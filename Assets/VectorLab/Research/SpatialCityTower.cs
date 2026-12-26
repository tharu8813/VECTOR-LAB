using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The tower on Namsan from the inside: a round hall at its foot, a lift that really goes up through the shaft, and the round deck
    // with its windows. "a" runs to the right for somebody who comes in, "b" further into the house, both from the middle of the tower;
    // heights are metres over the place at the top of the hill.
    public static class SpatialCityTower
    {
        // Half the width of both rooms, their floors and how high they are.
        public const float Wide=11.3f,Low=.52f,High=82.35f,LobbyTall=3.8f,DeckTall=3.6f,Way=High-Low;
        // The walls round the lift, the cabin in them, and half its door.
        public const float Core=1.75f,Car=1.4f,Gap=.62f,DoorHigh=2.2f,CarTall=2.5f;
        // The way in: half the width of the door, and where the steps before it begin and end.
        public const float Entry=.96f,EntryHigh=2.6f,StepIn=13.02f,StepOut=14.5f,StepWide=2.3f,Fence=10.55f;
        // The back of the shaft is glass between these heights.
        public const float GlassLow=9.7f,GlassHigh=75;
        private static object known;
        private static Vector3 top,right,into;
        public static bool Here=>SpatialCityHill.Here;
        private static void Know()
        {
            var p=SpatialCityHill.Points;if(ReferenceEquals(p,known))return;known=p;walls.Clear();lids.Clear();things.Clear();Lift=new TowerLift();if(p==null)return;
            var end=p[p.Length-1];float l=(float)Math.Sqrt(end.Dx*end.Dx+end.Dz*end.Dz);into=new Vector3((float)end.Dx/l,0,(float)end.Dz/l);right=new Vector3(into.z,0,-into.x);
            top=new Vector3((float)SpatialCityHill.PeakX,(float)SpatialCityHill.Top+SpatialCityScenery.Base,(float)SpatialCityHill.PeakZ);Build();
        }
        public static Vector3 Top{get{Know();return top;}}
        public static Vector3 Right{get{Know();return right;}}
        public static Vector3 Into{get{Know();return into;}}
        public static TowerLift Lift{get;private set;}=new TowerLift();
        public static Vector3 At(float a,float b,float y=0){Know();return top+right*a+into*b+Vector3.up*y;}
        public static Vector3 Turn(Vector3 way)=>Right*way.x+Vector3.up*way.y+Into*way.z;
        public static void Local(double x,double z,out float a,out float b){Know();float dx=(float)x-top.x,dz=(float)z-top.z;a=dx*right.x+dz*right.z;b=dx*into.x+dz*into.z;}
        public static bool Near(double x,double z,double reach=0){if(!Here)return false;double dx=x-SpatialCityHill.PeakX,dz=z-SpatialCityHill.PeakZ,r=StepOut+reach;return dx*dx+dz*dz<r*r;}

        // ---- Where somebody is ----

        public enum Place { Outside, Lobby, Lift, Deck }
        public static Place Of(double x,double y,double z)
        {
            if(!Near(x,z))return Place.Outside;Local(x,z,out float a,out float b);float h=(float)y-top.y;if(Math.Abs(a)<Core&&b<Core&&b>-Core+.2f)return Place.Lift;
            return a*a+b*b>Wide*Wide?Place.Outside:h>High*.5f?Place.Deck:Place.Lobby;
        }
        // The floor under somebody at that height, NaN where the ground of the hill counts.
        public static double Floor(double x,double y,double z,out double dx,out double dz)
        {
            dx=dz=0;if(!Near(x,z))return double.NaN;Local(x,z,out float a,out float b);double h=y-top.y;
            if(Math.Abs(a)<Core&&Math.Abs(b)<Core&&Math.Abs(h-Low-Lift.Rise)<1.3)return top.y+Low+Lift.Rise;
            double r=Math.Sqrt(a*a+b*b);if(h>High*.5)return r<Wide?top.y+High:double.NaN;
            if(r<StepIn)return top.y+Low;if(b>0||Math.Abs(a)>StepWide||-b>StepOut)return double.NaN;
            // The steps before the door as a ramp.
            double k=(StepOut+b)/(StepOut-StepIn);k=Math.Max(0,Math.Min(1,k));double rise=k>0&&k<1?Low/(StepOut-StepIn):0;dx=into.x*rise;dz=into.z*rise;return top.y+Low*k;
        }

        // ---- What is solid ----

        private static readonly List<StaticBoxContact> walls=new List<StaticBoxContact>(),lids=new List<StaticBoxContact>();
        private static readonly List<Indoor.Thing> things=new List<Indoor.Thing>();
        public static IReadOnlyList<Indoor.Thing> Things{get{Know();return things;}}
        private static StaticBoxContact Box(float a0,float a1,float b0,float b1,float y0,float y1)=>StaticBoxContact.Turned(top+right*((a0+a1)*.5f)+into*((b0+b1)*.5f)+Vector3.up*((y0+y1)*.5f),new Vector3((a1-a0)*.5f,(y1-y0)*.5f,(b1-b0)*.5f),right);
        public static ShopRooms Room(bool deck,bool plan)=>new ShopRooms(deck?ShopRooms.Fit.TowerDeck:ShopRooms.Fit.TowerLobby,Wide*2,Wide*2,deck?DeckTall:LobbyTall,deck?4177:1291,0,false,false,plan);
        private static void Build()
        {
            void Ring(float r,float thick,float y0,float y1,bool open)
            {
                for(int i=open?1:0;i<36;i++)
                {
                    double t=i*Math.PI/18;var out_=right*(float)Math.Sin(t)-into*(float)Math.Cos(t);
                    walls.Add(StaticBoxContact.Turned(top+out_*r+Vector3.up*((y0+y1)*.5f),new Vector3(r*.0888f,(y1-y0)*.5f,thick),right*(float)Math.Cos(t)+into*(float)Math.Sin(t)));
                }
            }
            Ring(Wide-.02f,.12f,-.5f,Low+LobbyTall,true);Ring(Fence+.12f,.12f,High-.4f,High+DeckTall,false);walls.Add(Box(-1.1f,1.1f,-Wide-.1f,-Wide+.14f,EntryHigh,Low+LobbyTall));
            const float up=High+DeckTall+1,c=Core,k=Car;walls.Add(Box(-c,-k,-c,c,-1,up));walls.Add(Box(k,c,-c,c,-1,up));walls.Add(Box(-c,c,k,c,-1,up));walls.Add(Box(-c,-Gap,-c,-k,-1,up));walls.Add(Box(Gap,c,-c,-k,-1,up));
            // Between the two floors there is no door.
            walls.Add(Box(-Gap,Gap,-c,-k,Low+DoorHigh,High-.05f));walls.Add(Box(-Gap,Gap,-c,-k,High+DoorHigh,up));
            lids.Add(Box(-Wide,Wide,-Wide,-c,Low+LobbyTall,High-.02f));lids.Add(Box(-Wide,Wide,c,Wide,Low+LobbyTall,High-.02f));lids.Add(Box(-Wide,-c,-c,c,Low+LobbyTall,High-.02f));lids.Add(Box(c,Wide,-c,c,Low+LobbyTall,High-.02f));lids.Add(Box(-Wide,Wide,-Wide,Wide,High+DeckTall,up));
            foreach(bool deck in new[]{false,true})
            {
                var plan=Room(deck,true);float y=deck?High:Low;foreach(var b in plan.Blocks)walls.Add(Box(b.X0-Wide,b.X1-Wide,b.Z0-Wide,b.Z1-Wide,y+b.Y0,y+b.Y1));
                foreach(var s in plan.Spots)if(!s.Staff&&s.Kind!=TownPeople.Kind.Sit)walls.Add(Box(s.X-Wide-.15f,s.X-Wide+.15f,s.Z-Wide-.15f,s.Z-Wide+.15f,y,y+1.7f));
                foreach(var p in plan.Points)
                {
                    var t=new Indoor.Thing{What=p.What,At=top+right*(p.At.x-Wide)+into*(p.At.z-Wide)+Vector3.up*(y+p.At.y),Way=right*p.Way.x+into*p.Way.z,Arg=p.Arg,Room=-1};
                    if(p.What==ShopRooms.Use.Seat)foreach(var s in plan.Spots)if(s.Kind==TownPeople.Kind.Sit&&Math.Abs(s.X-p.At.x)<.3f&&Math.Abs(s.Z-p.At.z)<.3f)t.Taken=true;things.Add(t);
                }
            }
        }
        // The box before the door is only there for cars.
        public static bool Opens(StaticBoxContact b){Know();var m=(b.Min+b.Max)*.5f-(top-into*12.4f);return m.x*m.x+m.z*m.z<.2f;}
        public static void Solids(double x,double z,float reach,double y,List<StaticBoxContact> found)
        {
            if(!Near(x,z,reach))return;Know();void Look(StaticBoxContact b){if(b.Max.y>y+FootPlayer.Climb&&b.Min.y<y+FootPlayer.Tall&&x>b.Min.x-reach&&x<b.Max.x+reach&&z>b.Min.z-reach&&z<b.Max.z+reach)found.Add(b);}
            foreach(var b in walls)Look(b);foreach(var b in Doors())Look(b);
        }
        // What stops a look.
        public static IEnumerable<StaticBoxContact> Blinds()
        {
            Know();foreach(var b in walls)if(b.Max.y-b.Min.y>1.9f)yield return b;foreach(var b in lids)yield return b;foreach(var b in Doors())yield return b;float y=Low+(float)Lift.Rise;yield return Box(-Core,Core,-Core,Core,y+CarTall-.03f,y+CarTall+.6f);
        }
        // The doors of the lift: shut on a floor where it is not.
        private static object builtFor;
        private static StaticBoxContact[] doors;
        private static IEnumerable<StaticBoxContact> Doors()
        {
            if(doors==null||!ReferenceEquals(builtFor,known)){builtFor=known;doors=new[]{Box(-Gap,Gap,-Core,-Car,-1,Low+DoorHigh),Box(-Gap,Gap,-Core,-Car,High-.1f,High+DoorHigh)};}
            for(int i=0;i<2;i++)if(Lift.Here!=i||!Lift.Passes)yield return doors[i];
        }
    }

    // The lift: it stands with its doors open, shuts them, goes at a steady pace and opens them on the other floor.
    public sealed class TowerLift
    {
        public const double Most=5,Push=1.1,Stays=7;
        // Metres above the lower floor, and how fast that grows.
        public double Rise{get;private set;}
        public double Speed{get;private set;}
        // 0 shut, 1 open.
        public double Door{get;private set;}
        public int Goal{get;private set;}
        private bool open;
        private double stays;
        // 0 below, 1 above, -1 on the way.
        public int Here=>Rise<=0?0:Rise>=SpatialCityTower.Way?1:-1;
        public bool Moves=>Here<0;
        public bool Passes=>Door>.6;
        // It just came to a floor; it just set off.
        public bool Came{get;private set;}
        public bool Left{get;private set;}
        // Somebody presses the button of a floor, in the cabin or before its doors.
        public void Press(int floor){if(Moves){next=floor;return;}if(floor==Here){open=true;stays=Stays;Goal=floor;return;}Goal=floor;open=false;}
        private int next=-1;
        // "held" while somebody stands in the door.
        public void Step(double dt,bool held)
        {
            Came=Left=false;if(dt<=0)return;
            if(Here>=0)
            {
                if(held&&Door>0)open=true;Door=Math.Max(0,Math.Min(1,Door+(open?dt:-dt)/1.3));
                if(open&&Door>=1&&!held){stays-=dt;if(stays<=0||Goal!=Here)open=false;}
                if(open||Door>0||Goal==Here)return;Left=true;
            }
            double end=Goal==1?SpatialCityTower.Way:0,gap=Math.Abs(end-Rise),want=Math.Min(Most,Math.Sqrt(2*Push*gap)+.03);int way=end>Rise?1:-1;
            double v=Math.Min(want,Math.Abs(Speed)+Push*dt);Speed=v*way;Rise+=Speed*dt;
            if(Math.Abs(end-Rise)>.0005&&(end-Rise)*way>0)return;
            Rise=end;Speed=0;Came=true;open=true;stays=Stays;if(next>=0&&next!=Goal){Goal=next;stays=2;}next=-1;
        }
        // For pictures and checks.
        public void Set(double rise,double door){Rise=rise;Door=door;Speed=0;open=door>0;stays=Stays;Goal=rise>0?1:0;next=-1;}
    }
}
