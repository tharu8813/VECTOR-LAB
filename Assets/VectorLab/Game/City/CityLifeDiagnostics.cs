using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Section 6: Citizen AI diagnostics, normal-wait vs path-error classification,
    // stuck-path recovery, and per-citizen dev inspection data.
    public sealed partial class CityLife
    {
        public enum CitizenStopKind
        {
            Moving,
            NormalWait,
            PathError
        }

        public struct CitizenDiagnostic
        {
            public int Index;
            public string Role;
            public string Goal;
            public string State;
            public TrafficVector Position;
            public TrafficVector Destination;
            public double StateDuration;
            public int PathFailures;
            public CitizenStopKind StopKind;
            public string StopDetail;
        }

        public sealed partial class Person
        {
            public int PathFailures;
            public double DiagStateSince;
            internal int DiagLastStateKey;
            internal double DiagStuckSeconds;
        }

        public int TotalPathFailures { get; private set; }
        public int PathRecoveries { get; private set; }

        private void TrackCitizenDiagnostics(Person p)
        {
            double now = World.Time;
            int stateKey = ((int)p.Doing << 8) ^ ((int)p.Act << 4) ^ (int)p.Aim ^ (p.Staff != null ? ((int)p.Staff.State << 16) : 0);
            if (stateKey != p.DiagLastStateKey)
            {
                p.DiagLastStateKey = stateKey;
                p.DiagStateSince = now;
            }

            if (p.Staff != null) { p.DiagStuckSeconds = 0; return; }

            bool supposedToWalk = p.Doing == Doing.Walk && p.Act == Act.None && p.Friend == null && p.Trip == null && p.Cab == null && !p.Tours && !p.Hub;
            if (supposedToWalk && p.Velocity.SquareLength < 0.0025)
            {
                p.DiagStuckSeconds += Dt;
                // Recover from pathfinding stall so no citizen freezes indefinitely.
                if (p.DiagStuckSeconds > 12.0)
                {
                    p.PathFailures++;
                    TotalPathFailures++;
                    p.DiagStuckSeconds = 0;
                    p.Path.Clear();
                    Plan(p);
                    if (p.Path.Count > 0) PathRecoveries++;
                }
            }
            else
            {
                p.DiagStuckSeconds = 0;
            }
        }

        public CitizenDiagnostic InspectCitizen(int index)
        {
            var p = People[index];
            double now = World.Time;
            var dest = p.Position;
            if (p.Staff != null)
            {
                dest = p.Staff.State == StaffState.OffDuty || p.Staff.State == StaffState.CommutingOut
                    ? p.Staff.Home
                    : p.Staff.Post;
            }
            else if (p.Path.Count > 0)
            {
                dest = p.Path[p.Path.Count - 1].P;
            }

            CitizenStopKind stopKind = CitizenStopKind.Moving;
            string detail = "Walking";

            if (p.Staff != null)
            {
                var st = p.Staff.State;
                if (p.Staff.RetryAt > now)
                {
                    stopKind = CitizenStopKind.PathError;
                    detail = "Commute route unavailable, retry pending";
                }
                else if (p.Path.Count>0 && p.Path[0].Gate && p.Doing==Doing.Wait)
                {
                    stopKind = CitizenStopKind.NormalWait;
                    detail = "Waiting at crossing";
                }
                else if (st == StaffState.Working || st == StaffState.ServingCustomer || st == StaffState.Resting || st == StaffState.MealBreak || st == StaffState.ShiftChange || st == StaffState.OffDuty)
                {
                    stopKind = CitizenStopKind.NormalWait;
                    detail = st.ToString();
                }
                else
                {
                    stopKind = CitizenStopKind.Moving;
                    detail = st.ToString();
                }
            }
            else if (p.Velocity.SquareLength < 0.01)
            {
                if (p.Doing == Doing.Wait || p.Doing == Doing.Aboard || p.Doing == Doing.Down || p.Doing == Doing.Rise)
                {
                    stopKind = CitizenStopKind.NormalWait;
                    detail = p.On != null ? "CrosswalkWait" : p.Trip != null ? "BusWait" : p.Cab != null ? "TaxiWait" : p.Doing.ToString();
                }
                else if (p.Act != Act.None)
                {
                    stopKind = CitizenStopKind.NormalWait;
                    detail = "Act:" + p.Act;
                }
                else if (p.Path.Count == 0 || p.DiagStuckSeconds > 3.0)
                {
                    stopKind = CitizenStopKind.PathError;
                    detail = p.Path.Count == 0 ? "EmptyPath" : "Stalled(" + p.DiagStuckSeconds.ToString("F1") + "s)";
                }
                else
                {
                    stopKind = CitizenStopKind.NormalWait;
                    detail = "Yielding";
                }
            }

            return new CitizenDiagnostic
            {
                Index = index,
                Role = p.Staff != null ? "Staff:" + p.Staff.Role : "Citizen",
                Goal = p.Staff != null ? p.Staff.State.ToString() : p.Aim.ToString(),
                State = p.Doing + "/" + p.Act,
                Position = p.Position,
                Destination = dest,
                StateDuration = Math.Max(0, now - (p.Staff != null ? p.Staff.StateSince : p.DiagStateSince)),
                PathFailures = p.PathFailures,
                StopKind = stopKind,
                StopDetail = detail
            };
        }

        public void GatherNearestDiagnostics(TrafficVector origin, int maxCount, List<CitizenDiagnostic> output, out int moving, out int normalWait, out int pathErrors)
        {
            output.Clear();
            moving = normalWait = pathErrors = 0;
            // Count city-wide citizen stop states and find nearest maxCount citizens.
            var bestIdx = new int[maxCount];
            var bestDistSq = new double[maxCount];
            for (int k = 0; k < maxCount; k++) { bestIdx[k] = -1; bestDistSq[k] = double.MaxValue; }

            for (int i = 0; i < People.Count; i++)
            {
                var p = People[i];
                if (p.Act == Act.Away) continue;
                bool isMoving = p.Velocity.SquareLength >= 0.01;
                if (isMoving) moving++;
                else if (p.Staff != null && p.Staff.RetryAt > World.Time) pathErrors++;
                else if (p.Staff == null && p.Doing == Doing.Walk && p.Act == Act.None && (p.Path.Count == 0 || p.DiagStuckSeconds > 3.0)) pathErrors++;
                else normalWait++;

                double dx = p.Position.X - origin.X, dz = p.Position.Z - origin.Z;
                double dSq = dx * dx + dz * dz;
                if (dSq < bestDistSq[maxCount - 1])
                {
                    int slot = maxCount - 1;
                    while (slot > 0 && dSq < bestDistSq[slot - 1])
                    {
                        bestDistSq[slot] = bestDistSq[slot - 1];
                        bestIdx[slot] = bestIdx[slot - 1];
                        slot--;
                    }
                    bestDistSq[slot] = dSq;
                    bestIdx[slot] = i;
                }
            }

            for (int k = 0; k < maxCount; k++)
                if (bestIdx[k] >= 0) output.Add(InspectCitizen(bestIdx[k]));
        }
    }
}
