using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Refine hood/fascia and optionally the three cabin skin patches, keeping all
    // original node IDs, skeleton, engine/transmission and mount topology.
    // Synthetic membrane springs, not material-calibrated shell elements.
    public sealed class RefinedFrontChassis
    {
        public const int Grid=5;
        [Flags]
        public enum SolverOptimizations
        {
            None=0, Bounds=1, LocalFaceEnergy=2, LocalStaticSelfEnergy=4,
            TravelCache=8, BoundsCache=16,
            All=Bounds|LocalFaceEnergy|LocalStaticSelfEnergy|TravelCache|BoundsCache
        }
        private readonly NodeBeamSolver.NodeSpec[] nodes;
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.BendSpec[] bends;
        private readonly NodeBeamSolver.CrushSpec[] crush;
        private readonly NodeFaceContact.Spec[] faces;
        private readonly int[,] grid=new int[5,Grid*Grid];
        private readonly int[][] triangles=new int[5][];
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public int CrushCount=>crush.Length;
        public int FaceCount=>faces.Length;
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.BendSpec Bend(int i)=>bends[i];
        public NodeBeamSolver.CrushSpec Crush(int i)=>crush[i];
        public int PanelNode(FrontPanelChassis.Panel p,int x,int y)=>grid[(int)p,y*Grid+x];
        public int TriangleIndex(FrontPanelChassis.Panel p,int i)=>triangles[(int)p][i];

        // Research parameter only: the validated baseline remains 1.
        public float FrontBendScale { get; }
        public bool MatchPanelElasticEnergy { get; }
        public bool RefineCabinSkin { get; }
        // Opt-in uniform redistribution for coupled wheel experiments.
        public float BodyMassScale { get; }
        public int PanelNode(MultiPanelChassis.Panel p,int x,int y)
        {
            if(!RefineCabinSkin)throw new InvalidOperationException("Cabin skin refinement is disabled.");
            if((int)p<0||(int)p>2||x<0||x>=Grid||y<0||y>=Grid)throw new ArgumentOutOfRangeException();
            return grid[2+(int)p,y*Grid+x];
        }
        public int TriangleIndex(MultiPanelChassis.Panel p,int i)
        {
            if(!RefineCabinSkin)throw new InvalidOperationException("Cabin skin refinement is disabled.");
            if((int)p<0||(int)p>2)throw new ArgumentOutOfRangeException(nameof(p));
            return triangles[2+(int)p][i];
        }
        // Opt-in driving supports. Under 1 g the original crash model (always
        // run without gravity) has three soft spots:
        // - front subframe nodes 88/89 are linked only by beams in the rail
        //   plane (y=0.35), so they have no first-order vertical stiffness and
        //   sag ~12 cm, oscillating, with the engine mounted on them;
        // - the four engine mounts are nearly horizontal, so the engine sags
        //   ~5 cm onto the underbody panel and rests on it;
        // - the four transmission mounts are nearly horizontal too, so the
        //   transmission sags 13-20 cm onto them.
        // Driving adds two diagonal braces per subframe node to the pillar nodes
        // above the front rail (subframe beam material) and four upper engine
        // mounts from the engine's top corners to the pillar nodes at y=1.25,
        // front and rear symmetric (engine mount material), and four upper
        // transmission mounts likewise (transmission mount material). Appended after all
        // existing beams; crash research models keep the original topology.
        public bool DrivingSupports { get; }
        public const int DrivingSupportCount=12;
        private static readonly int[,] drivingSupportBeams=
            {{88,32},{88,41},{89,33},{89,42},{92,30},{93,31},{96,41},{97,42},
             {100,16},{101,17},{104,30},{105,31}};
        public bool YieldingStructure { get; }
        // The engine casings, subframe and mounts were purely elastic up to
        // fracture and gave up to 40% of a crash back as rebound. The yield
        // strains sit above the peaks of hard driving and jumps (.17% in the
        // casings, 1.6% elsewhere), so only crashes bend them. Tuned to the
        // rebound of real cars, not to measured material data.
        public const float CasingStiffness=1e6f,CasingYield=.03f,StructureYield=.13f,StructurePlasticRate=1000,StructureMaxPlasticStrain=.2f;
        // Sheet metal keeps a fold and does not flap. The elastic skin and weakly
        // damped frame kept swinging for seconds after a crash, like jelly.
        // Folds past these angles (radians) stay; bending stiffness is in
        // N*m/rad, damping relative to critical. Tuned by eye and settling time.
        public const float SkinBend=1000,SkinFold=.06f,FrameBendScale=20,FrameFold=.05f,FoldDamping=.4f,BeamDamping=.4f,MountDampingScale=8;
        // Highest damping rate per second a node may get: what 110 of the
        // session's 112 substeps per tick can integrate. More would cost
        // extra substeps for the whole car (1.8 to 6.5 ms per tick, measured).
        public const float DampingRateLimit=3300;
        // Rate per second at which a damaged car's rattling dies away, once
        // the obstacle pushes less than the impulse per tick (about 1 g).
        public const float SettleRate=20,SettleImpulse=100;
        // With SteadyBody: always, and the less the harder something pushes, so that a blow still bends what it hits.
        public const float SteadyRate=80,SteadyImpulse=130,Unloading=.6f;
        // Crush rails of the driven car against those of the test chassis. A wall
        // at 30 km/h dents the front by about 2 cm, at 50 by 10, at 65 by 17 and at 100 by 34:
        // less than real cars show, chosen by feel. A slow knock leaves hardly a mark.
        // Their stiffness keeps the stronger rails from storing the hit like springs.
        public const float RailStrength=18,RailHardening=25,RailStiffness=22,SheetStrength=16,FoldStrength=1.35f,CabinYield=.09f;
        public RefinedFrontChassis(float frontBendScale=1f,bool matchPanelElasticEnergy=false,bool refineCabinSkin=false,float bodyMassScale=1f,bool drivingSupports=false,bool yieldingStructure=false)
        {
            YieldingStructure=yieldingStructure;
            DrivingSupports=drivingSupports;
            if(float.IsNaN(frontBendScale)||float.IsInfinity(frontBendScale)||frontBendScale<.25f||frontBendScale>4f)
                throw new ArgumentOutOfRangeException(nameof(frontBendScale));
            if(float.IsNaN(bodyMassScale)||float.IsInfinity(bodyMassScale)||bodyMassScale<.8f||bodyMassScale>1f)
                throw new ArgumentOutOfRangeException(nameof(bodyMassScale));
            BodyMassScale=bodyMassScale;
            FrontBendScale=frontBendScale;
            MatchPanelElasticEnergy=matchPanelElasticEnergy;
            RefineCabinSkin=refineCabinSkin;
            var original=new IntegratedPowertrainChassis();
            var body=new FrontPanelChassis();
            var ns=new List<NodeBeamSolver.NodeSpec>();
            var bs=new List<NodeBeamSolver.BeamSpec>();
            var js=new List<NodeBeamSolver.BendSpec>();
            var fs=new List<NodeFaceContact.Spec>();
            for(int i=0;i<original.NodeCount;i++)
            {
                var n=original.Node(i);
                ns.Add(new NodeBeamSolver.NodeSpec(n.Position,n.Mass,n.Fixed,
                    i>=43&&i<88?FrontPanelChassis.ContactRadius:n.Radius));
            }
            var oldToNew=new int[original.BeamCount];
            for(int i=0;i<original.BeamCount;i++)
            {
                bool replace=(i>=305&&i<325)||(i>=341&&i<361);
                if(RefineCabinSkin&&((i>=173&&i<193)||(i>=217&&i<237)||(i>=261&&i<281)))replace=true;
                oldToNew[i]=replace?-1:bs.Count;
                if(!replace)bs.Add(original.Beam(i));
            }
            for(int i=0;i<(RefineCabinSkin?15:33);i++)
            {
                var j=body.Bend(i);
                js.Add(new NodeBeamSolver.BendSpec(oldToNew[j.LeftBeam],oldToNew[j.RightBeam],j.Stiffness));
            }
            crush=new NodeBeamSolver.CrushSpec[original.CrushCount];
            for(int i=0;i<crush.Length;i++)
            {
                var q=original.Crush(i);
                crush[i]=yieldingStructure?new NodeBeamSolver.CrushSpec(q.A,q.B,q.Elastic*RailStiffness,q.Yield*RailStrength,q.Hardening*RailHardening,
                    q.DenseStart,q.DenseHardening*RailStrength,q.Stroke,q.TensionStiffness):q;
            }
            // Retain all coarse exterior nodes and their original mounts.
            // New nodes only fill in the intervening grid points.
            for(int k=0;k<(RefineCabinSkin?5:2);k++)
            {
                int start=k<2?FrontPanelChassis.Start((FrontPanelChassis.Panel)k):MultiPanelChassis.Start((MultiPanelChassis.Panel)(k-2));
                Vector3 outward=k<2?FrontPanelChassis.Outward((FrontPanelChassis.Panel)k):MultiPanelChassis.Outward((MultiPanelChassis.Panel)(k-2));
                float total=0;for(int i=0;i<9;i++)total+=original.Node(start+i).Mass;
                float mass=total/(Grid*Grid);
                for(int y=0;y<Grid;y++)
                for(int x=0;x<Grid;x++)
                {
                    int id;
                    if(x%2==0&&y%2==0)
                    {
                        id=start+(y/2)*3+x/2;
                        var n=ns[id];ns[id]=new NodeBeamSolver.NodeSpec(n.Position,mass,false,n.Radius);
                    }
                    else
                    {
                        int cx=Math.Min(x/2,1),cy=Math.Min(y/2,1);
                        float u=x*.5f-cx,v=y*.5f-cy;
                        Vector3 a=original.Node(start+cy*3+cx).Position,b=original.Node(start+cy*3+cx+1).Position;
                        Vector3 c=original.Node(start+(cy+1)*3+cx).Position,d=original.Node(start+(cy+1)*3+cx+1).Position;
                        Vector3 position=a*((1-u)*(1-v))+b*(u*(1-v))+c*((1-u)*v)+d*(u*v);
                        id=ns.Count;ns.Add(new NodeBeamSolver.NodeSpec(position,mass,false,FrontPanelChassis.ContactRadius));
                    }
                    grid[k,y*Grid+x]=id;
                }
                int Id(int x,int y)=>grid[k,y*Grid+x];
                var panelIds=new int[Grid*Grid];
                for(int i=0;i<panelIds.Length;i++)panelIds[i]=grid[k,i];
                var links=new Dictionary<(int,int),int>();
                int Link(int a,int b)
                {
                    var key=(Math.Min(a,b),Math.Max(a,b));
                    if(links.TryGetValue(key,out int index))return index;
                    index=bs.Count;links.Add(key,index);
                    // In-plane 2D spring stiffness unchanged at half spacing;
                    // damping scaled with spacing. Not a convergence proof.
                    // 3x3 -> 5x5: axis link sum(length^2) is 5/6 of
                    // coarse, diagonal sum is unchanged. Only correct axis links.
                    bool axial=false;
                    if(MatchPanelElasticEnergy&&k<2)
                    {
                        int ia=Array.IndexOf(panelIds,a),ib=Array.IndexOf(panelIds,b);
                        axial=ia%Grid==ib%Grid||ia/Grid==ib/Grid;
                    }
                    bs.Add(new NodeBeamSolver.BeamSpec(a,b,MatchPanelElasticEnergy&&k<2&&axial?96000:80000,30,.012f,.4f,15,.18f));
                    return index;
                }
                var ts=new List<int>();
                for(int y=0;y<Grid;y++)
                for(int x=0;x<Grid;x++)
                {
                    int a=Id(x,y);
                    if(x<Grid-1)Link(a,Id(x+1,y));
                    if(y<Grid-1)Link(a,Id(x,y+1));
                    if(x<Grid-1&&y<Grid-1)
                    {
                        int b=Id(x+1,y),c=Id(x,y+1),d=Id(x+1,y+1);
                        Link(a,d);Link(b,c);
                        // Preserve front winding; cabin winding is chosen from
                        // its actual rest geometry and outward direction.
                        bool forward=k==0||(k>=2&&Vector3.Dot(Vector3.Cross(ns[c].Position-ns[a].Position,ns[d].Position-ns[a].Position),outward)>0);
                        if(forward){ts.Add(a);ts.Add(c);ts.Add(d);ts.Add(a);ts.Add(d);ts.Add(b);}
                        else{ts.Add(a);ts.Add(d);ts.Add(c);ts.Add(a);ts.Add(b);ts.Add(d);}
                    }
                    if(x>0&&x<Grid-1)js.Add(new NodeBeamSolver.BendSpec(Link(Id(x-1,y),a),Link(a,Id(x+1,y)),40*(k<2?FrontBendScale*(MatchPanelElasticEnergy?.8f:1f):1f)));
                    if(y>0&&y<Grid-1)js.Add(new NodeBeamSolver.BendSpec(Link(Id(x,y-1),a),Link(a,Id(x,y+1)),40*(k<2?FrontBendScale*(MatchPanelElasticEnergy?.8f:1f):1f)));
                }
                triangles[k]=ts.ToArray();
            }
            var coarse=original.CreateSolver(engineHood:true,engineUnderbody:true,engineFascia:true);
            for(int i=0;i<coarse.FaceContactCount;i++)
            {
                var f=coarse.FaceContactSpec(i);
                if(f.Node>=IntegratedPowertrainChassis.EngineStart&&f.Node<IntegratedPowertrainChassis.TransmissionStart&&
                    (f.Patch==1||f.Patch==3))continue;
                fs.Add(f);
            }
            foreach(var p in new[]{FrontPanelChassis.Panel.Hood,FrontPanelChassis.Panel.Bumper})
            {
                int start=FrontPanelChassis.Start(p),k=(int)p;
                // Copy original skin-to-skeleton support triangles to newly
                // inserted skin nodes; existing coarse contacts are retained.
                for(int y=0;y<Grid;y++)
                for(int x=0;x<Grid;x++)
                {
                    if(x%2==0&&y%2==0)continue;
                    for(int i=0;i<coarse.FaceContactCount;i++)
                    {
                        var f=coarse.FaceContactSpec(i);
                        if(f.Node==start)fs.Add(new NodeFaceContact.Spec(PanelNode(p,x,y),f.A,f.B,f.C,
                            f.Restitution,f.BounceThreshold,f.Patch));
                    }
                }
                for(int i=IntegratedPowertrainChassis.EngineStart;i<IntegratedPowertrainChassis.TransmissionStart;i++)
                for(int j=0;j<triangles[k].Length;j+=3)
                    fs.Add(new NodeFaceContact.Spec(i,triangles[k][j],triangles[k][j+1],triangles[k][j+2],patch:k==0?1:3));
            }
            if(RefineCabinSkin)
                foreach(var p in new[]{MultiPanelChassis.Panel.Roof,MultiPanelChassis.Panel.Left,MultiPanelChassis.Panel.Right})
                {
                    int start=MultiPanelChassis.Start(p);
                    for(int y=0;y<Grid;y++)for(int x=0;x<Grid;x++)
                    {
                        if(x%2==0&&y%2==0)continue;
                        for(int i=0;i<coarse.FaceContactCount;i++)
                        {
                            var f=coarse.FaceContactSpec(i);
                            if(f.Node==start)fs.Add(new NodeFaceContact.Spec(PanelNode(p,x,y),f.A,f.B,f.C,
                                f.Restitution,f.BounceThreshold,f.Patch));
                        }
                    }
                }
            // Apply only after all skin donor transfers. Preserve geometry,
            // mass fractions and COM, and keep the default crash model exact.
            if(BodyMassScale!=1f)
                for(int i=0;i<ns.Count;i++)
                {
                    var n=ns[i];
                    ns[i]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass*BodyMassScale,n.Fixed,n.Radius);
                }
            int baseBeams=RefineCabinSkin?714:558;
            if(DrivingSupports)
            {
                if(bs.Count!=baseBeams)throw new InvalidOperationException("Unexpected refined front topology.");
                int Find(int a,int b)
                {
                    int index=bs.FindIndex(x=>(x.A==a&&x.B==b)||(x.A==b&&x.B==a));
                    if(index<0)throw new InvalidOperationException("Missing driving support template beam");
                    return index;
                }
                var subframe=bs[Find(88,28)];var mount=bs[Find(90,28)];var gearbox=bs[Find(98,14)];
                for(int i=0;i<DrivingSupportCount;i++)
                {
                    int lower=drivingSupportBeams[i,0],upper=drivingSupportBeams[i,1];
                    var lp=ns[lower].Position;var up=ns[upper].Position;
                    if(ns[lower].Fixed||ns[upper].Fixed||up.y<lp.y+.4f||Math.Abs(up.x)<Math.Abs(lp.x)||Math.Sign(up.x)!=Math.Sign(lp.x))
                        throw new InvalidOperationException("Unexpected driving support geometry");
                    var t=i<4?subframe:i<8?mount:gearbox;
                    bs.Add(new NodeBeamSolver.BeamSpec(lower,upper,t.Stiffness,t.Damping,t.YieldStrain,t.BreakStrain,
                        t.PlasticRate,t.MaxPlasticStrain,t.TensionOnly));
                }
            }
            if(yieldingStructure)
            {
                // Sheets and what holds them: bumper beam, edges and inner panels that the plain grid does not have.
                for(int i=0;i<bs.Count;i++)
                {
                    var b=bs[i];if(b.TensionOnly||b.Stiffness<79000||b.Stiffness>121000)continue;
                    bs[i]=new NodeBeamSolver.BeamSpec(b.A,b.B,b.Stiffness,b.Damping,b.YieldStrain*(b.PlasticRate>0?SheetStrength:1),b.BreakStrain,b.PlasticRate,b.MaxPlasticStrain);
                }
                var added=new float[bs.Count];var own=new float[ns.Count];var extra=new float[ns.Count];
                for(int i=0;i<bs.Count;i++)
                {
                    var b=bs[i];own[b.A]+=b.Damping;own[b.B]+=b.Damping;
                    if(b.TensionOnly)continue;
                    float ma=ns[b.A].Mass,mb=ns[b.B].Mass;
                    float damping=Math.Max(b.Damping,2*BeamDamping*(float)Math.Sqrt(b.Stiffness*ma*mb/(ma+mb)));
                    bool Powertrain(int n)=>n>=IntegratedPowertrainChassis.EngineStart&&n<IntegratedPowertrainChassis.EngineStart+16;
                    if(Powertrain(b.A)!=Powertrain(b.B))damping*=MountDampingScale;
                    added[i]=damping-b.Damping;extra[b.A]+=added[i];extra[b.B]+=added[i];
                }
                // Share of the wish each node can take.
                float Share(int n)=>extra[n]<=0?1:Mathf.Clamp((.5f*DampingRateLimit*ns[n].Mass-own[n])/extra[n],0,1);
                for(int i=0;i<bs.Count;i++)
                {
                    var b=bs[i];
                    if(b.TensionOnly)continue;
                    float damping=b.Damping+added[i]*Math.Min(Share(b.A),Share(b.B));
                    if(b.PlasticRate>0)bs[i]=new NodeBeamSolver.BeamSpec(b.A,b.B,b.Stiffness,damping,b.YieldStrain,b.BreakStrain,StructurePlasticRate,b.MaxPlasticStrain);
                    else bs[i]=new NodeBeamSolver.BeamSpec(b.A,b.B,b.Stiffness,damping,b.Stiffness<CasingStiffness?StructureYield:b.A<35&&b.B<35?CabinYield:CasingYield,
                        b.BreakStrain,StructurePlasticRate,StructureMaxPlasticStrain);
                }
            }
            if(yieldingStructure)
                for(int i=0;i<js.Count;i++)
                {
                    var j=js[i];var l=bs[j.LeftBeam];var r=bs[j.RightBeam];
                    int middle=l.A==r.A||l.A==r.B?l.A:l.B,a=l.A==middle?l.B:l.A,c=r.A==middle?r.B:r.A;
                    bool skin=j.Stiffness<100;float k=skin?SkinBend*FoldStrength:j.Stiffness*FrameBendScale;
                    double la=(ns[a].Position-ns[middle].Position).magnitude,lc=(ns[c].Position-ns[middle].Position).magnitude;
                    // Inertia of the fold: both ends against the middle.
                    double inverse=1/(ns[a].Mass*la*la)+1/(ns[c].Mass*lc*lc)+(1/la+1/lc)*(1/la+1/lc)/ns[middle].Mass;
                    js[i]=new NodeBeamSolver.BendSpec(j.LeftBeam,j.RightBeam,k,skin?SkinFold:FrameFold,StructurePlasticRate,
                        (float)(2*FoldDamping*Math.Sqrt(k/inverse)));
                }
            nodes=ns.ToArray();beams=bs.ToArray();bends=js.ToArray();faces=fs.ToArray();
            if(NodeCount!=(RefineCabinSkin?186:138)||BeamCount!=baseBeams+(DrivingSupports?DrivingSupportCount:0)||
                BendCount!=(RefineCabinSkin?165:93)||FaceCount!=(RefineCabinSkin?1260:876))
                throw new InvalidOperationException("Unexpected refined front topology.");
        }
        // Named research presets select algorithms only, never timestep,
        // material properties or contact tolerances. Explicit opt-in: the
        // legacy CreateSolver signature and its defaults remain unchanged.
        public enum SolverPreset
        {
            Reference,
            OptimizedSerial,
            FastResearch,
            FastResearchStaticBox,
            FastResearchStaticBounds,
            FastResearchBendReuse
        }

        public NodeBeamSolver CreateSolverForPreset(SolverPreset preset,bool frontalWall=false,
            int sideObstacle=0,bool roofStriker=false,bool strikerContact=true)
        {
            switch(preset)
            {
                case SolverPreset.Reference:
                    return CreateSolver(frontalWall:frontalWall,sideObstacle:sideObstacle,
                        roofStriker:roofStriker,strikerContact:strikerContact);
                case SolverPreset.OptimizedSerial:
                    return CreateSolver(frontalWall:frontalWall,optimized:true,sideObstacle:sideObstacle,
                        roofStriker:roofStriker,strikerContact:strikerContact);
                case SolverPreset.FastResearch:
                    return CreateSolver(frontalWall:frontalWall,optimized:true,sideObstacle:sideObstacle,
                        roofStriker:roofStriker,strikerContact:strikerContact,
                        cachePatchBounds:true,groupFaceTravel:true);
                case SolverPreset.FastResearchStaticBox:
                case SolverPreset.FastResearchStaticBounds:
                case SolverPreset.FastResearchBendReuse:
                    var solver=CreateSolver(frontalWall:frontalWall,optimized:true,sideObstacle:sideObstacle,
                        roofStriker:roofStriker,strikerContact:strikerContact,
                        cachePatchBounds:true,groupFaceTravel:true);
                    solver.RejectSeparatedStaticBoxes=true;
                    solver.RejectSeparatedStaticPlanes=preset!=SolverPreset.FastResearchStaticBox;
                    solver.ReuseBendGeometry=preset==SolverPreset.FastResearchBendReuse;
                    return solver;
                default: throw new ArgumentOutOfRangeException(nameof(preset));
            }
        }

        public NodeBeamSolver CreateSolver(bool frontalWall=false,bool optimized=false,int sideObstacle=0,bool roofStriker=false,bool strikerContact=true,SolverOptimizations? optimizationOverride=null,int axialGeometryWorkers=1,bool cachePatchBounds=false,bool groupFaceTravel=false,bool directPatchValidation=false,StaticBoxContact[] drivingBoxes=null,bool drivingGround=false,float drivingRollDegrees=0,float drivingLift=0,float drivingPitchDegrees=0,bool roadPose=false,bool constrainDrivingBoxes=false)
        {
            if(sideObstacle< -1||sideObstacle>1||(frontalWall&&sideObstacle!=0)||(roofStriker&&(frontalWall||sideObstacle!=0)))
                throw new ArgumentException("Choose one obstacle mode.");
            StaticPlaneContact[] planes=null;
            if(frontalWall)
            {
                float leading=float.NegativeInfinity;
                foreach(var n in nodes)leading=Mathf.Max(leading,n.Position.z+n.Radius);
                planes=new[]{new StaticPlaneContact(Vector3.back,-(leading+.15f),0)};
            }
            if(drivingBoxes!=null&&(frontalWall||sideObstacle!=0||roofStriker))throw new ArgumentException("Choose one obstacle mode.");
            if(drivingGround&&(frontalWall||sideObstacle!=0||roofStriker))throw new ArgumentException("Driving ground is not a research impact mode.");
            if(drivingGround)planes=new[]{new StaticPlaneContact(Vector3.up,0,.05f,.5f,staticFriction:.55f,kineticFriction:.4f)};
            if(constrainDrivingBoxes&&(drivingBoxes==null||!(drivingGround||roadPose)))throw new ArgumentException("Box constraint requires a driving pose with boxes");
            StaticBoxContact[] boxes=drivingBoxes;
            if(sideObstacle!=0)
            {
                float leading=float.NegativeInfinity;
                foreach(var n in nodes)leading=Mathf.Max(leading,sideObstacle*n.Position.x+n.Radius);
                float near=leading+.15f,far=near+.5f;
                boxes=new[]{new StaticBoxContact(new Vector3(sideObstacle<0?-far:near,.2f,-.22f),
                    new Vector3(sideObstacle<0?-near:far,1.4f,.22f))};
            }
            var options=optimizationOverride??(optimized?SolverOptimizations.All:SolverOptimizations.None);
            bool Has(SolverOptimizations flag)=>(options&flag)!=0;
            if((options&~SolverOptimizations.All)!=0||(Has(SolverOptimizations.BoundsCache)&&!Has(SolverOptimizations.Bounds)))
                throw new ArgumentException("Invalid solver optimization combination.");
            if(float.IsNaN(drivingRollDegrees)||float.IsInfinity(drivingRollDegrees)||Math.Abs(drivingRollDegrees)>180||
                float.IsNaN(drivingLift)||float.IsInfinity(drivingLift)||drivingLift<(roadPose?-2:0)||drivingLift>10||
                float.IsNaN(drivingPitchDegrees)||float.IsInfinity(drivingPitchDegrees)||Math.Abs(drivingPitchDegrees)>30||
                (roadPose&&(drivingGround||frontalWall||sideObstacle!=0||roofStriker))||
                (!roadPose&&drivingPitchDegrees!=0)||(!drivingGround&&!roadPose&&(drivingRollDegrees!=0||drivingLift!=0)))
                throw new ArgumentException("Invalid driving initial pose");
            var pose=nodes;
            if(drivingRollDegrees!=0||drivingLift!=0||drivingPitchDegrees!=0)
            {
                var rotation=Quaternion.AngleAxis(drivingRollDegrees,Vector3.forward);
                if(drivingPitchDegrees!=0)rotation=Quaternion.AngleAxis(drivingPitchDegrees,Vector3.right)*rotation;
                pose=new NodeBeamSolver.NodeSpec[NodeCount];
                for(int i=0;i<NodeCount;i++)
                {
                    var n=nodes[i];
                    pose[i]=new NodeBeamSolver.NodeSpec(rotation*n.Position+Vector3.up*drivingLift,n.Mass,n.Fixed,n.Radius);
                }
            }
            var contacts=faces;
            if(roofStriker)
            {
                pose=new NodeBeamSolver.NodeSpec[NodeCount+1];Array.Copy(nodes,pose,NodeCount);
                pose[NodeCount]=new NodeBeamSolver.NodeSpec(nodes[MultiPanelChassis.Start(MultiPanelChassis.Panel.Roof)+4].Position+
                    new Vector3(.07f,.29f,.04f),PanelCoupon.StrikerMass,false,PanelCoupon.StrikerRadius);
                if(strikerContact)
                {
                    int[] surface;
                    if(RefineCabinSkin)surface=triangles[2];
                    else
                    {
                        var cabin=new MultiPanelChassis();surface=new int[24];
                        for(int i=0;i<24;i++)surface[i]=cabin.TriangleIndex(MultiPanelChassis.Panel.Roof,i);
                    }
                    contacts=new NodeFaceContact.Spec[faces.Length+surface.Length/3];
                    Array.Copy(faces,contacts,faces.Length);
                    for(int i=0;i<surface.Length;i+=3)
                        contacts[faces.Length+i/3]=new NodeFaceContact.Spec(NodeCount,surface[i],surface[i+1],surface[i+2],patch:0);
                }
            }
            return new NodeBeamSolver(pose,beams,bendSpecs:bends,compressionSpecs:crush,
                trackEnergy:true,surfaceContacts:contacts,contactPlanes:planes,contactBoxes:boxes,
                // The coupon constraint supports exactly one static contact. Driving
                // poses use the box-only variant next to the road plane.
                constrainRestingContact:!drivingGround&&!roadPose&&(frontalWall||sideObstacle!=0||(drivingBoxes!=null&&drivingBoxes.Length>0)),
                rejectDiscreteFaceBounds:Has(SolverOptimizations.Bounds),localFaceProjectionEnergy:Has(SolverOptimizations.LocalFaceEnergy),
                localStaticSelfProjectionEnergy:Has(SolverOptimizations.LocalStaticSelfEnergy),cacheFaceTravel:Has(SolverOptimizations.TravelCache),cacheFaceBounds:Has(SolverOptimizations.BoundsCache),
                axialGeometryWorkers:axialGeometryWorkers,cachePatchBounds:cachePatchBounds,groupFaceTravel:groupFaceTravel,directPatchValidation:directPatchValidation,
                constrainBoxRestingContact:constrainDrivingBoxes);
        }
    }
}
