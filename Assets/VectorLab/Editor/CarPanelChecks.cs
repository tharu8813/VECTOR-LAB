using System;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Doors, bonnet and boot lid: shut in any driving, sprung by a crash, off
    // in a hard one, and never a change to how the car drives.
    public static class CarPanelChecks
    {
        private const string File="Assets/VectorLab/Game/Cars/Resources/Gourami.bytes";
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Car panels: "+message);}
        private sealed class Result
        {
            public readonly CarPanels.State[] States=new CarPanels.State[6];
            public readonly float[] Widest=new float[6],Bent=new float[6];
            public float Lowest=9,Farthest,Hanging,Left;
            public Vector3 End;
            public long Allocated;
            public string Text="";
            public bool Any { get{foreach(var s in States)if(s!=CarPanels.State.Shut)return true;return false;} }
        }
        private static RefinedSpatialDrivingSession Session(StaticBoxContact box,RefinedSpatialRoad road=null)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,obstacles:box==null?null:new[]{box},
                yieldingStructure:true,road:road,car:CarSpec.Gourami);
            s.RoadHandling=true;s.Rig.HubsBend=s.Rig.SteadyBody=true;return s;
        }
        private static void Push(RefinedSpatialDrivingSession s,Vector3 speed)
        {
            for(int i=0;i<s.Rig.Model.NodeCount;i++)s.Rig.Solver.ApplyImpulse(i,speed*s.Rig.Model.Node(i).Mass);
            for(int i=0;i<4;i++)s.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,speed*RefinedSpatialSuspension.WheelMass);
        }
        private static Result Run(CarModel car,Vector3 speed,StaticBoxContact box,int ticks,Func<int,RefinedSpatialDrivingSession.Input> drive=null,RefinedSpatialRoad road=null,bool panels=true)
        {
            var s=Session(box,road);var r=new Result();var graph=new RefinedComponentGraph(s.Rig.Model,s.Rig.Solver);var p=panels?new CarPanels(car,s):null;
            for(int t=0;t<ticks+50;t++)
            {
                if(t>=30&&t<50)Push(s,speed*.05f);
                s.Step(drive==null||t<50?default:drive(t-50));if(p==null)continue;
                long before=GC.GetAllocatedBytesForCurrentThread();p.Step(graph);if(t>60&&graph.ComponentCount==1)r.Allocated+=GC.GetAllocatedBytesForCurrentThread()-before;
                for(int i=0;i<p.Count;i++)
                {
                    r.Widest[i]=Math.Max(r.Widest[i],p.Angle(i));if(p[i]!=CarPanels.State.Loose){r.Bent[i]=Math.Max(r.Bent[i],p.Bent(i));continue;}
                    r.Lowest=Math.Min(r.Lowest,p.Lowest(i));r.Farthest=Math.Max(r.Farthest,(p.Middle(i)-s.Center).magnitude);
                }
            }
            r.End=s.Center;
            // Not one is left in the air, wherever the car went.
            for(int i=0;p!=null&&i<p.Count;i++)if(p[i]==CarPanels.State.Loose){r.Hanging=Math.Max(r.Hanging,p.Lowest(i));r.Left=Math.Max(r.Left,(p.Middle(i)-s.Center).magnitude);}
            for(int i=0;p!=null&&i<p.Count;i++)
            {
                r.States[i]=p[i];r.Text+=p[i]==CarPanels.State.Shut?"-":p[i]==CarPanels.State.Loose?"X":((int)(r.Widest[i]*57.3f)).ToString();r.Text+=i<5?" ":"";
            }
            if(p!=null&&panels)
            {
                // Starting again shuts everything.
                s.Reset();p.Step(graph);for(int i=0;i<p.Count;i++)Require(p[i]==CarPanels.State.Shut&&p.Angle(i)==0,"Reset shuts panel "+i);
            }
            return r;
        }
        private static StaticBoxContact Wall(float speed)=>new StaticBoxContact(new Vector3(-6,0,6+.3f*speed),new Vector3(6,3,7+.3f*speed));
        private static void Shapes(CarModel car)
        {
            Require(car.Panels.Length==6,"Six panels");
            for(int i=0;i<6;i++)
            {
                var part=CarModel.Only(car.Body,i);var h=car.Panels[i];Require(part!=null&&part.Vertices.Length>1500,"Panel "+i+" has a shape");
                var way=Vector3.Cross(h.HingeB-h.HingeA,h.Latch-h.HingeA);Require(Math.Abs(Vector3.Dot(way.normalized,h.Way))>.6f,"Panel "+i+" opens outwards");
                foreach(var g in part.Groups)Require(g.Role!=CarModel.Role.TailLamp||i==1,"No lamp on panel "+i);
                // Nothing of a door reaches over the middle of the car.
                if(i>1)foreach(var v in part.Vertices)Require(v.x*h.Way.x>.4f,"Panel "+i+" stays on its side: "+v);
            }
            int all=0,split=0;foreach(var g in car.Body.Groups)all+=g.Indices.Length;
            for(int i=-1;i<6;i++)foreach(var g in CarModel.Only(car.Body,i<0?255:i).Groups)split+=g.Indices.Length;
            Require(all==split,"No triangle across a gap: "+split+" of "+all);
            for(int w=3;w<7;w++)
            {
                int at=-1;for(int v=0;v<car.Glass.Vertices.Length;v++)if(car.Glass.Pane[v]==w){if(at<0)at=car.Glass.Panel[v];Require(car.Glass.Panel[v]==at,"Window on one door");}
                Require(at>=2&&at<6,"Side window "+w+" is in a door");
            }
        }
        // Bonnet of any car in a town crash, its boot when it is struck from behind, and both after hard driving.
        internal static string Springs(CarModel car)
        {
            var front=Run(car,new Vector3(0,0,14),Wall(14),400);var rear=Run(car,new Vector3(0,0,-14),new StaticBoxContact(new Vector3(-6,0,-11.2f),new Vector3(6,3,-10.2f)),400);var calm=Run(car,Vector3.zero,null,1300,t=>new RefinedSpatialDrivingSession.Input(t<600?1:.4f,0,t>1050?1:0,t>600&&t<1050?((t/90)%2==0?1:-1):0));
            Require(front.States[0]!=CarPanels.State.Shut,"The bonnet of "+car.Name+" springs open: "+front.Text);Require(rear.States[1]!=CarPanels.State.Shut,"The boot of "+car.Name+" springs open: "+rear.Text);Require(!calm.Any,car.Name+" keeps all shut in hard driving: "+calm.Text);return front.Text+" / "+rear.Text;
        }
        public static void Run()
        {
            var car=CarModel.Parse(System.IO.File.ReadAllBytes(File));Shapes(car);
            var r=new Result[11];RefinedSpatialDrivingSession.Input Hard(int t)=>
                new RefinedSpatialDrivingSession.Input(t<900?1:t<1500?.6f:0,0,t>1900?1:0,t>1000&&t<1900?((t/90)%2==0?1:-1):0);
            Parallel.Invoke(new ParallelOptions{MaxDegreeOfParallelism=6},
                ()=>r[0]=Run(car,Vector3.zero,null,2400,Hard),
                ()=>r[1]=Run(car,Vector3.zero,null,2400,Hard,null,false),
                ()=>r[2]=Run(car,new Vector3(0,0,8),Wall(8),600),
                ()=>r[3]=Run(car,new Vector3(0,0,14),Wall(14),600),
                ()=>r[4]=Run(car,new Vector3(0,0,20),Wall(20),1200),
                ()=>r[5]=Run(car,new Vector3(0,0,28),Wall(28),1200),
                ()=>r[6]=Run(car,new Vector3(0,0,-14),new StaticBoxContact(new Vector3(-6,0,-11.2f),new Vector3(6,3,-10.2f)),600),
                ()=>r[7]=Run(car,new Vector3(20,0,0),new StaticBoxContact(new Vector3(2.15f,0,-.3f),new Vector3(2.55f,3,.1f)),1200),
                ()=>r[8]=Run(car,new Vector3(0,0,20),Wall(20),1200),
                // The car backs away from the wall it lost its bonnet at.
                ()=>r[10]=Run(car,new Vector3(0,0,28),Wall(28),1300,t=>new RefinedSpatialDrivingSession.Input(0,t>120?1:0,0)),
                ()=>r[9]=Run(car,new Vector3(0,0,20),Wall(20),1200,null,null,false));
            string text=FormattableString.Invariant($"wall 8 [{r[2].Text}] 14 [{r[3].Text}] 20 [{r[4].Text}] 28 [{r[5].Text}] rear 14 [{r[6].Text}] side pole 20 [{r[7].Text}]");
            Debug.Log("PANELS "+text);
            float bent=0;foreach(float b in r[0].Bent)bent=Math.Max(bent,b);
            Require(!r[0].Any&&bent<.02f,"Stay shut in hard driving, bent "+bent);
            Require(r[0].End==r[1].End&&r[4].End==r[9].End,"The car drives the same with them");
            Require(r[4].Text==r[8].Text&&r[4].Farthest==r[8].Farthest,"The same crash twice");
            Require(r[2].States[0]==CarPanels.State.Swinging&&r[3].States[0]==CarPanels.State.Swinging,"The bonnet springs open and stays on in a town crash");
            for(int i=1;i<6;i++)Require(r[2].States[i]==CarPanels.State.Shut&&r[3].States[i]==CarPanels.State.Shut,"Doors hold in a town crash");
            Require(r[5].States[0]==CarPanels.State.Loose,"The bonnet comes off at 100 km/h");
            // The front takes the blow: the cabin keeps its shape and its doors, or nobody would get out of it.
            for(int i=2;i<6;i++)Require(r[4].States[i]==CarPanels.State.Shut,"Doors hold when the front hits a wall at 70 km/h: "+r[4].Text);
            Require(r[6].States[1]!=CarPanels.State.Shut,"The boot springs open when hit from behind");
            Require(r[7].States[5]!=CarPanels.State.Shut&&r[7].States[2]==CarPanels.State.Shut&&r[7].States[4]==CarPanels.State.Shut,"A pole opens the door it hits, not the other side: "+r[7].Text);
            foreach(var x in new[]{r[4],r[5],r[7]})Require(x.Lowest>-.12f&&x.Farthest<45,"Loose panels stay on the ground and near: "+x.Lowest+" "+x.Farthest);
            Require(r[10].States[0]==CarPanels.State.Loose&&r[10].Hanging<.05f&&r[10].Left>6,"The car leaves its bonnet behind: "+r[10].Hanging+" m up, "+r[10].Left+" m away");
            Require(r[0].Allocated==0,"Allocates "+r[0].Allocated);
            Debug.Log("VECTOR LAB CAR PANELS PASS | "+text+FormattableString.Invariant($" | driving bends {bent*1000:F0} mm"));
        }
    }
}
