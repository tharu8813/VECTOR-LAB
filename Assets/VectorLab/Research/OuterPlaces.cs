using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What people have built out there, and the trees.
    public static partial class SpatialCityScenery
    {
        private static void OuterPlaces(){outerTrees.Clear();outerRows.Clear();LayVillages();AirportThings();OuterTrees();OuterFoil();}
        private static void OuterDraw(OuterBuild on)
        {
            DrawVillages(on);DrawAirport(on);
            // The bare bank round the reservoir.
            {
                const int cuts=96;Vector3 B(int k,double r){double a=k*2*Math.PI/cuts,x=OuterLand.PondX+r*Math.Cos(a),z=OuterLand.PondZ+r*Math.Sin(a);return new Vector3((float)x,(float)OuterLand.Rise(x,z)+.05f,(float)z);}
                for(int k=0;k<cuts;k++)for(double r=OuterLand.PondR-4;r<OuterLand.PondR+7;r+=2.75){var p=B(k,r);on.On(Part.Soil,See.Wide,p.x,p.z).Quad(p,B(k+1,r),B(k+1,r+2.75),B(k,r+2.75),Vector3.up);}
            }
            foreach(var l in outerLamps)
            {
                var b=on.On(Part.Metal,See.Near,l.Foot.x,l.Foot.z);var head=l.Foot+Vector3.up*l.Tall+l.Way*l.Reach;b.Rod(l.Foot-Vector3.up*.4f,l.Foot+Vector3.up*(l.Tall-.2f),.1f,.06f,6,false);b.Rod(l.Foot+Vector3.up*(l.Tall-.3f),head+Vector3.up*.06f,.05f,.04f,5,false);
                b.Box(head.x-.3f,head.x+.3f,head.y,head.y+.09f,head.z-.3f,head.z+.3f,true);on.On(Part.Lamp,See.Near,l.Foot.x,l.Foot.z).Box(head.x-.26f,head.x+.26f,head.y-.02f,head.y,head.z-.26f,head.z+.26f,true);
            }
            foreach(var t in outerTrees)
            {
                // Trees as they look from some way off; the wood of the trunk close by.
                var leaves=on.On(Part.Leaves,See.Middle,t.Foot.x,t.Foot.z);leaves.Append(TreeShape.Of(t.Kind,t.Shape,2).Leaves,t.Foot,t.Turn,t.Wide,t.High);on.On(Part.Bark,See.Near,t.Foot.x,t.Foot.z).Rod(t.Foot-Vector3.up*.3f,t.Foot+Vector3.up*(t.High*.55f),.02f*t.High+.03f,.012f*t.High,6,false);
            }
            foreach(var r in outerRows){var m=(r.A+r.B)*.5f;on.On(Part.TreeLine,See.Wide,m.x,m.z).Card(r.A,r.B,r.High,r.High,r.U,r.U+.25f);}
        }

        // ---- trees ----

        private static readonly List<Planted> outerTrees=new List<Planted>();
        private static int outerCount;
        private static readonly List<(Vector3 A,Vector3 B,float High,float U)> outerRows=new List<(Vector3,Vector3,float,float)>();
        private static void OuterTree(double x,double z,float high,TreeShape.Kind kind,Dice d,bool solid=true)
        {
            var foot=new Vector3((float)x,(float)OuterLand.Rise(x,z)-.05f,(float)z);// The usual ones stand with those of the city; the great one of a village is drawn by itself.
            if(high<=TallestTree*1.02f){streetKind=kind;trees.Add(new Tree(foot,high/TreeGrowth));streetKind=null;outerCount++;}else outerTrees.Add(new Planted(foot,d.Next()*6.28f,high*d.Range(.86f,1.1f),high,kind,d.Index(TreeShape.Shapes)));float r=.1f+.012f*high;if(solid)outerSolids.Add(new StaticBoxContact(foot-new Vector3(r,.8f,r),foot+new Vector3(r,3,r)));
        }
        private static bool Wood(double x,double z){if(OuterLand.OnCircuit(x,z)||OuterLand.OnProving(x,z)||HomeNear(x,z,14))return false;double d=Math.Sqrt((x-OuterLand.PondX)*(x-OuterLand.PondX)+(z-OuterLand.PondZ)*(z-OuterLand.PondZ));return d>OuterLand.PondR+9;}
        private static void OuterTrees()
        {
            outerCount=0;var d=new Dice(4411);HillGrid(out float ox,out float oz,out _,out _);
            // Along the roads of the country, on alternate sides, and in small woods where nobody has a field.
            foreach(var w in OuterLand.Ways)
            {
                if(w.Kind==OuterLand.Kind.Highway)continue;bool isle=w.Points[0].X<0;double step=w.Kind==OuterLand.Kind.Country?22:isle?17:31;
                for(double s=34;s<w.Length-34;s+=step*(.8+.4*d.Next()))foreach(int side in new[]{-1,1})
                {
                    if(d.Next()<(isle?.12f:.35f))continue;OuterLand.At(w,s,side*(w.Half+4.2+1.6*d.Next()),out double x,out double z,out _,out _,out _);if(x>0&&x<3090||OuterLand.Edge(x,z,out _,out _)<3.3||!Wood(x,z)||HomeNear(x,z,11))continue;
                    OuterTree(x,z,d.Range(5.5f,8.5f),isle?TreeShape.Kind.Zelkova:w.Kind==OuterLand.Kind.Country?TreeShape.Kind.Cherry:TreeShape.Kind.Zelkova,d);
                }
            }
            for(int k=0;k<5200&&outerCount<1500;k++)
            {
                double x=3130+d.Next()*2250,z=-1330+d.Next()*2660,wild=Math.Sin(x/173+1)*Math.Sin(z/151+2)+.5*Math.Sin((x-z)/97);if(wild>-.62||OuterLand.Edge(x,z,out _,out _)<7||!Wood(x,z))continue;int i=(int)Math.Floor((x-ox)/LandCell),j=(int)Math.Floor((z-oz)/LandCell);
                if(FieldAt(i,j,ox+(i+.5)*LandCell,oz+(j+.5)*LandCell)>0)continue;OuterTree(x,z,d.Range(6,10.5f),d.Next()<.6f?TreeShape.Kind.Zelkova:TreeShape.Kind.Plane,d);
            }
            // The edges of the woods on the hills around, as rows seen from afar.
            for(int k=0;k<520;k++)
            {
                double x=3100+d.Next()*2560,z=-1960+d.Next()*3920,a=d.Next()*Math.PI;bool far=k>=400;if(far){x=-760-d.Next()*560;z=d.Next()<.5f?-1900+d.Next()*1500:420+d.Next()*1500;}float u=d.Next(),high=d.Range(10,16);int steps=5+d.Index(9);Vector3 last=default;bool joined=false;
                for(int q=0;q<steps;q++){double y=OuterLand.Ground(x,z);bool keep=y>14&&!OuterLand.OnCircuit(x,z)&&OuterLand.Edge(x,z,out _,out _)>20;var foot=new Vector3((float)x,(float)y-1.2f,(float)z);if(keep&&joined)outerRows.Add((last,foot,high,u+q*.25f));joined=keep;last=foot;a+=(d.Next()-.5)*.4;x+=Math.Cos(a)*15;z+=Math.Sin(a)*15;}
            }
        }
    }
}
