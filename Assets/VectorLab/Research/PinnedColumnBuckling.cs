using System;

namespace VectorLab.Research
{
    // Displacement-controlled, planar, first-mode pinned-pinned column.
    // Small-slope geometric nonlinearity; linear elastic material.
    // Independent research model, not a general 3D beam or crash solver.
    public sealed class PinnedColumnBuckling
    {
        private readonly double gradient, bending, axial, modalMass, damping, maxAmplitude;
        public double Length { get; }
        public int Intervals { get; }
        public double EulerLoad { get; }
        public double CriticalLoad => bending / gradient;
        public double CriticalShortening => CriticalLoad / axial;
        public double Shortening { get; private set; }
        public double Amplitude { get; private set; }
        public double Velocity { get; private set; }
        // Positive is compression; negative is tension.
        public double AxialReaction => axial * (Shortening - .5 * gradient * Amplitude * Amplitude);
        public double EquilibriumAmplitude => Math.Sqrt(Math.Max(0, 2 * (Shortening - CriticalShortening) / gradient));

        public PinnedColumnBuckling(CircularSection section, double length, int intervals, double modalDamping)
        {
            if (section == null || !Finite(length) || length <= 0 || intervals < 4 || intervals > 1024 ||
                !Finite(modalDamping) || modalDamping < 0)
                throw new ArgumentException("Invalid pinned-column parameters.");
            Length = length; Intervals = intervals; damping = modalDamping;
            double h = length / intervals;
            double lambda = 4 * Math.Pow(Math.Sin(Math.PI / (2 * intervals)), 2);
            // y_i = q sin(pi*i/N). Sum sin² = N/2.
            gradient = lambda * intervals / (2 * h);
            bending = section.YoungModulus * section.SecondMoment * lambda * lambda * intervals / (2 * h * h * h);
            axial = section.AxialStiffness(length);
            modalMass = section.Mass(length) / 2;
            // Conservative finite-difference slope bound of 0.1.
            maxAmplitude = .1 * h / Math.Sqrt(lambda);
            EulerLoad = Math.PI * Math.PI * section.YoungModulus * section.SecondMoment / (length * length);
            if (!Positive(gradient) || !Positive(bending) || !Positive(axial) ||
                !Positive(modalMass) || !Positive(maxAmplitude) || !Positive(EulerLoad) ||
                !Positive(CriticalLoad) || !Positive(CriticalShortening))
                throw new ArgumentException("Column properties overflow or underflow.");
        }

        public void Reset(double initialAmplitude = 0)
        {
            if (!Finite(initialAmplitude) || Math.Abs(initialAmplitude) > maxAmplitude)
                throw new ArgumentException("Seed outside small-slope envelope.");
            Amplitude = initialAmplitude; Velocity = 0; Shortening = 0;
        }

        public void SetShortening(double value)
        {
            if (!Finite(value) || value < 0 || value > .01 * Length)
                throw new ArgumentException("Shortening outside research envelope (0-1% length).");
            Shortening = value;
        }

        public double TransversePosition(int station)
        {
            if (station < 0 || station > Intervals) throw new ArgumentOutOfRangeException(nameof(station));
            if (station == 0 || station == Intervals) return 0;
            return Amplitude * Math.Sin(Math.PI * station / Intervals);
        }

        public double MechanicalEnergy()
        {
            double extension = Shortening - .5 * gradient * Amplitude * Amplitude;
            return .5 * modalMass * Velocity * Velocity + .5 * bending * Amplitude * Amplitude
                + .5 * axial * extension * extension;
        }

        public void Step(double seconds, int substeps)
        {
            if (!Finite(seconds) || seconds <= 0 || substeps < 1 || substeps > 1024)
                throw new ArgumentException("Invalid column step.");
            double h = seconds / substeps;
            // Bound absolute tangent stiffness across the permitted amplitude.
            double bound = bending + axial * gradient *
                (Shortening + 1.5 * gradient * maxAmplitude * maxAmplitude);
            if (!Positive(h) || !Finite(bound) || h * Math.Sqrt(bound / modalMass) > .25 ||
                h * damping / modalMass > .25)
                throw new ArgumentException("Substep too large for column parameters.");
            for (int s = 0; s < substeps; s++)
            {
                double force = (AxialReaction * gradient - bending) * Amplitude - damping * Velocity;
                double velocity = Velocity + h * force / modalMass;
                double amplitude = Amplitude + h * velocity;
                if (!Finite(velocity) || !Finite(amplitude) || Math.Abs(amplitude) > maxAmplitude)
                    throw new InvalidOperationException("Column left small-slope envelope; reset required.");
                Velocity = velocity; Amplitude = amplitude;
            }
        }

        private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
        private static bool Positive(double v) => Finite(v) && v > 0;
    }
}
