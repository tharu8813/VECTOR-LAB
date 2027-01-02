using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The small things of a street: covers and drains in
    // the road, bins, hydrants, switch boxes, benches and bicycles on the pavement.
    public static partial class SpatialCityScenery
    {
        // Push that a litter bin and a hydrant stand, Ns.
        public const float BinLimit=350,HydrantLimit=2600;

        // Somebody who works in a shop, or stands on the tower. Customers come in from the street. Known once the town is drawn.
        public readonly struct Guest
        {public readonly Vector3 Position;public readonly double Heading;public readonly int Look;public readonly TownPeople.Kind Kind;public readonly bool Staff;public Guest(Vector3 position,double heading,int look,TownPeople.Kind kind,bool staff=false){Position=position;Heading=heading;Look=look;Kind=kind;Staff=staff;}}
        private static readonly List<Guest> guests=new List<Guest>();
        public static IReadOnlyList<Guest> Guests=>guests;

        // Covers and drains in the road, and what stands along the kerb between trees and lamps.
        private static void FurnishKerb(SpatialCity.Link l)
        {
            Vector3 At(double across,double along,float y)=>l.AlongZ?new Vector3((float)(l.At+across),y,(float)along):new Vector3((float)along,y,(float)(l.At+across));
            void Piece(double across,double along,float y0,float y1,float wide,float length,Part part)
            {var c=At(across,along,(y0+y1)*.5f);bits.Add((c,l.AlongZ?new Vector3(wide,y1-y0,length):new Vector3(length,y1-y0,wide),part));}
            void Solid(double across,double along,float wide,float length,float high)
            {var c=At(across,along,0);float x=(l.AlongZ?wide:length)*.5f,z=(l.AlongZ?length:wide)*.5f;poles.Add(new StaticBoxContact(new Vector3(c.x-x,-.5f,c.z-z),new Vector3(c.x+x,Base+high,c.z+z)));}
            double from=l.Begin,to=l.End,half=SpatialCity.Half(l.Kind),bay=SpatialCity.Bay(l.Kind);var dice=new Dice((int)(l.At*31+from*17)+(l.AlongZ?5:0));
            if(to-from<20)return;
            for(double a=from+dice.Range(6,16);a<to-6;a+=dice.Range(26,44))
            {
                // Iron cover in the wheel track or the middle of a lane.
                int side=dice.Next()<.5f?-1:1;double across=side*Math.Min(half-1.2,dice.Range(1.0f,2.4f));
                things.Add(("Cover",At(across,a,0),dice.Next()<.5f?Vector3.forward:Vector3.right));
            }
            if(l.Kind==SpatialCity.Road.Lane)return;
            foreach(int side in new[]{-1,1})for(double a=from+dice.Range(4,14);a<to-4;a+=dice.Range(19,27))
            {
                double across=side*(half-.23);Piece(across,a,-.05f,.005f,.34f,.52f,Part.Metal);Piece(across,a,-.05f,.006f,.28f,.46f,Part.Dark);
                for(int k=-3;k<=3;k++)Piece(across,a+k*.065,-.04f,.0085f,.28f,.018f,Part.Metal);
            }
            // Between the poles, which stand every nine metres.
            int spaces=Math.Max(1,(int)Math.Round((to-from-6)/9.0));double step=(to-from-6)/spaces;
            foreach(int side in new[]{-1,1})
            {
                var there=At(side*(half+1),(from+to)*.5,0);var block=SpatialCity.BlockAt(there.x,there.z);if(block==null||block.Walk<3)continue;
                for(int n=0;n<spaces;n++)
                {
                    double a=from+3+(n+.5)*step;float pick=dice.Next();var foot=At(side*(half+.72),a,Base);if(BridgeApproach(foot)||SpatialCityStation.Clear(foot.x,foot.z)||SpatialCityEntrances.Before(foot.x,foot.z))continue;
                    // The same order on every pavement: stands for bicycles at one end, hydrant or switch box at the other, benches in
                    // between with a bin right beside each, and room to walk everywhere else.
                    bool first=n==0,last=n==spaces-1,rest=!first&&!last&&n%4==1,litter=!first&&!last&&n%4==2,green=!first&&!last&&n%8==4;
                    Vector3 road=l.AlongZ?Vector3.right*-side:Vector3.forward*-side,along_=l.AlongZ?Vector3.forward:Vector3.right;
                    if(litter)
                    {
                        var bin=Pole(foot,.21f,BinLimit);bin.Rods.Add((foot,foot+Vector3.up*.78f,.19f,.21f));bin.Rods.Add((foot+Vector3.up*.78f,foot+Vector3.up*.91f,.225f,.225f));bin.Thing="Bin";bin.Way=along_;
                    }
                    else if(last&&pick<.5f)
                    {
                        var h=Pole(foot,.13f,HydrantLimit);h.Rods.Add((foot,foot+Vector3.up*.60f,.10f,.085f));h.Rods.Add((foot+Vector3.up*.60f,foot+Vector3.up*.74f,.10f,.03f));h.Rods.Add((foot,foot+Vector3.up*.05f,.15f,.15f));
                        var across=l.AlongZ?Vector3.forward:Vector3.right;h.Rods.Add((foot+Vector3.up*.45f-across*.16f,foot+Vector3.up*.45f+across*.16f,.05f,.05f));h.Thing="Hydrant";h.Way=road;
                    }
                    else if(last&&pick<.8f)
                    {
                        Piece(side*(half+.72),a,Base,Base+.1f,.5f,1.12f,Part.Curb);foreach(int e in new[]{-1,1})things.Add(("Cabinet",At(side*(half+.72),a+e*.265,Base+.1f),road*-1));
                        Solid(side*(half+.72),a,.48f,1.08f,1.22f);
                    }
                    else if(green)
                    {
                        foreach(int e in new[]{-1,1}){things.Add(("Planter",At(side*(half+.72),a+e*.47,Base),road*-1));foreach(int f in new[]{-1,0,1})bushes.Add((At(side*(half+.72),a+e*.47+f*.26,Base+.52f),.21f));}
                        Solid(side*(half+.72),a,.44f,1.88f,.7f);
                    }
                    else if(rest)Bench(foot.x,foot.z,-side,l.AlongZ);
                    else if(first&&pick<.6f)
                    {
                        const int count=4;for(int k=0;k<count;k++)Bicycle(At(side*(half+.72),a+(k-(count-1)*.5)*.62,Base),l.AlongZ?Vector3.right*side:Vector3.forward*side,dice);
                        Solid(side*(half+.72),a,.9f,count*.62f,.95f);
                    }
                }
            }
        }
        private static void Bicycle(Vector3 at,Vector3 way,Dice dice)
        {
            var part=dice.Index(4) switch{0=>Part.Red,1=>Part.Panel,2=>Part.Metal,_=>Part.Dark};var side=Vector3.Cross(Vector3.up,way);var lean=side*.09f;
            // Seen from its side: forward, up; leaning on its stand.
            Vector3 P(float f,float u,float s=0)=>at+way*f+Vector3.up*u+lean*u+side*s;
            void Bar(Vector3 a,Vector3 b,float r,Part p,int sides=5)=>bars.Add((a,b,r,r,p,sides));
            foreach(float w in new[]{-.33f,.33f})
            {
                const int n=12;for(int k=0;k<n;k++){double a=2*Math.PI*k/n,b=2*Math.PI*(k+1)/n;Bar(P(w+.29f*(float)Math.Cos(a),.31f+.29f*(float)Math.Sin(a)),P(w+.29f*(float)Math.Cos(b),.31f+.29f*(float)Math.Sin(b)),.016f,Part.Dark,4);}
                for(int k=0;k<4;k++){double a=Math.PI*k/4;float c=.28f*(float)Math.Cos(a),d=.28f*(float)Math.Sin(a);Bar(P(w-c,.31f-d),P(w+c,.31f+d),.0025f,Part.Metal,3);}
            }
            Vector3 seat=P(-.14f,.78f),crank=P(-.03f,.30f),head=P(.24f,.74f);
            Bar(seat,crank,.014f,part);Bar(seat,head,.014f,part);Bar(crank,head,.016f,part);Bar(P(-.33f,.31f),crank,.010f,part);Bar(P(-.33f,.31f),seat,.009f,part);Bar(head,P(.33f,.31f),.012f,part);
            Bar(seat,P(-.15f,.86f),.012f,Part.Metal);Bar(P(-.27f,.88f),P(-.04f,.875f),.04f,Part.Dark);Bar(head,P(.22f,.92f),.012f,Part.Metal);Bar(P(.20f,.92f,-.26f),P(.20f,.92f,.26f),.012f,Part.Dark);Bar(P(-.03f,.30f,-.09f),P(-.03f,.30f,.09f),.012f,Part.Metal);
        }
    }
}
