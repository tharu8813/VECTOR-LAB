using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab.Game
{
    // Decides from the body around each window when its glass cracks and when
    // it falls out: how hard that part is knocked and how far the frame bends.
    public sealed class WindowGlass
    {
        public enum State { Whole, Cracked, Broken }
        // Speed change of the frame in one tick, m/s, and change of length between
        // corners. Hard braking and cornering reach .1 m/s and 1%, a 14 km/h
        // wall hit 2 m/s and 2%, a 40 km/h one 4 to 5 m/s and 5%.
        public const float CrackShock=4.5f,BreakShock=7.6f,SideShock=3.8f,AcrossShare=.85f,AwayShare=.75f,EdgeShare=.5f,CrackBend=.10f,BreakBend=.24f;
        // Windscreens are two panes glued together, side windows are toughened and burst sooner.
        private readonly bool[] sideways;
        private readonly float[] facing;
        // Corners of a small window can hang on nearly the same nodes, m.
        public const float Shortest=.45f;
        // The pattern shows for a moment before the pieces fall.
        public const int CrackTicks=8;
        // The glass material group of the source sedan, which also holds two mirrors.
        public const int Panel=3,Near=3;
        private readonly int[][] ids;
        private readonly Vector3[][] rest;
        private readonly int[] anchors;
        private readonly float[] lengths;
        private readonly State[] states;
        private readonly int[] crackedFor;
        private readonly float[] crackU,crackV;
        private readonly Vector3[] speeds;
        private readonly Vector3[] corner=new Vector3[4];
        public int Count=>ids.Length;
        // Changes whenever a window does.
        public int Revision { get; private set; }
        public State this[int pane]=>states[pane];
        public float CrackU(int pane)=>crackU[pane];
        public float CrackV(int pane)=>crackV[pane];
        public int Vertex(int pane,int c)=>ids[pane][c];
        public Vector3 Rest(int pane,int c)=>rest[pane][c];
        public float LastShock(int pane)=>shocks[pane];
        public float LastBend(int pane)=>bends[pane];
        private readonly float[] shocks,bends;
        // The sedan as it is drawn, with its body already fitted to the wheels.
        public WindowGlass(RefinedSedanAsset sedan,RefinedFrontChassis model):this(Quads(sedan),model){}
        public WindowGlass(CarModel car,RefinedFrontChassis model):this(Quads(car),model){}
        private static (int[][],Vector3[][]) Quads(CarModel car)
        {
            var ids=new int[car.Windows.Length][];var rest=new Vector3[ids.Length][];
            // The car keeps its own window meshes.
            for(int i=0;i<ids.Length;i++){ids[i]=new[]{-1,-1,-1,-1};rest[i]=car.Windows[i].Corners;}
            return (ids,rest);
        }
        private static (int[][],Vector3[][]) Quads(RefinedSedanAsset sedan)
        {
            var paneIds=new List<int[]>();var paneRest=new List<Vector3[]>();
            if(sedan!=null&&sedan.panels.Length>Panel)
            {
                var source=sedan.panels[Panel].indices;
                for(int i=0;i+5<source.Length;i+=6)
                {
                    var four=new List<int>();for(int k=0;k<6;k++)if(!four.Contains(source[i+k]))four.Add(source[i+k]);
                    if(four.Count!=4)continue;
                    // The source writes each window's corners in order around it.
                    four.Sort();var at=new Vector3[4];
                    for(int k=0;k<4;k++)at[k]=sedan.vertices[four[k]]+RefinedSedanBinding.AssetOffset;
                    if((at[2]-at[0]).magnitude<.3f)continue; // mirror
                    paneIds.Add(four.ToArray());paneRest.Add(at);
                }
            }
            return (paneIds.ToArray(),paneRest.ToArray());
        }
        private WindowGlass((int[][] Ids,Vector3[][] Places) quads,RefinedFrontChassis model)
        {
            ids=quads.Ids;rest=quads.Places;states=new State[Count];crackedFor=new int[Count];crackU=new float[Count];crackV=new float[Count];
            shocks=new float[Count];bends=new float[Count];
            anchors=new int[Count*4*Near];lengths=new float[Count*6];speeds=new Vector3[anchors.Length];
            sideways=new bool[Count];facing=new float[Count];
            for(int p=0;p<Count;p++)
            {
                float inner=9,outer=-9;foreach(var x in rest[p]){inner=Mathf.Min(inner,x.x);outer=Mathf.Max(outer,x.x);}sideways[p]=outer-inner<.5f;
                var face=Vector3.Cross(rest[p][1]-rest[p][0],rest[p][3]-rest[p][0]);float along=0;foreach(var x in rest[p])along+=x.z;
                facing[p]=Mathf.Sign(sideways[p]?face.x*(inner+outer):face.z*along);
                for(int c=0;c<4;c++)
                    for(int k=0;k<Near;k++)
                    {
                        int at=(p*4+c)*Near,best=-1;float distance=float.MaxValue;
                        for(int n=0;n<model.NodeCount;n++)
                        {
                            // Outer body only, like the painted skin.
                            if(n>=IntegratedPowertrainChassis.LeftSubframe&&n<106||Array.IndexOf(anchors,n,at,k)>=0)continue;
                            float d=(model.Node(n).Position-rest[p][c]).sqrMagnitude;
                            if(d<distance){distance=d;best=n;}
                        }
                        anchors[at+k]=best;
                    }
                for(int c=0;c<4;c++)corner[c]=Corner(p,c,model,null);
                Lengths(p,true);
            }
        }
        private Vector3 Corner(int pane,int c,RefinedFrontChassis model,NodeBeamSolver solver)
        {
            var sum=Vector3.zero;
            for(int k=0;k<Near;k++)
            {int n=anchors[(pane*4+c)*Near+k];sum+=solver==null?model.Node(n).Position:solver.LocalPosition(n);}
            return sum/Near;
        }
        private float Lengths(int pane,bool store)
        {
            float worst=0;int at=pane*6;
            for(int a=0;a<4;a++)for(int b=a+1;b<4;b++,at++)
            {
                float length=(corner[a]-corner[b]).magnitude;
                if(store)lengths[at]=length;else worst=Mathf.Max(worst,Mathf.Abs(length-lengths[at])/Mathf.Max(lengths[at],Shortest));
            }
            return worst;
        }
        public void Clear(NodeBeamSolver solver)
        {
            for(int p=0;p<Count;p++){states[p]=State.Whole;crackedFor[p]=0;shocks[p]=bends[p]=0;}
            Revision++;Follow(solver);
        }
        // Takes over the present motion without judging it.
        public void Follow(NodeBeamSolver solver){for(int i=0;i<anchors.Length;i++)speeds[i]=solver.Velocity(anchors[i]);}
        // Returns the windows that fell out in this tick as bits.
        public int Step(NodeBeamSolver solver)
        {
            int fell=0;
            for(int p=0;p<Count;p++)
            {
                float shock=0,hardest=0;int struck=0;var push=Vector3.zero;
                for(int c=0;c<4;c++)
                {
                    float here=0;
                    for(int k=0;k<Near;k++)
                    {
                        int at=(p*4+c)*Near+k;var now=solver.Velocity(anchors[at]);
                        var by=now-speeds[at];here+=by.magnitude;push+=by;speeds[at]=now;
                    }
                    shock+=here/(4*Near);if(here>hardest){hardest=here;struck=c;}
                }
                for(int c=0;c<4;c++)corner[c]=Corner(p,c,null,solver);
                // The door that is hit comes in at its window; the one across is only shaken.
                // So with the rear screen in a crash at the front.
                var outward=Vector3.Cross(corner[1]-corner[0],corner[3]-corner[0])*facing[p];float square=Vector3.Dot(push,outward);
                if(square>0)shock*=sideways[p]?AcrossShare:AwayShare;
                // A pane stands far more along its own plane than through it.
                if(sideways[p])shock*=EdgeShare+(1-EdgeShare)*Mathf.Abs(square)/Mathf.Max(push.magnitude*outward.magnitude,1e-6f);
                shocks[p]=shock;if(states[p]==State.Broken)continue;
                bends[p]=Lengths(p,false);
                if(states[p]==State.Whole)
                {
                    // Toughened side glass holds or falls to crumbs; only the laminated screens stay cracked.
                    if(sideways[p]?shock<SideShock&&bends[p]<BreakBend:shock<CrackShock&&bends[p]<CrackBend)continue;
                    states[p]=State.Cracked;crackedFor[p]=0;Revision++;
                    // Cracks start at the hardest hit corner.
                    crackU[p]=struck==1||struck==2?.76f:.24f;crackV[p]=struck>=2?.72f:.28f;
                }
                if(shock>=(sideways[p]?SideShock:BreakShock)||bends[p]>=BreakBend)crackedFor[p]=Math.Max(crackedFor[p],1);
                if(crackedFor[p]>0&&crackedFor[p]++>=CrackTicks){states[p]=State.Broken;Revision++;fell|=1<<p;}
            }
            return fell;
        }
        // Point of a window from its four corners, u along the bottom edge.
        public static Vector3 Point(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float u,float v)=>
            (a*(1-u)+b*u)*(1-v)+(d*(1-u)+c*u)*v;
        public Vector3 Point(int pane,float u,float v,NodeBeamSolver solver)
        {
            for(int c=0;c<4;c++)corner[c]=Corner(pane,c,null,solver)+solver.Origin;
            return Point(corner[0],corner[1],corner[2],corner[3],u,v);
        }
        public Vector3 Speed(int pane)
        {
            var sum=Vector3.zero;for(int k=0;k<4*Near;k++)sum+=speeds[pane*4*Near+k];return sum/(4*Near);
        }
    }
}
