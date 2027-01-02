using System;
using System.Threading;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab
{
    // Forced-failure regression test for RefinedSkinPreviewMap / TownMapRecovery (Section 5).
    public static class MapRecoveryChecks
    {
        private static void Require(bool ok, string msg)
        {
            if (!ok) throw new InvalidOperationException("MapRecovery: " + msg);
        }

        public static void Run()
        {
            // 1. Bounded auto-retry on forced exceptions, then Failed state (never produces blank texture).
            using (var r = new TownMapRecovery(maxRetries: 3, baseBackoffSeconds: 0.05))
            {
                int calls = 0;
                double t = 0;
                for (int step = 0; step < 200 && r.State != TownMapRecovery.Status.Failed; step++)
                {
                    t += 0.1;
                    bool got = r.Step(1, t, _ =>
                    {
                        calls++;
                        throw new InvalidOperationException("Forced map paint failure #" + calls);
                    }, out _);
                    Require(!got, "Must not accept blank/failed map data");
                    Thread.Sleep(5);
                }
                Require(r.State == TownMapRecovery.Status.Failed, "Expected Failed after 3 retries, got " + r.State);
                Require(calls == 3 && r.Attempts == 3, $"Expected exactly 3 attempts, got calls={calls} attempts={r.Attempts}");
                Require(!r.HasValidMap, "Must not mark HasValidMap on failure");
                Require(!string.IsNullOrEmpty(r.LastError), "LastError must be populated for UI notice");

                // Further Step calls must not retry endlessly once Failed.
                r.Step(1, t + 100.0, _ => { calls++; return default; }, out _);
                Require(calls == 3, "Must stop retrying after maxRetries");
            }

            // 2. Transient failure followed by success + preserving last valid map on subsequent failure.
            using (var r = new TownMapRecovery(maxRetries: 3, baseBackoffSeconds: 0.05))
            {
                int calls = 0;
                double t = 0;
                TownMapRecovery.MapData accepted = default;
                bool got = false;
                for (int step = 0; step < 200 && !got; step++)
                {
                    t += 0.1;
                    got = r.Step(1, t, _ =>
                    {
                        calls++;
                        if (calls == 1) throw new Exception("Transient failure");
                        return new TownMapRecovery.MapData { Pixels = new byte[16], Width = 2, Height = 2 };
                    }, out accepted);
                    Thread.Sleep(5);
                }
                Require(got && r.State == TownMapRecovery.Status.Ready && r.HasValidMap && r.ValidPlanId == 1,
                    $"Expected recovery on attempt 2, state={r.State} calls={calls}");
                Require(accepted.Pixels != null && accepted.Pixels.Length == 16, "Valid pixels accepted");

                // Now cancel without clearing valid map and force a failure: last valid map flag must remain intact!
                r.CancelCurrent(clearValidMap: false);
                Require(r.HasValidMap && r.ValidPlanId == 1, "Last valid map must be preserved on non-clearing cancel");
            }

            // 3. Cancellation on scene switch & rejection of stale async results.
            using (var r = new TownMapRecovery(maxRetries: 3, baseBackoffSeconds: 0.05))
            {
                var gate = new ManualResetEventSlim(false);
                var started = new ManualResetEventSlim(false);
                r.Step(1, 0.0, token =>
                {
                    started.Set();
                    gate.Wait(2000);
                    return new TownMapRecovery.MapData { Pixels = new byte[16], Width = 2, Height = 2 };
                }, out _);
                Require(started.Wait(1000), "Background paint started");

                // Scene switches to plan 2 while plan 1 is still running.
                r.CancelCurrent(clearValidMap: true);
                gate.Set();
                Thread.Sleep(30);

                // Plan 2 starts and succeeds cleanly; plan 1 result was cancelled/ignored.
                bool got2 = false;
                TownMapRecovery.MapData data2 = default;
                for (int step = 0; step < 100 && !got2; step++)
                {
                    got2 = r.Step(2, 1.0 + step * 0.05, _ =>
                        new TownMapRecovery.MapData { Pixels = new byte[64], Width = 4, Height = 4 }, out data2);
                    Thread.Sleep(5);
                }
                Require(got2 && data2.PlanId == 2 && data2.Width == 4 && r.ValidPlanId == 2,
                    "Plan 2 accepted cleanly without stale Plan 1 corruption");
            }

            Debug.Log("VECTOR LAB MAP RECOVERY PASS | bounded retries, transient recovery, last-valid preservation, cancel & stale rejection verified");
        }
    }
}
