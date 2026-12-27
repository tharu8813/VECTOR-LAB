using System;
using UnityEngine;

namespace VectorLab.Research
{
    // What keeps a car from rolling on for a hundred metres after a crash. A hard blow puts on the brakes, as the
    // multi-collision brake of newer cars does, until the car stands or the driver drives on. And a wheel that was
    // bent or pushed out of its place rubs on what is round it. Chosen for the game, not measured on a car.
    public sealed class SpatialCrashStop
    {
        // Change of speed over the ground within a tenth of a second that counts as a crash, m/s: twice what full brakes do.
        // Or a wheel that begins to drag with so much more of its load.
        public const float Blow=2.2f;public const double Ruined=.1;
        // Of the weight: how hard it brakes, and what one ruined wheel drags at most of what stands on it.
        public const double Brakes=.45,Rubs=.3;
        // Seconds on the throttle after which the driver has taken over.
        private const float TakesOver=1;
        private const int Window=12;
        private readonly Vector3[] was=new Vector3[Window];
        private int seen;
        private float drove,stood;
        private double dragged;
        public bool Active { get; private set; }
        public void Reset(){seen=0;drove=stood=0;dragged=0;Active=false;}
        // Rub is that of the worst wheel. Before a tick; true while the brakes are to be on.
        public bool Step(Vector3 velocity,double rub,bool pedal,float dt)
        {
            velocity.y=0;var before=was[seen%Window];was[seen%Window]=velocity;
            bool ruined=rub>dragged+Ruined;if(ruined)dragged=rub;
            if(++seen>Window&&(ruined||(velocity-before).magnitude>Blow)){Active=true;drove=stood=0;}
            if(!Active)return false;
            if(pedal)drove+=dt;stood=velocity.magnitude<.2f?stood+dt:0;
            if(drove>TakesOver||stood>.5f)Active=false;
            return Active&&!pedal;
        }
        // Share of its load that a wheel drags with: turned, leaning or pushed along the car.
        public static double Rub(double toe,double lean,double along)=>
            Rubs*Math.Min(1,Math.Max(0,Math.Abs(toe)-.015)/.145+Math.Max(0,Math.Abs(lean)-.015)/.12+Math.Max(0,Math.Abs(along)-.06)/.2);
    }
}
