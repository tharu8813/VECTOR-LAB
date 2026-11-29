using System;

namespace VectorLab.Research
{
    // Linear isotropic elastic, circular solid or annular section. SI units.
    // Not a substitute for rectangular thin-wall torsion or local shell buckling.
    public sealed class CircularSection
    {
        public double YoungModulus { get; }
        public double PoissonRatio { get; }
        public double Density { get; }
        public double Area { get; }
        public double SecondMoment { get; }
        public double PolarMoment => 2 * SecondMoment;
        public double ShearModulus => YoungModulus / (2 * (1 + PoissonRatio));

        public CircularSection(double outerRadius, double innerRadius, double youngModulus,
            double poissonRatio, double density)
        {
            if (!Positive(outerRadius) || !Finite(innerRadius) || innerRadius < 0 ||
                innerRadius >= outerRadius || !Positive(youngModulus) ||
                !Finite(poissonRatio) || poissonRatio <= -1 || poissonRatio >= .5 || !Positive(density))
                throw new ArgumentException("Invalid circular section or isotropic material.");
            YoungModulus = youngModulus;
            PoissonRatio = poissonRatio;
            Density = density;
            Area = Math.PI * (outerRadius - innerRadius) * (outerRadius + innerRadius);
            SecondMoment = Area * (outerRadius * outerRadius + innerRadius * innerRadius) / 4;
            if (!Positive(Area) || !Positive(SecondMoment) || !Positive(PolarMoment) || !Positive(ShearModulus))
                throw new ArgumentException("Section properties overflow or underflow.");
        }

        public double AxialStiffness(double length) => Checked(YoungModulus * Area / Length(length));
        public double BendStiffness(double length) => Checked(YoungModulus * SecondMoment / Length(length));
        public double TorsionStiffness(double length) => Checked(ShearModulus * PolarMoment / Length(length));
        public double Mass(double length) => Checked(Density * Area * Length(length));
        public double SpinInertia(double length) => Checked(Density * PolarMoment * Length(length));

        private static double Length(double v)
        {
            if (!Positive(v)) throw new ArgumentOutOfRangeException(nameof(v));
            return v;
        }

        private static double Checked(double v)
        {
            if (!Positive(v)) throw new ArgumentException("Derived section property overflow or underflow.");
            return v;
        }

        private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
        private static bool Positive(double v) => Finite(v) && v > 0;
    }
}
