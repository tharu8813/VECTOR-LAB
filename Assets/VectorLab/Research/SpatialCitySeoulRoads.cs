using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What is painted on roads with many lanes.
    public static partial class SpatialCityScenery
    {
        // One half of such a road: dashes between the lanes that become unbroken before a signal, and arrows in the lanes there.
        private static void WideLines(SpatialCity.Link l,int s,Action<double,double,double,double,RefinedDrivingTrack.MarkKind> line,List<RefinedDrivingTrack.Mark> list)
        {
            const double solid=26;const RefinedDrivingTrack.MarkKind white=RefinedDrivingTrack.MarkKind.White;
            double from=l.Begin,to=l.End,wide=SpatialCity.Width(l.Kind);int lanes=SpatialCity.Lanes(l.Kind);
            // Cars keep right: on this half they go up where s has the sign of the right side.
            bool up=s==(l.AlongZ?1:-1);var ahead=up?l.B:l.A;bool halts=ahead.Signalled&&to-from>solid*2;
            double a0=from+(halts&&!up?solid:0),a1=to-(halts&&up?solid:0);
            for(int n=1;n<lanes;n++)
            {
                for(double a=a0+2;a+3<a1;a+=8)line(s*wide*n,a,a+3,.12,white);
                if(halts)line(s*wide*n,up?a1:from,up?to:a0,.12,white);
            }
            if(to-from<10)return;
            int onward=l.AlongZ?up?1:3:up?0:2;bool straight=ahead.Arm[onward],left=ahead.Arm[(onward+1)%4]&&!ahead.Divided,right=ahead.Arm[(onward+3)%4];
            if(!straight&&!left&&!right)return;
            bool uturn=ahead.Arrows&&lanes>=3;
            bool rightOnly=ahead.Signalled&&lanes>=4&&straight&&right;
            int parts=0;if(!straight){int into=SpatialCity.Lanes(l.AlongZ?ahead.AlongX:ahead.AlongZ);parts=Math.Max(1,Math.Min(into,lanes-lanes/3));}
            double way=up?1:-1;
            if(uturn&&to-from>=16)
            {
                // Korean white dashed U-turn zone marking along the inner centerline edge before the stop line.
                double zoneEnd=(up?to:from)-way*2.5,zoneStart=zoneEnd-way*Math.Min(14,Math.Max(4,to-from-6));
                double lo=Math.Min(zoneStart,zoneEnd),hi=Math.Max(zoneStart,zoneEnd);
                for(double a=lo;a+1.0<=hi;a+=2.0)line(s*.28,a,a+1.0,.15,white);
            }
            double firstBack=Math.Min(7.0,(to-from)*.42);
            var backs=to-from>=42?new[]{7.0,19.0}:new[]{firstBack};
            foreach(double back in backs)for(int n=0;n<lanes;n++)
            {
                // As the lanes of the traffic lead on.
                bool goes=straight&&(n>0||!left||!ahead.Arrows)&&!(rightOnly&&n==lanes-1),toLeft=left&&(straight?n==0:n<parts),toRight=right&&(straight?n==lanes-1:n>=parts||!left);
                PaintArrow(list,l,s*wide*(n+.5),(up?to:from)-way*back,way,goes,toLeft,toRight,uturn&&n==0);
            }
        }
        // Directional lane arrows on all 1- and 2-lane streets (including alleys, bends, and unsignalized junctions).
        private static void ApproachArrows(SpatialCity.Link l,int s,List<RefinedDrivingTrack.Mark> list)
        {
            double from=l.Begin,to=l.End,wide=SpatialCity.Width(l.Kind);int lanes=SpatialCity.Lanes(l.Kind);
            if(to-from<10)return;
            bool up=s==(l.AlongZ?1:-1);var ahead=up?l.B:l.A;
            int onward=l.AlongZ?up?1:3:up?0:2;
            bool straight=ahead.Arm[onward],left=ahead.Arm[(onward+1)%4]&&!ahead.Divided,right=ahead.Arm[(onward+3)%4];
            if(!straight&&!left&&!right)return;
            double way=up?1:-1;
            double firstBack=Math.Min(7.0,(to-from)*.42);
            var backs=to-from>=42?new[]{7.0,19.0}:new[]{firstBack};
            foreach(double back in backs)for(int n=0;n<lanes;n++)
            {
                bool goes=straight,toLeft=left&&n==0,toRight=right&&n==lanes-1;
                PaintArrow(list,l,s*wide*(n+.5),(up?to:from)-way*back,way,goes,toLeft,toRight);
            }
        }
        // A green board over the outer lanes that tells where the next crossing leads. The pictures count from the east to the left.
        private static void Overhead(SpatialCity.Link l)
        {
            double half=SpatialCity.Half(l.Kind),from=l.Begin,to=l.End;if(to-from<64||l.Kind!=SpatialCity.Road.Boulevard&&(l.A.Id+l.B.Id)%2!=0)return;
            foreach(bool up in new[]{true,false})
            {
                var ahead=up?l.B:l.A;if(!ahead.Signalled||ahead.Arms<4)continue;
                // Halfway between two of the trees and lamps beside the road.
                int spaces=Math.Max(1,(int)Math.Round((to-from-6)/9.0)),n=Math.Max(1,(int)Math.Round((to-from-6-46)/(to-from-6)*spaces));double along=from+3+(up?n+.5:spaces-n-.5)*(to-from-6)/spaces;
                int side=(l.AlongZ?1:-1)*(up?1:-1);var way=l.AlongZ?new Vector3(0,0,up?-1:1):new Vector3(up?-1:1,0,0);
                Vector3 At(double across,float y)=>(l.AlongZ?new Vector3((float)(l.At+side*across),Base,(float)along):new Vector3((float)along,Base,(float)(l.At+side*across)))+Vector3.up*y;
                var post=Pole(At(half+.75,0),.15f,SignalLimit);post.Rods.Add((At(half+.75,0),At(half+.75,8.1f),.15f,.11f));
                foreach(float y in new[]{6.3f,7.6f})post.Rods.Add((At(half+.75,y),At(half-5.6,y),.075f,.06f));
                post.Boards.Add(new Board(At(half-3.5,6.95f)+way*.13f,way,Plate.Overhead,l.AlongZ?up?1:3:up?0:2,5));
            }
        }
        private static void PaintArrow(List<RefinedDrivingTrack.Mark> list,SpatialCity.Link l,double across,double along,double way,bool goes,bool left,bool right,bool uturn=false)
        {
            // In the eyes of the driver: to the right and ahead; the turn is counted from ahead to the right.
            void Bar(double x,double y,double wide,double length,double turn)
            {
                double side=l.AlongZ?way:-way,u=l.At+across+side*x,v=along+way*y;
                if(l.AlongZ?InUnderpass(u,v):InUnderpass(v,u))return;
                float yaw=(float)((l.AlongZ?way>0?0:180:way>0?90:270)+turn);
                list.Add(l.AlongZ?new RefinedDrivingTrack.Mark((float)u,(float)v,(float)wide,(float)length,RefinedDrivingTrack.MarkKind.White,yaw):new RefinedDrivingTrack.Mark((float)v,(float)u,(float)wide,(float)length,RefinedDrivingTrack.MarkKind.White,yaw));
            }
            if(uturn)
            {
                // Combined Korean Left + U-turn (or pure U-turn) lane marking: rising right stem, left branch at top, U-turn arch dropping on the left.
                double sx=left?.18:.24;
                Bar(sx,-.65,.16,goes?3.4:2.4,0);
                if(goes)foreach(int e in new[]{-1,1})Bar(sx+e*.21,.9,.15,.85,-e*32);
                if(left)
                {
                    Bar(sx-.42,.38,.16,.92,-90);
                    foreach(int q in new[]{-1,1})Bar(sx-.72,.38+q*.2,.15,.68,-(90+q*36));
                }
                // U-turn 180-degree loop arching left and pointing backward.
                Bar(sx-.16,-.22,.15,.44,-45);
                Bar(sx-.38,-.08,.15,.42,-90);
                Bar(sx-.60,-.22,.15,.44,45);
                Bar(sx-.74,-.78,.16,.95,0);
                foreach(int e in new[]{-1,1})Bar(sx-.74+e*.20,-1.18,.15,.65,e*34);
                return;
            }
            Bar(0,-1.1,.16,goes?3.4:1.6,0);
            if(goes)foreach(int e in new[]{-1,1})Bar(e*.21,.45,.15,.85,-e*32);
            foreach(int e in new[]{-1,1})
            {
                if(!(e<0?left:right))continue;
                Bar(e*.42,-.35,.16,.98,e*90);foreach(int q in new[]{-1,1})Bar(e*.72,-.35+q*.2,.15,.7,e*(90+q*36));
            }
        }
        // Korean white dashed curved left-turn guide lines inside signalized multi-lane intersections.
        private static void LeftTurnGuides(List<RefinedDrivingTrack.Mark> list)
        {
            const RefinedDrivingTrack.MarkKind white=RefinedDrivingTrack.MarkKind.White;
            double[] ax={1,0,-1,0},az={0,1,0,-1};
            foreach(var c in SpatialCity.Crossings)
            {
                if(!c.Signalled||c.OnRing||c.Arms<3)continue;
                double d=Math.Max(3.5,c.Stop-SpatialCity.CrosswalkNear-.6);
                for(int inArm=0;inArm<4;inArm++)
                {
                    int onward=(inArm+2)%4,outArm=(inArm+3)%4;
                    if(!c.Arm[inArm]||!c.Arm[outArm])continue;
                    var inRoad=inArm%2==1?c.AlongZ:c.AlongX;
                    var outRoad=outArm%2==1?c.AlongZ:c.AlongX;
                    int inLanes=SpatialCity.Lanes(inRoad),outLanes=SpatialCity.Lanes(outRoad);
                    if(Math.Max(inLanes,outLanes)<2)continue;
                    double inWide=SpatialCity.Width(inRoad),outWide=SpatialCity.Width(outRoad);
                    int turnLanes=c.Arm[onward]?1:Math.Max(1,Math.Min(outLanes,inLanes-inLanes/3));
                    // Direction of travel entering from inArm and exiting along outArm; right-hand normals for keep-right lanes.
                    double idx=-ax[inArm],idz=-az[inArm],irx=idz,irz=-idx;
                    double odx=ax[outArm],odz=az[outArm],orx=odz,orz=-odx;
                    for(int k=0;k<=turnLanes;k++)
                    {
                        double inOff=k==0?.26:k*inWide;
                        double outOff=k==0?.26:Math.Min(k,outLanes)*outWide;
                        double p0x=c.X+ax[inArm]*d+irx*inOff,p0z=c.Z+az[inArm]*d+irz*inOff;
                        double p2x=c.X+ax[outArm]*d+orx*outOff,p2z=c.Z+az[outArm]*d+orz*outOff;
                        double a=(p2x-p0x)*idx+(p2z-p0z)*idz;
                        if(a<2)continue;
                        double p1x=p0x+idx*a,p1z=p0z+idz*a;
                        // Estimate arc length and place evenly spaced curved dashes.
                        double approx=Math.Sqrt((p1x-p0x)*(p1x-p0x)+(p1z-p0z)*(p1z-p0z))+Math.Sqrt((p2x-p1x)*(p2x-p1x)+(p2z-p1z)*(p2z-p1z));
                        int dashes=Math.Max(4,(int)Math.Round(approx*.78/1.85));
                        for(int i=0;i<dashes;i++)
                        {
                            double t=(i+.5)/dashes,u=1-t;
                            double x=u*u*p0x+2*u*t*p1x+t*t*p2x,z=u*u*p0z+2*u*t*p1z+t*t*p2z;
                            if(SpatialCityScenery.InUnderpass(x,z))continue;
                            double tx=2*u*(p1x-p0x)+2*t*(p2x-p1x),tz=2*u*(p1z-p0z)+2*t*(p2z-p1z);
                            float yaw=(float)(Math.Atan2(tx,tz)*180/Math.PI);
                            list.Add(new RefinedDrivingTrack.Mark((float)x,(float)z,.13f,.85f,white,yaw));
                        }
                    }
                }
            }
        }
    }
}
