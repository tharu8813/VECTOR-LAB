using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // First density increment: refine only hood and fascia, keeping all
    // original node IDs, skeleton, engine/transmission and mount topology.
    // Synthetic membrane springs, not material-calibrated shell elements.
    public sealed class RefinedFrontChassis
    {
        public const int Grid=5;
        private readonly NodeBeamSolver.NodeSpec[] nodes;
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.BendSpec[] bends;
        private readonly NodeBeamSolver.CrushSpec[] crush;
        private readonly NodeFaceContact.Spec[] faces;
        private readonly int[,] grid=new int[2,Grid*Grid];
        private readonly int[][] triangles=new int[2][];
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
        public RefinedFrontChassis(float frontBendScale=1f,bool matchPanelElasticEnergy=false)
        {
            if(float.IsNaN(frontBendScale)||float.IsInfinity(frontBendScale)||frontBendScale<.25f||frontBendScale>4f)
                throw new ArgumentOutOfRangeException(nameof(frontBendScale));
            FrontBendScale=frontBendScale;
            MatchPanelElasticEnergy=matchPanelElasticEnergy;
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
                oldToNew[i]=replace?-1:bs.Count;
                if(!replace)bs.Add(original.Beam(i));
            }
            for(int i=0;i<33;i++)
            {
                var j=body.Bend(i);
                js.Add(new NodeBeamSolver.BendSpec(oldToNew[j.LeftBeam],oldToNew[j.RightBeam],j.Stiffness));
            }
            crush=new NodeBeamSolver.CrushSpec[original.CrushCount];
            for(int i=0;i<crush.Length;i++)crush[i]=original.Crush(i);
            // Retain all coarse exterior nodes and their original mounts.
            // New nodes only fill in the intervening grid points.
            foreach(var p in new[]{FrontPanelChassis.Panel.Hood,FrontPanelChassis.Panel.Bumper})
            {
                int k=(int)p,start=FrontPanelChassis.Start(p);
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
                    if(MatchPanelElasticEnergy)
                    {
                        int ia=Array.IndexOf(panelIds,a),ib=Array.IndexOf(panelIds,b);
                        axial=ia%Grid==ib%Grid||ia/Grid==ib/Grid;
                    }
                    bs.Add(new NodeBeamSolver.BeamSpec(a,b,MatchPanelElasticEnergy&&axial?96000:80000,30,.012f,.4f,15,.18f));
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
                        if(p==FrontPanelChassis.Panel.Hood){ts.Add(a);ts.Add(c);ts.Add(d);ts.Add(a);ts.Add(d);ts.Add(b);}
                        else{ts.Add(a);ts.Add(d);ts.Add(c);ts.Add(a);ts.Add(b);ts.Add(d);}
                    }
                    if(x>0&&x<Grid-1)js.Add(new NodeBeamSolver.BendSpec(Link(Id(x-1,y),a),Link(a,Id(x+1,y)),40*FrontBendScale*(MatchPanelElasticEnergy?.8f:1f)));
                    if(y>0&&y<Grid-1)js.Add(new NodeBeamSolver.BendSpec(Link(Id(x,y-1),a),Link(a,Id(x,y+1)),40*FrontBendScale*(MatchPanelElasticEnergy?.8f:1f)));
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
            nodes=ns.ToArray();beams=bs.ToArray();bends=js.ToArray();faces=fs.ToArray();
            if(NodeCount!=138||BeamCount!=558||BendCount!=93||FaceCount!=876)
                throw new InvalidOperationException("Unexpected refined front topology.");
        }
        public NodeBeamSolver CreateSolver(bool frontalWall=false,bool optimized=false)
        {
            StaticPlaneContact[] planes=null;
            if(frontalWall)
            {
                float leading=float.NegativeInfinity;
                foreach(var n in nodes)leading=Mathf.Max(leading,n.Position.z+n.Radius);
                planes=new[]{new StaticPlaneContact(Vector3.back,-(leading+.15f),0)};
            }
            return new NodeBeamSolver(nodes,beams,bendSpecs:bends,compressionSpecs:crush,
                trackEnergy:true,surfaceContacts:faces,contactPlanes:planes,constrainRestingContact:frontalWall,
                rejectDiscreteFaceBounds:optimized,localFaceProjectionEnergy:optimized,
                localStaticSelfProjectionEnergy:optimized,cacheFaceTravel:optimized,cacheFaceBounds:optimized);
        }
    }
}
