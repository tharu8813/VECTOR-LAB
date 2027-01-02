using System;
using System.Threading;
using System.Threading.Tasks;

namespace VectorLab.Game.Menu
{
    /// <summary>
    /// Manages asynchronous map image generation with bounded auto-retry,
    /// cancellation on scene/town switch, stale-result rejection, and
    /// last-valid-map preservation so route guidance continues even on failure.
    /// </summary>
    public sealed class TownMapRecovery : IDisposable
    {
        public const int DefaultMaxRetries = 3;

        public enum Status
        {
            Idle,
            Loading,
            Ready,
            Retrying,
            Failed
        }

        public struct MapData
        {
            public byte[] Pixels;
            public int Width;
            public int Height;
            public int PlanId;
        }

        private readonly int maxRetries;
        private readonly double baseBackoffSeconds;
        private CancellationTokenSource cts;
        private Task<MapData> activeTask;
        private int generation;
        private int activeGeneration;
        private int activePlanId;
        private int attempts;
        private double retryAt;

        public Status State { get; private set; } = Status.Idle;
        public int Attempts => attempts;
        public int Generation => generation;
        public string LastError { get; private set; }
        public bool HasValidMap { get; private set; }
        public int ValidPlanId { get; private set; } = -1;
        public int IgnoredStaleResults { get; private set; }

        public TownMapRecovery(int maxRetries = DefaultMaxRetries, double baseBackoffSeconds = 1.5)
        {
            this.maxRetries = Math.Max(1, maxRetries);
            this.baseBackoffSeconds = Math.Max(0.05, baseBackoffSeconds);
        }

        /// <summary>
        /// Cancels any in-flight generation and advances the generation counter
        /// so late results from previous scenes/plans are strictly ignored.
        /// </summary>
        public void CancelCurrent(bool clearValidMap, bool waitForExit = false)
        {
            generation++;
            var running = activeTask;
            if (cts != null)
            {
                try { cts.Cancel(); } catch (ObjectDisposedException) { }
            }
            if (waitForExit && running != null && !running.IsCompleted)
            {
                try { running.Wait(2000); } catch (AggregateException) { }
            }
            if (cts != null)
            {
                cts.Dispose();
                cts = null;
            }
            activeTask = null;
            activeGeneration = 0;
            attempts = 0;
            retryAt = 0;
            LastError = null;
            if (clearValidMap)
            {
                HasValidMap = false;
                ValidPlanId = -1;
            }
            State = HasValidMap ? Status.Ready : Status.Idle;
        }

        /// <summary>
        /// Requests generation for <paramref name="planId"/> if not already ready or in-flight.
        /// Returns true when a fresh result was accepted into <paramref name="accepted"/>.
        /// </summary>
        public bool Step(int planId, double nowSeconds, Func<CancellationToken, MapData> paintJob, out MapData accepted)
        {
            accepted = default;
            if (paintJob == null) return false;

            // If a task is active, poll its completion.
            if (activeTask != null)
            {
                if (!activeTask.IsCompleted) return false;

                var completed = activeTask;
                int taskGen = activeGeneration;
                int taskPlan = activePlanId;
                activeTask = null;

                // Reject stale or cancelled results (scene/town switched mid-flight).
                if (taskGen != generation || taskPlan != planId || completed.IsCanceled)
                {
                    IgnoredStaleResults++;
                    return false;
                }

                if (completed.IsFaulted)
                {
                    var ex = completed.Exception?.GetBaseException();
                    LastError = ex != null ? ex.Message : "Unknown map generation error";
                    if (attempts < maxRetries)
                    {
                        double delay = baseBackoffSeconds * Math.Pow(2, attempts - 1);
                        retryAt = nowSeconds + delay;
                        State = Status.Retrying;
                    }
                    else
                    {
                        State = Status.Failed;
                    }
                    return false;
                }

                var result = completed.Result;
                if (result.Pixels == null || result.Pixels.Length == 0 || result.Width <= 0 || result.Height <= 0)
                {
                    LastError = "Map generator returned empty pixel buffer";
                    if (attempts < maxRetries)
                    {
                        double delay = baseBackoffSeconds * Math.Pow(2, attempts - 1);
                        retryAt = nowSeconds + delay;
                        State = Status.Retrying;
                    }
                    else
                    {
                        State = Status.Failed;
                    }
                    return false;
                }

                HasValidMap = true;
                ValidPlanId = planId;
                LastError = null;
                State = Status.Ready;
                accepted = result;
                return true;
            }

            // Already have a valid map for this plan.
            if (HasValidMap && ValidPlanId == planId && State == Status.Ready)
                return false;

            // Exhausted retries for this generation; wait for explicit retry or scene change.
            if (State == Status.Failed)
                return false;

            // Waiting for retry backoff window.
            if (State == Status.Retrying && nowSeconds < retryAt)
                return false;

            // Start a new attempt.
            StartAttempt(planId, paintJob);
            return false;
        }

        /// <summary>
        /// Allows manual retry after failure without losing the last valid map.
        /// </summary>
        public void RequestRetry()
        {
            if (State == Status.Failed)
            {
                attempts = 0;
                retryAt = 0;
                LastError = null;
                State = Status.Idle;
            }
        }

        private void StartAttempt(int planId, Func<CancellationToken, MapData> paintJob)
        {
            if (cts != null)
            {
                try { cts.Cancel(); } catch (ObjectDisposedException) { }
                cts.Dispose();
            }
            cts = new CancellationTokenSource();
            var token = cts.Token;
            attempts++;
            generation++;
            activeGeneration = generation;
            activePlanId = planId;
            State = Status.Loading;
            activeTask = Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();
                var data = paintJob(token);
                token.ThrowIfCancellationRequested();
                data.PlanId = planId;
                return data;
            }, token);
        }

        public void Dispose()
        {
            CancelCurrent(clearValidMap: true);
        }
    }
}
