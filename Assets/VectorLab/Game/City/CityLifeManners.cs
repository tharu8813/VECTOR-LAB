using System;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // How people share the street: each a place of their own at the kerb, two side by side without treading on
    // each other, bicycles where there is room, and nobody straight back over the crossing they have just used.
    public sealed partial class CityLife
    {
        public sealed partial class Person
        {
            // The corner they came from, block*4+corner, and the crossing they used last and when.
            internal int From=-1;
            internal Crosswalk Came;
            internal double CameAt=-1e9;
            // The crossing at which they have chosen a place to wait.
            internal Crosswalk Stood;
            // Where they walk beside their friend: the way both go, softened, and how far round the friend: a quarter turn is left of them, a half behind, three quarters right.
            internal double Flank=double.NaN,Turned=Math.PI*.5,Swaps=-1e9;
            internal int Wing;
            internal bool Rests;
            // How far they step aside for those who come, and how they fall in behind the slow; both softened.
            internal double Shy,Slows=1,Veer;
            internal TrafficVector WalkingIntent,TravelDirection;
            // The line a bicycle keeps, from the kerb, and until when.
            internal double Lane,LaneUntil=-1;
        }

        // ---- at a crossing ----

        // Would that way lead them back to where they have just come from?
        private bool Backwards(Person p,Field f)
        {
            int k=p.Block*4+p.Corner,to=f.Next[k];if(to>=0&&to==p.From)return true;
            // Not over it again after the next corner either.
            for(int hop=0;hop<3&&to>=0;hop++){if(to/4!=k/4)foreach(var way in over[k])if(way.To==to){Over_(k,way,0,out _,out var walk,out _,out _);if(Fresh(p,walk))return true;}k=to;to=f.Next[k];}return false;
        }
        private bool Fresh(Person p,Crosswalk w)=>w!=null&&w==p.Came&&World.Time-p.CameAt<90;

        // A free place at the kerb, some in front, some behind, spread over the whole crossing.
        private void Stand(Person p,ref Goal goal)
        {
            if(goal.Over==null||goal.Peek||p.Stood==goal.Over||!goal.Over.Signalled||WalkSignal(goal.At,goal.Along)==Walk.Go)return;p.Stood=goal.Over;
            var kerb=(p.Position-goal.Over.A).SquareLength<(p.Position-goal.Over.B).SquareLength?goal.Over.A:goal.Over.B;var on=goal.Over.Way*(kerb.Equals(goal.Over.A)?1:-1);
            double own=TrafficVector.Dot(goal.P-kerb,on.Left),space=p.Bike!=null&&p.Bike.On?1.15:.82,best=double.MaxValue;var pick=goal.P;crowd.Query(kerb,7,close);
            for(int row=0;row<5;row++)for(int k=-5;k<=5;k++)
            {
                double aside=k*.55+(row%2)*.27+(p.Look%7-3)*.03,back=row*.72+(p.Look*5%9)*.03;var at=kerb-on*back+on.Left*aside;if(!Stands(at))continue;double room=9;
                void Near(TrafficVector other,double need){room=Math.Min(room,(other-at).Length-need);if(p.With!=null&&!p.With.Within)room=Math.Min(room,(other-at-on.Left*(p.With.Turned<Math.PI?.74:-.74)).Length-need);}
                foreach(int id in close){var q=People[id];if(q==p||q==p.With||q.Within||q.Act==Act.Away)continue;bool waits=q.Path.Count>0&&q.Path[0].Gate&&q.Path[0].Over==goal.Over&&q.Stood==goal.Over;if(waits)Near(q.Path[0].P,space);if(!waits||q.Doing==Doing.Wait)Near(q.Position,space);}
                if(footOut)Near(footAt,1);
                double cost=back*.55+Math.Abs(aside-own)*.35+Math.Max(0,Math.Abs(aside)-1.9)*.8+(room<0?-room*9:0)+((p.Look*31+row*7+k*13)&15)*.03;if(p.With!=null){var beside=at+on.Left*(p.With.Turned<Math.PI?.74:-.74);if(!Stands(beside))cost+=2;}
                if(cost<best){best=cost;pick=at;}
            }
            goal.P=pick;p.Path[0]=goal;
        }
        private bool Stands(TrafficVector at)
        {
            if(SpatialCity.Curb(at.X,at.Z,out _,out _)>-.4)return false;int n=solids.Select(at.X,at.Z,.35f,stand);for(int i=0;i<n;i++){var b=solids.Box(stand[i]);if(b.Max.y>.45f&&b.Min.y<1.7f&&FootWorld.Touch(b,at,.3,out _,out _))return false;}return true;
        }
        private readonly int[] stand=new int[12];
        // Waiting, they make a little room for each other, and more for those who come over the road, without turning away from the street.
        private const double Stuck_=3;
        private void Shuffle(Person p)
        {
            var push=default(TrafficVector);crowd.Query(p.Position,1.2,close);foreach(int id in close){var q=People[id];if(q==p||q==p.With||q.Within)continue;var gap=p.Position-q.Position;double d=gap.Length;double need=q.Doing==Doing.Cross||q.Doing==Doing.Walk&&q.Act==Act.None&&Lost(q)>Stuck_?1.1:.66;if(d<need&&d>1e-3)push+=gap*((need-d)*1.6/d);}
            if(footOut){var gap=p.Position-footAt;double d=gap.Length;if(d<.75&&d>1e-3)push+=gap*((.75-d)*1.6/d);}
            if(Swept(p.Position)&&p.Path.Count>1&&(p.Path[0].P-p.Position).Length<1.1){Walkers(p,default,false);var back=TrafficVector.FromAngle(p.Heading)*-1;if(Stands(p.Position+back*.12)){Walkers(p,back*.9,false);Elbows(p);return;}}
            double v=push.Length;if(v<.05)push=default;else if(v>.4)push*=.4/v;if(v>=.05){var to=p.Position+push.Normalized*.12;if(!Stands(to))push=default;}Walkers(p,push,false);Elbows(p);
        }

        // The front of a long bus swings out over the kerb when it turns: whoever waits at the corner takes a step back before it comes.
        private bool Swept(TrafficVector at)
        {
            foreach(var run in BusRuns)
            {
                var b=run.Car.Body;if(b.Speed<1)continue;var off=at-b.Position;if(off.SquareLength>324)continue;var way=b.Forward;double along=TrafficVector.Dot(off,way),aside=Math.Abs(TrafficVector.Dot(off,way.Left));
                if(along>0&&along<b.Length*.5+b.Speed*1.5&&aside<b.Width*.5+.75)return true;
            }
            return false;
        }

        // ---- past each other ----

        // Whoever comes too near within the next seconds: a little aside in good time, on the side on which they pass anyway.
        private void Foresee(Person p,ref TrafficVector wish)
        {
            double pace=wish.Length;if(pace<.3)return;var way=wish*(1/pace);
            if((steps+p.Look)%4==0)
            {
                double shy=0,slow=1;crowd.Query(p.Position,4.6,close);foreach(int id in close)
                {
                    var q=People[id];if(q==p||q==p.With||q==p.Friend||q.Within||q.Act==Act.Away)continue;var r=q.Position-p.Position;double ahead=TrafficVector.Dot(r,way);if(ahead<.1)continue;
                    var v=q.Velocity-way*pace;double vv=v.SquareLength;if(vv<.04)continue;double t=-TrafficVector.Dot(r,v)/vv;if(t<=0||t>2.8)continue;
                    var miss=r+v*t;double d=miss.Length,room=q.Bike!=null&&q.Bike.On||p.Bike!=null&&p.Bike.On?1.05:.78;if(d>=room)continue;double side=TrafficVector.Dot(miss,way.Left);
                    // Straight at each other both keep to their right.
                    double to=Math.Abs(side)<.12?-1:side>0?-1:1,near=1-t/2.8;shy+=to*(room-d)*(.5+1.6*near);
                    // Behind somebody slower with no room beside them: at their pace.
                    if(TrafficVector.Dot(q.Velocity,way)>.2&&ahead<1.3&&Math.Abs(TrafficVector.Dot(r,way.Left))<.45)slow=Math.Min(slow,TrafficMath.Clamp(TrafficVector.Dot(q.Velocity,way)/pace+(ahead-.7)*.5,.3,1));
                }
                if(footOut&&!p.Within)Yield(p,way,pace,ref shy);
                p.Shy+=(TrafficMath.Clamp(shy,-.9,.9)-p.Shy)*.35;p.Slows+=(slow-p.Slows)*.35;
            }
            wish=way*(pace*p.Slows)+way.Left*(p.Shy*Math.Min(pace,1.3));
        }
        // Two bodies are never in one place.
        private void Elbows(Person p)
        {
            crowd.Query(p.Position,fallen>0?2.3:.9,close);var push=default(TrafficVector);foreach(int id in close){var q=People[id];if(q==p||q.Within||q.Act==Act.Away)continue;var gap=p.Position-(Lies(q)?Nearest(q,p.Position):q.Position);double d=gap.Length;double room=(p.Bike?.On==true||q.Bike?.On==true) ? .82 : .50;
                if(d<room&&d>1e-4)push+=gap*((room-d)*.6/d);}
            // Nor through the player who stands in the way.
            if(footOut){var gap=p.Position-footAt;double d=gap.Length;if(d<.55&&d>1e-4)push+=gap*((.55-d)*.6/d);}
            double v=push.Length;if(v>1.1*Dt)push*=1.1*Dt/v;
            // Steering is speed limited. Resolve the last bit of contact separately when the
            // player walks faster than that limit, without pushing a walker off the kerb.
            if(footOut)
            {
                var gap=p.Position+push-footAt;
                double distance=gap.Length;
                // A little further out than they touch, or a tub beside them keeps them just out of reach of this.
                if(distance<.62)
                {
                    var normal=distance>1e-5?gap.Normalized:TrafficVector.FromAngle(p.Heading).Left;
                    var correction=normal*Math.Max(0,Math.Min(.53-distance,3*Dt));
                    // Straight in front of somebody who stands they would wait for ever: round them, on the side they are on or else to
                    // the right, and on the other one where there is no room.
                    var way=p.WalkingIntent;double pace=way.Length;
                    if(p.Doing==Doing.Walk&&pace>.3&&TrafficVector.Dot(normal,way)<-.5*pace&&footPace.Length<.3)
                    {
                        way*=1/pace;var side=way.Left*(TrafficVector.Dot(gap,way.Left)>.02?1:-1);
                        // The side with room beside the one who stands, so that they do not turn back half way.
                        bool here=Stands(footAt+side*.56),there=Stands(footAt-side*.56);if(here!=there){if(there)side=side*-1;}else if(!Stands(p.Position+side*.35))side=side*-1;if(Stands(p.Position+side*.35))correction+=side*(.45*Dt);
                    }
                    var target=p.Position+push+correction;
                    if(p.Doing!=Doing.Walk||SpatialCity.Curb(target.X,target.Z,out _,out _)<=-.3)
                    {
                        push+=correction;
                        double closing=TrafficVector.Dot(p.Velocity,normal);
                        if(closing<0&&distance<.53)p.Velocity-=normal*closing;
                    }
                }
            }
            if(push.SquareLength<1e-8)return;var to=p.Position+push;if(p.Doing==Doing.Walk&&SpatialCity.Curb(to.X,to.Z,out _,out _)>-.3)return;p.Position=to;double into=TrafficVector.Dot(p.Velocity,push.Normalized);if(into<0)p.Velocity-=push.Normalized*(into*.5);
        }

        // ---- in twos ----

        private const double Apart_=.74;
        private static TrafficVector Beside(Person p)=>p.Friend.Position+TrafficVector.FromAngle((double.IsNaN(p.Flank)?p.Friend.Heading:p.Flank)+p.Turned)*(Apart_+.16*Math.Abs(Math.Cos(p.Turned)));
        // On which side there is room for two; behind the other one where there is none.
        private void Flanks(Person p,bool road)
        {
            var f=p.Friend;if(double.IsNaN(p.Flank)){p.Flank=f.Heading;if(p.Wing==0)p.Wing=p.Look%4<2?1:-1;p.Turned=p.Wing>0?Math.PI*.5:Math.PI*1.5;}
            double off=Math.IEEERemainder(f.Heading-p.Flank,2*Math.PI),most=(f.Velocity.Length>.3?2.4:1.2)*Dt;p.Flank+=TrafficMath.Clamp(off*Dt*4,-most,most);
            if((steps+p.Look)%10==0&&World.Time>p.Swaps)
            {
                var way=TrafficVector.FromAngle(p.Flank);bool Room(int wing){for(int k=0;k<3;k++){var at=f.Position+way.Left*(wing*Apart_)+way*(k*.7);if(!road&&SpatialCity.Curb(at.X,at.Z,out _,out _)>-.5||Solid(p,at))return false;}return true;}
                int side=p.Wing==0?1:p.Wing,want=Room(side)?side:Room(-side)?-side:0;if(want!=p.Wing){p.Wing=want;p.Swaps=World.Time+(want==0?1.2:2.5);}
            }
            double to=p.Wing>0?Math.PI*.5:p.Wing<0?Math.PI*1.5:Math.PI;p.Turned+=TrafficMath.Clamp(to-p.Turned,-1.6*Dt,1.6*Dt);
        }
        private bool Solid(Person p,TrafficVector at){for(int i=0;i<p.ThingCount;i++)if(FootWorld.Touch(solids.Box(p.Things[i]),at,.28,out _,out _))return true;return false;}

        // ---- bicycles ----

        // The emptiest line along the pavement, looked for now and then.
        private double Lane(Person p,TrafficVector way,TrafficVector road,double inset,double low,double high)
        {
            if(World.Time<p.LaneUntil&&p.Lane>=low&&p.Lane<=high)return p.Lane;p.LaneUntil=World.Time+.5;double best=double.MaxValue,pick=inset;crowd.Query(p.Position,13,close);
            for(double at=low;at<=high+.01;at+=Math.Max(.3,(high-low)/8))
            {
                double cost=Math.Abs(at-inset)*.22+Math.Abs(at-p.Lane)*.12;foreach(int id in close)
                {
                    var q=People[id];if(q==p||q.Within)continue;var r=q.Position-p.Position;double ahead=TrafficVector.Dot(r,way);if(ahead<-.6||ahead>13)continue;
                    // Where they will be when it gets there.
                    double soon=Math.Min(3.5,Math.Max(0,ahead)/3.4);var then=r+q.Velocity*soon;double line=inset-TrafficVector.Dot(then,road),off=Math.Abs(line-at);if(off<1.15)cost+=(1.15-off)*2.2*(1-Math.Max(0,ahead)/15);
                }
                for(int i=0;i<p.ThingCount;i++){var b=solids.Box(p.Things[i]);var m=new TrafficVector((b.Min.x+b.Max.x)*.5,(b.Min.z+b.Max.z)*.5)-p.Position;double ahead=TrafficVector.Dot(m,way);if(ahead<0)continue;double half=(Math.Abs(road.X)>.5?b.Max.x-b.Min.x:b.Max.z-b.Min.z)*.5,off=Math.Abs(inset-TrafficVector.Dot(m,road)-at)-half;if(half<2&&off<.55)cost+=2;}
                if(cost<best){best=cost;pick=at;}
            }
            return p.Lane=pick;
        }
        // People for every ten metres along one side of a block.
        private double Crowded(int block,int from,int to)
        {
            var a=CornerPoint(block,from,.5);var b=CornerPoint(block,to,.5);double l=(b-a).Length;int n=0,parts=Math.Max(1,(int)(l/9));for(int i=0;i<parts;i++){crowd.Query(TrafficVector.Lerp(a,b,(i+.5)/parts),4.5,close);n+=close.Count;}
            return (n*10/Math.Max(9,l)+.15)/Math.Max(1.2,SpatialCity.Blocks[block].Walk-1);
        }
    }
}
