using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Doors, bonnet and boot lid of an imported car. A bent opening springs the
    // latch, then the panel swings on its hinges with the motion of the car, and
    // it comes off when the hinges are torn. Off the car it falls and slides as
    // one stiff piece. It only watches the session: the car drives the same.
    public sealed class CarPanels
    {
        public enum State { Shut,Swinging,Loose }
        private const float Dt=RefinedSpatialDrivingSession.Dt;
        // How far the latch moves against the hinges, m: it springs, and the hinges tear.
        // Hard driving stays under a centimetre.
        // Doors hold longer than the lids.
        public const float LidGives=.03f,BootGives=.045f,DoorGives=.11f,HingesTear=.45f;
        // A hard shove springs a latch that is only a little out of line.
        public const float LatchJolt=9;
        // What one last hinge holds: a jerk in m/s, and the way it lasts when the panel is dragged along, m.
        public const float LastHinge=1.9f,Dragged=14;
        // A sprung lid is also thrown off its bent hinges when the car stops hard, m/s within a tenth of a second.
        public const float Thrown=16,ThrownBent=.16f;
        // What a node solver gives in a single tick of a crash is not the pull of the whole car, m/s2.
        private const float HardestPull=250;
        // Speed of the latch edge when the panel is thrown against its stop, m/s.
        public const float StopBreaks=9;
        private const int Corners=8,Keys=Corners+3;
        private sealed class Panel
        {
            public CarModel.Hinged Shape;
            public State State;
            public float Angle,Before,Rate,Jam,Reach,Area,Hardest;
            // As long as it hangs on the car, in the frame of the cabin.
            public Vector3 Hinge,Axis,Middle,Normal,HingeSpeed,Jolt;
            public float ToA,ToB,Bow,Gives,Bent;
            // Loose: where the frame it was drawn in has gone.
            public Vector3 Place,PlaceBefore,Speed,Turning;
            public CarBodySkin.Turn Turn,TurnBefore;
            public readonly Vector3[] Points=new Vector3[Corners];
            public int Age,Still;
            public float Knock;
            // Still held at one end of its hinge line: 0 none, 1 or 2 which end.
            public int Held;public float Rubbed;
            // Held open by hand or by its strut, also when the latch is sprung.
            public bool Propped;public Vector3 Joint;
        }
        private readonly RefinedSpatialDrivingSession session;
        private readonly CarBodySkin keys;
        private readonly Panel[] panels;
        private readonly int[] near=new int[4];
        private readonly Func<int,Vector3> position;
        private int ticks;
        private Vector3 spin;
        private CarBodySkin.Turn frame;
        private Vector3 origin;
        private bool started;
        // Ends of the hull as it is bent now, behind and ahead of the cabin.
        private float tail,nose;
        public int Count=>panels.Length;
        // Loudest knock of a panel in the last tick, 0 to 1.
        public float Knock { get; private set; }
        public State this[int i]=>panels[i].State;
        public float Angle(int i)=>panels[i].Angle;
        public float Bent(int i)=>panels[i].Bent;
        public float Hardest(int i)=>panels[i].Hardest;
        public bool Hanging(int i)=>panels[i].State==State.Loose&&panels[i].Held>0;
        // Opened by hand: a shut or sprung door follows it. False when there is no door left to move.
        public bool Work(int i,float angle){var p=panels[i];if(p.State==State.Loose)return false;p.Angle=Math.Min(angle,p.Shape.Furthest);p.Rate=0;if(p.State==State.Swinging&&p.Angle<p.Jam)p.Angle=p.Jam;return true;}
        public void Prop(int i,bool on)=>panels[i].Propped=on;
        public bool Asleep(int i)=>panels[i].Still>=60;
        public Vector3 Middle(int i)=>panels[i].State==State.Loose?panels[i].Place+panels[i].Turn.Apply(panels[i].Middle):
            keys.World(Swing(panels[i],panels[i].Angle,panels[i].Middle));
        public Vector3 Speed(int i)=>panels[i].Speed;
        // Lowest corner of a loose panel above the ground, m.
        public float Lowest(int i)
        {
            float low=float.MaxValue;var p=panels[i];
            foreach(var q in p.Points){var w=p.Place+p.Turn.Apply(q);low=Math.Min(low,Vector3.Dot(w-Ground(w,out var n),n));}
            return low;
        }

        public CarPanels(CarModel car,RefinedSpatialDrivingSession session)
        {
            this.session=session??throw new ArgumentNullException(nameof(session));position=session.Rig.Solver.Position;
            panels=new Panel[car.Panels.Length];var all=new Vector3[panels.Length*Keys];var up=new Vector3[all.Length];
            for(int i=0;i<panels.Length;i++)
            {
                var p=panels[i]=new Panel{Shape=car.Panels[i]};int at=i*Keys;
                all[at]=p.Shape.HingeA;all[at+1]=p.Shape.HingeB;all[at+2]=p.Shape.Latch;
                // Its outermost points stand for the whole panel.
                for(int k=0;k<Corners;k++)
                {
                    float best=-1;var pick=p.Shape.Latch;
                    for(int v=0;v<car.Body.Vertices.Length;v+=3)
                    {
                        if(car.Body.Panel[v]!=i)continue;float far=float.MaxValue;var q=car.Body.Vertices[v];
                        for(int m=0;m<k;m++)far=Math.Min(far,(q-all[at+3+m]).sqrMagnitude);
                        if(k==0)far=(q-p.Shape.Latch).sqrMagnitude;
                        if(far>best){best=far;pick=q;}
                    }
                    all[at+3+k]=pick;
                }
                p.ToA=(p.Shape.Latch-p.Shape.HingeA).magnitude;p.ToB=(p.Shape.Latch-p.Shape.HingeB).magnitude;
                p.Gives=i<2?(p.Shape.HingeA.z>0?LidGives:BootGives):DoorGives;
                var side=Vector3.Cross(p.Shape.HingeB-p.Shape.HingeA,p.Shape.Latch-p.Shape.HingeA).normalized;
                for(int k=0;k<Corners;k++)p.Bow+=Vector3.Dot(all[at+3+k]-p.Shape.HingeA,side)/Corners;
                p.Reach=(p.Shape.Latch-(p.Shape.HingeA+p.Shape.HingeB)*.5f).magnitude;
                p.Area=p.Reach*Math.Max(.8f,(p.Shape.HingeB-p.Shape.HingeA).magnitude);
            }
            for(int i=0;i<up.Length;i++)up[i]=new Vector3(0,1,0);
            keys=new CarBodySkin(session.Rig.Model,all,up,car.Shift,car.Fit);
            Clear();
        }
        public void Clear()
        {
            foreach(var p in panels){p.State=State.Shut;p.Propped=false;p.Angle=p.Before=p.Rate=p.Jam=p.Bent=p.Hardest=0;p.Jolt=Vector3.zero;p.Age=p.Still=p.Held=0;p.Rubbed=0;p.Speed=p.Turning=Vector3.zero;}
            ticks=session.Ticks;started=false;Knock=0;spin=Vector3.zero;Follow(null);
        }
        private void Follow(RefinedComponentGraph parts)
        {
            keys.Follow(position,parts);tail=0;nose=0;
            for(int i=0;i<panels.Length;i++){float z=keys.Vertices[i*Keys+2].z;tail=Math.Min(tail,z+.16f);nose=Math.Max(nose,z-.2f);}
            tail=Math.Max(tail,-2.3f);nose=Math.Min(nose,2.1f);
            for(int i=0;i<panels.Length;i++)
            {
                var p=panels[i];if(p.State==State.Loose)continue;int at=i*Keys;var v=keys.Vertices;
                Vector3 a=v[at],b=v[at+1],latch=v[at+2];p.Hinge=(a+b)*.5f;p.Axis=(b-a).normalized;
                if(Vector3.Dot(Vector3.Cross(p.Axis,latch-p.Hinge),p.Shape.Way)<0)p.Axis=-p.Axis;
                p.Normal=Vector3.Cross(p.Axis,latch-p.Hinge).normalized;p.Middle=Vector3.zero;
                for(int k=0;k<Corners;k++){p.Points[k]=v[at+3+k];p.Middle+=p.Points[k]/Corners;}
                p.Bent=Math.Max(Math.Abs((latch-a).magnitude-p.ToA),Math.Abs((latch-b).magnitude-p.ToB));
                // Pushed in between hinge and latch.
                p.Bent=Math.Max(p.Bent,.7f*Math.Abs(Vector3.Dot(p.Middle-a,Vector3.Cross(b-a,latch-a).normalized)-p.Bow));
            }
        }
        // Share of the panel whose nodes are no longer joined to the cabin.
        private float Torn(int panel,RefinedComponentGraph parts)
        {
            if(parts==null||parts.ComponentCount<2)return 0;
            int off=0;for(int k=0;k<Keys;k++)if(!parts.IsAttached(keys.Ids[(panel*Keys+k)*CarBodySkin.Influences]))off++;
            return off/(float)Keys;
        }
        private static Vector3 Around(Vector3 axis,float angle,Vector3 v)
        {
            float s=(float)Math.Sin(angle),c=(float)Math.Cos(angle);
            return v*c+Vector3.Cross(axis,v)*s+axis*(Vector3.Dot(axis,v)*(1-c));
        }
        private static Vector3 Swing(Panel p,float angle,Vector3 local)=>p.Hinge+Around(p.Axis,angle,local-p.Hinge);
        private static CarBodySkin.Turn Rotated(Vector3 axis,float angle,CarBodySkin.Turn t)
        {
            var x=Around(axis,angle,t.X).normalized;var y=Around(axis,angle,t.Y);y=(y-x*Vector3.Dot(x,y)).normalized;
            return new CarBodySkin.Turn(x,y,Vector3.Cross(x,y));
        }
        // Where to draw what was bent in the frame of the cabin. Share runs from
        // the tick before to the last one.
        public void Pose(int i,float share,Vector3 carOrigin,CarBodySkin.Turn car,out Vector3 place,out CarBodySkin.Turn turn)
        {
            var p=panels[i];
            if(p.State==State.Loose)
            {
                // The middle moves straight, the panel turns about it.
                var from=p.PlaceBefore+p.TurnBefore.Apply(p.Middle);var to=p.Place+p.Turn.Apply(p.Middle);
                var x=(p.TurnBefore.X*(1-share)+p.Turn.X*share).normalized;var y=p.TurnBefore.Y*(1-share)+p.Turn.Y*share;y=(y-x*Vector3.Dot(x,y)).normalized;
                turn=new CarBodySkin.Turn(x,y,Vector3.Cross(x,y));place=from+(to-from)*share-turn.Apply(p.Middle);return;
            }
            float angle=p.Before+(p.Angle-p.Before)*share;
            if(angle==0){place=carOrigin;turn=car;return;}
            turn=new CarBodySkin.Turn(car.Apply(Around(p.Axis,angle,new Vector3(1,0,0))),car.Apply(Around(p.Axis,angle,new Vector3(0,1,0))),car.Apply(Around(p.Axis,angle,new Vector3(0,0,1))));
            place=carOrigin+car.Apply(p.Hinge-Around(p.Axis,angle,p.Hinge));
        }
        // Call after every tick of the session.
        public void Step(RefinedComponentGraph parts)
        {
            Knock=0;
            if(session.Ticks!=ticks+1)
            {
                if(session.Ticks==ticks)return;
                if(session.Ticks<ticks){Clear();return;}
                started=false;
            }
            ticks=session.Ticks;parts?.Refresh();Follow(parts);
            var solver=session.Rig.Solver;var model=session.Rig.Model;
            // Mean motion of the cabin.
            var middle=Vector3.zero;var speed=Vector3.zero;float mass=0;
            for(int i=0;i<35;i++)
            {
                if(parts!=null&&!parts.IsAttached(i))continue;
                float m=model.Node(i).Mass;middle+=solver.Position(i)*m;speed+=solver.Velocity(i)*m;mass+=m;
            }
            if(!(mass>0))return;
            middle/=mass;speed/=mass;
            var now=keys.Frame;var turned=Vector3.zero;
            if(started)turned=(Vector3.Cross(frame.X,now.X)+Vector3.Cross(frame.Y,now.Y)+Vector3.Cross(frame.Z,now.Z))*(.5f/Dt);
            var twist=turned-spin;spin=turned;frame=now;origin=keys.Origin;
            for(int i=0;i<panels.Length;i++)
            {
                var p=panels[i];p.Before=p.Angle;p.PlaceBefore=p.Place;p.TurnBefore=p.Turn;p.Knock=0;if(p.Shape.Fixed)continue;
                if(p.State!=State.Loose)
                {
                    var hinge=speed+Vector3.Cross(turned,keys.World(p.Hinge)-middle);var push=started?(hinge-p.HingeSpeed)/Dt:Vector3.zero;p.HingeSpeed=hinge;
                    p.Jolt+=push*Dt-p.Jolt*(Dt/.1f);p.Hardest=Math.Max(p.Hardest,p.Jolt.magnitude);
                    if(!(push.sqrMagnitude<1e12f))push=Vector3.zero;
                    float pull=push.magnitude;if(pull>HardestPull)push*=HardestPull/pull;
                    if(p.State==State.Shut&&(p.Bent>p.Gives||p.Gives==LidGives&&p.Bent>p.Gives*.35f&&p.Hardest>LatchJolt||
                        // Struck from behind the lock of the boot gives as well.
                        p.Gives==BootGives&&p.Bent>.004f&&Vector3.Dot(p.Jolt,frame.Z)>LatchJolt))
                    {p.State=State.Swinging;p.Rate=1.2f+Math.Min(3,10*p.Bent);p.Knock=.2f;}
                    if(p.State==State.Swinging&&!p.Propped)Swing(p,push,Vector3.Dot(twist,frame.Apply(p.Axis)));
                    if(p.Bent>HingesTear||p.Bent>ThrownBent&&p.Hardest>Thrown||Torn(i,parts)>.5f)p.State=State.Loose;
                    if(p.State==State.Loose){Release(p,turned);Hold(p,i,parts);}
                }
                else
                {
                    // A car coming near wakes what lies still.
                    if(p.Still>=60&&speed.sqrMagnitude>.04f&&(p.Place+p.Turn.Apply(p.Middle)-middle).sqrMagnitude<16)p.Still=0;
                    if(p.Still<60)Fly(p,middle,speed,turned);
                }
                Knock=Math.Max(Knock,p.Knock);
            }
            started=true;
        }
        private void Swing(Panel p,Vector3 push,float twist)
        {
            var axis=frame.Apply(p.Axis);var arm=frame.Apply(Around(p.Axis,p.Angle,p.Middle-p.Hinge));arm-=axis*Vector3.Dot(axis,arm);
            var normal=Vector3.Cross(axis,arm).normalized;float length=Math.Max(.1f,arm.magnitude);
            // A flat plate turning about its edge; all per kilogram.
            float inertia=length*length*4/3;
            float torque=Vector3.Dot(axis,Vector3.Cross(arm,new Vector3(0,-9.81f,0)-push));
            float wind=Vector3.Dot(p.HingeSpeed+normal*(p.Rate*length),normal);
            // Shut panels lie in the flow, open ones stand in it.
            torque-=.72f*p.Area*wind*Math.Abs(wind)*length/p.Shape.Mass*Mathf.Clamp01(p.Angle*6);
            float rate=p.Rate+torque/inertia*Dt-twist,drag=1.6f*Dt;
            rate=rate>drag?rate-drag:rate<-drag?rate+drag:0;rate=Mathf.Clamp(rate,-16,16);
            p.Angle+=rate*Dt;
            // A bent panel no longer fits its opening.
            p.Jam=Math.Max(p.Jam,Mathf.Clamp((p.Bent-p.Gives*.5f)*1.1f,.02f,.20f));
            if(p.Angle>p.Shape.Furthest)
            {
                float hit=rate*p.Reach;if(hit>StopBreaks)p.State=State.Loose;
                if(hit>1)p.Knock=Mathf.Clamp01(hit*.05f);
                p.Angle=p.Shape.Furthest;rate*=-.22f;
            }
            else if(p.Angle<p.Jam&&rate<0)
            {
                float hit=-rate*p.Reach;if(hit>1)p.Knock=Mathf.Clamp01(hit*.05f);
                p.Angle=Math.Min(p.Jam,Math.Max(p.Before,p.Angle));rate*=-.18f;
            }
            p.Rate=rate;
        }
        private void Release(Panel p,Vector3 turned)
        {
            Vector3 X=Around(p.Axis,p.Angle,new Vector3(1,0,0)),Y=Around(p.Axis,p.Angle,new Vector3(0,1,0)),Z=Around(p.Axis,p.Angle,new Vector3(0,0,1));
            p.Turn=new CarBodySkin.Turn(frame.Apply(X),frame.Apply(Y),frame.Apply(Z));
            p.Place=origin+frame.Apply(p.Hinge-Around(p.Axis,p.Angle,p.Hinge));
            var axis=frame.Apply(p.Axis);var arm=p.Turn.Apply(p.Middle-p.Hinge);
            p.Turning=turned+axis*p.Rate;
            p.Speed=p.HingeSpeed+Vector3.Cross(p.Turning,arm)+frame.Apply(p.Shape.Way)*1.2f;
            p.Age=p.Still=0;p.PlaceBefore=p.Place;p.TurnBefore=p.Turn;p.Knock=.3f;
        }
        // One end of the hinge line mostly goes first; the panel hangs and drags on the other for a while.
        private void Hold(Panel p,int panel,RefinedComponentGraph parts)
        {
            p.Held=0;p.Rubbed=0;if(p.Bent>HingesTear*1.25f||p.Hardest>Thrown*1.6f||Torn(panel,parts)>.5f)return;
            var a=keys.Vertices[panel*Keys];var b=keys.Vertices[panel*Keys+1];
            // The end farther from the blow, which is the one less moved from the shape it had.
            bool first=(a-p.Shape.HingeA).sqrMagnitude<=(b-p.Shape.HingeB).sqrMagnitude;
            p.Held=first?1:2;p.Joint=first?a:b;p.Speed-=frame.Apply(p.Shape.Way)*.6f;
        }
        private Vector3 Around(Panel p,int panel)=>origin+frame.Apply(keys.Vertices[panel*Keys+p.Held-1]);
        private void Fly(Panel p,Vector3 middle,Vector3 speed,Vector3 turned)
        {
            const int parts=2;const float h=Dt/parts,friction=.55f;float size=p.Reach*.42f,inertia=size*size;bool touched=false,leaning=false;
            p.Age++;
            int count=0;var field=session.ObstacleField;var heart=p.Place+p.Turn.Apply(p.Middle);
            if(field!=null)count=field.Select(heart.x,heart.z,2,near);
            int boxes=field!=null?count:session.Rig.ObstacleCount;
            for(int s=0;s<parts;s++)
            {
                p.Speed+=new Vector3(0,-9.81f*h,0);
                // Sheets are slowed by the air face on.
                var face=p.Turn.Apply(p.Normal);float through=Vector3.Dot(p.Speed,face);
                p.Speed-=face*Mathf.Clamp(.72f*p.Area*through*Math.Abs(through)/p.Shape.Mass*h,-Math.Abs(through),Math.Abs(through));
                p.Turning*=1-.6f*h;float most=p.Turning.magnitude;if(most>25)p.Turning*=25/most;
                heart=p.Place+p.Turn.Apply(p.Middle)+p.Speed*h;
                float angle=p.Turning.magnitude*h;if(angle>1e-7f)p.Turn=Rotated(p.Turning.normalized,angle,p.Turn);
                var groundLift=Vector3.zero;var otherLift=Vector3.zero;
                for(int k=0;k<Corners;k++)
                {
                    var r=p.Turn.Apply(p.Points[k]-p.Middle);var at=heart+r;
                    var ground=Ground(at,out var n);float deep=Vector3.Dot(ground-at,n);
                    if(deep>0){Meet(n,Vector3.zero,friction);if(deep>groundLift.y)groundLift=n*deep;touched=true;}
                    for(int b=0;b<boxes;b++)
                    {
                        var box=field!=null?field.Box(near[b]):session.Rig.Obstacle(b);
                        if(box==null||!Inside(at,box.Min,box.Max,out n,out deep))continue;
                        Meet(n,Vector3.zero,friction);otherLift+=n*Math.Min(deep,.04f);
                    }
                    // The hull of the car and the cabin on it, once clear of the opening.
                    if(p.Age<18||p.Held>0&&(p.Points[k]-p.Joint).sqrMagnitude<.16f)continue;
                    var local=frame.Back(at-origin);
                    if(!Inside(local,new Vector3(-.84f,.2f,tail),new Vector3(.84f,.86f,nose),out n,out deep)&&
                        !Inside(local,new Vector3(-.62f,.8f,-1.7f),new Vector3(.62f,1.28f,.7f),out n,out deep))continue;
                    n=frame.Apply(n);Meet(n,speed+Vector3.Cross(turned,at-middle),.15f);otherLift+=n*Math.Min(deep,.006f);leaning=true;

                    void Meet(Vector3 normal,Vector3 other,float grip)
                    {
                        var v=p.Speed+Vector3.Cross(p.Turning,r)-other;float into=Vector3.Dot(v,normal);if(into>=0)return;
                        var c=Vector3.Cross(r,normal);float push=-(into<-1?1.25f:1)*into/(1+c.sqrMagnitude/inertia);
                        if(-into>1.5f)p.Knock=Math.Max(p.Knock,Mathf.Clamp01(-into*.045f));
                        Add(normal*push);
                        v=p.Speed+Vector3.Cross(p.Turning,r)-other;v-=normal*Vector3.Dot(v,normal);float slide=v.magnitude;if(slide<1e-4f)return;
                        var way=v/slide;c=Vector3.Cross(r,way);
                        Add(way*-Math.Min(grip*push,slide/(1+c.sqrMagnitude/inertia)));
                    }
                    void Add(Vector3 kick){p.Speed+=kick;p.Turning+=Vector3.Cross(r,kick)/inertia;}
                }
                if(p.Held>0)
                {
                    int panel=Array.IndexOf(panels,p);var arm=p.Turn.Apply(p.Joint-p.Middle);var pin=Around(p,panel);
                    var carries=speed+Vector3.Cross(turned,pin-middle);var gap=pin-heart-arm;
                    var need=carries+gap*(.25f/h)-p.Speed-Vector3.Cross(p.Turning,arm);float far=need.magnitude;
                    p.Rubbed+=touched?p.Speed.magnitude*h:0;
                    if(gap.sqrMagnitude>.04f||far>LastHinge||p.Rubbed>Dragged){p.Held=0;p.Knock=Math.Max(p.Knock,.25f);}
                    else if(far>1e-5f)
                    {
                        var way=need/far;var c=Vector3.Cross(arm,way);var kick=way*(far/(1+c.sqrMagnitude/inertia));
                        p.Speed+=kick;p.Turning+=Vector3.Cross(arm,kick)/inertia;p.Turning*=1-3f*h;leaning=true;
                    }
                }
                p.Place=heart+(groundLift+otherLift)*.6f-p.Turn.Apply(p.Middle);
            }
            if(!(p.Place.sqrMagnitude<1e12f))throw new InvalidOperationException("Nonfinite car panel");
            // Whatever it leans on may drive away.
            p.Still=touched&&!leaning&&p.Speed.sqrMagnitude<.02f&&p.Turning.sqrMagnitude<.06f?p.Still+1:0;
            if(p.Still>=60){p.PlaceBefore=p.Place;p.TurnBefore=p.Turn;p.Speed=p.Turning=Vector3.zero;}
        }
        private static bool Inside(Vector3 at,Vector3 min,Vector3 max,out Vector3 normal,out float deep)
        {
            normal=Vector3.zero;deep=0;
            if(at.x<=min.x||at.x>=max.x||at.y<=min.y||at.y>=max.y||at.z<=min.z||at.z>=max.z)return false;
            deep=max.y-at.y;normal=new Vector3(0,1,0);
            if(at.x-min.x<deep){deep=at.x-min.x;normal=new Vector3(-1,0,0);}if(max.x-at.x<deep){deep=max.x-at.x;normal=new Vector3(1,0,0);}
            if(at.z-min.z<deep){deep=at.z-min.z;normal=new Vector3(0,0,-1);}if(max.z-at.z<deep){deep=max.z-at.z;normal=new Vector3(0,0,1);}
            return true;
        }
        private Vector3 Ground(Vector3 at,out Vector3 normal)
        {
            var road=session.Road;normal=new Vector3(0,1,0);
            if(road==null)return new Vector3(at.x,0,at.z);
            if(road.Terrain==null){var sample=road.At(at);normal=sample.Normal;return sample.Point;}
            double y=road.Terrain.Height(at.x,at.y,at.z,out double dx,out double dz);
            if(dx!=0||dz!=0)normal=new Vector3((float)-dx,1,(float)-dz).normalized;
            return new Vector3(at.x,(float)y,at.z);
        }
    }
}
