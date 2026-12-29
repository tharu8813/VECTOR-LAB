using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace VectorLab.Research
{
    // Who comes to see the great places: visitors who look and take pictures, couples who talk, guards before the gate, travellers with
    // their cases. Where each of them is follows from the time alone; nobody stands in a wall or walks through one.
    public static partial class SpatialCityScenery
    {
        public enum Dress { Own, Guard, Officer, Case }
        public sealed class Visitor
        {
            // One place, or a way that is walked there and back again.
            public Vector3[] Way;public double[] Far;public double Heading,Pace=1.15,Rest=12,Start;public int Look;public TownPeople.Kind Kind;public Dress Dress;
            public Vector3 Middle;public float Around;
            public void Where(double time,out Vector3 at,out double heading,out double speed)
            {
                at=Way[0];heading=Heading;speed=0;if(Way.Length<2)return;double whole=Far[Far.Length-1],walk=whole/Pace,round=2*(walk+Rest),t=(time+Start)%round;if(t<0)t+=round;bool back=t>=walk+Rest;if(back)t-=walk+Rest;
                double s=Math.Min(whole,t*Pace);bool stands=t>=walk;if(back)s=whole-s;int k=1;while(k<Far.Length-1&&Far[k]<s)k++;double f=Math.Max(0,Math.Min(1,(s-Far[k-1])/Math.Max(1e-6,Far[k]-Far[k-1])));at=Way[k-1]+(Way[k]-Way[k-1])*(float)f;
                // At the far end one looks at what one came for.
                if(stands){heading=back?Math.Atan2(Way[1].z-Way[0].z,Way[1].x-Way[0].x):Heading;return;}
                double left=Math.Min(t,walk-t);speed=Pace*Math.Min(1,.25+left);var d=(Way[k]-Way[k-1])*(back?-1:1);heading=Math.Atan2(d.z,d.x);
            }
        }
        private static List<Visitor> visitors;private static bool visitorsOf;
        public static IReadOnlyList<Visitor> Visitors
        {get{var known=Volatile.Read(ref visitors);if(known!=null&&visitorsOf==SpatialCity.Seoul)return known;Lay();lock(works){if(visitors!=null&&visitorsOf==SpatialCity.Seoul)return visitors;var list=SpatialCity.Seoul?Invite():new List<Visitor>();visitorsOf=SpatialCity.Seoul;Volatile.Write(ref visitors,list);return list;}}}
        // The floor under somebody who comes from that height.
        public static float VisitorFloor(float x,float y,float z){if(OuterLand.Beyond(x,z))return (float)OuterLand.Rise(x,z);double f=RaisedFloor(x,y,z);return double.IsNaN(f)?Base:(float)f;}
        private static List<Visitor> Invite()
        {
            var list=new List<Visitor>();var here=new List<StaticBoxContact>();foreach(var p in poles)if(p.Max.x>1640&&p.Min.x<2010&&p.Max.z>-345&&p.Min.z<395)here.Add(p);foreach(var p in outerSolids)if(p.Max.x>-5425&&p.Min.x<-5260||p.Max.x>-1450&&p.Min.x<-1050||p.Max.x>3250&&p.Min.x<4860)here.Add(p);var random=new System.Random(20261229);double R(double a,double b)=>a+(b-a)*random.NextDouble();
            bool Free(Vector3 at,float r){foreach(var p in here)if(p.Max.x>at.x-r&&p.Min.x<at.x+r&&p.Max.z>at.z-r&&p.Min.z<at.z+r&&p.Max.y>at.y+.30f&&p.Min.y<at.y+1.8f)return false;foreach(var t in trees)if(Math.Abs(t.Foot.x-at.x)<r+.3f&&Math.Abs(t.Foot.z-at.z)<r+.3f)return false;return !SpatialCityEntrances.Before(at.x,at.z);}
            bool Alone(Vector3 at,float r){foreach(var v in list)if(v.Way.Length==1){float o=v.Dress==Dress.Guard||v.Dress==Dress.Officer?2.6f:r;if((v.Way[0]-at).sqrMagnitude<o*o)return false;}return true;}
            void Add(Visitor v){v.Look=(int)(random.NextDouble()*99991);var lo=v.Way[0];var hi=lo;foreach(var p in v.Way){lo=new Vector3(Math.Min(lo.x,p.x),Math.Min(lo.y,p.y),Math.Min(lo.z,p.z));hi=new Vector3(Math.Max(hi.x,p.x),Math.Max(hi.y,p.y),Math.Max(hi.z,p.z));}v.Middle=(lo+hi)*.5f;v.Around=(hi-lo).magnitude*.5f;v.Far=new double[v.Way.Length];for(int k=1;k<v.Way.Length;k++)v.Far[k]=v.Far[k-1]+(v.Way[k]-v.Way[k-1]).magnitude;list.Add(v);}
            bool Stand(float x,float z,float tx,float tz,TownPeople.Kind kind,Dress dress=Dress.Own,float y=Base)
            {var at=new Vector3(x,VisitorFloor(x,y,z),z);if(!Free(at,.34f)||!Alone(at,.75f))return false;Add(new Visitor{Way=new[]{at},Heading=Math.Atan2(tz-z,tx-x),Kind=kind,Dress=dress});return true;}
            // A way over the given points, taken only when it is free from end to end and has no step that nobody could climb.
            bool Walk(Dress dress,float tx,float tz,params (float X,float Z)[] points)
            {
                var way=new List<Vector3>();float y=VisitorFloor(points[0].X,Base+.2f,points[0].Z);way.Add(new Vector3(points[0].X,y,points[0].Z));for(int k=1;k<points.Length;k++)
                {
                    var (ax,az)=points[k-1];var (bx,bz)=points[k];float l=(float)Math.Sqrt((bx-ax)*(bx-ax)+(bz-az)*(bz-az));int n=Math.Max(1,(int)Math.Ceiling(l/.2f));float slope=float.NaN;for(int i=1;i<=n;i++){float x=ax+(bx-ax)*i/n,z=az+(bz-az)*i/n,at=VisitorFloor(x,y,z);if(Math.Abs(at-y)>.32f||!Free(new Vector3(x,at,z),.32f))return false;
                        // A corner wherever the ground begins or ends to rise.
                        float s=(at-y)*n/l;var last=way[way.Count-1];if(i>1&&Math.Abs(s-slope)>.02f)way.Add(new Vector3(ax+(bx-ax)*(i-1)/n,y,az+(bz-az)*(i-1)/n));slope=s;y=at;}way.Add(new Vector3(bx,y,bz));
                }
                Add(new Visitor{Way=way.ToArray(),Heading=Math.Atan2(tz-points[points.Length-1].Z,tx-points[points.Length-1].X),Kind=random.Next(3)==0?TownPeople.Kind.Look:TownPeople.Kind.Text,Dress=dress,Pace=R(.95,1.35),Rest=R(7,22),Start=R(0,900)});return true;
            }
            // So many in a field: some alone with their telephones, some two by two.
            void Crowd(float x0,float x1,float z0,float z1,int many,float tx,float tz,double cases=0,float y=Base)
            {
                for(int n=0,tries=0;n<many&&tries<many*12;tries++)
                {
                    float x=(float)R(x0,x1),z=(float)R(z0,z1);double what=random.NextDouble();var dress=random.NextDouble()<cases?Dress.Case:Dress.Own;if(what<.36){if(Stand(x,z,tx,tz,TownPeople.Kind.Text,dress,y))n++;}else if(what<.62){if(Stand(x,z,tx,tz,TownPeople.Kind.Look,dress,y))n++;}
                    else{double a=R(0,6.28);float o=(float)Math.Cos(a)*.48f,p=(float)Math.Sin(a)*.48f;if(Stand(x+o,z+p,x-o,z-p,TownPeople.Kind.Talk,dress,y)){n++;if(Stand(x-o,z-p,x+o,z+p,TownPeople.Kind.Listen,Dress.Own,y))n++;}}
                }
            }
            foreach(var b in SpatialCity.Blocks)
            {
                if(b.Use!=SpatialCity.District.Landmark)continue;float x0=(float)(b.X0+b.Walk),x1=(float)(b.X1-b.Walk),z0=(float)(b.Z0+b.Walk),z1=(float)(b.Z1-b.Walk);
                if(b.Z1>300)
                {
                    float m=(float)SpatialCity.RoadX[25],gate=z0+21,g0=gate-6.4f,g1=gate+6.4f,second=gate+48,far=z1-72,hall=far-34,front=z0+3.2f;
                    foreach(int i in new[]{-1,1}){Stand(m+i*4.7f,g0-1.3f,m+i*4.7f,z0-9,TownPeople.Kind.Idle,Dress.Officer);Stand(m+i*11.2f,g0-1.3f,m+i*11.2f,z0-9,TownPeople.Kind.Idle,Dress.Guard);Stand(m+i*10.6f,front+2.2f,m+i*10.6f,z0-9,TownPeople.Kind.Idle,Dress.Guard);Stand(m+i*10.6f,front+6.2f,m-i*30,front+6.2f,TownPeople.Kind.Idle,Dress.Guard);Stand(m+i*2.6f,second-6.3f,m+i*2.6f,z0,TownPeople.Kind.Idle,Dress.Guard);}
                    Crowd(m-30,m+30,z0+2,g0-3,16,m,gate);Crowd(m-12,m+12,z0+4.5f,g0-3,4,m,gate);foreach(float o in new[]{-1.9f,-.7f,.8f,1.7f})Walk(Dress.Own,m,hall,(m+o,front+2),(m+o,second-8),(m+o*.6f,second-5),(m+o*.6f,second+7),(m+o*1.6f,second+16+o*3));
                    foreach(float o in new[]{-8.5f,8.5f})Walk(Dress.Own,m,gate,(m+o,front+1.5f),(m+o,g1+6),(m+o*1.3f,g1+18));foreach(float z in new[]{z0+2.3f,z0+4.0f})Walk(Dress.Own,m,gate,(m-33,z),(m-16,z),(m-15,z0+2.3f),(m+15,z0+2.3f),(m+16,z),(m+33,z));
                    Crowd(m-40,m+40,second+10,hall-22,18,m,hall);foreach(float o in new[]{-2.6f,-1.2f,1.3f,2.7f})Walk(Dress.Own,m,hall+5,(m+o,second+9),(m+o,hall-13.5f),(m+o,hall-7.4f));foreach(int i in new[]{-1,1})Walk(Dress.Own,m,hall,(m+i*3.0f,hall-22.5f),(m+i*3.0f,hall-14.3f),(m+i*17.6f,hall-14.3f),(m+i*19.5f,hall-2),(m+i*19.5f,hall+9));
                    Crowd(m-7,m+7,hall-8.4f,hall-5.6f,4,m,hall+5,0,Base+3.3f);Crowd(m-21,m+21,hall-15.6f,hall-14.2f,4,m,second,0,Base+2.5f);
                    float px=m-80,pz=far-10;Crowd(px+23.6f,px+27.5f,pz-24,pz+22,7,px,pz);Walk(Dress.Own,px,pz,(px+26,pz-26),(px+26,pz-8),(px+11.8f,pz-8),(px+11.8f,pz+6));Walk(Dress.Own,px,pz,(m-58.5f,gate+16),(m-58.5f,far));Walk(Dress.Own,m,far,(m+58,far-8),(m+58,gate+14));
                    Crowd(m-46,m+46,far+9,far+13,5,m,far+20);
                }
                else if(b.Z0<-300)
                {
                    float plaza=x1-46,o0=z0+6,o1=o0+66,mz=(o0+o1)*.5f,f=plaza+2,n0=o1+9,n1=z1-3,nz=(n0+n1)*.5f;foreach(float d in new[]{-27.2f,-13.6f,13.6f,27.2f}){Walk(Dress.Case,plaza-34,nz,(x1-7,nz+d*1.3f),(f+4,nz+d),(f-8,nz+d),(f-8,nz+Math.Sign(d)*(4.2f+Math.Abs(d)*.04f)),(f-29,nz+Math.Sign(d)*(4.2f+Math.Abs(d)*.04f)));Walk(d>0?Dress.Case:Dress.Own,x1,nz,(f-28,nz+Math.Sign(d)*(3.4f+Math.Abs(d)*.04f)),(f-9.4f,nz+Math.Sign(d)*(3.4f+Math.Abs(d)*.04f)),(f-9.4f,nz+d+.8f),(f+5,nz+d+.8f),(x1-8.2f,nz+d-4));}
                    Crowd(plaza-22,plaza-8,nz-9,nz+9,10,plaza-34,nz,.6);Crowd(plaza-29,plaza-8,n0+7,n1-7,12,plaza-34,nz,.45);Crowd(plaza+6,x1-6,n0+4,n1-3,12,plaza,nz,.5);Crowd(plaza+7,x1-6,o0+4,o1-3,10,plaza,mz,.15);Walk(Dress.Own,plaza,mz,(x1-6.4f,z0+4),(x1-6.4f,z1-5));Walk(Dress.Case,plaza,mz,(plaza+9.4f,z1-6),(plaza+9.4f,z0+6));
                }
                else if(b.I0==24)
                {
                    float mx=x1-37,lz=z0+33,back=z1-1;Crowd(mx-26,mx+26,lz-20,lz+18,20,mx,z1);Crowd(x1-16,x1-2,z0+1.5f,z0+15,7,x1-9,z0+7.5f);Crowd(mx-28,mx+28,lz+30.5f,lz+32.5f,6,mx,z1);foreach(float r in new[]{.8f,2.2f}){var ring=new (float,float)[25];for(int k=0;k<25;k++){double t=-Math.PI*(.92+k*.84/24*1.02);ring[k]=(mx+(33+r)*(float)Math.Cos(t),lz+(29+r)*(float)Math.Sin(t));}Walk(Dress.Own,mx,z1,ring);}
                    Walk(Dress.Own,mx,z1,(mx-24,lz-14),(mx+20,lz+15));Walk(Dress.Own,mx,z0,(mx+22,lz-10),(mx-20,lz+12));Stand(mx-1.2f,back-7.5f,mx-1.2f,back,TownPeople.Kind.Idle);Stand(mx+1.3f,back-7.5f,mx+1.3f,back,TownPeople.Kind.Idle);Crowd(mx-12,mx+12,back-5,back-1.5f,4,mx,back-9);Walk(Dress.Own,mx,back-9,(mx+1.2f,back+3),(mx+1.2f,back-5.2f));
                }
                else
                {
                    float s1=x0+36,mx=x0+17,kz=z1-45,az=z0+24;Crowd(mx-9,mx+9,kz-16,kz-7.5f,12,mx,kz);Crowd(mx-10,mx+10,az+5.5f,kz-12,12,mx,kz);Crowd(mx-13,mx+13,z0+1.5f,az-19,7,mx,az);Crowd(mx-9.8f,mx+9.8f,kz+8,z1-3,7,mx,z1+60);
                    foreach(float o in new[]{-5.4f,-2,2.4f,5.2f})Walk(Dress.Own,mx,kz,(mx+o,az+6),(mx+o,kz-8.5f-(o+5)*.4f));foreach(float x in new[]{mx-11.6f,mx+11.4f})Walk(Dress.Own,mx,z1+60,(x,z0+3),(x,z1-3));float t=(z0+z1)*.5f;Crowd(s1+.6f,s1+3.0f,t-20,t+20,6,x1,t);Crowd(s1+5.4f,s1+9.6f,t-20,t+20,5,x0,t,0,Base+2.2f);
                }
            }
            if(OuterLand.Here)
            {
                // Travellers and greeters along the terminal forecourt, metro entrances and bus stops at Inman Airport.
                float tx=(float)OuterLand.TerminalX1;
                Crowd(tx+3.5f,tx+12.2f,-220,-50,16,tx,-135,.72,Lift0);
                Crowd(tx+3.5f,tx+12.2f,-38,52,18,tx,10,.78,Lift0);
                Crowd(tx+3.5f,tx+12.2f,65,220,16,tx,140,.72,Lift0);
                Crowd(tx+16.5f,tx+23.5f,-170,-125,8,tx+38,-150,.65,Lift0);
                Crowd(tx+16.5f,tx+23.5f,125,170,8,tx+38,150,.65,Lift0);
                foreach(float z in new[]{-195f,-155,-110,-65,-25,25,65,110,155,195})
                {
                    Walk(Dress.Case,tx,z,(tx+4.5f,z-18),(tx+8.5f,z),(tx+4.5f,z+18));
                    Walk(Dress.Case,tx+30,z,(tx+20.5f,z+16),(tx+18.5f,z),(tx+20.5f,z-16));
                }
                // Travellers inside the walkable Inman Airport terminal concourse (check-in, info desk, security, lounges).
                Crowd(-5316,-5303,-70,70,12,-5340,0,.78,Lift0);
                Crowd(-5364,-5328,-74,74,24,-5350,0,.82,Lift0);
                Crowd(-5384,-5368,-55,55,12,-5390,0,.80,Lift0);
                foreach(float z in new[]{-45f,-15,15,45})
                {
                    Walk(Dress.Case,-5380,z,(-5304,z),(-5328,z),(-5368,z));
                }
                Walk(Dress.Case,-5347,75,(-5330,-70),(-5330,0),(-5330,70));
                Walk(Dress.Case,-5347,-75,(-5366,70),(-5366,0),(-5366,-70));
                // Residents around the two countryside village hubs (Sunny and Pine).
                foreach(var b in outerBuildings)if(b.Kind==Rural.Hall||b.Kind==Rural.Pavilion)
                {
                    var p=b.To(0,0,b.Deep*.5f+2.6f);var look=b.To(0,0,b.Deep*.5f+10);
                    Crowd(p.x-7,p.x+7,p.z-7,p.z+7,5,look.x,look.z,0,(float)OuterLand.Rise(p.x,p.z));
                }
                // Strollers and sightseers along the west coast promenade and observation deck.
                {
                    float ox=(float)OuterLand.ShoreX(265)+14;
                    Crowd(ox-2.5f,ox+2.5f,252,278,8,ox-40,265,0,(float)OuterLand.Rise(ox,265));
                    float hx=(float)OuterLand.ShoreX(-70)+24;
                    Crowd(hx-4,hx+4,-82,-60,6,hx-40,-70,0,(float)OuterLand.Rise(hx,-70));
                }
                // Walkers and anglers around the east countryside reservoir pavilion and boardwalk.
                {
                    double a=140*Math.PI/180,vx=OuterLand.PondX+(OuterLand.PondR+11)*Math.Cos(a),vz=OuterLand.PondZ+(OuterLand.PondR+11)*Math.Sin(a);
                    Crowd((float)vx-10,(float)vx+10,(float)vz-10,(float)vz+10,10,(float)OuterLand.PondX,(float)OuterLand.PondZ,0,(float)OuterLand.Rise(vx,vz));
                }
                // Spectators & paddock staff at the racing circuit entrance, plus test engineers at the proving ground.
                Crowd(4759,4776,522,580,14,4790,552,0,(float)OuterLand.Rise(4768,552));
                Crowd(4596,4606,-392,-352,8,4550,-372,0,(float)OuterLand.Rise(4600,-372));
                Crowd(4497,4506,-392,-352,6,4550,-372,0,(float)OuterLand.Rise(4500,-372));
                // Waiting passengers at outer village (51) and airport (601) bus stops, standing safely off the road verge.
                var outerStops=new (float X,float Z,float Ox,float Oz,double Cases)[]
                {
                    (3402,190,7,0,0),(3450,779,0,-7,0),(3700,560,-6,-4,0),(4790,430,7,0,0),
                    (4550,-285,-7,0,0),(4060,-400,-7,0,0),(3500,-708,0,7,0),(3310,-340,7,0,0),
                    (-5120,420,0,-7,.75),
                };
                foreach(var st in outerStops)
                {
                    float bx=st.X+st.Ox,bz=st.Z+st.Oz;
                    if(OuterLand.Edge(bx,bz,out _,out _)<1.5)continue;
                    Crowd(bx-2.5f,bx+2.5f,bz-2.5f,bz+2.5f,2,st.X,st.Z,st.Cases,(float)OuterLand.Rise(bx,bz));
                }
            }
            return list;
        }
    }
}
