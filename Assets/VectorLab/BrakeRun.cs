using UnityEngine;

namespace VectorLab
{
    public sealed class BrakeRun
    {
        public enum Phase { Ready, Measuring, Finished, Cancelled }

        public Phase State { get; private set; }
        public float EntryKmh { get; private set; }
        public float Distance { get; private set; }
        private Vector3 previousPosition;

        public void Reset()
        {
            State = Phase.Ready;
            EntryKmh = Distance = 0f;
        }

        public void Observe(Vector3 position, float speed, bool braking, bool invalid)
        {
            if (State == Phase.Ready && braking && speed >= 2f && !invalid)
            {
                State = Phase.Measuring;
                EntryKmh = speed * 3.6f;
                previousPosition = position;
                return;
            }

            if (State != Phase.Measuring)
                return;

            if (!braking || invalid)
            {
                State = Phase.Cancelled;
                return;
            }

            Distance += Vector3.ProjectOnPlane(position - previousPosition, Vector3.up).magnitude;
            previousPosition = position;
            if (speed < .35f)
                State = Phase.Finished;
        }
    }
}
