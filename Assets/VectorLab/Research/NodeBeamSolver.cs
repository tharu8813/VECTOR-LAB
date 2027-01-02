using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Research only: SI units, axial springs and optional straight bending joints, no vehicle/PhysX coupling.
    // The owner supplies a fixed step and explicitly selected substep count.
    public sealed class NodeBeamSolver
    {
        public readonly struct NodeSpec
        {
            public readonly Vector3 Position;
            public readonly float Mass;
            public readonly bool Fixed;
            public readonly float Radius;
            public NodeSpec(Vector3 position, float mass, bool fixedNode = false, float radius = 0f)
            { Position = position; Mass = mass; Fixed = fixedNode; Radius = radius; }
        }

        public readonly struct BeamSpec
        {
            public readonly int A, B;
            public readonly float Stiffness, Damping, YieldStrain, BreakStrain, PlasticRate, MaxPlasticStrain;
            public readonly bool TensionOnly;
            public BeamSpec(int a, int b, float stiffness, float damping, float yieldStrain,
                float breakStrain, float plasticRate, float maxPlasticStrain, bool tensionOnly = false)
            {
                A = a; B = b; Stiffness = stiffness; Damping = damping; YieldStrain = yieldStrain;
                BreakStrain = breakStrain; PlasticRate = plasticRate; MaxPlasticStrain = maxPlasticStrain; TensionOnly = tensionOnly;
            }
        }

        // Straight rest joint linking two axial beams that share a middle node.
        // Stiffness in N*m/rad^2 (small-angle tangent).
        public readonly struct BendSpec
        {
            public readonly int LeftBeam, RightBeam;
            public readonly float Stiffness;
            // Optional: angle in radians a fold may spring back by, rate at
            // which anything beyond it becomes permanent, and N*m*s/rad.
            public readonly float YieldAngle, PlasticRate, Damping;
            public bool Folds => PlasticRate > 0 || Damping > 0;
            public BendSpec(int leftBeam, int rightBeam, float stiffness, float yieldAngle = 0, float plasticRate = 0, float damping = 0)
            { LeftBeam = leftBeam; RightBeam = rightBeam; Stiffness = stiffness; YieldAngle = yieldAngle; PlasticRate = plasticRate; Damping = damping; }
        }

        public readonly struct BendJoint
        {
            public readonly BendSpec Spec;
            public readonly int A, B, C;
            public BendJoint(BendSpec spec, int a, int b, int c)
            { Spec = spec; A = a; B = b; C = c; }
        }

        // Independent compression-only link; never place an axial beam on the same pair.
        public readonly struct CrushSpec
        {
            public readonly int A, B;
            public readonly float Elastic, Yield, Hardening, DenseStart, DenseHardening, Stroke, TensionStiffness;
            public CrushSpec(int a, int b, float elastic, float yield, float hardening,
                float denseStart, float denseHardening, float stroke, float tensionStiffness = 0)
            {
                A = a; B = b; Elastic = elastic; Yield = yield; Hardening = hardening;
                DenseStart = denseStart; DenseHardening = denseHardening; Stroke = stroke; TensionStiffness = tensionStiffness;
            }
        }

        // Spine A-B, marker spokes A-C and B-D. All three must be axial beams.
        public readonly struct TwistSpec
        {
            public readonly int Spine, LeftSpoke, RightSpoke;
            public readonly float Stiffness;
            public TwistSpec(int spine, int leftSpoke, int rightSpoke, float stiffness)
            { Spine = spine; LeftSpoke = leftSpoke; RightSpoke = rightSpoke; Stiffness = stiffness; }
        }

        private readonly struct TwistJoint
        {
            public readonly TwistSpec Spec;
            public readonly int A, B, C, D;
            public readonly float MinimumLength;
            public TwistJoint(TwistSpec spec, int a, int b, int c, int d, float minimumLength)
            { Spec = spec; A = a; B = b; C = c; D = d; MinimumLength = minimumLength; }
        }

        private readonly NodeFaceContact.Spec[] faceContacts;
        private readonly bool continuousFaceContact;
        public long SweptFaceContactCount { get; private set; }
        public long SweptFaceQueryCount { get; private set; }
        public long SweptFaceUncertainCount { get; private set; }
        public double TruncatedFaceDriftTime { get; private set; }
        private readonly int[][] faceGroups;
        public int FacePatchCount=>faceGroups.Length;
        public int FaceContactCount=>faceContacts.Length;
        public long FaceContactImpulseCount { get; private set; }
        // Workload diagnostics, not wall-clock timers. Count only executed
        // discrete closest-feature queries and full frozen-potential evaluations.
        public long DiscreteFaceGeometryQueries { get; private set; }
        public long DiscreteFaceBoundsRejected { get; private set; }
        private readonly bool rejectDiscreteFaceBounds;
        private readonly int[] faceBoundsIds;
        private readonly int[][] vertexBoundsIds;
        private readonly NodeFaceContact.DiscreteBounds[] faceBoundsCache;
        private readonly bool[] faceBoundsValid;
        public int UniqueFaceBounds=>faceBoundsCache?.Length??0;
        public long FaceBoundsBuilds { get; private set; }
        public long FaceBoundsReuses { get; private set; }
        public long FaceBoundsInvalidations { get; private set; }
        private readonly int[] patchBoundsIds;
        private readonly int[][] patchBoundsVertices,vertexPatchBoundsIds;
        private readonly Vector3[] patchMin,patchMax;
        private readonly bool[] patchValid,patchValidated;
        private readonly bool directPatchValidation;
        public long PatchDirectValidationFaces { get; private set; }
        // Optional batch prefilter for discrete face sweeps (see FaceSweepPrefilter).
        // Only used with discrete triangle bounds rejection and patch bounds;
        // groups it marks separated are skipped exactly as the per-group path would.
        private IFaceSweepPrefilter faceSweepPrefilter;
        private FaceSweepLayout faceSweepLayout;
        private byte[] faceSweepSeparated;
        public IFaceSweepPrefilter FaceSweepPrefilter
        {
            get=>faceSweepPrefilter;
            set
            {
                if(value!=null&&(patchValid==null||!rejectDiscreteFaceBounds||continuousFaceContact))
                    throw new InvalidOperationException("Face sweep prefilter requires discrete bounds rejection and patch bounds.");
                if(value!=null&&faceSweepLayout==null){faceSweepLayout=BuildFaceSweepLayout();faceSweepSeparated=new byte[faceGroups.Length];}
                faceSweepPrefilter=value;
            }
        }
        public FaceSweepLayout FaceSweepLayoutForTests=>faceSweepLayout??BuildFaceSweepLayout();
        // Diagnostic: evaluate two prefilters at the current positions and
        // count groups where their flags differ (must be zero).
        public int CompareFaceSweepPrefilters(IFaceSweepPrefilter first,IFaceSweepPrefilter second)
        {
            var layout=FaceSweepLayoutForTests;
            var a=new byte[layout.GroupCount];var b=new byte[layout.GroupCount];
            first.Evaluate(layout,positions,a);second.Evaluate(layout,positions,b);
            int mismatches=0;
            for(int g=0;g<a.Length;g++)if(a[g]!=b[g])mismatches++;
            return mismatches;
        }
        public long FaceSweepPrefilterSkippedGroups { get; private set; }
        public long FaceSweepPrefilterEvaluations { get; private set; }
        private FaceSweepLayout BuildFaceSweepLayout()
        {
            if(patchBoundsIds==null)throw new InvalidOperationException("Face sweep layout requires patch bounds.");
            int groups=faceGroups.Length,faces=0;
            foreach(var group in faceGroups)faces+=group.Length;
            var query=new int[groups];var radius=new float[groups];var patch=new int[groups];
            var start=new int[groups];var count=new int[groups];
            var fa=new int[faces];var fb=new int[faces];var fc=new int[faces];
            int cursor=0;
            for(int g=0;g<groups;g++)
            {
                var group=faceGroups[g];
                query[g]=faceContacts[group[0]].Node;radius[g]=nodes[query[g]].Radius;
                patch[g]=patchBoundsIds[g];start[g]=cursor;count[g]=group.Length;
                foreach(int index in group)
                {
                    var f=faceContacts[index];
                    if(f.Node!=query[g])throw new InvalidOperationException("Face group mixes query nodes.");
                    fa[cursor]=f.A;fb[cursor]=f.B;fc[cursor]=f.C;cursor++;
                }
            }
            int patches=patchBoundsVertices.Length,vertices=0;
            foreach(var list in patchBoundsVertices)vertices+=list.Length;
            var vStart=new int[patches];var vCount=new int[patches];var flat=new int[vertices];
            cursor=0;
            for(int id=0;id<patches;id++)
            {
                vStart[id]=cursor;vCount[id]=patchBoundsVertices[id].Length;
                foreach(int v in patchBoundsVertices[id])flat[cursor++]=v;
            }
            return new FaceSweepLayout(query,radius,patch,start,count,fa,fb,fc,vStart,vCount,flat,nodes.Length);
        }
        public int UniquePatchBounds=>patchValid?.Length??0;
        public long PatchBoundsBuilds { get; private set; }
        public long PatchBoundsReuses { get; private set; }
        public long PatchBoundsInvalidations { get; private set; }
        public long PatchBoundsRejectedGroups { get; private set; }
        public long PatchBoundsRejectedFaces { get; private set; }
        public long PatchBoundsValidationFaces { get; private set; }
        private readonly (int Node,int Vertex)[] faceTravelPairs;
        private readonly int[] faceTravelNodes;
        private readonly Vector3[] facePredictedVelocities;
        public long FaceTravelPairChecks { get; private set; }
        public long FaceTravelVelocityEvaluations { get; private set; }
        public int UniqueFaceTravelPairs=>faceTravelPairs?.Length??0;
        private readonly (int Query,int Set)[] travelGroups;
        private readonly int[][] travelVertexSets;
        private readonly Vector3[] travelMin,travelMax;
        public long TravelGroupChecks { get; private set; }
        public long TravelGroupCertifiedPairs { get; private set; }
        public long TravelGroupBoundsBuilds { get; private set; }
        public long FrozenPotentialEvaluations { get; private set; }
        public long LocalFacePotentialEvaluations { get; private set; }
        public long LocalFacePotentialTerms { get; private set; }
        private readonly int[][] facePotentialTerms,nodePotentialTerms;
        private readonly int[] pairPotentialScratch;
        public long LocalStaticPotentialEvaluations { get; private set; }
        public long LocalSelfPotentialEvaluations { get; private set; }
        public long LocalStaticPotentialTerms { get; private set; }
        public long LocalSelfPotentialTerms { get; private set; }
        private readonly long[] nodeFaceImpulseCounts;
        private readonly long[] faceImpulseCounts;
        private readonly double[] faceImpulseMagnitudes,faceKineticLosses;
        private readonly Vector3[] faceQueryImpulses;
        // Indexed by the original surface contact specification, not the
        // nearest-feature group. Records discrete/CCD normal response only;
        // resting force/velocity constraints and positional projection are separate.
        public NodeFaceContact.Spec FaceContactSpec(int index)=>faceContacts[index];
        public long FaceImpulseCount(int index)=>faceImpulseCounts[index];
        public double FaceImpulseMagnitude(int index)=>faceImpulseMagnitudes[index];
        public Vector3 FaceQueryImpulse(int index)=>faceQueryImpulses[index];
        public double FaceKineticLoss(int index)=>faceKineticLosses[index];
        // Counts impulses on the query sphere only, not triangle vertices.
        public long NodeFaceImpulseCount(int i)=>nodeFaceImpulseCounts[i];
        public double FaceContactKineticLoss { get; private set; }
        public Vector3 FaceContactSupportImpulse { get; private set; }
        public double FaceContactCorrectionDistance { get; private set; }
        private readonly bool constrainRestingContact;
        // Any number of frictionless boxes, next to an unconstrained plane.
        private readonly bool constrainBoxRestingContact;
        private readonly bool coupledRestingContact;
        private readonly bool velocityRestingContact,auditDiscreteStages,predictiveRestingContact;
        public double VelocityConstraintKineticLoss { get; private set; }
        public Vector3 VelocityConstraintSupportImpulse { get; private set; }
        public long VelocityConstraintRows { get; private set; }
        public double VelocityConstraintMaxResidual { get; private set; }
        public double ConstitutiveStageResidual { get; private set; }
        public double DriftStageResidual { get; private set; }
        public double ContactStageResidual { get; private set; }
        public double CrushStageResidual { get; private set; }
        public double StageResidualSum=>ConstitutiveStageResidual+DriftStageResidual+ContactStageResidual+CrushStageResidual;
        private double StageEnergy()=>FrozenPotential()+CrushAbsorbedWork()+TotalContactKineticLoss+
            AxialDampingLoss+AxialPlasticLoss+BendDampingLoss+BendPlasticLoss+FractureEnergyLoss-ContactProjectionEnergy+PreciseKineticEnergy();
        private double PreciseKineticEnergy()
        {
            double total=0;
            for(int i=0;i<nodes.Length;i++)total+=NodeKineticEnergy(i);
            return total;
        }
        private double StageExternalWork(Vector3 gravity)
        {
            double total=0;
            for(int i=0;i<nodes.Length;i++)if(!nodes[i].Fixed)
            {
                Vector3 dx=positions[i]-energyStartPositions[i];
                total+=DotDouble(appliedLoads[i],dx)+nodes[i].Mass*DotDouble(gravity,dx);
            }
            return total;
        }
        private readonly System.Collections.Generic.List<RestingRow> restingRows=new System.Collections.Generic.List<RestingRow>();
        private readonly Vector3[] faceReactions;
        public long CoupledRestingRowCount { get; private set; }
        public double CoupledRestingMaxResidual { get; private set; }
        public double PredictiveConstraintMaxTarget { get; private set; }
        public double FaceConstraintWork { get; private set; }
        public Vector3 FaceConstraintSupportImpulse { get; private set; }
        private struct RestingRow
        {
            public int I,A,B,C;
            public Vector3 Normal,Weights;
            public double Effective,Lambda,Gap,Target;
        }
        private readonly Vector3[] constraintReactions;
        public Vector3 StaticConstraintImpulse { get; private set; }
        private readonly Vector3[] nodeStaticImpulses,nodeConstraintImpulses;
        private readonly long[] nodeStaticHits;
        // Cumulative per-node static impulses, excluding internal self/face
        // contacts. Reaction impulses are separate from impact impulses.
        public Vector3 NodeStaticImpulse(int i)=>nodeStaticImpulses[i];
        public Vector3 NodeConstraintImpulse(int i)=>nodeConstraintImpulses[i];
        public long NodeStaticHitCount(int i)=>nodeStaticHits[i];
        public long StaticConstraintCount { get; private set; }
        public double StaticConstraintWork { get; private set; }
        private readonly bool trackEnergy;
        private readonly Vector3[] energyStartPositions,energyStartVelocities;
        private readonly bool[] energyContactSeen;
        // Subset of normal loss, classified heuristically, never added twice.
        public double RestingConstraintNormalLoss { get; private set; }
        public double UnclassifiedContactNormalLoss => ContactNormalLoss-RestingConstraintNormalLoss;
        private double initialTrackedEnergy;
        public bool EnergyTrackingEnabled => trackEnergy;
        public double AppliedImpulseWork { get; private set; }
        public double AppliedLoadWork { get; private set; }
        public double GravityWork { get; private set; }
        public double AxialDampingLoss { get; private set; }
        public double AxialPlasticLoss { get; private set; }
        public double FractureEnergyLoss { get; private set; }
        // Signed change in frozen-state structural potential during contact projection.
        public double ContactProjectionEnergy { get; private set; }
        // The only energy term whose cost grows with contacts. Nothing in the
        // motion depends on it, so the game leaves it out; the balance is then unavailable.
        public bool TrackProjectionEnergy { get; set; }=true;
        public double ContactNormalLoss => TotalContactKineticLoss-ContactFrictionLoss;
        public double EnergyBalanceResidual()
        {
            if(!trackEnergy) throw new InvalidOperationException("Energy tracking is disabled.");
            if(!TrackProjectionEnergy) throw new InvalidOperationException("Projection energy is not tracked.");
            return MechanicalEnergy()+CrushAbsorbedWork()+TotalContactKineticLoss+
                AxialDampingLoss+AxialPlasticLoss+BendDampingLoss+BendPlasticLoss+FractureEnergyLoss-
                AppliedImpulseWork-AppliedLoadWork-GravityWork-ContactProjectionEnergy-initialTrackedEnergy;
        }

        private readonly StaticPlaneContact[] planes;
        private readonly StaticBoxContact[] boxes,worldBoxes;
        private readonly bool continuousStaticContact;
        private readonly bool continuousSelfContact;
        private readonly long[] sweptSelfPairs;
        private readonly SweptContactBroadphase sweptBroadphase;
        public long SweptBoundsChecks { get; private set; }
        public int LastSweptCandidateCount { get; private set; }
        public long SweptSelfContactCount { get; private set; }
        public long SweptSelfCandidateChecks { get; private set; }
        public double TruncatedSelfDriftTime { get; private set; }
        public long SweptContactCount { get; private set; }
        public double TruncatedDriftTime { get; private set; }
        public int BoxCount => boxes.Length;
        // Immutable contact geometry for read-only visualization/debugging.
        public int PlaneCount => planes.Length;
        public StaticPlaneContact PlaneGeometry(int i)=>planes[i];
        public StaticBoxContact BoxGeometry(int i)=>worldBoxes[i];
        public long BoxContactImpulseCount { get; private set; }
        public long PlaneContactImpulseCount { get; private set; }
        public Vector3 BoxContactImpulse { get; private set; }
        public Vector3 PlaneContactImpulse { get; private set; }
        private readonly SelfContactSettings selfContact;
        private readonly SpatialContactHash contactHash;
        private readonly long[] referencePairs;
        private readonly System.Collections.Generic.Dictionary<long, System.Collections.Generic.List<int>> selfAxial =
            new System.Collections.Generic.Dictionary<long, System.Collections.Generic.List<int>>();
        private readonly System.Collections.Generic.HashSet<long> selfCrush =
            new System.Collections.Generic.HashSet<long>();
        public int LastSelfCandidateCount { get; private set; }
        public long TotalSelfCandidateChecks { get; private set; }
        public double SelfContactKineticLoss { get; private set; }
        public double SelfContactCorrectionDistance { get; private set; }
        public Vector3 SelfContactSupportImpulse { get; private set; }
        public long SelfContactImpulseCount { get; private set; }

        public Vector3 ContactImpulse { get; private set; }
        // A crash adds thousands of tiny impulses to a large float sum; the
        // carry keeps what each addition would round away.
        private Vector3 contactImpulseCarry,staticConstraintCarry,boxImpulseCarry,planeImpulseCarry;
        // The same for motion. A slow sideways creep is smaller than the last
        // digit of a position and was dropped every substep; a vibrating car
        // hid that, a well damped one slowly left its line.
        private Vector3[] positionCarry,velocityCarry;
        public bool CarryMotionRounding
        {
            get=>positionCarry!=null;
            set
            {
                if(value==CarryMotionRounding)return;
                positionCarry=value?new Vector3[nodes.Length]:null;velocityCarry=value?new Vector3[nodes.Length]:null;
            }
        }
        private void Move(int i,Vector3 change)
        {
            if(positionCarry!=null)positions[i]=AddCarried(positions[i],change,ref positionCarry[i]);
            else positions[i]+=change;
        }
        private static Vector3 AddCarried(Vector3 sum,Vector3 value,ref Vector3 carry)
        {
            var y=value-carry;var next=sum+y;carry=(next-sum)-y;return next;
        }
        public double ContactKineticLoss { get; private set; }
        public Vector3 ContactFrictionImpulse { get; private set; }
        public double ContactFrictionLoss { get; private set; }
        public double ContactCorrectionDistance { get; private set; }
        public long ContactImpulseCount { get; private set; }
        private readonly TwistJoint[] twists;
        private readonly CrushSpec[] crushSpecs;
        private readonly PlasticCrushElement[] crush;
        private readonly double[] crushLengths;
        private readonly BendJoint[] bends;
        private readonly NodeSpec[] nodes;
        private readonly BeamSpec[] beams;
        private readonly Vector3[] positions, velocities, forces, appliedLoads, initialDirections;
        private readonly float[] originalLengths, restLengths;
        // Experimental read-only axial geometry stage. Worker results are
        // indexed by beam; all mutation and reductions stay on caller thread.
        private float[] axialGeometryLengths;
        private Vector3[] axialGeometryAxes;
        private IAxialGeometryKernel axialGeometryKernel;
        // Opt-in; never combine an external kernel with parallel workers.
        public IAxialGeometryKernel AxialGeometryKernel
        {
            get=>axialGeometryKernel;
            set
            {
                if(value!=null&&AxialGeometryWorkers>1)
                    throw new InvalidOperationException("Axial geometry kernel cannot coexist with parallel workers");
                if(value!=null&&axialGeometryLengths==null)
                {
                    axialGeometryLengths=new float[beams.Length];
                    axialGeometryAxes=new Vector3[beams.Length];
                }
                axialGeometryKernel=value;
            }
        }
        // Whole axial force pass. Ignored while another axial experiment is
        // active, because those need the full loop.
        public IAxialForceKernel AxialForceKernel { get; set; }
        // Hard crashes can crush a panel triangle to zero area or a rail past
        // its validated stroke. Off keeps the strict research behavior, which
        // stops and asks for a reset.
        public bool ContinueThroughSevereDamage { get; set; }
        public long AxialForceKernelPasses { get; private set; }
        private readonly System.Threading.Tasks.ParallelOptions axialParallelOptions;
        private readonly Action<int> axialGeometryChunk;
        public int AxialGeometryWorkers { get; }
        public long AxialGeometryBatches { get; private set; }
        // Opt-in: pristine beams have identical total and elastic strain.
        // Never approximate a division or reuse strain after plastic deformation.
        public bool ReusePristineAxialStrain { get; set; }
        // Optional per-substep geometry reuse; positions are unchanged during
        // axial/crush/bend force assembly. Never used by energy or contact queries.
        private float[] bendCachedLengths;
        private Vector3[] bendCachedAxes;
        private bool reuseBendGeometry;
        public bool ReuseBendGeometry
        {
            get=>reuseBendGeometry;
            set
            {
                if(value&&bendCachedLengths==null)
                {bendCachedLengths=new float[beams.Length];bendCachedAxes=new Vector3[beams.Length];}
                reuseBendGeometry=value;
            }
        }
        public long BendGeometryReuses { get; private set; }
        private readonly bool[] broken;
        private readonly float maxFrequencySquared, maxDampingRate;
        // Optional diagnostic wall-clock timers. Contact sub-stages are
        // nested within Contact; material detail stages are nested within Material.
        // All six main stages remain disjoint.
        public enum ProfileStage { Material,Resting,Travel,Drift,Contact,Ledger,StaticSweep,FaceSweep,SelfSweep,
            MaterialSetup,AxialForces,CrushForces,BendForces,TwistForces,MaterialAudit }
        private readonly long[] profileTicks=new long[15];
        public bool StageProfilingEnabled { get; set; }
        // Only skip discrete face/static sweeps after an unchanged complete
        // pass. Never shorten active contact or self sweeps.
        public bool SkipUnchangedContactSweeps { get; set; }
        public long UnchangedContactSweepsSkipped { get; private set; }
        public bool RejectSeparatedStaticBoxes { get; set; }
        // Nodes near any plane or box, and the node/box pairs that can touch.
        // Otherwise every contact sweep tests every node against all of them.
        public bool CullStaticPairs { get; set; }
        private const float StaticPairMargin=.25f;
        private int[] staticNodes,boxPairNodes,boxPairBoxes,nearBoxes;
        private int staticNodeCount,boxPairCount;
        private float staticPairAge,staticPairLife=-1;
        public long StaticPairBuilds { get; private set; }
        public bool RejectSeparatedStaticPlanes { get; set; }
        public long StaticPlaneSeparatedRejected { get; private set; }
        public long StaticPlaneExactQueries { get; private set; }
        public long StaticBoxBoundsRejected { get; private set; }
        public long StaticBoxExactQueries { get; private set; }
        public long ProfileTicks(ProfileStage stage)=>profileTicks[(int)stage];
        private long ProfileStart()=>StageProfilingEnabled?System.Diagnostics.Stopwatch.GetTimestamp():0;
        private void ProfileMark(ref long start,ProfileStage stage)
        {
            if(!StageProfilingEnabled)return;
            long now=System.Diagnostics.Stopwatch.GetTimestamp();
            profileTicks[(int)stage]+=now-start;start=now;
        }

        public int StiffnessGuardNode { get; } = -1;
        public int DampingGuardNode { get; } = -1;
        public float GuardFrequencyBound => Mathf.Sqrt(maxFrequencySquared);
        public float GuardDampingRate => maxDampingRate;

        public int NodeCount => nodes.Length;
        public int BeamCount => beams.Length;
        public int BendCount => bends.Length;
        public int CrushCount => crush.Length;
        public int TwistCount => twists.Length;
        public bool TwistActive(int i)
        {
            var s = twists[i].Spec;
            return !broken[s.Spine] && !broken[s.LeftSpoke] && !broken[s.RightSpoke];
        }
        public float TwistAngle(int i)
        {
            if (!TwistActive(i)) throw new InvalidOperationException("Inactive twist joint.");
            return EvaluateTwist(twists[i]).Angle;
        }
        public double TwistEnergy()
        {
            double sum = 0;
            for (int i = 0; i < twists.Length; i++)
                if (TwistActive(i)) sum += EvaluateTwist(twists[i]).Energy;
            return sum;
        }
        public double CrushCompression(int i) => crush[i].Compression;
        public double CrushPermanentCompression(int i) => crush[i].PermanentCompression;
        public double CrushForce(int i) => crush[i].Force;
        public double CrushRetentionExtension(int i)
        {
            var s = crushSpecs[i];
            return Math.Max(0, Vector3.Distance(positions[s.A],positions[s.B]) - (crushLengths[i]-crush[i].PermanentCompression));
        }
        public double CrushTensionForce(int i) => crushSpecs[i].TensionStiffness * CrushRetentionExtension(i);
        public double CrushAbsorbedWork(int i) => crush[i].AbsorbedWork;
        public double CrushAbsorbedWork()
        {
            double sum = 0;
            foreach (var element in crush) sum += element.AbsorbedWork;
            return sum;
        }
        public bool BendActive(int i) => !broken[bends[i].Spec.LeftBeam] && !broken[bends[i].Spec.RightBeam];
        public Vector3 Position(int i) => positions[i]+Origin;
        // Floats get coarser away from zero, and the stiff engine casings turn
        // that rounding into shaking. Internal positions are relative to this
        // point; Position and BoxGeometry stay in world coordinates.
        public Vector3 Origin { get; private set; }
        public Vector3 LocalPosition(int i) => positions[i];
        // Between ticks only; box count and contact settings stay as built.
        internal void ReplaceBox(int i,StaticBoxContact world)
        {
            if(world==null||world.StaticFriction!=boxes[i].StaticFriction||world.KineticFriction!=boxes[i].KineticFriction||world.Restitution!=boxes[i].Restitution)
                throw new ArgumentException("Replacement box needs the same material");
            worldBoxes[i]=world;boxes[i]=world.Relative(Origin);
            movingBoxTime=0;if(boxReceived!=null)boxReceived[i]=Vector3.zero;
            if(world.Velocity!=Vector3.zero){movingBoxes=true;boxReceived??=new Vector3[boxes.Length];}
        }
        // Boxes that move keep their speed until they are replaced before the next tick.
        // What the car gave each of them since then, in Ns.
        private bool movingBoxes;
        internal bool HasMovingBoxes=>movingBoxes;
        private float movingBoxTime;
        private Vector3[] boxReceived;
        internal Vector3 BoxReceived(int i)=>boxReceived==null?Vector3.zero:boxReceived[i];
        internal Vector3 BoxShift(StaticBoxContact box)=>box.Velocity*movingBoxTime;
        // The whole car turned about the vertical through the origin, by quarters to the left. Only before the first tick.
        internal void Face(int quarters)
        {
            if(ElapsedTime!=0)throw new InvalidOperationException("Only at rest");
            for(int i=0;i<positions.Length;i++)positions[i]=Quarter(positions[i],quarters);
        }
        internal static Vector3 Quarter(Vector3 p,int quarters){for(int k=quarters&3;k>0;k--)p=new Vector3(-p.z,p.y,p.x);return p;}
        // Turned about a place and carried to another one, as it stands, and moving from there on.
        internal static Vector3 Turned(Vector3 p,float sine,float cosine)=>new Vector3(p.x*cosine+p.z*sine,p.y,-p.x*sine+p.z*cosine);
        internal void Put(Vector3 about,float sine,float cosine,Vector3 to,Vector3 speed)
        {
            if(planes.Length!=0)throw new InvalidOperationException("Only on a road");
            var origin=new Vector3((float)Math.Round(to.x/128)*128,0,(float)Math.Round(to.z/128)*128);about-=Origin;to-=origin;Origin=origin;
            for(int i=0;i<positions.Length;i++){positions[i]=Turned(positions[i]-about,sine,cosine)+to;velocities[i]=Turned(velocities[i],sine,cosine)+speed;}
            if(positionCarry!=null){Array.Clear(positionCarry,0,positionCarry.Length);Array.Clear(velocityCarry,0,velocityCarry.Length);}
            for(int i=0;i<boxes.Length;i++)boxes[i]=worldBoxes[i].Relative(Origin);
            // Nothing found near the old place counts here.
            staticPairAge=0;staticPairLife=-1;if(patchValid!=null)Array.Clear(patchValid,0,patchValid.Length);if(faceBoundsValid!=null)Array.Clear(faceBoundsValid,0,faceBoundsValid.Length);
        }
        // The whole car to another place of the map, as it is.
        internal void Relocate(Vector3 by)
        {
            foreach(var plane in planes)
                if(Vector3.Dot(plane.Normal,by)!=0)throw new ArgumentException("Only along the contact planes");
            Origin+=by;for(int i=0;i<boxes.Length;i++)boxes[i]=worldBoxes[i].Relative(Origin);
        }
        internal void ShiftOrigin(Vector3 delta)
        {
            foreach(var plane in planes)
                if(Vector3.Dot(plane.Normal,delta)!=0)throw new ArgumentException("Origin can only move along the contact planes");
            Origin+=delta;
            for(int i=0;i<positions.Length;i++)positions[i]-=delta;
            for(int i=0;i<boxes.Length;i++)boxes[i]=worldBoxes[i].Relative(Origin);
        }
        public Vector3 Velocity(int i) => velocities[i];
        public float InverseNodeMass(int i) => InverseMass(i);
        public float OriginalLength(int i) => originalLengths[i];
        public float RestLength(int i) => restLengths[i];
        // Permanent fold of a joint in radians; zero is straight.
        private float[] foldAngles;
        // |u+v|^2 at the yield angle: below it a straight joint cannot fold.
        private float[] foldLimits;
        // Sine and cosine of the fold, and the cosine of the angle it springs back by: a folded joint needs no trigonometry until it folds further.
        private double[] foldSines,foldCosines,yieldCosines;
        // Installed by the player; the loop below does the same without it.
        public IBendForceKernel BendForceKernel { get; set; }
        public long BendForceKernelPasses { get; private set; }
        public float FoldAngle(int i) => foldAngles[i];
        public double BendPlasticLoss { get; private set; }
        public double BendDampingLoss { get; private set; }
        private bool damaged;
        // Any broken beam or folded joint since the last reset.
        public bool Damaged => damaged;
        private int[] settleParent;
        private bool[] settleAttached;
        private long settleRevision = -1;
        private int settleRoot = -1;
        // Torn joints and folded sheets rub where the model has free hinges.
        // Takes that part of the motion of everything still attached to the
        // root node away which is not motion of the whole: the rigid velocity
        // and spin, and so both momenta, stay the same.
        public void SettleDamage(int root, float rate, float dt, bool whole = false)
        {
            if (root < 0 || root >= nodes.Length || !Finite(rate) || rate < 0 || !Finite(dt) || dt < 0) throw new ArgumentException("Invalid settling");
            if (!damaged && !whole || rate == 0 || dt == 0) return;
            if (settleParent == null) { settleParent = new int[nodes.Length]; settleAttached = new bool[nodes.Length]; }
            if (settleRevision != TopologyRevision || settleRoot != root)
            {
                for (int i = 0; i < nodes.Length; i++) settleParent[i] = i;
                for (int i = 0; i < beams.Length; i++) if (!broken[i]) settleParent[SettleRoot(beams[i].A)] = SettleRoot(beams[i].B);
                for (int i = 0; i < nodes.Length; i++) settleAttached[i] = !nodes[i].Fixed && SettleRoot(i) == SettleRoot(root);
                settleRevision = TopologyRevision; settleRoot = root;
            }
            double mass = 0, cx = 0, cy = 0, cz = 0, vx = 0, vy = 0, vz = 0;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!settleAttached[i]) continue;
                double m = nodes[i].Mass; var p = positions[i]; var v = velocities[i]; mass += m;
                cx += m * p.x; cy += m * p.y; cz += m * p.z; vx += m * v.x; vy += m * v.y; vz += m * v.z;
            }
            if (mass <= 0) return;
            cx /= mass; cy /= mass; cz /= mass; vx /= mass; vy /= mass; vz /= mass;
            double lx = 0, ly = 0, lz = 0, xx = 0, yy = 0, zz = 0, xy = 0, xz = 0, yz = 0;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!settleAttached[i]) continue;
                double m = nodes[i].Mass, x = positions[i].x - cx, y = positions[i].y - cy, z = positions[i].z - cz;
                double u = velocities[i].x - vx, v = velocities[i].y - vy, w = velocities[i].z - vz;
                lx += m * (y * w - z * v); ly += m * (z * u - x * w); lz += m * (x * v - y * u);
                xx += m * (y * y + z * z); yy += m * (x * x + z * z); zz += m * (x * x + y * y);
                xy -= m * x * y; xz -= m * x * z; yz -= m * y * z;
            }
            double a = yy * zz - yz * yz, b = xz * yz - xy * zz, c = xy * yz - xz * yy, determinant = xx * a + xy * b + xz * c;
            // A few nodes in a line have no defined spin.
            if (!(determinant > 1e-9 * xx * yy * zz)) return;
            double wx = (a * lx + b * ly + c * lz) / determinant;
            double wy = (b * lx + (xx * zz - xz * xz) * ly + (xy * xz - xx * yz) * lz) / determinant;
            double wz = (c * lx + (xy * xz - xx * yz) * ly + (xx * yy - xy * xy) * lz) / determinant;
            double keep = Math.Exp(-(double)rate * dt), loss = 0;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (!settleAttached[i]) continue;
                double x = positions[i].x - cx, y = positions[i].y - cy, z = positions[i].z - cz;
                double rx = vx + wy * z - wz * y, ry = vy + wz * x - wx * z, rz = vz + wx * y - wy * x;
                double u = velocities[i].x - rx, v = velocities[i].y - ry, w = velocities[i].z - rz;
                double before = trackEnergy ? NodeKineticEnergy(i) : 0;
                velocities[i] = new Vector3((float)(rx + keep * u), (float)(ry + keep * v), (float)(rz + keep * w));
                if (trackEnergy) loss += before - NodeKineticEnergy(i);
            }
            BendDampingLoss += loss;
        }
        private int SettleRoot(int i) { while (settleParent[i] != i) i = settleParent[i] = settleParent[settleParent[i]]; return i; }
        private static double BendAngle(Vector3 u, Vector3 v) => 2 * Math.Asin(Math.Min(1, .5 * Math.Sqrt((u + v).sqrMagnitude)));
        // k(1 - cos(angle - fold)); the straight form is more accurate near rest.
        private double BendPotential(int i, Vector3 u, Vector3 v)
        {
            var spec = bends[i].Spec;
            if (foldAngles[i] == 0) return .5 * spec.Stiffness * (u + v).sqrMagnitude;
            double s = Math.Sin(.5 * (BendAngle(u, v) - foldAngles[i]));
            return 2 * spec.Stiffness * s * s;
        }
        private void FoldForces(int i, float la, float lc, Vector3 u, Vector3 v, float h, out Vector3 fa, out Vector3 fc)
        {
            var joint = bends[i]; var spec = joint.Spec;
            if (foldAngles[i] == 0)
            {
                // Never folded and not about to: the same forces without any
                // trigonometry. This is every joint of an undamaged car.
                float open = (u + v).sqrMagnitude;
                if (open <= foldLimits[i])
                {
                    float c = Mathf.Clamp(Vector3.Dot(u, v), -1f, 1f);
                    Vector3 p = (v - c * u) / la, q = (u - c * v) / lc;
                    float turn = Vector3.Dot(p, velocities[joint.A] - velocities[joint.B]) + Vector3.Dot(q, velocities[joint.C] - velocities[joint.B]);
                    float drag = spec.Damping * turn / Mathf.Max(.5f * open * (2 - .5f * open), 4e-6f);
                    if (trackEnergy) BendDampingLoss += (double)drag * turn * h;
                    fa = -(spec.Stiffness + drag) * p; fc = -(spec.Stiffness + drag) * q;
                    return;
                }
            }
            double half = .5 * Math.Sqrt((u + v).sqrMagnitude); if (half > 1) half = 1;
            // Sine and cosine of the angle, and by the sums of angles those of what it is bent beyond the fold.
            double rest = Math.Sqrt(1 - half * half), sa = 2 * half * rest, ca = 1 - 2 * half * half;
            if (spec.PlasticRate > 0 && ca * foldCosines[i] + sa * foldSines[i] < yieldCosines[i])
            {
                double bent = 2 * Math.Asin(half) - foldAngles[i], excess = Math.Max(0, Math.Abs(bent) - spec.YieldAngle);
                double before = trackEnergy ? BendPotential(i, u, v) : 0;
                foldAngles[i] = (float)Math.Max(0, foldAngles[i] + Math.Sign(bent) * excess * (1 - Math.Exp(-spec.PlasticRate * h)));
                foldSines[i] = Math.Sin(foldAngles[i]);foldCosines[i] = Math.Cos(foldAngles[i]);damaged = true;
                if (trackEnergy) BendPlasticLoss += Math.Max(0, before - BendPotential(i, u, v));
            }
            // Gradient of the angle. Its direction fades out where the joint
            // is straight and has none.
            float cosine = Mathf.Clamp(Vector3.Dot(u, v), -1f, 1f), sine = Mathf.Max((float)sa, .002f);
            Vector3 ga = (v - cosine * u) / (la * sine), gc = (u - cosine * v) / (lc * sine);
            float rate = Vector3.Dot(ga, velocities[joint.A] - velocities[joint.B]) + Vector3.Dot(gc, velocities[joint.C] - velocities[joint.B]);
            if (trackEnergy) BendDampingLoss += (double)spec.Damping * rate * rate * h;
            float moment = spec.Stiffness * (float)(sa * foldCosines[i] - ca * foldSines[i]) + spec.Damping * rate;
            fa = -moment * ga; fc = -moment * gc;
        }
        public bool IsBroken(int i) => broken[i];
        // Monotonic invalidation token, including reset even at equal broken counts.
        public long TopologyRevision { get; private set; }
        public enum FailureCause { None, Commanded, StrainLimit }
        public readonly struct BeamFailure
        {
            public readonly FailureCause Cause;
            public readonly double Time;
            public readonly float Strain, AxialForce;
            public readonly double EnergyLoss;
            internal BeamFailure(FailureCause cause,double time,float strain,float force,double energy)
            {Cause=cause;Time=time;Strain=strain;AxialForce=force;EnergyLoss=energy;}
        }
        private readonly BeamFailure[] failures;
        public double ElapsedTime { get; private set; }
        public BeamFailure Failure(int i)=>failures[i];
        // Instantaneous constitutive estimate at the current state, not an
        // integrated load cell or the last applied force. Positive=tension.
        public float BeamAxialForce(int i)
        {
            if(broken[i])return 0;
            var b=beams[i];Vector3 delta=positions[b.B]-positions[b.A];
            float length=delta.magnitude;
            if(b.TensionOnly&&length<=restLengths[i])return 0;
            Vector3 axis=length>1e-7f?delta/length:initialDirections[i];
            return b.Stiffness*(length-restLengths[i])+b.Damping*Vector3.Dot(velocities[b.B]-velocities[b.A],axis);
        }

        // Explicit externally commanded failure, e.g. a controlled release
        // fixture. Same energy accounting as constitutive strain fracture.
        // Does not impart an impulse or prescribe component motion.
        public bool BreakBeam(int i)=>FailBeam(i,FailureCause.Commanded);
        private bool FailBeam(int i,FailureCause cause)
        {
            if(broken[i]) return false;
            var b=beams[i];
            float length=Vector3.Distance(positions[b.A],positions[b.B]);
            float strain=(length-originalLengths[i])/originalLengths[i];
            float force=BeamAxialForce(i);
            double before=trackEnergy?AxialEnergy(i,length)+BendingEnergy()+TwistEnergy():0;
            broken[i]=true;damaged=true;TopologyRevision++;
            double loss=trackEnergy?Math.Max(0,before-BendingEnergy()-TwistEnergy()):0;
            if(trackEnergy) FractureEnergyLoss+=loss;
            failures[i]=new BeamFailure(cause,ElapsedTime,strain,force,loss);
            return true;
        }

        public NodeBeamSolver(NodeSpec[] nodeSpecs, BeamSpec[] beamSpecs, BendSpec[] bendSpecs = null, CrushSpec[] compressionSpecs = null, TwistSpec[] twistSpecs = null, StaticPlaneContact[] contactPlanes = null, SelfContactSettings selfContactSettings = null, StaticBoxContact[] contactBoxes = null, bool continuousStaticContact = false, bool continuousSelfContact = false, bool trackEnergy = false, bool constrainRestingContact = false, NodeFaceContact.Spec[] surfaceContacts = null, bool continuousFaceContact = false, bool coupledRestingContact = false, bool velocityRestingContact = false, bool auditDiscreteStages = false, bool predictiveRestingContact = false, bool rejectDiscreteFaceBounds = false, bool localFaceProjectionEnergy = false, bool localStaticSelfProjectionEnergy = false, bool cacheFaceTravel = false, bool cacheFaceBounds = false, int axialGeometryWorkers = 1, bool cachePatchBounds = false, bool groupFaceTravel = false, bool directPatchValidation = false, bool constrainBoxRestingContact = false)
        {
            if (nodeSpecs == null || nodeSpecs.Length == 0 || beamSpecs == null)
                throw new ArgumentException("Nodes and beam list are required.");
            if(axialGeometryWorkers<1||axialGeometryWorkers>8)throw new ArgumentOutOfRangeException(nameof(axialGeometryWorkers));
            AxialGeometryWorkers=axialGeometryWorkers;
            this.trackEnergy=trackEnergy;
            this.rejectDiscreteFaceBounds=rejectDiscreteFaceBounds;
            if(cacheFaceBounds&&!rejectDiscreteFaceBounds)throw new ArgumentException("Bounds cache requires bounds rejection.");
            if(directPatchValidation&&!cachePatchBounds)throw new ArgumentException("Direct patch validation requires patch bounds.");
            this.directPatchValidation=directPatchValidation;
            if(cachePatchBounds&&(!cacheFaceBounds||continuousFaceContact))throw new ArgumentException("Patch bounds require discrete triangle bounds cache.");
            if(groupFaceTravel&&(!cacheFaceTravel||continuousFaceContact))throw new ArgumentException("Grouped travel requires discrete travel cache.");
            if(constrainBoxRestingContact&&(constrainRestingContact||coupledRestingContact||continuousStaticContact))
                throw new ArgumentException("Box resting constraint is a separate discrete contact mode.");
            this.constrainBoxRestingContact=constrainBoxRestingContact;
            this.constrainRestingContact=constrainRestingContact||constrainBoxRestingContact;
            this.coupledRestingContact=coupledRestingContact;
            this.velocityRestingContact=velocityRestingContact;
            this.auditDiscreteStages=auditDiscreteStages;
            this.predictiveRestingContact=predictiveRestingContact;
            if(predictiveRestingContact&&(!coupledRestingContact||velocityRestingContact))
                throw new ArgumentException("Predictive force mode requires coupled force constraints.");
            if(velocityRestingContact&&(!coupledRestingContact||!trackEnergy))
                throw new ArgumentException("Velocity resting mode requires coupled resting configuration and energy tracking.");
            if(auditDiscreteStages&&(!trackEnergy||continuousStaticContact||continuousSelfContact||continuousFaceContact))
                throw new ArgumentException("Stage audit requires discrete energy-tracked solver.");
            if(coupledRestingContact&&(!constrainRestingContact||continuousStaticContact||
                continuousSelfContact||continuousFaceContact||surfaceContacts==null||surfaceContacts.Length==0))
                throw new ArgumentException("Coupled resting constraints require discrete static and face contacts.");
            faceReactions=coupledRestingContact?new Vector3[nodeSpecs.Length]:null;
            constraintReactions=this.constrainRestingContact&&trackEnergy?new Vector3[nodeSpecs.Length]:null;
            energyStartPositions=trackEnergy?new Vector3[nodeSpecs.Length]:null;
            energyStartVelocities=trackEnergy?new Vector3[nodeSpecs.Length]:null;
            energyContactSeen=trackEnergy?new bool[nodeSpecs.Length]:null;
            nodes = (NodeSpec[])nodeSpecs.Clone();
            faceContacts=surfaceContacts==null?Array.Empty<NodeFaceContact.Spec>():
                (NodeFaceContact.Spec[])surfaceContacts.Clone();
            this.continuousFaceContact=continuousFaceContact;
            if(faceContacts.Length>4096 || (faceContacts.Length>0&&!continuousFaceContact&&(continuousSelfContact||continuousStaticContact)) ||
                (continuousFaceContact&&faceContacts.Length==0))
                throw new ArgumentException("Invalid face contact/CCD configuration.");
            beams = (BeamSpec[])beamSpecs.Clone();
            positions = new Vector3[nodes.Length]; velocities = new Vector3[nodes.Length];
            nodeFaceImpulseCounts=new long[nodes.Length];
            faceImpulseCounts=new long[faceContacts.Length];
            faceImpulseMagnitudes=new double[faceContacts.Length];
            faceKineticLosses=new double[faceContacts.Length];
            faceQueryImpulses=new Vector3[faceContacts.Length];
            nodeStaticImpulses=new Vector3[nodes.Length];
            nodeConstraintImpulses=new Vector3[nodes.Length];
            nodeStaticHits=new long[nodes.Length];
            forces = new Vector3[nodes.Length]; appliedLoads = new Vector3[nodes.Length]; initialDirections = new Vector3[beams.Length];
            originalLengths = new float[beams.Length]; restLengths = new float[beams.Length];
            broken = new bool[beams.Length];
            if(AxialGeometryWorkers>1&&beams.Length>0)
            {
                axialGeometryLengths=new float[beams.Length];
                axialGeometryAxes=new Vector3[beams.Length];
                axialParallelOptions=new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=AxialGeometryWorkers};
                axialGeometryChunk=PrepareAxialGeometryChunk;
            }
            failures=new BeamFailure[beams.Length];
            var stiffnessSum = new float[nodes.Length];
            var dampingSum = new float[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
                if (!Finite(nodes[i].Position) || !Finite(nodes[i].Mass) || nodes[i].Mass <= 0f || !Finite(nodes[i].Radius) || nodes[i].Radius < 0f)
                    throw new ArgumentException("Node position, positive mass and nonnegative radius must be finite.");
            var groups=new System.Collections.Generic.List<System.Collections.Generic.List<int>>();
            var patchIndices=new System.Collections.Generic.Dictionary<(int,int),int>();
            var uniqueFaces=new System.Collections.Generic.HashSet<(int,int,int,int)>();
            for(int faceIndex=0;faceIndex<faceContacts.Length;faceIndex++)
            {
                var face=faceContacts[faceIndex];
                face.Validate(nodes.Length);
                int[] ids={face.A,face.B,face.C};Array.Sort(ids);
                if(!uniqueFaces.Add((face.Node,ids[0],ids[1],ids[2])))
                    throw new ArgumentException("Duplicate node/triangle contact.");
                int group;
                if(face.Patch<0||!patchIndices.TryGetValue((face.Node,face.Patch),out group))
                {
                    group=groups.Count;
                    groups.Add(new System.Collections.Generic.List<int>());
                    if(face.Patch>=0)patchIndices.Add((face.Node,face.Patch),group);
                }
                else
                {
                    var first=faceContacts[groups[group][0]];
                    if(first.Restitution!=face.Restitution||first.BounceThreshold!=face.BounceThreshold)
                        throw new ArgumentException("Contact patch coefficients must agree.");
                }
                groups[group].Add(faceIndex);
                if(nodes[face.Node].Fixed||nodes[face.Node].Radius<=0)
                    throw new ArgumentException("Face contact sphere must be mobile with positive radius.");
                var g=NodeFaceContact.ClosestGeometry(nodes[face.Node].Position,nodes[face.A].Position,
                    nodes[face.B].Position,nodes[face.C].Position);
                if(g.Distance<nodes[face.Node].Radius-1e-6f)
                    throw new ArgumentException("Initial node overlaps triangle.");
            }
            faceGroups=groups.ConvertAll(group=>group.ToArray()).ToArray();
            if(cacheFaceBounds)
            {
                var ids=new System.Collections.Generic.Dictionary<(int,int,int),int>();
                var incident=new System.Collections.Generic.List<int>[nodes.Length];
                for(int i=0;i<nodes.Length;i++)incident[i]=new System.Collections.Generic.List<int>();
                faceBoundsIds=new int[faceContacts.Length];
                for(int i=0;i<faceContacts.Length;i++)
                {
                    var f=faceContacts[i];var key=(f.A,f.B,f.C);
                    if(!ids.TryGetValue(key,out int id))
                    {
                        id=ids.Count;ids.Add(key,id);
                        incident[f.A].Add(id);incident[f.B].Add(id);incident[f.C].Add(id);
                    }
                    faceBoundsIds[i]=id;
                }
                faceBoundsCache=new NodeFaceContact.DiscreteBounds[ids.Count];
                faceBoundsValid=new bool[ids.Count];
                vertexBoundsIds=Array.ConvertAll(incident,list=>list.ToArray());
            }
            if(cachePatchBounds)
            {
                // Share only exactly ordered lists of ordered triangle IDs.
                // Construction-time strings are not used during integration.
                var ids=new System.Collections.Generic.Dictionary<string,int>();
                var vertices=new System.Collections.Generic.List<int[]>();
                var incident=new System.Collections.Generic.List<int>[nodes.Length];
                for(int i=0;i<nodes.Length;i++)incident[i]=new System.Collections.Generic.List<int>();
                patchBoundsIds=new int[faceGroups.Length];
                for(int i=0;i<faceGroups.Length;i++)
                {
                    var group=faceGroups[i];
                    if(group.Length<2){patchBoundsIds[i]=-1;continue;}
                    string key=string.Join(",",Array.ConvertAll(group,index=>faceBoundsIds[index]));
                    if(!ids.TryGetValue(key,out int id))
                    {
                        id=ids.Count;ids.Add(key,id);
                        var used=new System.Collections.Generic.HashSet<int>();
                        foreach(int index in group)
                        {var f=faceContacts[index];used.Add(f.A);used.Add(f.B);used.Add(f.C);}
                        var set=new int[used.Count];used.CopyTo(set);Array.Sort(set);
                        vertices.Add(set);
                        foreach(int v in set)incident[v].Add(id);
                    }
                    patchBoundsIds[i]=id;
                }
                patchBoundsVertices=vertices.ToArray();
                vertexPatchBoundsIds=Array.ConvertAll(incident,list=>list.ToArray());
                patchMin=new Vector3[ids.Count];patchMax=new Vector3[ids.Count];
                patchValid=new bool[ids.Count];patchValidated=new bool[ids.Count];
            }
            if(cacheFaceTravel&&!continuousFaceContact)
            {
                var travelPairs=new System.Collections.Generic.List<(int Node,int Vertex)>();
                var seen=new System.Collections.Generic.HashSet<(int,int)>();
                var used=new System.Collections.Generic.HashSet<int>();
                foreach(var f in faceContacts)
                {
                    Add(f.Node,f.A);Add(f.Node,f.B);Add(f.Node,f.C);
                }
                faceTravelPairs=travelPairs.ToArray();
                faceTravelNodes=new int[used.Count];used.CopyTo(faceTravelNodes);Array.Sort(faceTravelNodes);
                facePredictedVelocities=new Vector3[nodes.Length];
                if(groupFaceTravel)
                {
                    var byQuery=new System.Collections.Generic.Dictionary<int,System.Collections.Generic.List<int>>();
                    var order=new System.Collections.Generic.List<int>();
                    foreach(var pair in faceTravelPairs)
                    {
                        if(!byQuery.TryGetValue(pair.Node,out var list))
                        {list=new System.Collections.Generic.List<int>();byQuery.Add(pair.Node,list);order.Add(pair.Node);}
                        list.Add(pair.Vertex);
                    }
                    var sets=new System.Collections.Generic.List<int[]>();
                    var setIds=new System.Collections.Generic.Dictionary<string,int>();
                    travelGroups=new (int Query,int Set)[order.Count];
                    for(int j=0;j<order.Count;j++)
                    {
                        int query=order[j];var vertices=byQuery[query].ToArray();Array.Sort(vertices);
                        string key=string.Join(",",vertices);
                        if(!setIds.TryGetValue(key,out int id))
                        {id=sets.Count;setIds.Add(key,id);sets.Add(vertices);}
                        travelGroups[j]=(query,id);
                    }
                    travelVertexSets=sets.ToArray();
                    travelMin=new Vector3[sets.Count];travelMax=new Vector3[sets.Count];
                }
                void Add(int query,int vertex)
                {
                    // Ordered pair: each query sphere has its own radius.
                    if(seen.Add((query,vertex)))travelPairs.Add((query,vertex));
                    used.Add(query);used.Add(vertex);
                }
            }
            planes = contactPlanes == null ? Array.Empty<StaticPlaneContact>() :
                (StaticPlaneContact[])contactPlanes.Clone();
            if (planes.Length > 3) throw new ArgumentException("At most three orthogonal planes supported.");
            for (int i = 0; i < planes.Length; i++)
            {
                if (planes[i] == null) throw new ArgumentException("Null contact plane.");
                for (int j = 0; j < i; j++)
                    if (Mathf.Abs(Vector3.Dot(planes[i].Normal, planes[j].Normal)) > 1e-6f)
                        throw new ArgumentException("Only mutually orthogonal contact planes supported.");
                foreach (var node in nodes)
                    if (planes[i].Clearance(node.Position, node.Radius) < -1e-6f)
                        throw new ArgumentException("Initial node overlaps a contact plane.");
            }
            boxes = contactBoxes == null ? Array.Empty<StaticBoxContact>() : (StaticBoxContact[])contactBoxes.Clone();
            worldBoxes=(StaticBoxContact[])boxes.Clone();
            this.continuousStaticContact = continuousStaticContact;
            if (continuousStaticContact && boxes.Length > 0)
                foreach (var node in nodes)
                    if (!node.Fixed && node.Radius <= 0)
                        throw new ArgumentException("Swept box contact requires positive moving-node radii.");
            if (boxes.Length > 32) throw new ArgumentException("At most 32 research boxes supported.");
            foreach (var box in boxes)
            {
                if (box == null) throw new ArgumentException("Null contact box.");
                foreach (var node in nodes)
                    if (box.Clearance(node.Position, node.Radius) < -1e-6f)
                        throw new ArgumentException("Initial node overlaps a contact box.");
            }
            if(constrainBoxRestingContact)
                foreach(var box in boxes)
                    if(box.StaticFriction!=0)throw new ArgumentException("Box resting constraint requires frictionless boxes.");
            if(constrainRestingContact)
            {
                if(planes.Length+boxes.Length!=1 ||
                    (planes.Length==1 && planes[0].StaticFriction!=0) ||
                    (boxes.Length==1 && boxes[0].StaticFriction!=0))
                    throw new ArgumentException("Resting force constraint requires one frictionless static obstacle.");
            }
            for (int i = 0; i < beams.Length; i++)
            {
                var b = beams[i];
                if (b.A < 0 || b.A >= nodes.Length || b.B < 0 || b.B >= nodes.Length || b.A == b.B ||
                    !Finite(b.Stiffness) || b.Stiffness <= 0f || !Finite(b.Damping) || b.Damping < 0f ||
                    !Finite(b.YieldStrain) || b.YieldStrain <= 0f ||
                    !Finite(b.BreakStrain) || b.BreakStrain <= b.YieldStrain ||
                    !Finite(b.PlasticRate) || b.PlasticRate < 0f ||
                    !Finite(b.MaxPlasticStrain) || b.MaxPlasticStrain < 0f || b.MaxPlasticStrain >= 1f ||
                    (b.TensionOnly && (b.Damping != 0 || b.PlasticRate != 0 || b.MaxPlasticStrain != 0)))
                    throw new ArgumentException("Invalid beam indices or material parameters.");
                Vector3 delta = nodes[b.B].Position - nodes[b.A].Position;
                originalLengths[i] = delta.magnitude;
                if (!Finite(originalLengths[i]) || originalLengths[i] < 1e-5f)
                    throw new ArgumentException("Beam needs a nonzero finite length.");
                initialDirections[i] = delta / originalLengths[i];
                stiffnessSum[b.A] += b.Stiffness; stiffnessSum[b.B] += b.Stiffness;
                dampingSum[b.A] += b.Damping; dampingSum[b.B] += b.Damping;
            }
            crushSpecs = compressionSpecs == null ? Array.Empty<CrushSpec>() : (CrushSpec[])compressionSpecs.Clone();
            crush = new PlasticCrushElement[crushSpecs.Length];
            crushLengths = new double[crushSpecs.Length];
            var pairs = new System.Collections.Generic.HashSet<long>();
            foreach (var beam in beams) pairs.Add(PairKey(beam.A, beam.B));
            for (int i = 0; i < crush.Length; i++)
            {
                var spec = crushSpecs[i];
                if (spec.A < 0 || spec.A >= nodes.Length || spec.B < 0 || spec.B >= nodes.Length ||
                    spec.A == spec.B || !pairs.Add(PairKey(spec.A, spec.B)))
                    throw new ArgumentException("Invalid or overlapping crush link.");
                double length = Vector3.Distance(nodes[spec.A].Position, nodes[spec.B].Position);
                if (double.IsNaN(length) || double.IsInfinity(length) || length < 1e-5 ||
                    spec.Stroke >= length - 1e-5 || !Finite(spec.TensionStiffness) || spec.TensionStiffness < 0)
                    throw new ArgumentException("Crush stroke must leave a nonzero separation.");
                crushLengths[i] = length;
                crush[i] = new PlasticCrushElement(spec.Elastic, spec.Yield, spec.Hardening,
                    spec.DenseStart, spec.DenseHardening, spec.Stroke);
                stiffnessSum[spec.A] += Mathf.Max(spec.Elastic,spec.TensionStiffness); stiffnessSum[spec.B] += Mathf.Max(spec.Elastic,spec.TensionStiffness);
            }
            bends = new BendJoint[bendSpecs?.Length ?? 0];
            foldAngles = new float[bends.Length];foldLimits = new float[bends.Length];
            foldSines = new double[bends.Length];foldCosines = new double[bends.Length];yieldCosines = new double[bends.Length];
            var bendPairs = new System.Collections.Generic.HashSet<long>();
            for (int i = 0; i < bends.Length; i++)
            {
                var spec = bendSpecs[i];
                int l = spec.LeftBeam, r = spec.RightBeam;
                if (l < 0 || l >= beams.Length || r < 0 || r >= beams.Length || l == r ||
                    !Finite(spec.Stiffness) || spec.Stiffness <= 0f || !Finite(spec.YieldAngle) || spec.YieldAngle < 0f ||
                    !Finite(spec.PlasticRate) || spec.PlasticRate < 0f || !Finite(spec.Damping) || spec.Damping < 0f)
                    throw new ArgumentException("Invalid bending joint.");
                long key = ((long)Math.Min(l, r) << 32) | (uint)Math.Max(l, r);
                if (!bendPairs.Add(key)) throw new ArgumentException("Duplicate bending joint.");
                var left = beams[l]; var right = beams[r];
                int b = left.A == right.A || left.A == right.B ? left.A : left.B;
                if (b != right.A && b != right.B) throw new ArgumentException("Bending beams must share a node.");
                int a = left.A == b ? left.B : left.A, c = right.A == b ? right.B : right.A;
                Vector3 u = (nodes[a].Position - nodes[b].Position).normalized;
                Vector3 v = (nodes[c].Position - nodes[b].Position).normalized;
                if (a == c || (u + v).sqrMagnitude > 1e-8f)
                    throw new ArgumentException("Only initially straight bending joints are supported.");
                bends[i] = new BendJoint(spec, a, b, c);
                double limit = 2 * Math.Sin(.5 * Math.Min(spec.YieldAngle, Math.PI));
                foldLimits[i] = spec.PlasticRate > 0 ? (float)(limit * limit) : float.PositiveInfinity;
                foldCosines[i] = 1;yieldCosines[i] = Math.Cos(Math.Min(spec.YieldAngle, Math.PI));
                // Conservative initial rate estimate; active joints also check
                // current lengths before applying forces. Not a stability proof.
                float minLength = Mathf.Min(originalLengths[l], originalLengths[r]);
                float bound = 16f * spec.Stiffness / (minLength * minLength);
                stiffnessSum[a] += bound; stiffnessSum[b] += bound; stiffnessSum[c] += bound;
            }
            twists = new TwistJoint[twistSpecs?.Length ?? 0];
            var seenTwists = new System.Collections.Generic.HashSet<(int, int, int)>();
            for (int i = 0; i < twists.Length; i++)
            {
                var spec = twistSpecs[i];
                if (spec.Spine < 0 || spec.Spine >= beams.Length ||
                    spec.LeftSpoke < 0 || spec.LeftSpoke >= beams.Length ||
                    spec.RightSpoke < 0 || spec.RightSpoke >= beams.Length ||
                    spec.Spine == spec.LeftSpoke || spec.Spine == spec.RightSpoke ||
                    spec.LeftSpoke == spec.RightSpoke || !Finite(spec.Stiffness) || spec.Stiffness <= 0f)
                    throw new ArgumentException("Invalid twist joint.");
                if (!seenTwists.Add((spec.Spine, Math.Min(spec.LeftSpoke, spec.RightSpoke),
                    Math.Max(spec.LeftSpoke, spec.RightSpoke))))
                    throw new ArgumentException("Duplicate twist joint.");
                var spine = beams[spec.Spine];
                int a = spine.A, b = spine.B;
                var left = beams[spec.LeftSpoke]; var right = beams[spec.RightSpoke];
                if (left.A != a && left.B != a) { int swap = a; a = b; b = swap; }
                if ((left.A != a && left.B != a) || (right.A != b && right.B != b))
                    throw new ArgumentException("Twist spokes must attach to opposite spine ends.");
                int c = left.A == a ? left.B : left.A, d = right.A == b ? right.B : right.A;
                if (c == b || d == a || c == d) throw new ArgumentException("Twist needs four distinct nodes.");
                Vector3 axis = (nodes[b].Position - nodes[a].Position).normalized;
                Vector3 u = (nodes[c].Position - nodes[a].Position).normalized;
                Vector3 v = (nodes[d].Position - nodes[b].Position).normalized;
                if (Mathf.Abs(Vector3.Dot(axis, u)) > 1e-4f ||
                    Mathf.Abs(Vector3.Dot(axis, v)) > 1e-4f || (u - v).sqrMagnitude > 1e-8f)
                    throw new ArgumentException("Initial twist spokes must be perpendicular and parallel.");
                float minimum = Mathf.Min(originalLengths[spec.Spine],
                    Mathf.Min(originalLengths[spec.LeftSpoke], originalLengths[spec.RightSpoke]));
                twists[i] = new TwistJoint(spec, a, b, c, d, minimum * .5f);
                float bound = 64f * spec.Stiffness / (minimum * minimum);
                stiffnessSum[a] += bound; stiffnessSum[b] += bound;
                stiffnessSum[c] += bound; stiffnessSum[d] += bound;
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].Fixed) continue;
                float frequency=2f * stiffnessSum[i] / nodes[i].Mass;
                float damping=2f * dampingSum[i] / nodes[i].Mass;
                if(frequency>maxFrequencySquared)StiffnessGuardNode=i;
                if(damping>maxDampingRate)DampingGuardNode=i;
                maxFrequencySquared = Mathf.Max(maxFrequencySquared, frequency);
                maxDampingRate = Mathf.Max(maxDampingRate, damping);
            }
            if(trackEnergy&&(localFaceProjectionEnergy||localStaticSelfProjectionEnergy))
            {
                var incident=BuildNodePotentialTerms();
                if(localFaceProjectionEnergy)facePotentialTerms=BuildFacePotentialTerms(incident);
                if(localStaticSelfProjectionEnergy)
                {
                    nodePotentialTerms=incident;
                    pairPotentialScratch=new int[beams.Length+crush.Length+bends.Length+twists.Length];
                }
            }
            if (!Finite(maxFrequencySquared) || !Finite(maxDampingRate))
                throw new ArgumentException("Material rates overflow.");
            if(continuousFaceContact &&
                ((planes.Length+boxes.Length>0&&!continuousStaticContact)||
                 (selfContactSettings!=null&&!continuousSelfContact)))
                throw new ArgumentException("Surface CCD requires CCD for every enabled contact family.");
            selfContact = selfContactSettings;
            this.continuousSelfContact = continuousSelfContact;
            if (continuousSelfContact)
            {
                if (selfContact == null || nodes.Length > (selfContact.UseSpatialHash ? 8192 : 512) ||
                    (!continuousStaticContact && planes.Length + boxes.Length > 0))
                    throw new ArgumentException("Swept self-contact requires self settings, selected node budget and static CCD when obstacles exist.");
                if (selfContact.UseSpatialHash)
                    sweptBroadphase = new SweptContactBroadphase(Array.ConvertAll(nodes,n=>n.Radius));
                else
                {
                    var swept = new System.Collections.Generic.List<long>();
                    for (int a = 0; a < nodes.Length; a++)
                    for (int b = a + 1; b < nodes.Length; b++)
                        if (nodes[a].Radius > 0 && nodes[b].Radius > 0 && !(nodes[a].Fixed && nodes[b].Fixed))
                            swept.Add(PairKey(a,b));
                    sweptSelfPairs = swept.ToArray();
                }
            }
            for (int i = 0; i < nodes.Length; i++) positions[i] = nodes[i].Position;
            if (selfContact != null)
            {
                if (nodes.Length > (selfContact.UseSpatialHash ? 8192 : 512))
                    throw new ArgumentException("Self-contact node count exceeds selected research mode.");
                for (int i = 0; i < beams.Length; i++)
                {
                    long key = PairKey(beams[i].A, beams[i].B);
                    if (!selfAxial.TryGetValue(key, out var list))
                        selfAxial[key] = list = new System.Collections.Generic.List<int>();
                    list.Add(i);
                }
                foreach (var spec in crushSpecs) selfCrush.Add(PairKey(spec.A, spec.B));
                if (selfContact.UseSpatialHash)
                {
                    var radii = Array.ConvertAll(nodes, n => n.Radius);
                    contactHash = new SpatialContactHash(radii);
                }
                else
                {
                    var referenceCandidates = new System.Collections.Generic.List<long>();
                    for (int i = 0; i < nodes.Length; i++)
                    for (int j = i + 1; j < nodes.Length; j++)
                        if (nodes[i].Radius > 0 && nodes[j].Radius > 0) referenceCandidates.Add(PairKey(i, j));
                    referencePairs = referenceCandidates.ToArray();
                }
                foreach (long key in SelfCandidates())
                {
                    int i = (int)(key >> 32), j = (int)key;
                    if (SelfPairActive(key, i, j) &&
                        Vector3.Distance(positions[i], positions[j]) < nodes[i].Radius + nodes[j].Radius - 1e-6f)
                        throw new ArgumentException("Initially overlapping unconnected self-contact nodes.");
                }
            }
            Reset();
        }

        private System.Collections.Generic.IReadOnlyList<long> SelfCandidates()
        {
            if (selfContact == null) return Array.Empty<long>();
            return contactHash != null ? contactHash.Build(positions) : referencePairs;
        }

        private bool SelfPairActive(long key, int a, int b)
        {
            if ((nodes[a].Fixed && nodes[b].Fixed) || selfCrush.Contains(key)) return false;
            if (selfAxial.TryGetValue(key, out var links))
                foreach (int beam in links)
                    if (!broken[beam]) return false;
            return true;
        }

        // Current maximum geometric penetration, not a cumulative statistic.
        public float MaximumContactPenetration()
        {
            float maximum = 0;
            for (int i = 0; i < nodes.Length; i++)
                foreach (var plane in planes)
                    maximum = Mathf.Max(maximum, -plane.Clearance(positions[i], nodes[i].Radius));
            for (int i = 0; i < nodes.Length; i++)
                foreach (var box in boxes)
                    maximum = Mathf.Max(maximum, -box.Clearance(positions[i], nodes[i].Radius));
            foreach (long key in SelfCandidates())
            {
                int a = (int)(key >> 32), b = (int)key;
                if (SelfPairActive(key, a, b))
                    maximum = Mathf.Max(maximum, nodes[a].Radius + nodes[b].Radius -
                        Vector3.Distance(positions[a], positions[b]));
            }
            foreach(var face in faceContacts)
            {
                var g=NodeFaceContact.ClosestGeometry(positions[face.Node],positions[face.A],positions[face.B],positions[face.C],ContinueThroughSevereDamage);
                maximum=Mathf.Max(maximum,nodes[face.Node].Radius-g.Distance);
            }
            return maximum;
        }

        // Contact impulses are external only for planes or a fixed node.
        public Vector3 ExternalContactImpulse => ContactImpulse + SelfContactSupportImpulse + StaticConstraintImpulse + FaceContactSupportImpulse + FaceConstraintSupportImpulse + VelocityConstraintSupportImpulse;
        public double TotalContactKineticLoss => ContactKineticLoss + SelfContactKineticLoss + FaceContactKineticLoss + VelocityConstraintKineticLoss;

        private void ResolveSelfContactSweep(bool allowRestitution)
        {
            long profile=ProfileStart();
            var candidates = SelfCandidates();
            LastSelfCandidateCount = candidates.Count;
            TotalSelfCandidateChecks += candidates.Count;
            foreach (long key in candidates)
            {
                int a = (int)(key >> 32), b = (int)key;
                if (!SelfPairActive(key, a, b)) continue;
                var result = SpherePairContact.Resolve(positions[a], positions[b], velocities[a], velocities[b],
                    nodes[a].Radius, nodes[b].Radius, nodes[a].Mass, nodes[b].Mass,
                    nodes[a].Fixed, nodes[b].Fixed, selfContact, allowRestitution);
                RecordSelfContact(a,b,result);
            }
            ProfileMark(ref profile,ProfileStage.SelfSweep);
        }

        public void Reset()
        {
            Array.Clear(profileTicks,0,profileTicks.Length);
            UnchangedContactSweepsSkipped=0;
            StaticBoxBoundsRejected=StaticBoxExactQueries=StaticPairBuilds=0;staticPairAge=0;staticPairLife=-1;
            StaticPlaneSeparatedRejected=StaticPlaneExactQueries=0;
            Origin=Vector3.zero;Array.Copy(worldBoxes,boxes,boxes.Length);
            travelSplit=1;travelSplitHold=travelSplitRun=0;TravelSplitSubsteps=0;
            for (int i = 0; i < nodes.Length; i++) positions[i] = nodes[i].Position;
            Array.Clear(velocities, 0, velocities.Length);
            Array.Clear(forces, 0, forces.Length);
            Array.Clear(appliedLoads, 0, appliedLoads.Length);
            Array.Clear(broken, 0, broken.Length);TopologyRevision++;
            Array.Clear(failures,0,failures.Length);ElapsedTime=0;
            Array.Copy(originalLengths, restLengths, originalLengths.Length);
            Array.Clear(foldAngles, 0, foldAngles.Length);Array.Clear(foldSines, 0, foldSines.Length);for (int i = 0; i < foldCosines.Length; i++) foldCosines[i] = 1;
            BendPlasticLoss=BendDampingLoss=0;
            foreach (var element in crush) element.Reset();
            Array.Clear(nodeStaticImpulses,0,nodeStaticImpulses.Length);
            Array.Clear(nodeConstraintImpulses,0,nodeConstraintImpulses.Length);
            Array.Clear(nodeStaticHits,0,nodeStaticHits.Length);
            if(positionCarry!=null){Array.Clear(positionCarry,0,positionCarry.Length);Array.Clear(velocityCarry,0,velocityCarry.Length);}
            ContactImpulse = contactImpulseCarry = staticConstraintCarry = boxImpulseCarry = planeImpulseCarry = Vector3.zero;damaged=false; ContactKineticLoss = 0;
            ContactFrictionImpulse = Vector3.zero; ContactFrictionLoss = 0;
            ContactCorrectionDistance = 0; ContactImpulseCount = 0; BoxContactImpulseCount = 0; PlaneContactImpulseCount = 0;
            BoxContactImpulse=PlaneContactImpulse=Vector3.zero;
            SweptContactCount = 0; TruncatedDriftTime = 0;
            SweptSelfContactCount = 0; SweptSelfCandidateChecks = 0; TruncatedSelfDriftTime = 0;
            SweptBoundsChecks = 0; LastSweptCandidateCount = 0;
            LastSelfCandidateCount = 0; TotalSelfCandidateChecks = 0;
            SelfContactKineticLoss = 0; SelfContactCorrectionDistance = 0;
            SelfContactSupportImpulse = Vector3.zero; SelfContactImpulseCount = 0;
            AppliedImpulseWork=AppliedLoadWork=GravityWork=AxialDampingLoss=AxialPlasticLoss=FractureEnergyLoss=ContactProjectionEnergy=0;
            SweptFaceContactCount=0;SweptFaceQueryCount=0;SweptFaceUncertainCount=0;TruncatedFaceDriftTime=0;
            FaceContactImpulseCount=0;FaceContactKineticLoss=0;
            DiscreteFaceGeometryQueries=0;DiscreteFaceBoundsRejected=0;FrozenPotentialEvaluations=0;
            FaceTravelPairChecks=FaceTravelVelocityEvaluations=0;
            TravelGroupChecks=TravelGroupCertifiedPairs=TravelGroupBoundsBuilds=0;
            AxialGeometryBatches=0;BendGeometryReuses=0;
            FaceBoundsBuilds=FaceBoundsReuses=FaceBoundsInvalidations=0;
            PatchBoundsBuilds=PatchBoundsReuses=PatchBoundsInvalidations=PatchBoundsRejectedGroups=PatchBoundsRejectedFaces=PatchBoundsValidationFaces=0;
            PatchDirectValidationFaces=0;
            if(patchValid!=null)Array.Clear(patchValid,0,patchValid.Length);
            if(faceBoundsValid!=null)Array.Clear(faceBoundsValid,0,faceBoundsValid.Length);
            LocalFacePotentialEvaluations=0;LocalFacePotentialTerms=0;
            LocalStaticPotentialEvaluations=LocalSelfPotentialEvaluations=0;
            LocalStaticPotentialTerms=LocalSelfPotentialTerms=0;
            Array.Clear(nodeFaceImpulseCounts,0,nodeFaceImpulseCounts.Length);
            Array.Clear(faceImpulseCounts,0,faceImpulseCounts.Length);
            Array.Clear(faceImpulseMagnitudes,0,faceImpulseMagnitudes.Length);
            Array.Clear(faceKineticLosses,0,faceKineticLosses.Length);
            Array.Clear(faceQueryImpulses,0,faceQueryImpulses.Length);
            FaceContactSupportImpulse=Vector3.zero;FaceContactCorrectionDistance=0;
            RestingConstraintNormalLoss=0;
            StaticConstraintImpulse=Vector3.zero; StaticConstraintCount=0; StaticConstraintWork=0;
            FaceConstraintSupportImpulse=Vector3.zero;FaceConstraintWork=0;
            CoupledRestingRowCount=0;CoupledRestingMaxResidual=0;PredictiveConstraintMaxTarget=0;restingRows.Clear();
            VelocityConstraintKineticLoss=0;VelocityConstraintSupportImpulse=Vector3.zero;
            VelocityConstraintRows=0;VelocityConstraintMaxResidual=0;
            ConstitutiveStageResidual=DriftStageResidual=ContactStageResidual=CrushStageResidual=0;
            if(trackEnergy) initialTrackedEnergy=MechanicalEnergy();
        }

        // Instantaneous change of linear momentum, in N*s.
        public void ApplyImpulse(int i, Vector3 impulse)
        {
            if (!Finite(impulse)) throw new ArgumentException("Impulse must be finite.");
            if (!nodes[i].Fixed)
            {
                double before=trackEnergy?NodeKineticEnergy(i):0;
                velocities[i] += impulse / nodes[i].Mass;
                if(trackEnergy) AppliedImpulseWork+=NodeKineticEnergy(i)-before;
            }
        }

        // Persistent world-space force in newtons, held through every substep.
        // Set to zero to unload; fixed supports do not move.
        public void SetLoad(int i, Vector3 load)
        {
            if (!Finite(load)) throw new ArgumentException("Load must be finite.");
            appliedLoads[i] = load;
        }

        // A topology-based preflight only: passing this bound does not
        // guarantee nonlinear contact stability or response accuracy.
        private bool PassesMaterialStepGuard(float h) =>
            !(h * Mathf.Sqrt(maxFrequencySquared) > .25f || h * maxDampingRate > .25f);

        // Returns 0 when no allowed resolution (1..1024) passes.
        // Use exactly the same float division and predicate as Step.
        public int MinimumMaterialSubsteps(float seconds)
        {
            if(!Finite(seconds)||seconds<=0f)throw new ArgumentException("Invalid step duration.");
            if(!PassesMaterialStepGuard(seconds/1024))return 0;
            int lo=1,hi=1024;
            while(lo<hi)
            {
                int mid=lo+(hi-lo)/2;
                if(PassesMaterialStepGuard(seconds/mid))hi=mid;
                else lo=mid+1;
            }
            return lo;
        }

        public void Step(float seconds, int substeps, Vector3 gravity)
        {
            if (!Finite(seconds) || seconds <= 0f || substeps < 1 || substeps > 1024 || !Finite(gravity))
                throw new ArgumentException("Invalid step.");
            float h = seconds / substeps;
            // Conservative explicit-integration guard, not a proof of nonlinear stability.
            if (!PassesMaterialStepGuard(h))
                throw new ArgumentException("Substep too large for configured stiffness/damping.");
            for (int s = 0; s < substeps; s++) { IntegrateSplit(h, gravity); ElapsedTime+=h; if(movingBoxes)movingBoxTime+=h; }
        }

        private void PrepareAxialGeometryChunk(int chunk)
        {
            int start=(int)((long)beams.Length*chunk/AxialGeometryWorkers);
            int end=(int)((long)beams.Length*(chunk+1)/AxialGeometryWorkers);
            for(int i=start;i<end;i++)
            {
                if(broken[i])continue;
                var b=beams[i];
                Vector3 delta=positions[b.B]-positions[b.A];
                float length=delta.magnitude;
                axialGeometryLengths[i]=length;
                axialGeometryAxes[i]=length>1e-7f?delta/length:initialDirections[i];
            }
        }

        private void Integrate(float h, Vector3 gravity)
        {
            long profile=ProfileStart();
            long materialProfile=profile;
            if(trackEnergy)
            {
                Array.Copy(positions,energyStartPositions,positions.Length);
                Array.Copy(velocities,energyStartVelocities,velocities.Length);
                Array.Clear(energyContactSeen,0,energyContactSeen.Length);
            }
            double stageStart=auditDiscreteStages?StageEnergy():0;
            double dampingStart=AxialDampingLoss+BendDampingLoss;
            for (int i = 0; i < nodes.Length; i++) forces[i] = nodes[i].Mass * gravity + appliedLoads[i];
            ProfileMark(ref materialProfile,ProfileStage.MaterialSetup);
            if(axialGeometryKernel!=null&&beams.Length>0)
            {
                axialGeometryKernel.Evaluate(beams,positions,broken,initialDirections,axialGeometryLengths,axialGeometryAxes);
                AxialGeometryBatches++;
            }
            else if(axialGeometryChunk!=null)
            {
                System.Threading.Tasks.Parallel.For(0,AxialGeometryWorkers,axialParallelOptions,axialGeometryChunk);
                AxialGeometryBatches++;
            }
            var forceKernel=axialGeometryKernel!=null||axialGeometryChunk!=null?null:AxialForceKernel;
            AxialForceArrays kernelData=default;
            if(forceKernel!=null)
            {
                kernelData=new AxialForceArrays
                {
                    Beams=beams,Positions=positions,Velocities=velocities,Initial=initialDirections,Forces=forces,
                    Original=originalLengths,Rest=restLengths,Broken=broken,CacheBend=reuseBendGeometry,TrackEnergy=trackEnergy,Step=h,
                    BendLengths=bendCachedLengths,BendAxes=bendCachedAxes
                };
                AxialForceKernelPasses++;
            }
            for (int i = 0; i < beams.Length; i++)
            {
                if(forceKernel!=null)
                {
                    double loss=AxialDampingLoss;
                    i=forceKernel.Run(i,in kernelData,ref loss);AxialDampingLoss=loss;
                    if(i>=beams.Length)break;
                }
                if (broken[i]) continue;
                var b = beams[i];
                float length;Vector3 axis;
                if(axialGeometryKernel!=null||axialGeometryChunk!=null){length=axialGeometryLengths[i];axis=axialGeometryAxes[i];}
                else
                {
                    Vector3 delta = positions[b.B] - positions[b.A];
                    length = delta.magnitude;
                    axis = length > 1e-7f ? delta / length : initialDirections[i];
                }
                if(reuseBendGeometry){bendCachedLengths[i]=length;bendCachedAxes[i]=axis;}
                float totalStrain = (length - originalLengths[i]) / originalLengths[i];
                if ((b.TensionOnly ? totalStrain : Mathf.Abs(totalStrain)) >= b.BreakStrain)
                {
                    FailBeam(i,FailureCause.StrainLimit);
                    continue;
                }

                if (b.TensionOnly && length <= restLengths[i]) continue;
                float elasticStrain = ReusePristineAxialStrain && restLengths[i] == originalLengths[i]
                    ? totalStrain : (length - restLengths[i]) / originalLengths[i];
                float excess = Mathf.Abs(elasticStrain) - b.YieldStrain;
                if (excess > 0f && b.PlasticRate > 0f)
                {
                    // Relax only excess elastic strain; permanent rest-length change is bounded.
                    float blend = 1f - Mathf.Exp(-b.PlasticRate * h);
                    float change = Mathf.Sign(elasticStrain) * excess * originalLengths[i] * blend;
                    float limit = b.MaxPlasticStrain * originalLengths[i];
                    double before=trackEnergy?AxialEnergy(i,length):0;
                    restLengths[i] = Mathf.Clamp(restLengths[i] + change, originalLengths[i] - limit,
                        originalLengths[i] + limit);
                    if(trackEnergy) AxialPlasticLoss+=Math.Max(0,before-AxialEnergy(i,length));
                }
                float relativeSpeed = Vector3.Dot(velocities[b.B] - velocities[b.A], axis);
                if(trackEnergy) AxialDampingLoss+=(double)b.Damping*relativeSpeed*relativeSpeed*h;
                Vector3 force = axis * (b.Stiffness * (length - restLengths[i]) + b.Damping * relativeSpeed);
                forces[b.A] += force; forces[b.B] -= force;
            }
            ProfileMark(ref materialProfile,ProfileStage.AxialForces);
            for (int i = 0; i < crush.Length; i++)
            {
                var spec = crushSpecs[i];
                double signedForce = CrushTensionForce(i)-crush[i].Force;
                if (signedForce == 0) continue;
                Vector3 axis = (positions[spec.B] - positions[spec.A]).normalized;
                Vector3 force = axis * (float)signedForce;
                forces[spec.A] += force;
                forces[spec.B] -= force;
            }
            ProfileMark(ref materialProfile,ProfileStage.CrushForces);
            var bendKernel=reuseBendGeometry&&bends.Length>0?BendForceKernel:null;BendForceArrays bendData=default;
            if(bendKernel!=null)
            {
                bendData=new BendForceArrays
                {
                    Joints=bends,Beams=beams,Axes=bendCachedAxes,Velocities=velocities,Forces=forces,Lengths=bendCachedLengths,Original=originalLengths,FoldAngles=foldAngles,FoldLimits=foldLimits,
                    FoldSines=foldSines,FoldCosines=foldCosines,YieldCosines=yieldCosines,Broken=broken,TrackEnergy=trackEnergy,Step=h
                };
                BendForceKernelPasses++;
            }
            for (int i = 0; i < bends.Length; i++)
            {
                if(bendKernel!=null)
                {
                    double loss=BendDampingLoss;long reuses=BendGeometryReuses;i=bendKernel.Run(i,in bendData,ref loss,ref reuses);BendDampingLoss=loss;BendGeometryReuses=reuses;
                    if(i>=bends.Length)break;
                }
                if (!BendActive(i)) continue;
                var joint = bends[i];
                int left=joint.Spec.LeftBeam,right=joint.Spec.RightBeam;
                Vector3 a=Vector3.zero,c=Vector3.zero;
                float la,lc;
                if(reuseBendGeometry)
                {la=bendCachedLengths[left];lc=bendCachedLengths[right];}
                else
                {
                    a=positions[joint.A]-positions[joint.B];c=positions[joint.C]-positions[joint.B];
                    la=a.magnitude;lc=c.magnitude;
                }
                if (la < .5f * originalLengths[joint.Spec.LeftBeam] ||
                    lc < .5f * originalLengths[joint.Spec.RightBeam])
                {
                    if (ContinueThroughSevereDamage) continue;
                    throw new InvalidOperationException("Active bending joint collapsed; reset required.");
                }
                Vector3 u,v;
                // The collapse guard above is unchanged. For tiny lengths
                // the axial fallback direction is not equivalent; use original math.
                if(reuseBendGeometry&&la>1e-7f&&lc>1e-7f)
                {
                    u=beams[left].A==joint.B?bendCachedAxes[left]:-bendCachedAxes[left];
                    v=beams[right].A==joint.B?bendCachedAxes[right]:-bendCachedAxes[right];
                    BendGeometryReuses++;
                }
                else
                {
                    if(reuseBendGeometry){a=positions[joint.A]-positions[joint.B];c=positions[joint.C]-positions[joint.B];}
                    u=a/la;v=c/lc;
                }
                float cosine = Mathf.Clamp(Vector3.Dot(u, v), -1f, 1f);
                // U = k(1 + u dot v); F = -gradient(U). No singular acos
                // derivative at the straight rest configuration.
                Vector3 fa,fc;
                if(joint.Spec.Folds)FoldForces(i,la,lc,u,v,h,out fa,out fc);
                else
                {
                    fa = -joint.Spec.Stiffness / la * (v - cosine * u);
                    fc = -joint.Spec.Stiffness / lc * (u - cosine * v);
                }
                forces[joint.A] += fa; forces[joint.C] += fc;
                forces[joint.B] -= fa + fc;
            }
            ProfileMark(ref materialProfile,ProfileStage.BendForces);
            for (int i = 0; i < twists.Length; i++)
            {
                if (!TwistActive(i)) continue;
                var j = twists[i];
                var result = EvaluateTwist(j);
                forces[j.A] += result.ForceA; forces[j.B] += result.ForceB;
                forces[j.C] += result.ForceC; forces[j.D] += result.ForceD;
            }
            ProfileMark(ref materialProfile,ProfileStage.TwistForces);
            // Damping is accumulated during force assembly but belongs to
            // the subsequent kick/drift stage, not the material update.
            double stageMaterial=auditDiscreteStages?StageEnergy()-(AxialDampingLoss+BendDampingLoss-dampingStart):0;
            if(auditDiscreteStages)ConstitutiveStageResidual+=stageMaterial-stageStart;
            ProfileMark(ref materialProfile,ProfileStage.MaterialAudit);
            ProfileMark(ref profile,ProfileStage.Material);
            if(CullStaticPairs)UpdateStaticPairs(h);
            if(velocityRestingContact)
            {
                BuildRestingRows(.02f);
                Array.Clear(faceReactions,0,faceReactions.Length);
                Array.Clear(constraintReactions,0,constraintReactions.Length);
            }
            else if(coupledRestingContact) ApplyCoupledRestingConstraints(h);
            else if(constrainBoxRestingContact) ApplyBoxRestingConstraints(h);
            else if(constrainRestingContact) ApplyRestingForceConstraints(h);
            ProfileMark(ref profile,ProfileStage.Resting);
            if(!continuousFaceContact) GuardFaceTravel(h);
            ProfileMark(ref profile,ProfileStage.Travel);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].Fixed) continue;
                if (velocityCarry != null) velocities[i] = AddCarried(velocities[i], forces[i] * (h / nodes[i].Mass), ref velocityCarry[i]);
                else velocities[i] += forces[i] * (h / nodes[i].Mass);
                if (!continuousSelfContact && selfContact != null && nodes[i].Radius > 0 &&
                    velocities[i].magnitude * h > .5f * nodes[i].Radius)
                {
                    if (ContinueThroughSevereDamage)
                    {
                        float cap = (.48f * nodes[i].Radius) / h;
                        float mag = velocities[i].magnitude;
                        if (mag > 1e-6f && Finite(mag)) velocities[i] *= cap / mag;
                        else velocities[i] = Vector3.zero;
                    }
                    else throw new InvalidOperationException("Self-contact travel exceeds half radius; reset and use smaller substeps.");
                }
                if (!continuousSelfContact&&!continuousFaceContact&&!velocityRestingContact)
                {
                    if (continuousStaticContact) DriftWithStaticSweep(i, h);
                    else Move(i, velocities[i] * h);
                }
                if (!Finite(positions[i]) || !Finite(velocities[i]))
                {
                    if (ContinueThroughSevereDamage)
                    {
                        if (!Finite(velocities[i])) velocities[i] = Vector3.zero;
                        if (!Finite(positions[i])) positions[i] = Vector3.zero;
                    }
                    else throw new InvalidOperationException("Non-finite integration state; reset required.");
                }
            }
            if(velocityRestingContact)
            {
                ApplyRestingVelocityConstraints();
                AdvanceAll(h);
            }
            if (continuousSelfContact||continuousFaceContact) DriftWithSweptSelf(h);
            double stageDrift=auditDiscreteStages?StageEnergy():0;
            double driftWork=auditDiscreteStages?StageExternalWork(gravity):0;
            if(auditDiscreteStages)DriftStageResidual+=stageDrift-stageMaterial-driftWork;
            ProfileMark(ref profile,ProfileStage.Drift);
            ResolveContacts();
            ProfileMark(ref profile,ProfileStage.Contact);
            double stageContact=auditDiscreteStages?StageEnergy():0;
            double totalWork=auditDiscreteStages?StageExternalWork(gravity):0;
            if(auditDiscreteStages)ContactStageResidual+=stageContact-stageDrift-(totalWork-driftWork);
            for(int i=0;i<nodes.Length;i++)
            {
                if(!Finite(positions[i])||!Finite(velocities[i]))
                    throw new InvalidOperationException("Nonfinite post-contact state; reset required.");
                if(trackEnergy&&!nodes[i].Fixed)
                {
                    Vector3 displacement=positions[i]-energyStartPositions[i];
                    AppliedLoadWork+=DotDouble(appliedLoads[i],displacement);
                    GravityWork+=nodes[i].Mass*DotDouble(gravity,displacement);
                    if(constrainRestingContact) StaticConstraintWork+=DotDouble(constraintReactions[i],displacement);
                    if(coupledRestingContact) FaceConstraintWork+=DotDouble(faceReactions[i],displacement);
                }
            }
            // Synchronize constitutive state with new positions before returning
            // diagnostics or beginning the next explicit substep.
            for (int i = 0; i < crush.Length; i++)
            {
                var spec = crushSpecs[i];
                double length = Vector3.Distance(positions[spec.A], positions[spec.B]);
                crush[i].SetCompression(Math.Max(0, crushLengths[i] - length),ContinueThroughSevereDamage);
            }
            if(auditDiscreteStages)CrushStageResidual+=StageEnergy()-stageContact;
            ProfileMark(ref profile,ProfileStage.Ledger);
        }

        // Unilateral normal reaction at a stationary, already touching node.
        // No tangential force, no restitution, no position snapping. Curved
        // box edges/corners and moving contacts retain the impulse solver.
        // Experimental acceleration-level unilateral contact solve. Freeze
        // current normals/weights, solve nonnegative reaction forces jointly,
        // then drift. This is not a persistent manifold or curvature solver.
        private void BuildRestingRows(float speedTolerance,float gapTolerance=1e-5f)
        {
            restingRows.Clear();
            for(int i=0;i<nodes.Length;i++)
            {
                if(nodes[i].Fixed)continue;
                Vector3 normal;
                float gap;
                if(planes.Length==1)
                {
                    gap=planes[0].Clearance(positions[i],nodes[i].Radius);
                    if(Mathf.Abs(gap)>gapTolerance)continue;
                    normal=planes[0].Normal;
                }
                else
                {
                    if(!boxes[0].TryRestingFace(positions[i],nodes[i].Radius,gapTolerance,out normal))continue;
                    gap=boxes[0].Clearance(positions[i],nodes[i].Radius);
                }
                if(Mathf.Abs(Vector3.Dot(velocities[i],normal))>speedTolerance)continue;
                restingRows.Add(new RestingRow{I=i,A=-1,B=-1,C=-1,Normal=normal,Effective=InverseMass(i),Gap=gap});
            }
            foreach(var group in faceGroups)
            {
                int selected=-1;
                NodeFaceContact.Closest closest=default;
                foreach(int index in group)
                {
                    var f=faceContacts[index];
                    var g=NodeFaceContact.ClosestGeometry(positions[f.Node],positions[f.A],positions[f.B],positions[f.C],ContinueThroughSevereDamage);
                    if(selected<0||g.Distance<closest.Distance){selected=index;closest=g;}
                }
                var face=faceContacts[selected];
                if(Mathf.Abs(closest.Distance-nodes[face.Node].Radius)>gapTolerance||closest.Distance<=1e-7f)continue;
                Vector3 w=closest.Weights,n=closest.Normal;
                float vn=Vector3.Dot(velocities[face.Node]-velocities[face.A]*w.x-
                    velocities[face.B]*w.y-velocities[face.C]*w.z,n);
                if(Mathf.Abs(vn)>speedTolerance)continue;
                double effective=InverseMass(face.Node)+InverseMass(face.A)*(double)w.x*w.x+
                    InverseMass(face.B)*(double)w.y*w.y+InverseMass(face.C)*(double)w.z*w.z;
                restingRows.Add(new RestingRow{I=face.Node,A=face.A,B=face.B,C=face.C,
                    Normal=n,Weights=w,Effective=effective,Gap=closest.Distance-nodes[face.Node].Radius});
            }
        }
        private void ApplyCoupledRestingConstraints(float h)
        {
            if(predictiveRestingContact)
            {
                // Broader near-resting envelope; no bias from existing
                // overlap. Solve predicted end-of-drift gap >= 0 for
                // frozen geometry with semi-implicit Euler.
                BuildRestingRows(.05f,5e-5f);
                for(int i=0;i<restingRows.Count;i++)
                {
                    var row=restingRows[i];
                    row.Target=(-Math.Max(0,row.Gap)/h-RowVelocity(row))/h;
                    restingRows[i]=row;
                    PredictiveConstraintMaxTarget=Math.Max(PredictiveConstraintMaxTarget,Math.Abs(row.Target));
                }
            }
            else BuildRestingRows(.002f);
            Array.Clear(faceReactions,0,faceReactions.Length);
            if(trackEnergy)Array.Clear(constraintReactions,0,constraintReactions.Length);
            // Projected Gauss-Seidel on reaction magnitude, not on velocity.
            // Negative updates release previously allocated normal force.
            for(int sweep=0;sweep<64;sweep++)
            {
                double maxChange=0;
                for(int i=0;i<restingRows.Count;i++)
                {
                    var row=restingRows[i];
                    double next=Math.Max(0,row.Lambda-(RowAcceleration(row)-row.Target)/row.Effective);
                    double change=next-row.Lambda;
                    row.Lambda=next;restingRows[i]=row;
                    Vector3 reaction=row.Normal*(float)change;
                    forces[row.I]+=reaction;
                    if(row.A>=0)
                    {
                        AddMobileForce(row.A,-row.Weights.x*reaction);
                        AddMobileForce(row.B,-row.Weights.y*reaction);
                        AddMobileForce(row.C,-row.Weights.z*reaction);
                    }
                    maxChange=Math.Max(maxChange,Math.Abs(change));
                }
                if(maxChange<1e-4)break;
            }
            foreach(var row in restingRows)
            {
                double acceleration=RowAcceleration(row)-row.Target;
                double residual=row.Lambda>1e-4?Math.Abs(acceleration):Math.Max(0,-acceleration);
                CoupledRestingMaxResidual=Math.Max(CoupledRestingMaxResidual,residual);
                if(row.Lambda<=0)continue;
                CoupledRestingRowCount++;
                Vector3 reaction=row.Normal*(float)row.Lambda;
                if(row.A<0)
                {
                    StaticConstraintImpulse=AddCarried(StaticConstraintImpulse,reaction*h,ref staticConstraintCarry);nodeConstraintImpulses[row.I]+=reaction*h;
                    StaticConstraintCount++;
                    if(trackEnergy)constraintReactions[row.I]+=reaction;
                }
                else
                {
                    faceReactions[row.I]+=reaction;
                    RecordFaceReaction(row.A,-row.Weights.x*reaction,h);
                    RecordFaceReaction(row.B,-row.Weights.y*reaction,h);
                    RecordFaceReaction(row.C,-row.Weights.z*reaction,h);
                }
            }
        }
        // Inelastic velocity projection on near-resting rows after the
        // kick and before drift. Use net impulses for support bookkeeping;
        // intermediate signed PGS updates are not independent collisions.
        private void ApplyRestingVelocityConstraints()
        {
            if(restingRows.Count==0)return;
            double before=PreciseKineticEnergy();
            for(int sweep=0;sweep<64;sweep++)
            {
                double maxChange=0;
                for(int i=0;i<restingRows.Count;i++)
                {
                    var row=restingRows[i];
                    double next=Math.Max(0,row.Lambda-RowVelocity(row)/row.Effective);
                    double change=next-row.Lambda;
                    row.Lambda=next;restingRows[i]=row;
                    Vector3 impulse=row.Normal*(float)change;
                    AddMobileImpulse(row.I,impulse);
                    if(row.A>=0)
                    {
                        AddMobileImpulse(row.A,-row.Weights.x*impulse);
                        AddMobileImpulse(row.B,-row.Weights.y*impulse);
                        AddMobileImpulse(row.C,-row.Weights.z*impulse);
                    }
                    maxChange=Math.Max(maxChange,Math.Abs(change));
                }
                if(maxChange<1e-8)break;
            }
            foreach(var row in restingRows)
            {
                double vn=RowVelocity(row);
                VelocityConstraintMaxResidual=Math.Max(VelocityConstraintMaxResidual,
                    row.Lambda>1e-8?Math.Abs(vn):Math.Max(0,-vn));
                if(row.Lambda<=0)continue;
                VelocityConstraintRows++;
                Vector3 impulse=row.Normal*(float)row.Lambda;
                if(row.A<0)VelocityConstraintSupportImpulse+=impulse;
                else
                {
                    if(nodes[row.A].Fixed)VelocityConstraintSupportImpulse+=row.Weights.x*impulse;
                    if(nodes[row.B].Fixed)VelocityConstraintSupportImpulse+=row.Weights.y*impulse;
                    if(nodes[row.C].Fixed)VelocityConstraintSupportImpulse+=row.Weights.z*impulse;
                }
            }
            // Record actual signed kinetic change. Positive is dissipated;
            // a negative value exposes numerical injection instead of hiding it.
            VelocityConstraintKineticLoss+=before-PreciseKineticEnergy();
        }
        private void AddMobileImpulse(int i,Vector3 impulse)
        {if(!nodes[i].Fixed)velocities[i]+=impulse*InverseMass(i);}
        private double RowVelocity(RestingRow row)
        {
            Vector3 v=velocities[row.I];
            if(row.A>=0)v-=velocities[row.A]*row.Weights.x+velocities[row.B]*row.Weights.y+
                velocities[row.C]*row.Weights.z;
            return DotDouble(v,row.Normal);
        }

        private void AddMobileForce(int i,Vector3 force)
        {if(!nodes[i].Fixed)forces[i]+=force;}
        private Vector3 Acceleration(int i)=>nodes[i].Fixed?Vector3.zero:forces[i]*InverseMass(i);
        private double RowAcceleration(RestingRow row)
        {
            Vector3 a=Acceleration(row.I);
            if(row.A>=0)a-=Acceleration(row.A)*row.Weights.x+Acceleration(row.B)*row.Weights.y+
                Acceleration(row.C)*row.Weights.z;
            return DotDouble(a,row.Normal);
        }
        private void RecordFaceReaction(int i,Vector3 reaction,float h)
        {
            if(nodes[i].Fixed)FaceConstraintSupportImpulse-=reaction*h;
            else faceReactions[i]+=reaction;
        }

        private void ApplyRestingForceConstraints(float h)
        {
            if(trackEnergy) Array.Clear(constraintReactions,0,constraintReactions.Length);
            const float contactTolerance=1e-6f, speedTolerance=1e-6f;
            for(int i=0;i<nodes.Length;i++)
            {
                if(nodes[i].Fixed) continue;
                Vector3 normal;
                if(planes.Length==1)
                {
                    if(Mathf.Abs(planes[0].Clearance(positions[i],nodes[i].Radius))>contactTolerance) continue;
                    normal=planes[0].Normal;
                }
                else if(!boxes[0].TryRestingFace(positions[i],nodes[i].Radius,contactTolerance,out normal)) continue;
                ConstrainRestingNode(i,normal,h,speedTolerance);
            }
        }
        // Same reaction for every box face, but without the single-obstacle
        // restriction: a driving scene also has a frictional road plane.
        // Driving coordinates reach tens of meters, where a float position
        // cannot hold the 1e-6 coupon tolerance, so scale it by coordinate.
        private void ApplyBoxRestingConstraints(float h)
        {
            if(trackEnergy) Array.Clear(constraintReactions,0,constraintReactions.Length);
            if(CullStaticPairs)
            {
                for(int k=0;k<boxPairCount;k++)ConstrainBoxNode(boxPairNodes[k],boxes[boxPairBoxes[k]],h);
                return;
            }
            for(int i=0;i<nodes.Length;i++)
            {
                if(nodes[i].Fixed) continue;
                foreach(var box in boxes)ConstrainBoxNode(i,box,h);
            }
        }
        private void ConstrainBoxNode(int i,StaticBoxContact box,float h)
        {
            if(movingBoxes&&box.Velocity!=Vector3.zero)return;
            var p=positions[i];
            float tolerance=1e-6f+2.4e-7f*Mathf.Max(Mathf.Abs(p.x),Mathf.Max(Mathf.Abs(p.y),Mathf.Abs(p.z)));
            float reach=nodes[i].Radius+tolerance;
            if(box.Min.x-p.x>reach||p.x-box.Max.x>reach||box.Min.y-p.y>reach||p.y-box.Max.y>reach||
                box.Min.z-p.z>reach||p.z-box.Max.z>reach)return;
            if(!box.TryRestingFace(p,nodes[i].Radius,tolerance,out var normal)||Middle.HasValue&&StaticBoxContact.Traps(p,normal,Middle.Value))return;
            ConstrainRestingNode(i,normal,h,1e-6f);
        }
        // The margin is far beyond the travel and projection possible while the
        // list is in use: rebuilt after 1 ms, or every substep above 100 m/s.
        // Comparisons are written so that a NaN keeps the node or pair, which
        // then reaches the original validation.
        private void UpdateStaticPairs(float h)
        {
            staticPairAge+=h;
            if(staticPairAge<=staticPairLife)return;
            staticPairAge=h;
            if(staticNodes==null)
            {
                staticNodes=new int[nodes.Length];nearBoxes=new int[boxes.Length];
                boxPairNodes=new int[nodes.Length*boxes.Length];boxPairBoxes=new int[nodes.Length*boxes.Length];
            }
            int near=0;float fastest=0;
            if(boxes.Length>0)
            {
                float ax=float.PositiveInfinity,ay=ax,az=ax,bx=float.NegativeInfinity,by=bx,bz=bx;
                for(int i=0;i<positions.Length;i++)
                {
                    var p=positions[i];float r=nodes[i].Radius+StaticPairMargin;
                    ax=Math.Min(ax,p.x-r);ay=Math.Min(ay,p.y-r);az=Math.Min(az,p.z-r);
                    bx=Math.Max(bx,p.x+r);by=Math.Max(by,p.y+r);bz=Math.Max(bz,p.z+r);
                }
                for(int b=0;b<boxes.Length;b++)
                {
                    var lo=boxes[b].Min;var hi=boxes[b].Max;if(movingBoxes){var shift=BoxShift(boxes[b]);lo+=shift;hi+=shift;}
                    if(lo.x>bx||hi.x<ax||lo.y>by||hi.y<ay||lo.z>bz||hi.z<az)continue;
                    nearBoxes[near++]=b;
                }
            }
            staticNodeCount=boxPairCount=0;
            for(int i=0;i<nodes.Length;i++)
            {
                if(nodes[i].Fixed)continue;
                var p=positions[i];float r=nodes[i].Radius+StaticPairMargin;bool use=false;
                fastest=Math.Max(fastest,velocities[i].sqrMagnitude);
                foreach(var plane in planes)
                    if(!(Vector3.Dot(plane.Normal,p)-plane.Offset>r)){use=true;break;}
                for(int k=0;k<near;k++)
                {
                    var lo=boxes[nearBoxes[k]].Min;var hi=boxes[nearBoxes[k]].Max;if(movingBoxes){var shift=BoxShift(boxes[nearBoxes[k]]);lo+=shift;hi+=shift;}
                    if(lo.x-p.x>r||p.x-hi.x>r||lo.y-p.y>r||p.y-hi.y>r||lo.z-p.z>r||p.z-hi.z>r)continue;
                    boxPairNodes[boxPairCount]=i;boxPairBoxes[boxPairCount++]=nearBoxes[k];use=true;
                }
                if(use)staticNodes[staticNodeCount++]=i;
            }
            staticPairLife=fastest<=1e4f?1e-3f:0;
            StaticPairBuilds++;
        }
        private void ConstrainRestingNode(int i,Vector3 normal,float h,float speedTolerance)
        {
            if(Mathf.Abs(Vector3.Dot(velocities[i],normal))>speedTolerance) return;
            float inward=Vector3.Dot(forces[i],normal);
            if(inward>=0) return;
            Vector3 reaction=-inward*normal;
            // Use the actual rounded force increment for the impulse ledger.
            Vector3 previous=forces[i];
            forces[i]+=reaction;
            reaction=forces[i]-previous;
            StaticConstraintImpulse=AddCarried(StaticConstraintImpulse,reaction*h,ref staticConstraintCarry);
            nodeConstraintImpulses[i]+=reaction*h;
            StaticConstraintCount++;
            if(trackEnergy) constraintReactions[i]+=reaction;
        }

        private void RecordSelfContact(int a,int b,SpherePairContact.Result result)
        {
            bool projected=trackEnergy&&(positions[a].x!=result.PositionA.x||positions[a].y!=result.PositionA.y||positions[a].z!=result.PositionA.z||
                positions[b].x!=result.PositionB.x||positions[b].y!=result.PositionB.y||positions[b].z!=result.PositionB.z);
            int count=projected&&nodePotentialTerms!=null?MergePairPotentialTerms(a,b):0;
            double before=projected?SelfProjectionPotential(count):0;
            positions[a] = result.PositionA; positions[b] = result.PositionB;
            if(projected) ContactProjectionEnergy+=SelfProjectionPotential(count)-before;
            velocities[a] = result.VelocityA; velocities[b] = result.VelocityB;
            if(trackEnergy&&(projected||result.ImpulseOnB.sqrMagnitude>0))
            {energyContactSeen[a]=true;energyContactSeen[b]=true;}
            SelfContactKineticLoss += result.KineticLoss;
            SelfContactCorrectionDistance += result.Correction;
            if (result.ImpulseOnB.sqrMagnitude > 0f)
            {
                SelfContactImpulseCount++;
                if (nodes[a].Fixed) SelfContactSupportImpulse += result.ImpulseOnB;
                if (nodes[b].Fixed) SelfContactSupportImpulse -= result.ImpulseOnB;
            }
        }

        private void AdvanceAll(float seconds)
        {
            for (int i = 0; i < nodes.Length; i++)
                if (!nodes[i].Fixed)
                {
                    Move(i,velocities[i]*seconds);
                    if (!Finite(positions[i])) throw new InvalidOperationException("Nonfinite swept drift; reset required.");
                }
        }

        private readonly struct StaticHit
        {
            public readonly double Time;
            public readonly Vector3 Normal;
            public readonly StaticPlaneContact Plane;
            public readonly StaticBoxContact Box;
            public StaticHit(double time,Vector3 normal,StaticPlaneContact plane,StaticBoxContact box)
            { Time=time; Normal=normal; Plane=plane; Box=box; }
        }

        private bool FindStaticHit(int i,float remaining,out StaticHit hit)
        {
            hit=new StaticHit(2,Vector3.zero,null,null);
            if(nodes[i].Fixed) return false;
            Vector3 start=positions[i], delta=velocities[i]*remaining;
            float radius=nodes[i].Radius;
            foreach(var plane in planes)
            {
                double vn=Vector3.Dot(delta,plane.Normal);
                if(vn>=0) continue;
                double t=Math.Max(0,-plane.Clearance(start,radius)/vn);
                if(t<=1 && t<hit.Time) hit=new StaticHit(t,plane.Normal,plane,null);
            }
            foreach(var box in boxes)
                if(SweptBoxContact.TryHit(box,start,delta,radius,out var candidate) && candidate.Time<hit.Time)
                    hit=new StaticHit(candidate.Time,candidate.Normal,null,box);
            return hit.Time<=1;
        }

        private void ApplyStaticHit(int i,StaticHit hit)
        {
            var box=hit.Box; var plane=hit.Plane;
            float radius=nodes[i].Radius;
            float clearance=box!=null?box.Clearance(positions[i],radius):plane.Clearance(positions[i],radius);
            var result=StaticPlaneContact.ResolveNormal(positions[i],velocities[i],nodes[i].Mass,
                Mathf.Min(0,clearance),hit.Normal,
                box!=null?box.Restitution:plane.Restitution,
                box!=null?box.BounceThreshold:plane.BounceThreshold,
                box!=null?box.StaticFriction:plane.StaticFriction,
                box!=null?box.KineticFriction:plane.KineticFriction,true);
            RecordStaticContact(i,result,box!=null,trackEnergy?
                (box!=null?box.Clearance(energyStartPositions[i],radius):plane.Clearance(energyStartPositions[i],radius)):
                float.PositiveInfinity);
            SweptContactCount++;
        }

        // All moving nodes and both contact families share one event clock.
        // Static hits win exact time ties; node and obstacle ordering is stable.
        private void DriftWithSweptSelf(float h)
        {
            float remaining=h;
            for(int eventIndex=0;eventIndex<32 && remaining>0;eventIndex++)
            {
                double earliest=2;
                int hitA=-1,hitB=-1,staticNode=-1,faceIndex=-1;
                StaticHit staticHit=default;
                Vector3 normal=Vector3.zero;
                if(continuousStaticContact)
                    for(int i=0;i<nodes.Length;i++)
                        if(FindStaticHit(i,remaining,out var candidate) && candidate.Time<earliest)
                        {
                            earliest=candidate.Time; staticNode=i; staticHit=candidate;
                        }
                var candidates = !continuousSelfContact?Array.Empty<long>():
                    sweptBroadphase != null ? sweptBroadphase.Build(positions,velocities,remaining) :
                    (System.Collections.Generic.IReadOnlyList<long>)sweptSelfPairs;
                LastSweptCandidateCount = candidates.Count;
                if (sweptBroadphase != null) SweptBoundsChecks += sweptBroadphase.AxisChecks;
                foreach(long key in candidates)
                {
                    int a=(int)(key>>32),b=(int)key;
                    if(!SelfPairActive(key,a,b)) continue;
                    SweptSelfCandidateChecks++;
                    if(SweptSpherePair.TryHit(positions[a],positions[b],
                        (velocities[b]-velocities[a])*remaining,nodes[a].Radius,nodes[b].Radius,out var hit)
                        && hit.Time<earliest)
                    {
                        earliest=hit.Time; hitA=a; hitB=b; normal=hit.Normal; staticNode=-1;
                    }
                }
                if(continuousFaceContact)
                {
                    int candidateIndex=FindSweptFace(remaining,earliest,out double faceTime);
                    if(candidateIndex>=0)
                    {earliest=faceTime;faceIndex=candidateIndex;hitA=-1;staticNode=-1;}
                }
                if(hitA<0 && staticNode<0 && faceIndex<0) { AdvanceAll(remaining); return; }
                AdvanceAll(remaining*(float)earliest);
                if(staticNode>=0) ApplyStaticHit(staticNode,staticHit);
                else if(faceIndex>=0)
                {
                    var f=faceContacts[faceIndex];
                    var g=NodeFaceContact.ClosestGeometry(positions[f.Node],positions[f.A],positions[f.B],positions[f.C],ContinueThroughSevereDamage);
                    if(g.Distance>nodes[f.Node].Radius+4e-6f||g.Distance<=1e-7f||
                        !ApplyFaceResponse(faceIndex,g,Mathf.Max(0,nodes[f.Node].Radius-g.Distance),true))
                        FailFaceDrift(remaining*(float)(1-earliest),"Candidate response ambiguous");
                    SweptFaceContactCount++;
                }
                else
                {
                    var result=SpherePairContact.ResolveKnownContact(positions[hitA],positions[hitB],
                        velocities[hitA],velocities[hitB],nodes[hitA].Radius,nodes[hitB].Radius,
                        nodes[hitA].Mass,nodes[hitB].Mass,nodes[hitA].Fixed,nodes[hitB].Fixed,
                        selfContact,normal,true);
                    RecordSelfContact(hitA,hitB,result);
                    SweptSelfContactCount++;
                }
                remaining*=(float)(1-earliest);
            }
            // One global interval, not one interval per node. Do not double count
            // it in the static-only per-node truncation diagnostic.
            if(continuousFaceContact&&remaining>0)
                FailFaceDrift(remaining,"Global event budget exhausted");
            TruncatedSelfDriftTime+=remaining;
        }

        private void FailFaceDrift(float remaining,string reason)
        {
            SweptFaceUncertainCount++;
            TruncatedFaceDriftTime+=remaining;
            throw new InvalidOperationException("Surface CCD: "+reason+"; reset required.");
        }

        // A fixed supporting plane at the candidate separates every vertex
        // from the sphere for the rest of linear drift, within query tolerance.
        // This permits stable/separating contacts without blindly ignoring a
        // deforming or grazing triangle that might later approach.
        private bool SafeFaceRemainder(NodeFaceContact.Spec f,SweptNodeFace.Result hit,float remaining)
        {
            float radius=nodes[f.Node].Radius;
            double allowance=Math.Min(2e-6,radius*.02);
            Vector3 n=hit.Normal;
            foreach(int j in new[]{f.A,f.B,f.C})
            {
                Vector3 delta=positions[f.Node]-positions[j];
                Vector3 drift=(velocities[f.Node]-velocities[j])*remaining;
                if(DotDouble(delta,n)+DotDouble(drift,n)*hit.Time<radius-allowance ||
                    DotDouble(delta,n)+DotDouble(drift,n)<radius-allowance) return false;
            }
            return true;
        }

        private int FindSweptFace(float remaining,double upper,out double time)
        {
            int selected=-1;time=upper;
            double uncertainTime=double.PositiveInfinity;
            foreach(var group in faceGroups)
            foreach(int index in group)
            {
                var f=faceContacts[index];int i=f.Node;
                float radius=nodes[i].Radius;
                double tolerance=Math.Min(1e-6,radius*.01);
                SweptFaceQueryCount++;
                var hit=SweptNodeFace.Query(positions[i],positions[f.A],positions[f.B],positions[f.C],
                    velocities[i]*remaining,velocities[f.A]*remaining,velocities[f.B]*remaining,
                    velocities[f.C]*remaining,radius,tolerance);
                if(hit.State==SweptNodeFace.Status.Miss)continue;
                if(hit.State==SweptNodeFace.Status.Uncertain)
                {uncertainTime=Math.Min(uncertainTime,hit.Time);continue;}
                Vector3 w=hit.Weights;
                float vn=Vector3.Dot(velocities[i]-(velocities[f.A]*w.x+velocities[f.B]*w.y+
                    velocities[f.C]*w.z),hit.Normal);
                if(vn>=-1e-6f)
                {
                    if(!SafeFaceRemainder(f,hit,remaining))uncertainTime=Math.Min(uncertainTime,hit.Time);
                    continue;
                }
                // Static then sphere pair then stable face input order on ties.
                if(hit.Time<time){time=hit.Time;selected=index;}
            }
            // Earlier events can change drift and invalidate later uncertainty.
            // At or before the next event it cannot be ignored.
            if(uncertainTime<=Math.Min(1,time))
                FailFaceDrift(remaining,"Unresolved moving triangle query");
            return selected;
        }

        private void DriftWithStaticSweep(int i,float h)
        {
            float remaining=h;
            for(int eventIndex=0;eventIndex<8 && remaining>0;eventIndex++)
            {
                if(!FindStaticHit(i,remaining,out var hit))
                {
                    Move(i,velocities[i]*remaining);
                    return;
                }
                positions[i]+=velocities[i]*(remaining*(float)hit.Time);
                ApplyStaticHit(i,hit);
                remaining*=(float)(1-hit.Time);
            }
            TruncatedDriftTime+=remaining;
        }

        private void RecordStaticContact(int i, StaticPlaneContact.Result result, bool box,float startClearance)
        {
            bool projected=trackEnergy&&(positions[i].x!=result.Position.x||positions[i].y!=result.Position.y||positions[i].z!=result.Position.z);
            bool measured=projected&&TrackProjectionEnergy;
            double before=measured?StaticProjectionPotential(i):0;
            positions[i] = result.Position;
            if(measured) ContactProjectionEnergy+=StaticProjectionPotential(i)-before;
            velocities[i] = result.Velocity;
            if(trackEnergy)
            {
                Vector3 normalImpulse=result.Impulse-result.FrictionImpulse;
                if(!energyContactSeen[i] && Math.Abs(startClearance)<=1e-5f && normalImpulse.sqrMagnitude>0)
                {
                    Vector3 normal=normalImpulse.normalized;
                    // Already touching and nearly stationary in normal direction,
                    // then stopped again by this contact. This is a diagnostic
                    // classification, not a physical restitution/constraint solve.
                    if(Math.Abs(DotDouble(energyStartVelocities[i],normal))<=.001 &&
                        Math.Abs(DotDouble(result.Velocity,normal))<=.001)
                        RestingConstraintNormalLoss+=Math.Max(0,result.KineticLoss-result.FrictionKineticLoss);
                }
                if(projected||result.Impulse.sqrMagnitude>0) energyContactSeen[i]=true;
            }
            ContactImpulse = AddCarried(ContactImpulse,result.Impulse,ref contactImpulseCarry);
            nodeStaticImpulses[i]+=result.Impulse;
            ContactKineticLoss += result.KineticLoss;
            ContactFrictionImpulse += result.FrictionImpulse;
            ContactFrictionLoss += result.FrictionKineticLoss;
            ContactCorrectionDistance += result.Correction;
            if (result.Impulse.sqrMagnitude > 0f)
            {
                ContactImpulseCount++;
                nodeStaticHits[i]++;
                if (box){BoxContactImpulseCount++;BoxContactImpulse=AddCarried(BoxContactImpulse,result.Impulse,ref boxImpulseCarry);}
                else{PlaneContactImpulseCount++;PlaneContactImpulse=AddCarried(PlaneContactImpulse,result.Impulse,ref planeImpulseCarry);}
            }
        }

        private bool ResolveStaticSweep(bool allowRestitution)
        {
            long profile=ProfileStart();bool changed=false;
            if(SkipUnchangedContactSweeps&&planes.Length==0&&boxes.Length==0)return false;
            int pair=0,count=CullStaticPairs?staticNodeCount:nodes.Length;
            for (int n = 0; n < count; n++)
            {
                int i=CullStaticPairs?staticNodes[n]:n;
                if (nodes[i].Fixed) continue;
                foreach (var plane in planes)
                {
                    if(RejectSeparatedStaticPlanes&&plane.RejectSeparated(positions[i],velocities[i],nodes[i].Mass,nodes[i].Radius))
                    {StaticPlaneSeparatedRejected++;continue;}
                    StaticPlaneExactQueries++;
                    var result=plane.Resolve(positions[i], velocities[i], nodes[i].Mass,nodes[i].Radius,allowRestitution);
                    if(SkipUnchangedContactSweeps)
                        changed|=result.Correction!=0||result.Impulse.sqrMagnitude!=0||
                            result.Velocity.x!=velocities[i].x||result.Velocity.y!=velocities[i].y||result.Velocity.z!=velocities[i].z;
                    RecordStaticContact(i,result,false,trackEnergy?plane.Clearance(energyStartPositions[i],nodes[i].Radius):float.PositiveInfinity);
                }
                // Pairs are sorted by node, so the contact order is unchanged.
                if(CullStaticPairs)
                    for(;pair<boxPairCount&&boxPairNodes[pair]==i;pair++)
                        changed|=ResolveStaticBox(i,boxPairBoxes[pair],allowRestitution);
                else for(int b=0;b<boxes.Length;b++)
                    changed|=ResolveStaticBox(i,b,allowRestitution);
            }
            ProfileMark(ref profile,ProfileStage.StaticSweep);
            return changed;
        }
        // Seen from the box, then turned back into the world.
        // Middle of the car in the solver's own frame. When set, boxes do not hold parts that have got behind them.
        internal Vector3? Middle { get; set; }
        private bool ResolveMovingBox(int i,int b,StaticBoxContact box,bool allowRestitution)
        {
            var shift=BoxShift(box);var p=positions[i]-shift;var v=velocities[i]-box.Velocity;
            if(box.RejectSeparated(p,v,nodes[i].Mass,nodes[i].Radius,false,Vector3.zero)||Middle.HasValue&&box.Traps(p,nodes[i].Radius,Middle.Value-shift))return false;
            var r=box.Resolve(p,v,nodes[i].Mass,nodes[i].Radius,allowRestitution);
            if(r.Correction==0&&r.Impulse.sqrMagnitude==0)return false;
            boxReceived[b]-=r.Impulse;
            RecordStaticContact(i,new StaticPlaneContact.Result(r.Position+shift,r.Velocity+box.Velocity,r.Impulse,r.KineticLoss,r.Correction,
                r.FrictionImpulse,r.FrictionKineticLoss,r.Sticking),true,float.PositiveInfinity);
            return true;
        }
        private bool ResolveStaticBox(int i,int b,bool allowRestitution)
        {
            var box=boxes[b];if(movingBoxes&&box.Velocity!=Vector3.zero)return ResolveMovingBox(i,b,box,allowRestitution);
            if(RejectSeparatedStaticBoxes&&box.RejectSeparated(positions[i],velocities[i],nodes[i].Mass,
                nodes[i].Radius,trackEnergy,trackEnergy?energyStartPositions[i]:Vector3.zero))
            {StaticBoxBoundsRejected++;return false;}
            StaticBoxExactQueries++;if(Middle.HasValue&&box.Traps(positions[i],nodes[i].Radius,Middle.Value))return false;
            var result=box.Resolve(positions[i], velocities[i], nodes[i].Mass,nodes[i].Radius,allowRestitution);
            bool changed=SkipUnchangedContactSweeps&&(result.Correction!=0||result.Impulse.sqrMagnitude!=0||
                result.Velocity.x!=velocities[i].x||result.Velocity.y!=velocities[i].y||result.Velocity.z!=velocities[i].z);
            RecordStaticContact(i,result,true,trackEnergy?box.Clearance(energyStartPositions[i],nodes[i].Radius):float.PositiveInfinity);
            return changed;
        }

        private Vector3 PredictedVelocity(int i,float h)=>nodes[i].Fixed?Vector3.zero:
            velocities[i]+forces[i]*(h/nodes[i].Mass);

        private void GuardFaceTravel(float h)
        {
            if(faceTravelPairs!=null)
            {
                foreach(int i in faceTravelNodes)
                {facePredictedVelocities[i]=PredictedVelocity(i,h);FaceTravelVelocityEvaluations++;}
                if(travelGroups!=null){GuardGroupedTravel(h);return;}
                foreach(var pair in faceTravelPairs)
                {
                    FaceTravelPairChecks++;
                    float travel=(facePredictedVelocities[pair.Node]-facePredictedVelocities[pair.Vertex]).magnitude*h;
                    if(travel>.25f*nodes[pair.Node].Radius)ExcessTravel(travel/(.25f*nodes[pair.Node].Radius));
                }
                return;
            }
            foreach(var face in faceContacts)
            {
                Vector3 v=PredictedVelocity(face.Node,h);FaceTravelVelocityEvaluations++;
                float bound=.25f*nodes[face.Node].Radius;
                CheckFaceTravel(v,face.A,h,bound);CheckFaceTravel(v,face.B,h,bound);CheckFaceTravel(v,face.C,h,bound);
            }
        }

        private void GuardGroupedTravel(float h)
        {
            for(int id=0;id<travelVertexSets.Length;id++)
            {
                var vertices=travelVertexSets[id];
                Vector3 lo=facePredictedVelocities[vertices[0]],hi=lo;
                foreach(int vertex in vertices)
                {
                    var v=facePredictedVelocities[vertex];
                    lo=new Vector3(Math.Min(lo.x,v.x),Math.Min(lo.y,v.y),Math.Min(lo.z,v.z));
                    hi=new Vector3(Math.Max(hi.x,v.x),Math.Max(hi.y,v.y),Math.Max(hi.z,v.z));
                }
                travelMin[id]=lo;travelMax[id]=hi;TravelGroupBoundsBuilds++;
            }
            foreach(var group in travelGroups)
            {
                TravelGroupChecks++;
                Vector3 v=facePredictedVelocities[group.Query];
                float radius=nodes[group.Query].Radius;
                var lo=travelMin[group.Set];var hi=travelMax[group.Set];
                // L1 upper bound on every Euclidean relative speed. Use
                // double subtraction and a deliberate 4% safety margin;
                // extreme/near-boundary inputs take the original float path.
                double x=Math.Max(Math.Abs((double)v.x-lo.x),Math.Abs((double)v.x-hi.x));
                double y=Math.Max(Math.Abs((double)v.y-lo.y),Math.Abs((double)v.y-hi.y));
                double z=Math.Max(Math.Abs((double)v.z-lo.z),Math.Abs((double)v.z-hi.z));
                double upper=x+y+z;
                var vertices=travelVertexSets[group.Set];
                if(radius>=1e-20f&&h>=1e-20f&&upper<=1e15&&upper*h<=.24*(double)radius)
                {TravelGroupCertifiedPairs+=vertices.Length;continue;}
                foreach(int vertex in vertices)
                {
                    FaceTravelPairChecks++;
                    float travel=(v-facePredictedVelocities[vertex]).magnitude*h;
                    if(travel>.25f*radius)ExcessTravel(travel/(.25f*radius));
                }
            }
        }

        private void CheckFaceTravel(Vector3 v,int vertex,float h,float bound)
        {
            FaceTravelPairChecks++;FaceTravelVelocityEvaluations++;
            float travel=(v-PredictedVelocity(vertex,h)).magnitude*h;
            if(travel>bound)ExcessTravel(travel/bound);
        }
        // Parts crushed at very high speed can outrun the contact bound. In
        // severe-damage mode the next substeps are split instead of stopping.
        // Runs that never exceed the bound are untouched.
        private const int MaxTravelSplit=8,TravelSplitHold=32;
        private float excessTravel;
        private int travelSplit=1,travelSplitHold,travelSplitRun;
        // A blow is over in half a second. What still outruns the bound then is a folded part that trembles on the spot; it would keep the
        // whole car at eight times the work for good. From there on two parts are enough.
        private const int TravelSplitBlow=6000,TravelSplitAfter=2;
        public long TravelSplitSubsteps { get; private set; }
        private void ExcessTravel(float ratio)
        {
            if(!ContinueThroughSevereDamage)
                throw new InvalidOperationException("Face contact relative travel exceeds quarter radius; reset and reduce substep.");
            excessTravel=Math.Max(excessTravel,ratio);
        }
        private void IntegrateSplit(float h,Vector3 gravity)
        {
            int parts=travelSplit;float worst=0;
            for(int p=0;p<parts;p++){excessTravel=0;Integrate(h/parts,gravity);worst=Math.Max(worst,excessTravel);}
            if(parts>1){TravelSplitSubsteps++;travelSplitRun=Math.Min(TravelSplitBlow*2,travelSplitRun+1);}else if(travelSplitRun>0)travelSplitRun--;
            if(worst>0)
            {
                int most=travelSplitRun>TravelSplitBlow?TravelSplitAfter:MaxTravelSplit;travelSplit=(int)Math.Min(most,Math.Ceiling(Math.Min(most,1.25*worst*parts)));
                travelSplitHold=TravelSplitHold;
            }
            else if(parts>1&&--travelSplitHold<=0)travelSplit=1;
        }

        private float InverseMass(int i)=>nodes[i].Fixed?0:1f/nodes[i].Mass;
        private void FaceVertexImpulse(int i,Vector3 impulse)
        {
            if(nodes[i].Fixed) FaceContactSupportImpulse-=impulse;
            else velocities[i]+=impulse*InverseMass(i);
        }
        // Faces near enough to touch their node. The list holds until parts have
        // moved NearFaceTravel against each other, whatever moved them, so far
        // faces are skipped without changing a single contact.
        public bool CullFaceContacts { get; set; }
        public long NearFaceBuilds { get; private set; }
        public int NearFaceCount { get; private set; }
        private const float NearFaceTravel=.05f;
        // Rounding of the travel itself, on top of the bounds' own margin.
        private const float NearFaceMargin=NearFaceTravel+TouchTravel+.001f;
        // The same once more, much closer: the faces that can really touch until parts have moved this much against each other. In a
        // crushed car dozens of faces lie near a node and a handful touch, at every one of four passes a substep. The margin is that
        // of a move along all three axes at once, so nothing that is left out could have touched.
        private const float TouchTravel=.003f,TouchMargin=TouchTravel*1.75f+.0005f;
        private int[] touchGroups,touchStarts,touchFaces;
        private Vector3[] touchOrigins;
        private Vector3 touchLow,touchHigh;
        private int touchGroupCount=-1;
        // Nothing but the answers of the faces themselves has moved a node since the list was looked at.
        private bool touchKnown;
        public long TouchFaceBuilds { get; private set; }
        private void BuildTouchFaces()
        {
            // The wider list must hold for as long as this one does.
            if(nearGroupCount<0)BuildNearFaces();
            else
            {
                nearLow=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);nearHigh=-nearLow;
                foreach(int i in faceNodes)AddNearTravel(i);
                if(!NearFacesHold)BuildNearFaces();
            }
            if(touchOrigins==null){touchOrigins=new Vector3[nodes.Length];touchGroups=new int[faceGroups.Length];touchStarts=new int[faceGroups.Length+1];touchFaces=new int[faceContacts.Length];}
            foreach(int i in faceNodes)touchOrigins[i]=positions[i];
            touchLow=touchHigh=Vector3.zero;touchGroupCount=0;int count=0;
            for(int n=0;n<nearGroupCount;n++)
            {
                int first=count;
                for(int k=nearStarts[n];k<nearStarts[n+1];k++)
                {
                    var f=faceContacts[nearFaces[k]];float reach=nodes[f.Node].Radius+TouchMargin;Vector3 p=positions[f.Node],a=positions[f.A],b=positions[f.B],c=positions[f.C];
                    if(!NodeFaceContact.Apart(p,a,b,c,reach)&&!NodeFaceContact.OffPlane(p,a,b,c,reach))touchFaces[count++]=nearFaces[k];
                }
                if(count==first)continue;
                touchGroups[touchGroupCount]=nearGroups[n];touchStarts[touchGroupCount++]=first;
            }
            touchStarts[touchGroupCount]=count;TouchFaceBuilds++;
        }
        private void AddTouchTravel(int i)
        {
            Vector3 p=positions[i],o=touchOrigins[i];float x=p.x-o.x,y=p.y-o.y,z=p.z-o.z;
            touchLow.x=Math.Min(touchLow.x,x);touchLow.y=Math.Min(touchLow.y,y);touchLow.z=Math.Min(touchLow.z,z);
            touchHigh.x=Math.Max(touchHigh.x,x);touchHigh.y=Math.Max(touchHigh.y,y);touchHigh.z=Math.Max(touchHigh.z,z);
        }
        private bool TouchFacesHold=>touchHigh.x-touchLow.x<=TouchTravel&&touchHigh.y-touchLow.y<=TouchTravel&&touchHigh.z-touchLow.z<=TouchTravel;
        private void UpdateTouchFaces()
        {
            if(touchGroupCount>=0)
            {
                if(touchKnown)return;
                touchLow=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);touchHigh=-touchLow;
                foreach(int i in faceNodes)AddTouchTravel(i);
                if(TouchFacesHold){touchKnown=true;return;}
            }
            BuildTouchFaces();touchKnown=true;
        }
        private int[] faceNodes,nearGroups,nearStarts,nearFaces;
        private Vector3[] nearOrigins;
        private Vector3 nearLow,nearHigh;
        private int nearGroupCount=-1;
        private void BuildNearFaces()
        {
            if(faceNodes==null)
            {
                var used=new System.Collections.Generic.SortedSet<int>();
                foreach(var f in faceContacts){used.Add(f.Node);used.Add(f.A);used.Add(f.B);used.Add(f.C);}
                faceNodes=new int[used.Count];used.CopyTo(faceNodes);
                nearOrigins=new Vector3[nodes.Length];
                nearGroups=new int[faceGroups.Length];nearStarts=new int[faceGroups.Length+1];nearFaces=new int[faceContacts.Length];
            }
            foreach(int i in faceNodes)nearOrigins[i]=positions[i];
            nearLow=nearHigh=Vector3.zero;nearGroupCount=0;int count=0;
            for(int g=0;g<faceGroups.Length;g++)
            {
                int first=count;
                foreach(int index in faceGroups[g])
                {
                    var f=faceContacts[index];
                    if(!NodeFaceContact.Apart(positions[f.Node],positions[f.A],positions[f.B],positions[f.C],nodes[f.Node].Radius+NearFaceMargin))
                        nearFaces[count++]=index;
                }
                if(count==first)continue;
                nearGroups[nearGroupCount]=g;nearStarts[nearGroupCount++]=first;
            }
            nearStarts[nearGroupCount]=NearFaceCount=count;NearFaceBuilds++;
        }
        private void AddNearTravel(int i)
        {
            Vector3 p=positions[i],o=nearOrigins[i];float x=p.x-o.x,y=p.y-o.y,z=p.z-o.z;
            // Math.Min and Max keep a nonfinite value, which then forces a new list.
            nearLow.x=Math.Min(nearLow.x,x);nearLow.y=Math.Min(nearLow.y,y);nearLow.z=Math.Min(nearLow.z,z);
            nearHigh.x=Math.Max(nearHigh.x,x);nearHigh.y=Math.Max(nearHigh.y,y);nearHigh.z=Math.Max(nearHigh.z,z);
        }
        private bool NearFacesHold=>nearHigh.x-nearLow.x<=NearFaceTravel&&nearHigh.y-nearLow.y<=NearFaceTravel&&nearHigh.z-nearLow.z<=NearFaceTravel;
        private bool ResolveNearFaceSweep(bool allowRestitution)
        {
            long profile=ProfileStart();bool changed=false;
            UpdateTouchFaces();
            for(int n=0;n<touchGroupCount;n++)
            {
                int selected=-1;
                NodeFaceContact.Closest g=default;
                for(int k=touchStarts[n];k<touchStarts[n+1];k++)
                {
                    int index=touchFaces[k];var candidate=faceContacts[index];float radius=nodes[candidate.Node].Radius;
                    Vector3 p=positions[candidate.Node],a0=positions[candidate.A],b0=positions[candidate.B],c0=positions[candidate.C];
                    if(NodeFaceContact.Apart(p,a0,b0,c0,radius)||NodeFaceContact.OffPlane(p,a0,b0,c0,radius)){DiscreteFaceBoundsRejected++;continue;}
                    DiscreteFaceGeometryQueries++;
                    var q=NodeFaceContact.ClosestGeometry(p,a0,b0,c0,true);
                    if(selected<0||q.Distance<g.Distance){selected=index;g=q;}
                }
                if(selected<0)continue;
                var f=faceContacts[selected];
                float depth=nodes[f.Node].Radius-g.Distance;
                // Exactly on the face there is no side to push to; the next substep has one.
                if(depth<0||g.Distance<=1e-7f)continue;
                bool impulse=ApplyFaceResponse(selected,g,depth,allowRestitution);
                changed|=depth>0||impulse;
                if(depth<=0)continue;
                AddTouchTravel(f.Node);AddTouchTravel(f.A);AddTouchTravel(f.B);AddTouchTravel(f.C);
                if(TouchFacesHold)continue;
                // Go on after this group in the new list.
                int done=touchGroups[n];BuildTouchFaces();
                n=-1;while(n+1<touchGroupCount&&touchGroups[n+1]<=done)n++;
            }
            ProfileMark(ref profile,ProfileStage.FaceSweep);
            return changed;
        }
        private bool ResolveFaceSweep(bool allowRestitution)
        {
            if(CullFaceContacts&&ContinueThroughSevereDamage&&rejectDiscreteFaceBounds&&!continuousFaceContact)
                return ResolveNearFaceSweep(allowRestitution);
            long profile=ProfileStart();bool changed=false;
            // Static/self contact and drift can move vertices between sweeps.
            if(faceBoundsValid!=null)Array.Clear(faceBoundsValid,0,faceBoundsValid.Length);
            if(patchValid!=null)Array.Clear(patchValid,0,patchValid.Length);
            // Flags hold for the positions at sweep start; a face response
            // clears the flags that depend on the four nodes it moves.
            bool prefiltered=faceSweepPrefilter!=null;
            if(prefiltered){faceSweepPrefilter.Evaluate(faceSweepLayout,positions,faceSweepSeparated);FaceSweepPrefilterEvaluations++;}
            for(int groupIndex=0;groupIndex<faceGroups.Length;groupIndex++)
            {
                var group=faceGroups[groupIndex];
                if(prefiltered&&faceSweepSeparated[groupIndex]!=0)
                {
                    FaceSweepPrefilterSkippedGroups++;DiscreteFaceBoundsRejected+=group.Length;
                    if(patchBoundsIds[groupIndex]>=0){PatchBoundsRejectedGroups++;PatchBoundsRejectedFaces+=group.Length;}
                    continue;
                }
                if(patchValid!=null&&RejectSharedPatch(groupIndex,group))
                {
                    PatchBoundsRejectedGroups++;PatchBoundsRejectedFaces+=group.Length;
                    DiscreteFaceBoundsRejected+=group.Length;
                    continue;
                }
                // One closest feature per sphere/explicit patch per sweep.
                // Prevent a coplanar shared diagonal from acting as a ridge.
                int selected=-1;
                NodeFaceContact.Closest g=default;
                foreach(int index in group)
                {
                    var candidate=faceContacts[index];
                    Vector3 p=positions[candidate.Node],a0=positions[candidate.A],b0=positions[candidate.B],c0=positions[candidate.C];
                    if(rejectDiscreteFaceBounds&&RejectFaceBounds(index,p,a0,b0,c0,nodes[candidate.Node].Radius))
                    {DiscreteFaceBoundsRejected++;continue;}
                    DiscreteFaceGeometryQueries++;
                    var q=NodeFaceContact.ClosestGeometry(p,a0,b0,c0,ContinueThroughSevereDamage);
                    if(selected<0||q.Distance<g.Distance)
                    {selected=index;g=q;}
                }
                if(selected<0)continue;
                var f=faceContacts[selected];
                int i=f.Node,a=f.A,b=f.B,c=f.C;
                float depth=nodes[i].Radius-g.Distance;
                if(depth<0)continue;
                if(g.Distance<=1e-7f)
                {
                    // Exactly on the face there is no side to push to; the next substep has one.
                    if(ContinueThroughSevereDamage)continue;
                    throw new InvalidOperationException("Ambiguous closest contact normal; reset required.");
                }
                if(prefiltered)
                {
                    // The response moves only these four nodes.
                    faceSweepLayout.Invalidate(i,faceSweepSeparated);faceSweepLayout.Invalidate(a,faceSweepSeparated);
                    faceSweepLayout.Invalidate(b,faceSweepSeparated);faceSweepLayout.Invalidate(c,faceSweepSeparated);
                }
                bool impulse=ApplyFaceResponse(selected,g,depth,allowRestitution);
                changed|=depth>0||impulse;
                if(depth>0&&faceBoundsValid!=null)
                {
                    InvalidateFaceBounds(i);InvalidateFaceBounds(a);InvalidateFaceBounds(b);InvalidateFaceBounds(c);
                }
            }
            ProfileMark(ref profile,ProfileStage.FaceSweep);
            return changed;
        }

        private bool RejectSharedPatch(int groupIndex,int[] group)
        {
            int id=patchBoundsIds[groupIndex];
            if(id<0)return false;
            if(!patchValid[id])
            {
                var vertices=patchBoundsVertices[id];
                Vector3 lo=positions[vertices[0]],hi=lo;
                foreach(int v in vertices)
                {
                    var p=positions[v];
                    lo=new Vector3(Math.Min(lo.x,p.x),Math.Min(lo.y,p.y),Math.Min(lo.z,p.z));
                    hi=new Vector3(Math.Max(hi.x,p.x),Math.Max(hi.y,p.y),Math.Max(hi.z,p.z));
                }
                patchMin[id]=lo;patchMax[id]=hi;patchValid[id]=true;patchValidated[id]=false;
                PatchBoundsBuilds++;
            }
            else PatchBoundsReuses++;
            int query=faceContacts[group[0]].Node;Vector3 point=positions[query];float radius=nodes[query].Radius;
            if(!NodeFaceContact.RejectPatchBounds(point,patchMin[id],patchMax[id],radius))return false;
            if(!patchValidated[id])
            {
                // A far degenerate triangle must still throw, in original
                // member order. Once validated, geometry is unchanged until
                // a vertex correction or the next sweep invalidates the union.
                foreach(int index in group)
                {
                    var f=faceContacts[index];PatchBoundsValidationFaces++;
                    if(directPatchValidation)
                    {
                        // The bounded finite union contains every vertex.
                        // Union separation already implies member separation;
                        // do not repeat the member AABB calculation.
                        NodeFaceContact.ValidateSeparatedTriangle(positions[f.A],positions[f.B],positions[f.C],ContinueThroughSevereDamage);
                        PatchDirectValidationFaces++;
                    }
                    else if(!NodeFaceContact.RejectDiscreteBounds(point,positions[f.A],positions[f.B],positions[f.C],radius,ContinueThroughSevereDamage))
                        return false;
                }
                patchValidated[id]=true;
            }
            return true;
        }

        private bool RejectFaceBounds(int index,Vector3 p,Vector3 a,Vector3 b,Vector3 c,float radius)
        {
            if(faceBoundsCache==null)return NodeFaceContact.RejectDiscreteBounds(p,a,b,c,radius,ContinueThroughSevereDamage);
            int id=faceBoundsIds[index];
            if(!faceBoundsValid[id])
            {faceBoundsCache[id]=new NodeFaceContact.DiscreteBounds(a,b,c);faceBoundsValid[id]=true;FaceBoundsBuilds++;}
            else FaceBoundsReuses++;
            return faceBoundsCache[id].Reject(p,a,b,c,radius,ContinueThroughSevereDamage);
        }
        private void InvalidateFaceBounds(int node)
        {
            if(nodes[node].Fixed)return;
            foreach(int id in vertexBoundsIds[node])if(faceBoundsValid[id])
            {faceBoundsValid[id]=false;FaceBoundsInvalidations++;}
            if(patchValid!=null)foreach(int id in vertexPatchBoundsIds[node])if(patchValid[id])
            {patchValid[id]=false;PatchBoundsInvalidations++;}
        }

        private bool ApplyFaceResponse(int faceIndex,NodeFaceContact.Closest g,float depth,bool allowRestitution)
        {
            var f=faceContacts[faceIndex];
            int i=f.Node,a=f.A,b=f.B,c=f.C;
            Vector3 n=g.Normal;
            Vector3 w=g.Weights;
            float wi=InverseMass(i),wa=InverseMass(a),wb=InverseMass(b),wc=InverseMass(c);
            double effective=wi+(double)wa*w.x*w.x+(double)wb*w.y*w.y+(double)wc*w.z*w.z;
            if(depth>0)
            {
                bool measured=trackEnergy&&TrackProjectionEnergy;
                double before=measured?FaceProjectionPotential(faceIndex):0;
                Vector3 correction=n*(float)(depth/effective);
                positions[i]+=correction*wi;
                positions[a]-=correction*(wa*w.x);
                positions[b]-=correction*(wb*w.y);
                positions[c]-=correction*(wc*w.z);
                if(measured) ContactProjectionEnergy+=FaceProjectionPotential(faceIndex)-before;
                FaceContactCorrectionDistance+=depth;
            }
            float vn=Vector3.Dot(velocities[i]-(velocities[a]*w.x+velocities[b]*w.y+velocities[c]*w.z),n);
            if(vn<0)
            {
                float e=allowRestitution&&-vn>=f.BounceThreshold?f.Restitution:0;
                Vector3 impulse=n*(float)(-(1.0+e)*vn/effective);
                FaceVertexImpulse(i,impulse);
                FaceVertexImpulse(a,-w.x*impulse);
                FaceVertexImpulse(b,-w.y*impulse);
                FaceVertexImpulse(c,-w.z*impulse);
                double loss=.5*vn*vn/effective*(1.0-e*e);
                FaceContactKineticLoss+=loss;
                FaceContactImpulseCount++;
                nodeFaceImpulseCounts[i]++;
                faceImpulseCounts[faceIndex]++;
                faceImpulseMagnitudes[faceIndex]+=impulse.magnitude;
                faceQueryImpulses[faceIndex]+=impulse;
                faceKineticLosses[faceIndex]+=loss;
            }
            if(trackEnergy&&(depth>0||vn<0))
            {energyContactSeen[i]=true;energyContactSeen[a]=true;energyContactSeen[b]=true;energyContactSeen[c]=true;}
            return vn<0;
        }

        private void ResolveContacts()
        {
            if(faceContacts.Length>0)
            {
                ResolveStaticSweep(!continuousFaceContact);touchKnown=false;
                int iterations=Math.Max(4,selfContact==null?0:selfContact.Iterations);
                for(int i=0;i<iterations;i++)
                {
                    if(selfContact!=null){ResolveSelfContactSweep(!continuousFaceContact&&i==0);touchKnown=false;}
                    bool faceChanged=ResolveFaceSweep(!continuousFaceContact&&i==0);
                    bool staticChanged=ResolveStaticSweep(false);if(staticChanged||!SkipUnchangedContactSweeps)touchKnown=false;
                    // After a complete pass with no projection or impulse, further
                    // passes see identical state. That holds for the restitution
                    // pass too: restitution only acts through an impulse.
                    // Keep the original iteration budget whenever contact is active.
                    if(SkipUnchangedContactSweeps&&!continuousFaceContact&&!continuousSelfContact&&selfContact==null&&
                        !faceChanged&&!staticChanged)
                    {
                        UnchangedContactSweepsSkipped+=iterations-i-1;
                        break;
                    }
                }
                return;
            }
            ResolveStaticSweep(true);
            bool combined = planes.Length + boxes.Length > 0;
            if (selfContact == null)
            {
                // Recheck multiple static obstacles after their mutual corrections.
                if (boxes.Length > 0 && planes.Length + boxes.Length > 1)
                    for (int i = 0; i < 3; i++) ResolveStaticSweep(false);
                return;
            }
            for (int i = 0; i < selfContact.Iterations; i++)
            {
                ResolveSelfContactSweep(!combined || i == 0);
                if (combined) ResolveStaticSweep(false);
            }
        }

        private MovingAxisTwist.Result EvaluateTwist(TwistJoint j) =>
            MovingAxisTwist.Evaluate(positions[j.A], positions[j.B], positions[j.C], positions[j.D],
                j.Spec.Stiffness, j.MinimumLength);

        public Vector3 Momentum()
        {
            double x = 0, y = 0, z = 0;
            for (int i = 0; i < nodes.Length; i++)
            {double m = nodes[i].Mass; var v = velocities[i]; x += m * v.x; y += m * v.y; z += m * v.z;}
            return new Vector3((float)x, (float)y, (float)z);
        }

        public Vector3 AngularMomentum(Vector3 origin)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < nodes.Length; i++)
                sum += Vector3.Cross(positions[i] - origin, nodes[i].Mass * velocities[i]);
            return sum;
        }

        public double BendingEnergy()
        {
            double sum = 0;
            for (int i = 0; i < bends.Length; i++)
            {
                if (!BendActive(i)) continue;
                var j = bends[i];
                Vector3 u = (positions[j.A] - positions[j.B]).normalized;
                Vector3 v = (positions[j.C] - positions[j.B]).normalized;
                sum += BendPotential(i, u, v);
            }
            return sum;
        }

        // Mechanical kinetic + elastic spring and bending energy only; excludes gravity potential
        // and heat, plastic work and energy released at fracture.
        private static double DotDouble(Vector3 a,Vector3 b)=>(double)a.x*b.x+(double)a.y*b.y+(double)a.z*b.z;
        private double NodeKineticEnergy(int i)=>.5*nodes[i].Mass*DotDouble(velocities[i],velocities[i]);
        private double AxialEnergy(int i,double length)
        {
            if(broken[i]) return 0;
            var b=beams[i];
            double extension=length-restLengths[i];
            if(b.TensionOnly) extension=Math.Max(0,extension);
            return .5*b.Stiffness*extension*extension;
        }

        // Evaluate the geometry with internal plastic state held fixed. Crush
        // Force/ElasticEnergy are cached until the end of the substep, so
        // using MechanicalEnergy here would miss projection work on crush links.
        // Fixed topology: union all elements incident on the four nodes of
        // each face response, including elements that may later break.
        // Sorted unique IDs, allocated at construction, no hot-path allocation.
        private int[][] BuildNodePotentialTerms()
        {
            var incident=new System.Collections.Generic.List<int>[nodes.Length];
            for(int i=0;i<nodes.Length;i++)incident[i]=new System.Collections.Generic.List<int>();
            for(int i=0;i<beams.Length;i++){incident[beams[i].A].Add(i);incident[beams[i].B].Add(i);}
            int crushStart=beams.Length,bendStart=crushStart+crush.Length,twistStart=bendStart+bends.Length;
            for(int i=0;i<crush.Length;i++)
            {incident[crushSpecs[i].A].Add(crushStart+i);incident[crushSpecs[i].B].Add(crushStart+i);}
            for(int i=0;i<bends.Length;i++)
            {var j=bends[i];incident[j.A].Add(bendStart+i);incident[j.B].Add(bendStart+i);incident[j.C].Add(bendStart+i);}
            for(int i=0;i<twists.Length;i++)
            {var j=twists[i];incident[j.A].Add(twistStart+i);incident[j.B].Add(twistStart+i);incident[j.C].Add(twistStart+i);incident[j.D].Add(twistStart+i);}
            var result=new int[nodes.Length][];
            for(int i=0;i<result.Length;i++)result[i]=incident[i].ToArray();
            return result;
        }
        private int[][] BuildFacePotentialTerms(int[][] incident)
        {
            var result=new int[faceContacts.Length][];
            var unique=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<result.Length;i++)
            {
                var f=faceContacts[i];unique.Clear();
                unique.UnionWith(incident[f.Node]);unique.UnionWith(incident[f.A]);
                unique.UnionWith(incident[f.B]);unique.UnionWith(incident[f.C]);
                var terms=new int[unique.Count];unique.CopyTo(terms);Array.Sort(terms);result[i]=terms;
            }
            return result;
        }
        private double FaceProjectionPotential(int faceIndex)
        {
            if(facePotentialTerms==null)return FrozenPotential();
            LocalFacePotentialEvaluations++;
            var terms=facePotentialTerms[faceIndex];LocalFacePotentialTerms+=terms.Length;
            return LocalPotential(terms,terms.Length);
        }
        private double StaticProjectionPotential(int node)
        {
            if(nodePotentialTerms==null)return FrozenPotential();
            var terms=nodePotentialTerms[node];LocalStaticPotentialEvaluations++;LocalStaticPotentialTerms+=terms.Length;
            return LocalPotential(terms,terms.Length);
        }
        // Sorted union into a reusable buffer: no quadratic pair cache,
        // shared beam/joint terms appear once even if both nodes move.
        private int MergePairPotentialTerms(int a,int b)
        {
            var x=nodePotentialTerms[a];var y=nodePotentialTerms[b];
            int i=0,j=0,count=0;
            while(i<x.Length||j<y.Length)
            {
                int id;
                if(j==y.Length||(i<x.Length&&x[i]<y[j]))id=x[i++];
                else if(i==x.Length||y[j]<x[i])id=y[j++];
                else{id=x[i++];j++;}
                pairPotentialScratch[count++]=id;
            }
            return count;
        }
        private double SelfProjectionPotential(int count)
        {
            if(nodePotentialTerms==null)return FrozenPotential();
            LocalSelfPotentialEvaluations++;LocalSelfPotentialTerms+=count;
            return LocalPotential(pairPotentialScratch,count);
        }
        private double LocalPotential(int[] terms,int count)
        {
            int crushStart=beams.Length,bendStart=crushStart+crush.Length,twistStart=bendStart+bends.Length;
            double sum=0,bend=0,twist=0;
            for(int k=0;k<count;k++)
            {
                int id=terms[k];
                if(id<crushStart)
                {
                    if(!broken[id])sum+=AxialEnergy(id,Vector3.Distance(positions[beams[id].A],positions[beams[id].B]));
                }
                else if(id<bendStart)
                {
                    int i=id-crushStart;var spec=crushSpecs[i];
                    double e=Vector3.Distance(positions[spec.A],positions[spec.B])-
                        (crushLengths[i]-crush[i].PermanentCompression);
                    sum+=.5*(e<0?spec.Elastic:spec.TensionStiffness)*e*e;
                }
                else if(id<twistStart)
                {
                    int i=id-bendStart;if(!BendActive(i))continue;var j=bends[i];
                    Vector3 u=(positions[j.A]-positions[j.B]).normalized,v=(positions[j.C]-positions[j.B]).normalized;
                    bend+=BendPotential(i,u,v);
                }
                else
                {
                    int i=id-twistStart;if(TwistActive(i))twist+=EvaluateTwist(twists[i]).Energy;
                }
            }
            return sum+bend+twist;
        }

        private double FrozenPotential()
        {
            FrozenPotentialEvaluations++;
            double sum=0;
            for(int i=0;i<beams.Length;i++)
                if(!broken[i]) sum+=AxialEnergy(i,Vector3.Distance(positions[beams[i].A],positions[beams[i].B]));
            for(int i=0;i<crush.Length;i++)
            {
                var spec=crushSpecs[i];
                double e=Vector3.Distance(positions[spec.A],positions[spec.B])-
                    (crushLengths[i]-crush[i].PermanentCompression);
                sum+=.5*(e<0?spec.Elastic:spec.TensionStiffness)*e*e;
            }
            return sum+BendingEnergy()+TwistEnergy();
        }

        public double MechanicalEnergy()
        {
            double sum = 0;
            for (int i = 0; i < nodes.Length; i++) sum += .5 * nodes[i].Mass * velocities[i].sqrMagnitude;
            for (int i = 0; i < beams.Length; i++)
            {
                if (broken[i]) continue;
                var b = beams[i];
                double extension = Vector3.Distance(positions[b.A], positions[b.B]) - restLengths[i];
                if (b.TensionOnly) extension = Math.Max(0,extension);
                sum += .5 * b.Stiffness * extension * extension;
            }
            for (int i=0;i<crush.Length;i++)
            {
                sum += crush[i].ElasticEnergy;
                double extension=CrushRetentionExtension(i);
                sum += .5 * crushSpecs[i].TensionStiffness * extension * extension;
            }
            return sum + BendingEnergy() + TwistEnergy();
        }

        public void ClampRunawayVelocities(float maxSpeed)
        {
            float maxSq = maxSpeed * maxSpeed;
            for (int i = 0; i < velocities.Length; i++)
            {
                var v = velocities[i];
                if (!Finite(v)) { velocities[i] = Vector3.zero; continue; }
                float sq = v.sqrMagnitude;
                if (sq > maxSq) velocities[i] = v * (maxSpeed / Mathf.Sqrt(sq));
            }
        }

        private static long PairKey(int a, int b) => ((long)Math.Min(a, b) << 32) | (uint)Math.Max(a, b);

        private static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
        private static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
    }
}
