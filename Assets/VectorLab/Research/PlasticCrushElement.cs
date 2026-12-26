using System;

namespace VectorLab.Research
{
    // Compression-only phenomenological crush element. Displacement in m,
    // force in N, stiffness in N/m, work in J. No tension or rate dependence.
    // The yield envelope hardens, with additional hardening after densification.
    public sealed class PlasticCrushElement
    {
        private readonly double elastic, yield, hardening, denseStart, denseHardening, stroke;
        public double Compression { get; private set; }
        public double PermanentCompression { get; private set; }
        public double Force { get; private set; }
        public double ElasticEnergy => .5 * Force * Force / elastic;
        // All irreversible envelope work is counted as absorbed; this is not
        // a thermodynamic split between heat and stored hardening energy.
        public double AbsorbedWork
        {
            get
            {
                double p = PermanentCompression, dense = Math.Max(0, p - denseStart);
                return yield * p + .5 * hardening * p * p + .5 * denseHardening * dense * dense;
            }
        }

        public PlasticCrushElement(double elasticStiffness, double yieldForce, double hardeningStiffness,
            double densificationStart, double densificationHardening, double maximumStroke)
        {
            if (!Positive(elasticStiffness) || !Positive(yieldForce) || !Nonnegative(hardeningStiffness) ||
                !Nonnegative(densificationStart) || !Nonnegative(densificationHardening) ||
                !Positive(maximumStroke) || densificationStart >= maximumStroke)
                throw new ArgumentException("Invalid crush element properties.");
            elastic = elasticStiffness; yield = yieldForce; hardening = hardeningStiffness;
            denseStart = densificationStart; denseHardening = densificationHardening; stroke = maximumStroke;
            if (!Finite(elastic + hardening + denseHardening) || !Finite(elastic * stroke) ||
                !Finite(Envelope(stroke)) || !Finite(denseHardening * denseStart) ||
                !Finite(.5 * elastic * stroke * stroke) ||
                !Finite(yield * stroke + .5 * (hardening + denseHardening) * stroke * stroke))
                throw new ArgumentException("Crush properties overflow.");
        }

        public void Reset()
        {
            Compression = 0; PermanentCompression = 0; Force = 0;
        }

        // Prescribed displacement; exact monotonic return to piecewise-linear
        // yield envelope. Unloading/reloading below yield leaves plastic state.
        // A force-free gap remains until the permanent compression is reached.
        // Beyond the validated stroke the same envelope keeps hardening, but
        // only when the caller accepts that extrapolation.
        public void SetCompression(double value,bool allowOverstroke=false)
        {
            if (!Nonnegative(value) || value > stroke && !allowOverstroke)
                throw new ArgumentOutOfRangeException(nameof(value), "Outside validated crush stroke.");
            double p = PermanentCompression;
            double trial = elastic * (value - p);
            if (trial > Envelope(p))
            {
                double candidate = (elastic * value - yield) / (elastic + hardening);
                if (candidate > denseStart)
                    candidate = (elastic * value - yield + denseHardening * denseStart) /
                        (elastic + hardening + denseHardening);
                p = Math.Max(p, Math.Min(value, candidate));
            }
            double force = Math.Max(0, elastic * (value - p));
            if (!Finite(p) || !Finite(force))
                throw new InvalidOperationException("Nonfinite crush state.");
            Compression = value; PermanentCompression = p; Force = force;
        }

        private double Envelope(double p) => yield + hardening * p + denseHardening * Math.Max(0, p - denseStart);
        private static bool Finite(double x) => !double.IsNaN(x) && !double.IsInfinity(x);
        private static bool Positive(double x) => Finite(x) && x > 0;
        private static bool Nonnegative(double x) => Finite(x) && x >= 0;
    }
}
