using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The way to places in the town, its picture, and a car that is set down facing another way.
    public static class TownGuideChecks
    {
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Guide: "+m);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        public static void Ways()
        {
            var network=CityLife.Streets();var guide=new TownGuide(network);var dice=new TrafficRandom(3);int done=0,turnsSeen=0,again=0;double longest=0,slowest=0;string where="";
            var goals=new List<TrafficVector>();foreach(var s in SpatialCityStation.Sites)goals.Add(new TrafficVector(s.Edge-10,s.Middle));foreach(var p in SpatialCityPlaces.All)if(p.Id%37==0)goals.Add(new TrafficVector(p.At.x,p.At.z));
            var clock=new System.Diagnostics.Stopwatch();
            for(int k=0;k<120;k++)
            {
                RoadLane lane;do lane=network.Lanes[dice.Index(network.Lanes.Count)];while(lane.IsConnector||lane.Length<30);double s=dice.Range(5,lane.Length-5);
                var at=lane.PointAt(s);double heading=lane.DirectionAt(s).Angle;var goal=goals[k%goals.Count];
                clock.Restart();bool ok=guide.Start(goal,at,heading,false);slowest=Math.Max(slowest,clock.Elapsed.TotalMilliseconds);Require(ok,F($"A way from {at.X:F0} {at.Z:F0} to {goal.X:F0} {goal.Z:F0}"));
                // The line keeps to the road and has no jumps.
                for(int i=0;i+2<guide.Line.Count;i++)
                {
                    var a=guide.Line[i];var b=guide.Line[i+1];if(SpatialCity.Curb(a.X,a.Z,out _,out _)<-.6)where=F($"beside the road {a.X:F1} {a.Z:F1}");
                    if((b-a).Length>9&&SpatialCity.Curb((a.X+b.X)/2,(a.Z+b.Z)/2,out _,out _)<-.6)where=F($"across a block {a.X:F1} {a.Z:F1} to {b.X:F1} {b.Z:F1}");
                }
                Require(where=="",where);longest=Math.Max(longest,guide.Left);int number=guide.Number;
                // Follow it; every fourth driver misses a turn first.
                bool miss=k%4==3;var pos=guide.Line[0];int seg=0;double left=guide.Left;
                for(int step=0;step<20000&&guide.Active;step++)
                {
                    if(guide.Number!=number){number=guide.Number;again++;seg=0;pos=guide.Line[0];if(!miss)break;miss=false;}
                    if(miss&&step>40&&guide.Next!=TownGuide.Turn.Arrive){pos+=TrafficVector.FromAngle(heading)*1.5;guide.Step(pos,heading,10,false,.1);if(step>400){miss=false;seg=guide.Segment;}continue;}
                    double go=1.5;while(go>0&&seg+1<guide.Line.Count){var d=guide.Line[seg+1]-pos;double l=d.Length;if(l<=go){pos=guide.Line[seg+1];go-=l;seg++;}else{heading=d.Angle;pos+=d*(go/l);go=0;}}
                    if(guide.Next==TownGuide.Turn.Left||guide.Next==TownGuide.Turn.Right)turnsSeen++;guide.Step(pos,heading,10,false,.1);
                }
                if(guide.Arrived)done++;else where=F($"{at.X:F0} {at.Z:F0} to {goal.X:F0} {goal.Z:F0} left {guide.Left:F0} at {pos.X:F0} {pos.Z:F0} on {guide.Goal.X:F0}");
            }
            Require(done==120&&turnsSeen>200&&again>10,F($"{done} of 120 arrive, {again} new ways, {where}"));
            // On foot, whichever way one looks.
            Require(guide.Start(goals[0],new TrafficVector(-10,40),1,true)&&guide.Left>100,"On foot");
            Debug.Log(F($"VECTOR LAB TOWN GUIDE PASS | 120 drives, longest {longest:F0} m, {again} new ways after a missed turn, worked out in at most {slowest:F1} ms"));
        }
        // What is said on real ways: every turn when it comes, nothing twice, not all the time.
        public static void Words()
        {
            var network=CityLife.Streets();var dice=new TrafficRandom(8);var goals=new List<TrafficVector>();foreach(var p in SpatialCityPlaces.All)if(p.Id%41==0)goals.Add(new TrafficVector(p.At.x,p.At.z));
            int turns=0,told=0,said=0;double shortest=99;string sample="";bool korean=true;
            for(int k=0;k<40;k++)
            {
                RoadLane lane;do lane=network.Lanes[dice.Index(network.Lanes.Count)];while(lane.IsConnector||lane.Length<30);var pos=lane.PointAt(8);double heading=lane.DirectionAt(8).Angle;
                var guide=new TownGuide(network);var words=new GuideWords();korean=k%5!=4;Require(guide.Start(goals[k%goals.Count],pos,heading,false),"A way");pos=guide.Line[0];int seg=0,number=guide.Number;double speed=k%2==0?13.9:7,last=-9,time=0;string before="";bool begun=false,ended=false,close=false;var was=guide.Next;double wasIn=guide.NextIn;
                for(int i=0;i<40000&&!ended;i++)
                {
                    string text=words.Step(guide,speed,false,korean,.1);
                    if(text!=null)
                    {
                        if(k==0)sample+=F($" [{time:F0} s, {guide.NextIn:F0} m: {text}]");Require(text!=before,"Twice: "+text);if(begun&&guide.Active)shortest=Math.Min(shortest,time-last);
                        if(!begun)Require(text.Contains(korean?"시작":"started"),"First: "+text);begun=true;before=text;last=time;said++;if(guide.NextIn<Math.Max(45,speed*5.5)+20)close=true;if(!guide.Active)ended=true;
                    }
                    if(!guide.Active){if(!ended)break;continue;}
                    if(guide.Number!=number)break;
                    double go=speed*.1;while(go>0&&seg+1<guide.Line.Count){var d=guide.Line[seg+1]-pos;double l=d.Length;if(l<=go){pos=guide.Line[seg+1];go-=l;seg++;}else{heading=d.Angle;pos+=d*(go/l);go=0;}}
                    guide.Step(pos,heading,speed,false,.1);time+=.1;
                    // One turn is behind: was it announced?
                    if(guide.Next!=was||guide.NextIn>wasIn+15){if(was!=TownGuide.Turn.Straight&&was!=TownGuide.Turn.None){turns++;if(close)told++;}close=false;before="";}was=guide.Next;wasIn=guide.NextIn;
                }
                Require(guide.Number!=number||ended,"The end is told");
            }
            Require(turns>60&&told>=turns-2&&shortest>1,F($"{told} of {turns} turns told"));Debug.Log(F($"VECTOR LAB GUIDE WORDS PASS | {told} of {turns} turns told in {said} sentences, shortest pause {shortest:F1} s |{sample}"));
        }
        // The big city too, which is what players see.
        public static void Picture(){Picture(true);SpatialCity.Use(SpatialCity.Plan.Seoul);try{Picture(false);}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
        private static void Picture(bool old)
        {
            var clock=System.Diagnostics.Stopwatch.StartNew();var p=TownPicture.Paint();int w=TownPicture.Width,h=TownPicture.Height;Require(p.Length==w*h*4,"Size");
            int Red(double x,double z){int i=(int)((x-TownPicture.X0)*TownPicture.Metre),k=(int)((z-TownPicture.Z0)*TownPicture.Metre);return p[(k*w+i)*4];}
            var file=Environment.GetEnvironmentVariable("VECTOR_LAB_MAP");if(!string.IsNullOrEmpty(file)){using var o=System.IO.File.Create(file);var head=System.Text.Encoding.ASCII.GetBytes($"P6\n{w} {h}\n255\n");o.Write(head,0,head.Length);for(int y=h-1;y>=0;y--)for(int x=0;x<w;x++)o.Write(p,(y*w+x)*4,3);}
            if(old)Require(Red(-4,20)>100&&Red(-214,-100)<100,F($"Road and houses {Red(-4,20)} {Red(-214,-100)}"));for(int i=3;i<p.Length;i+=4)Require(p[i]==255,"Opaque");
            Debug.Log(F($"VECTOR LAB TOWN PICTURE PASS | {w} x {h} in {clock.ElapsedMilliseconds} ms"));
        }
        // The same drive in all four directions.
        public static void Facing()
        {
            string text="";double first=0;
            for(int q=0;q<4;q++)
            {
                var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,car:CarSpec.For("Gourami"),road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad());
                s.Face(q);var way=q==0?Vector3.forward:q==1?Vector3.left:q==2?Vector3.back:Vector3.right;s.Relocate(0,60);
                var from=s.Center;Require(Vector3.Dot(s.Heading,way)>.999f,F($"Faces {s.Heading.x:F2} {s.Heading.z:F2}"));
                for(int i=0;i<360;i++)s.Step(new RefinedSpatialDrivingSession.Input(gas:true));
                var gone=s.Center-from;double ahead=Vector3.Dot(gone,way),aside=Vector3.Cross(way,gone).y;if(q==0)first=ahead;text+=F($" {ahead:F2} m, {aside:F2} m aside;");
                Require(ahead>3&&Math.Abs(ahead-first)<.25&&Math.Abs(aside)<.35&&s.Rig.DetachedWheelCount==0,"Drives the same way:"+text);
            }
            Debug.Log("VECTOR LAB TOWN FACING PASS |"+text);
        }
    }
}
