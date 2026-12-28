using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The player struck: from then on the body itself falls, stumbles or keeps its feet, until it
    // stands again or lies ready for the recorded way up.
    public sealed partial class FootPlayer
    {
        // Makes a body out of the figure as it is seen now. Null: the recorded fall.
        public Func<FootPlayer,double,LivingBody> Flesh;
        public LivingBody Body { get; private set; }
        // How often a blow did not bring them down.
        public int Staggers { get; private set; }
        public double Wetness;
        private readonly List<LivingBody.Solid> obstacles=new List<LivingBody.Solid>();
        private int gathered;
        // Before the knock changes anything. A car pushes by itself, everything else needs a push.
        private void Embody(TrafficVector push,double speed,bool car,FootWorld world)
        {
            Body=null;if(Flesh==null)return;double ground=(world?.Ground(Position.X,Position.Z)??double.NaN)+Lift;Body=Flesh(this,ground);if(Body==null)return;
            Body.Lame=1;Body.Wetness=Wetness;Body.Go(new Vector3((float)Velocity.X,(float)(InAir?rises:0),(float)Velocity.Z));if(!car){Body.Push(new Vector3((float)push.X,0,(float)push.Z)*73,1.15f);if(speed>=4)Body.Topple();}
            Lift=LiftBefore=0;rises=0;Dip=0;gathered=0;
        }
        private void Fall(FootWorld world)
        {
            var b=Body;var near=b.Middle;double level=world.Ground(near.X,near.Z);
            // The walls round about change little within a few ticks, the cars every time.
            if(gathered--<=0){walls.Clear();foreach(var s in world.Solids(near,1.7,level))walls.Add(LivingBody.Of(s));gathered=5;}
            obstacles.Clear();obstacles.AddRange(walls);foreach(var h in world.Hulls)if((h.At-near).Length<h.HalfLength+2.2)obstacles.Add(LivingBody.Car(h.At,h.Heading,h.Velocity,h.Spin,h.HalfLength,h.HalfWidth,world.Ground(h.At.X,h.At.Z)));
            b.Out=Out;b.Pain=Limp;b.Surround(obstacles);b.Step(Dt,world.Ground);
            Position=b.Feet;Heading=b.Way;Velocity=new TrafficVector(b.Pace.x,b.Pace.z);Lying=b.Lying;Speed=0;effort=0;Spin=Drive=Bend=0;Gaze=0;
            if(b.Risen){Position=b.Stand;Heading=b.Heading;Velocity=default;Lying=1;Body=null;State=Doing.Rise;return;}
            if(b.Caught&&!Out){Staggers++;Position=b.Middle;Body=null;State=Doing.Upright;Lying=0;Since=0;effort=0;return;}
            if(State==Doing.Down&&!Out&&Since>Stays&&(b.Quiet&&!Covered(world)||Since>12+Stays-Lies)){b.Rise();State=Doing.Rise;Since=0;}
        }
        private readonly List<LivingBody.Solid> walls=new List<LivingBody.Solid>();
        // Whoever they run into gives way, and takes some of the speed.
        private void Barge(CityLife.Person other,CityLife life)
        {
            var gap=other.Position-Position;double d=gap.Length;if(d<1e-6)return;double into=TrafficVector.Dot(Velocity-other.Velocity,gap*(1/d));if(into<3||!life.Bump(other,gap*(into*.62/d),Position))return;
            Velocity*=.6;effort*=.6;
        }
    }
}
