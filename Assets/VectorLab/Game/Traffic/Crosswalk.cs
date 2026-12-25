using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // A marked crossing from kerb to kerb. The map puts it down, the city tells who is
    // on it or waits at it, drivers read it.
    public sealed class Crosswalk
    {
        public int Id;
        // Where people stand before they step onto the road.
        public TrafficVector A,B;
        public double HalfWidth=2;
        public bool Signalled;
        // With a signal: people may start or are still on their way.
        public bool Open;
        public readonly List<TrafficVehicle> People=new List<TrafficVehicle>();
        // When somebody last stepped off the kerb, so that no two do it in the same moment.
        public double LastStart=-10;
        public double Length=>(B-A).Length;
        public TrafficVector Way=>(B-A).Normalized;
        public TrafficVector Middle=>(A+B)*.5;
    }
    // The part of a lane that lies on a crossing, in metres along the lane, and
    // how far from A the middle of the lane crosses it.
    public readonly struct CrosswalkSpan
    {
        public readonly Crosswalk At;
        public readonly double From,To,Across;
        public CrosswalkSpan(Crosswalk at,double from,double to,double across){At=at;From=from;To=to;Across=across;}
    }
}
