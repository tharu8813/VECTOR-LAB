using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class NodeBeamChecks
    {
        private const float Step = 1f / 120f;
        private const int Substeps = 8;

        private static void RunCore()
        {
            var free = Pair(0f);
            free.ApplyImpulse(1, Vector3.right * 5f);
            Vector3 momentum = free.Momentum();
            double startEnergy = free.MechanicalEnergy(), peakError = 0;
            for (int i = 0; i < 240; i++)
            {
                free.Step(Step, Substeps, Vector3.zero);
                Require((free.Momentum() - momentum).magnitude < .01f, "Internal forces changed momentum.");
                peakError = Math.Max(peakError, Math.Abs(free.MechanicalEnergy() - startEnergy) / startEnergy);
            }
            Require(peakError < .03, "Elastic energy drift exceeded 3 percent.");

            var damped = Pair(20f);
            damped.ApplyImpulse(1, Vector3.right * 5f);
            double dampedStart = damped.MechanicalEnergy();
            for (int i = 0; i < 240; i++) damped.Step(Step, Substeps, Vector3.zero);
            // Free center-of-mass motion retains kinetic energy.
            Require(damped.MechanicalEnergy() < dampedStart * .6, "Damping did not remove relative motion energy.");
            Require((damped.Momentum() - Vector3.right * 5f).magnitude < .01f, "Damping changed total momentum.");

            foreach (float sign in new[] { 1f, -1f })
            {
                var plastic = Pair(35f, .015f, .8f, 90f, .3f, true);
                plastic.ApplyImpulse(1, Vector3.right * (15f * sign));
                for (int i = 0; i < 360; i++) plastic.Step(Step, Substeps, Vector3.zero);
                float rest = plastic.RestLength(0);
                Require(!plastic.IsBroken(0) && (rest - 1f) * sign > .01f, "Plastic rest length did not persist.");
                Require(Mathf.Abs(Vector3.Distance(plastic.Position(0), plastic.Position(1)) - rest) < .005f,
                    "Unloaded beam did not settle near its plastic length.");
                Require(plastic.Position(0) == Vector3.zero, "Fixed anchor moved.");
                plastic.Reset();
                Require(plastic.RestLength(0) == 1f && plastic.Velocity(1) == Vector3.zero, "Reset did not restore plastic state.");
            }

            var fracture = Pair(0f, .02f, .08f, 0f, 0f, true);
            fracture.ApplyImpulse(1, Vector3.right * 20f);
            for (int i = 0; i < 120 && !fracture.IsBroken(0); i++) fracture.Step(Step, Substeps, Vector3.zero);
            Require(fracture.IsBroken(0), "Beam did not fracture.");
            Vector3 v = fracture.Velocity(1);
            fracture.Step(Step, Substeps, Vector3.zero);
            Require((fracture.Velocity(1) - v).magnitude < 1e-5f, "Broken beam continued applying force.");
            fracture.Reset();
            Require(!fracture.IsBroken(0) && fracture.Position(1) == Vector3.right, "Fracture reset failed.");

            bool rejected = false;
            try { fracture.Step(1f, 1, Vector3.zero); } catch (ArgumentException) { rejected = true; }
            Require(rejected, "Unstable timestep was not rejected.");
            Debug.Log($"VECTOR LAB NODE BEAM CORE PASS | elastic peak relative energy error {peakError:P3}");
        }

        // One registry for Unity and the standalone C# harness. Unity
        // remains fail-fast; the harness can collect individual failures.
        internal static void RunEach(Action<string,Action> execute)
        {
            execute("NodeBeamCore",RunCore);
            execute(nameof(NodeBeamLatticeChecks),NodeBeamLatticeChecks.Run);
            execute(nameof(NodeBeamLoadChecks),NodeBeamLoadChecks.Run);
            execute(nameof(NodeBeamBendChecks),NodeBeamBendChecks.Run);
            execute(nameof(TorsionSectionChecks),TorsionSectionChecks.Run);
            execute(nameof(ColumnBucklingChecks),ColumnBucklingChecks.Run);
            execute(nameof(PlasticCrushChecks),PlasticCrushChecks.Run);
            execute(nameof(CrushFrameChecks),CrushFrameChecks.Run);
            execute(nameof(MovingAxisTwistChecks),MovingAxisTwistChecks.Run);
            execute(nameof(PlaneContactChecks),PlaneContactChecks.Run);
            execute(nameof(PlaneFrictionChecks),PlaneFrictionChecks.Run);
            execute(nameof(SelfContactChecks),SelfContactChecks.Run);
            execute(nameof(CombinedContactChecks),CombinedContactChecks.Run);
            execute(nameof(SpatialContactChecks),SpatialContactChecks.Run);
            execute(nameof(StaticBoxChecks),StaticBoxChecks.Run);
            execute(nameof(SweptContactChecks),SweptContactChecks.Run);
            execute(nameof(SweptSelfContactChecks),SweptSelfContactChecks.Run);
            execute(nameof(UnifiedSweptContactChecks),UnifiedSweptContactChecks.Run);
            execute(nameof(SweptBroadphaseChecks),SweptBroadphaseChecks.Run);
            execute(nameof(ResearchChassisChecks),ResearchChassisChecks.Run);
            execute(nameof(ChassisRetentionChecks),ChassisRetentionChecks.Run);
            execute(nameof(OffsetChassisChecks),OffsetChassisChecks.Run);
            execute(nameof(SideChassisChecks),SideChassisChecks.Run);
            execute(nameof(RefinedCabinChecks),RefinedCabinChecks.Run);
            execute(nameof(EnergyLedgerChecks),EnergyLedgerChecks.Run);
            execute(nameof(RestingConstraintChecks),RestingConstraintChecks.Run);
            execute(nameof(RoofDropChecks),RoofDropChecks.Run);
            execute(nameof(RefinedRoofDropChecks),RefinedRoofDropChecks.Run);
            execute(nameof(RefinedSkinBindingChecks),RefinedSkinBindingChecks.Run);
            execute(nameof(RefinedSedanBindingChecks),RefinedSedanBindingChecks.Run);
            execute(nameof(RefinedCutSurfaceChecks),RefinedCutSurfaceChecks.Run);
            execute(nameof(RefinedComponentGraphChecks),RefinedComponentGraphChecks.Run);
            execute(nameof(RefinedSuspensionSupportChecks),RefinedSuspensionSupportChecks.Run);
            execute(nameof(RefinedUnsprungSuspensionChecks),RefinedUnsprungSuspensionChecks.Run);
            execute(nameof(RefinedSuspensionEnduranceChecks),RefinedSuspensionEnduranceChecks.Run);
            execute(nameof(RefinedTireFrictionChecks),RefinedTireFrictionChecks.Run);
            execute(nameof(RefinedWheelRotationChecks),RefinedWheelRotationChecks.Run);
            execute(nameof(RefinedTireDriveChecks),RefinedTireDriveChecks.Run);
            execute(nameof(PowertrainChassisChecks),PowertrainChassisChecks.Run);
            execute(nameof(CasedPowertrainChecks),CasedPowertrainChecks.Run);
            execute(nameof(NodeFaceContactChecks),NodeFaceContactChecks.Run);
            execute(nameof(NodeFaceBoundaryChecks),NodeFaceBoundaryChecks.Run);
            execute(nameof(SweptNodeFaceChecks),SweptNodeFaceChecks.Run);
            execute(nameof(UnifiedFaceCcdChecks),UnifiedFaceCcdChecks.Run);
            execute(nameof(EngineReleaseChecks),EngineReleaseChecks.Run);
            execute(nameof(NaturalMountFailureChecks),NaturalMountFailureChecks.Run);
            execute(nameof(FreeEngineFailureChecks),FreeEngineFailureChecks.Run);
            execute(nameof(UnderbodyFailureChecks),UnderbodyFailureChecks.Run);
            execute(nameof(CoupledRestingChecks),CoupledRestingChecks.Run);
            execute(nameof(RestingVelocityChecks),RestingVelocityChecks.Run);
            execute(nameof(PredictiveRestingChecks),PredictiveRestingChecks.Run);
            execute(nameof(DenseCabinChassisChecks),DenseCabinChassisChecks.Run);
            execute(nameof(CabinDensityComparisonChecks),CabinDensityComparisonChecks.Run);
            execute(nameof(CabinLocalResponseChecks),CabinLocalResponseChecks.Run);
            execute(nameof(PanelCouponChecks),PanelCouponChecks.Run);
            execute(nameof(PanelImpactChecks),PanelImpactChecks.Run);
            execute(nameof(PanelMountFailureChecks),PanelMountFailureChecks.Run);
            execute(nameof(PanelledDenseChassisChecks),PanelledDenseChassisChecks.Run);
            execute(nameof(RoofSkinContactChecks),RoofSkinContactChecks.Run);
            execute(nameof(IntegratedPanelFailureChecks),IntegratedPanelFailureChecks.Run);
            execute(nameof(MultiPanelChassisChecks),MultiPanelChassisChecks.Run);
            execute(nameof(FrontPanelChassisChecks),FrontPanelChassisChecks.Run);
            execute(nameof(FrontPanelWallChecks),FrontPanelWallChecks.Run);
            execute(nameof(IntegratedPowertrainChecks),IntegratedPowertrainChecks.Run);
            execute(nameof(LongitudinalPowertrainChecks),LongitudinalPowertrainChecks.Run);
        }

        public static void Run()
        {
            RunEach((name,check)=>check());
            Debug.Log("VECTOR LAB NODE BEAM PASS | core and registered research fixtures");
        }

        private static NodeBeamSolver Pair(float damping, float yield = .3f, float fracture = .9f,
            float plastic = 0f, float maxPlastic = 0f, bool anchor = false)
        {
            return new NodeBeamSolver(new[] {
                new NodeBeamSolver.NodeSpec(Vector3.zero, 2f, anchor),
                new NodeBeamSolver.NodeSpec(Vector3.right, 2f)
            }, new[] { new NodeBeamSolver.BeamSpec(0, 1, 2000f, damping, yield, fracture, plastic, maxPlastic) });
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
