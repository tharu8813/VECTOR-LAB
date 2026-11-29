using System;

namespace VectorLab.Research
{
    // Independent scalar rotational solver, all stations share a fixed world axis.
    // Angles are unwrapped radians; no translation or moving-axis coupling.
    public sealed class FixedAxisTorsion
    {
        private readonly double[] inertia, stiffness, damping;
        private readonly bool[] fixedStation;
        private readonly double[] angle, omega, load, net;
        private readonly double rate, dampingRate;

        public int StationCount => angle.Length;
        public double Angle(int i) => angle[i];
        public double AngularVelocity(int i) => omega[i];

        public FixedAxisTorsion(double[] inertias, bool[] anchors, double[] segmentStiffness, double[] segmentDamping)
        {
            if (inertias == null || inertias.Length < 2 || anchors == null || anchors.Length != inertias.Length ||
                segmentStiffness == null || segmentDamping == null || segmentStiffness.Length != inertias.Length - 1 ||
                segmentDamping.Length != segmentStiffness.Length)
                throw new ArgumentException("Invalid torsion chain dimensions.");
            inertia = (double[])inertias.Clone();
            fixedStation = (bool[])anchors.Clone();
            stiffness = (double[])segmentStiffness.Clone();
            damping = (double[])segmentDamping.Clone();
            angle = new double[inertia.Length]; omega = new double[inertia.Length];
            load = new double[inertia.Length]; net = new double[inertia.Length];
            for (int i = 0; i < stiffness.Length; i++)
                if (!Finite(stiffness[i]) || stiffness[i] <= 0 || !Finite(damping[i]) || damping[i] < 0)
                    throw new ArgumentException("Invalid torsion spring.");
            double maxK = 0, maxC = 0;
            for (int i = 0; i < inertia.Length; i++)
            {
                if (!Finite(inertia[i]) || inertia[i] <= 0) throw new ArgumentException("Invalid spin inertia.");
                if (fixedStation[i]) continue;
                double k = (i > 0 ? stiffness[i - 1] : 0) + (i < stiffness.Length ? stiffness[i] : 0);
                double c = (i > 0 ? damping[i - 1] : 0) + (i < damping.Length ? damping[i] : 0);
                maxK = Math.Max(maxK, 2 * k / inertia[i]);
                maxC = Math.Max(maxC, 2 * c / inertia[i]);
            }
            rate = Math.Sqrt(maxK); dampingRate = maxC;
            if (!Finite(rate) || !Finite(dampingRate)) throw new ArgumentException("Torsion rates overflow.");
        }

        public void Reset()
        {
            Array.Clear(angle, 0, angle.Length); Array.Clear(omega, 0, omega.Length);
            Array.Clear(load, 0, load.Length); Array.Clear(net, 0, net.Length);
        }

        public void SetTorque(int i, double torque)
        {
            if (!Finite(torque)) throw new ArgumentException("Torque must be finite.");
            load[i] = torque;
        }

        public void ApplyAngularImpulse(int i, double impulse)
        {
            if (!Finite(impulse)) throw new ArgumentException("Impulse must be finite.");
            if (fixedStation[i]) return;
            double next = omega[i] + impulse / inertia[i];
            if (!Finite(next)) throw new ArgumentException("Angular impulse overflows.");
            omega[i] = next;
        }

        public double SegmentTorque(int i) =>
            stiffness[i] * (angle[i + 1] - angle[i]) + damping[i] * (omega[i + 1] - omega[i]);

        public void Step(double seconds, int substeps)
        {
            if (!Finite(seconds) || seconds <= 0 || substeps < 1 || substeps > 1024)
                throw new ArgumentException("Invalid torsion step.");
            double h = seconds / substeps;
            if (h <= 0 || h * rate > .25 || h * dampingRate > .25)
                throw new ArgumentException("Substep too large for torsion stiffness/damping.");
            for (int s = 0; s < substeps; s++)
            {
                Array.Copy(load, net, load.Length);
                for (int i = 0; i < stiffness.Length; i++)
                {
                    double torque = SegmentTorque(i);
                    net[i] += torque;
                    net[i + 1] -= torque;
                }
                for (int i = 0; i < angle.Length; i++)
                {
                    if (fixedStation[i]) continue;
                    omega[i] += h * net[i] / inertia[i];
                    angle[i] += h * omega[i];
                    if (!Finite(angle[i]) || !Finite(omega[i]))
                        throw new InvalidOperationException("Nonfinite torsion state; reset required.");
                }
            }
        }

        public double AngularMomentum()
        {
            double sum = 0;
            for (int i = 0; i < omega.Length; i++) sum += inertia[i] * omega[i];
            return sum;
        }

        public double MechanicalEnergy()
        {
            double sum = 0;
            for (int i = 0; i < omega.Length; i++) sum += .5 * inertia[i] * omega[i] * omega[i];
            for (int i = 0; i < stiffness.Length; i++)
            {
                double twist = angle[i + 1] - angle[i];
                sum += .5 * stiffness[i] * twist * twist;
            }
            return sum;
        }

        private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }
}
