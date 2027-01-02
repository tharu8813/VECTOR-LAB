using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The people of the town who are struck near the player fall with a body of their own: thrown by the
    // car itself, stumbling, putting out their hands. Further away, and for all who were given no figure,
    // it is the recorded fall.
    public sealed partial class CityLife
    {
        public sealed partial class Person
        {
            // While they reel, fall and lie.
            public LivingBody Body{get;internal set;}
            private TownPeople all;
            private TownPeople.Person figure;
            private float size=1;
            // How they look, from whoever draws them.
            public void Embody(TownPeople people,TownPeople.Person who,float scale){all=people;figure=who;size=scale;}
            internal bool Embodied=>figure!=null;
            internal LivingBody Posed(double ground,double speed)
            {
                var local=new TownPeople.Turn[TownPeople.Bones];new FootPose(all,figure).Pose(StrideBefore,speed/size,0,0,local,out var hip);
                return new LivingBody(all,figure,size,Position.X,ground,Position.Z,HeadingBefore,local,hip){Lame=Lame};
            }
        }
        // How far from the player, and how many at once.
        public const double FallsFrom=75;
        public const int FallsMost=6;
        private int tumbling;
        private readonly List<LivingBody.Solid> obstacles=new List<LivingBody.Solid>();
        private readonly int[] obstacleIds=new int[10];
        // Those who kept their feet, and those who were bumped into by the player.
        public int Staggers{get;private set;}
        public int Bumps{get;private set;}
        private static double FloorAt(double x,double z)=>SpatialCity.Height(x,z,out _,out _);
        // Struck in this step, going at that speed before.
        private bool Tumble(Person p,TrafficVector before,TrafficVector push)
        {
            if(!p.Embodied||p.Within||p.InLift||(p.Hub&&p.HubId>=100)||Math.Abs(p.Depth)>.35||(p.Position-Player.Position).Length>FallsFrom&&(!footOut||(p.Position-footAt).Length>FallsFrom))return false;
            tumbling=0;foreach(var q in People)if(q.Body!=null&&!q.Body.Asleep)tumbling++;if(tumbling>=FallsMost)return false;
            var b=p.Posed(FloorAt(p.Position.X,p.Position.Z),before.Length);b.Go(new Vector3((float)before.X,0,(float)before.Z));if(push.SquareLength>0)b.Push(new Vector3((float)push.X,0,(float)push.Z)*73,1.15f);
            b.Wetness=wetness;p.Body=b;p.Lying=0;return true;
        }
        // One step of somebody with such a body. False when they have none.
        private bool Tumbles(Person p)
        {
            var b=p.Body;if(b==null)return false;
            // Put somewhere else meanwhile.
            if((b.Feet-p.Position).SquareLength>9){p.Body=null;return false;}
            var near=b.Middle;obstacles.Clear();int n=solids.Select(near.X,near.Z,1.7f,obstacleIds);for(int i=0;i<n;i++)obstacles.Add(LivingBody.Of(solids.Box(obstacleIds[i])));
            bool under=false;void Hull(TrafficVehicle car,TrafficVector v,double spin,double ground)
            {
                double reach=car.Length*.5+2.2;var gap=car.Position-near;if(gap.SquareLength>reach*reach)return;obstacles.Add(LivingBody.Car(car.Position,car.Heading,v,spin,car.Length*.5,car.Width*.5,ground));
                under|=Math.Abs(TrafficVector.Dot(gap,car.Forward))<car.Length*.5+.2&&Math.Abs(TrafficVector.Cross(car.Forward,gap))<car.Width*.5+.2;
            }
            Hull(Player,Player.Forward*(Player.Speed-reverseSpeed),Player.YawRate,FloorAt(Player.Position.X,Player.Position.Z));
            standing.Query(near,7,close);foreach(int id in close){var car=Cars[id];Hull(car.Body,car.Parked?default:car.Loose?car.Velocity:car.Body.Forward*car.Body.Speed,car.Loose?car.Spin:car.Body.YawRate,car.Ground);}
            b.Pain=p.Hurt?.Limp??0;b.Surround(obstacles);b.Step(Dt,FloorAt);
            p.Position=b.Feet;p.Heading=b.Way;p.Velocity=new TrafficVector(b.Pace.x,b.Pace.z);p.Lying=b.Lying;
            if(b.Risen)
            {
                // From here the recorded way up goes on, from the same place.
                p.Position=b.Stand;p.Heading=b.Heading;p.Velocity=default;p.Lying=1;p.Body=null;return false;
            }
            if(b.Caught){Staggers++;p.Body=null;p.Lying=0;p.Velocity=default;p.Doing=Doing.Walk;p.Since=0;p.Arrived=-1;if(p.Tours||p.Hub){p.On=null;p.Path.Clear();}else p.Path.Insert(0,Off(p));}
            else if(p.Doing==Doing.Down)
            {
                double lies=p.Hurt==null?2.6:Wounds.Lies(p.Hurt.Now,4.5);if(p.Since>lies&&(b.Quiet&&!under||p.Since>lies+10)){b.Rise();p.Doing=Doing.Rise;p.Since=0;}
            }
            Register(p,true);return true;
        }
        // Somebody runs into them: they stumble or go down, and have something to say about it.
        public bool Bump(Person p,TrafficVector push,TrafficVector from)
        {
            if(p.Within||p.InLift||(p.Hub&&p.HubId>=100)||Math.Abs(p.Depth)>.35||p.Body!=null||p.Act==Act.Away||p.Doing==Doing.Down||p.Doing==Doing.Rise||p.Doing==Doing.Aboard||p.Seat>0||p.Bike!=null&&p.Bike.On||p.Cab!=null)return false;
            var way=p.HeadingBefore;p.HeadingBefore=p.Heading;if(!Tumble(p,p.Velocity,push)){p.HeadingBefore=way;return false;}if(p.Act!=Act.None)End(p);p.Doing=Doing.Down;p.Since=0;p.Velocity=push;p.Angry=true;p.Blames=from;if(footOut&&(from-footAt).SquareLength<4)Harms(null,p,false);Bumps++;Register(p,true);return true;
        }
    }
}
