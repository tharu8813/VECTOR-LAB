using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The underground: its lines and stops, the times of the trains and the measures the stations and the trains share.
    public static class MetroLine
    {
        // How far the edge of the platform lies before the back wall, how deep the track, how far the tunnel goes on.
        public const float Edge=3.4f,Track=1.1f,Tunnel=8;
        // The measures are those of the cars in Seoul: 19.5 m from coupling to coupling, 3.12 m wide, four pairs of doors 1.3 m wide.
        // Three cars, and every door of each of them opens onto the platform.
        public const float Car=19.5f,Pitch=Car/CarDoors,DoorHalf=.65f,Half=1.56f,High=2.40f;
        public const int Cars=3,CarDoors=4,Doors=Cars*CarDoors;
        // From the end of a car to the middle between two, half the width of the way through, and from the middle to a bogie.
        public const float Gap=.33f,Gang=.62f,Bogie=6.9f;
        // How long the platform is: the train, and a little more at either end.
        public const float Platform=Car*Cars+1.5f;
        // How wide the hall with the gates, the shops and the offices is.
        public const float Concourse=42;
        // The door of the platform before which a door of the train comes to stand, and back.
        private const int Before=(Cars*CarDoors-Doors)/2;
        public static bool AtPlatform(int car,int door){int k=car*CarDoors+door-Before;return k>=0&&k<Doors;}
        public static int CarOf(int door)=>(door+Before)/CarDoors;
        public static int DoorOf(int door)=>(door+Before)%CarDoors;
        // A door from the middle of the platform.
        public static float Door(int k)=>(k-(Doors-1)*.5f)*Pitch;
        // Seconds from when it stands: the doors open, shut, and it goes. Its coming is heard so long before.
        public const double Comes=7,Stands=20,Opens=.9,Shuts=Stands-2.2;
        // How long before a stop the four languages begin to tell its name, and when the platform hears of the next train: once the last one is gone.
        public const double Told=22.5,Melody=4.7;public static double Called(double round)=>Math.Max(Stands+2,round-25);
        // The languages of the announcements in their order; the recordings are named after them, see tools/Announcements.
        public static readonly string[] Tongues={"ko","en","ja","zh"};
        public const float Breath=.35f;public const string Voices="Voices/Metro/";
        public static string Said(string what,int stop,string tongue)=>what+"-"+stop+"-"+tongue;
        // All stations there are, and those of the town that is laid out.
        public const int Count=12,Small=6,Lines=3,Airport=11;public static int Here=>SpatialCity.Seoul?Count:Small;
        private static readonly string[] korean={"서율중앙","새솔공원","한빛시장","푸른숲","별마루","한누리대","서율","시청","청복궁","은행나무","서율대입구","인만공항"},english={"Seoyul Central","Saesol Park","Hanbit Market","Pureun Forest","Byeolmaru","Hannuri Univ.","Seoyul Station","City Hall","Cheongbokgung","Ginkgo","Seoyul Nat'l Univ.","Inman Airport"};
        public static string Name(int stop,bool ko)=>ko?korean[stop%Count]+"역":english[stop%Count];
        // The number of the station a house is.
        public static int Stop(SpatialCityVenues.Site s)=>s!=null&&s.Sunk?s.Number:0;

        // ---- Lines ----

        // The stops of each line in order. In Seoul all three lines are linear point-to-point routes (with Airport Railroad
        // stopping at west/central transfer hubs); the small town keeps its single circular loop.
        private static readonly (int Stop,bool Turned)[][] seoul={
            // Line 1 (Blue): West-East downtown trunk
            new[]{(5,false),(0,false),(1,false),(2,false),(6,false),(10,false),(9,true)},
            // Line 2 (Green): Northern & Palace-City Hall trunk
            new[]{(5,false),(4,true),(3,false),(8,false),(7,true),(6,false)},
            // Airport Railroad (Teal): Inman Airport <-> Hannuri Univ. <-> Hanbit Market <-> Seoyul Station
            new[]{(11,false),(5,false),(2,false),(6,false)},
        },town={new[]{(0,false),(1,false),(2,false),(3,false),(4,false),(5,false)}};
        public static (int Stop,bool Turned)[][] Routes=>SpatialCity.Seoul?seoul:town;
        public static bool Linear(int line)=>SpatialCity.Seoul;
        public static readonly int[] Colours={27,22,24};
        // The trains to the airport run as high-speed express trains with frequent service.
        public static double Fast(int line)=>line==2?42:19;public static double Often(int line)=>line==2?60:52;
        // An island between two tracks; two platforms above each other, one for each direction; islands above each other, one for each line.
        public enum Form { Island, Split, Double, Triple }
        private static readonly Form[] forms={Form.Island,Form.Island,Form.Double,Form.Island,Form.Split,Form.Triple,Form.Triple,Form.Split,Form.Island,Form.Island,Form.Island,Form.Island};
        public static Form FormOf(int stop)=>forms[stop%Count];
        public static int Storeys(int stop)=>FormOf(stop)==Form.Island?1:FormOf(stop)==Form.Triple?3:2;
        // On which storey a track lies, and which edges of a storey have one.
        public static int LevelOf(int stop,int line,bool back)
        {
            var f=FormOf(stop);if(f==Form.Island)return 1;if(f==Form.Split)return back?2:1;if(!SpatialCity.Seoul)return 1;
            int level=0;for(int l=0;l<=line;l++)foreach(var s in seoul[l])if(s.Stop==stop){level++;break;}
            return Math.Max(1,level);
        }
        public static bool Tracked(int stop,int level,bool back)
        {
            if(FormOf(stop)==Form.Split)return (level==2)==back;
            if(!SpatialCity.Seoul)return true;
            for(int l=0;l<seoul.Length;l++)for(int i=0;i<seoul[l].Length;i++)if(seoul[l][i].Stop==stop&&LevelOf(stop,l,back)==level)
                return i>0&&i<seoul[l].Length-1||back==seoul[l][i].Turned;
            return true;
        }
        // The line and the direction at an edge, for boards that hang there in any town.
        public static void Serves(int stop,int level,bool back,out int line,out int way)
        {
            line=0;way=back?1:0;
            for(int l=0;l<seoul.Length;l++)for(int i=0;i<seoul[l].Length;i++)
            {
                var s=seoul[l][i];if(s.Stop!=stop||Changes(stop)&&LevelOf(stop,l,back)!=level)continue;
                line=l;way=i==0?0:i==seoul[l].Length-1?1:s.Turned!=back?1:0;return;
            }
        }
        public static bool Changes(int stop)=>FormOf(stop)>=Form.Double;
        // Boards that name what comes before and after a stop are numbered by line, direction and place on the line.
        public const int Slots=28;
        public static int Slot(int line,int way,int stop)
        {
            int at=Array.FindIndex(seoul[line],s=>s.Stop==stop);if(at<0)return 0;
            int first=0;for(int l=0;l<line;l++)first+=(seoul[l].Length-1)*2;
            int m=seoul[line].Length;return way==0?first+Math.Min(at,m-2):first+(m-1)+Math.Max(0,m-1-at);
        }
        public static string Way(int way,bool ko)=>ko?way==0?"상행":"하행":SpatialCity.Seoul?(way==0?"eastbound":"westbound"):(way==0?"inner loop":"outer loop");
        // The trains to the airport run between Inman Airport and Seoyul Station.
        public static string Way(int line,int way,bool ko)=>line==2?ko?(way==0?"서율역 방면":"인만공항 방면"):(way==0?"for Seoyul":"for Airport"):Way(way,ko);
        public static string Title(int line,bool ko)=>line==2?ko?"공항철도":"Airport Railroad":ko?(line+1)+"호선":"Line "+(line+1);
        // The other lines one can change to.
        public static string Others(int stop,int line,bool ko){string all="";for(int l=0;l<seoul.Length;l++)if(l!=line)foreach(var s in seoul[l])if(s.Stop==stop)all+=(all==""?"":" · ")+Title(l,ko);return all;}
        // What stands in the round sign of a line.
        public static string Mark(int line)=>line==2?"A":(line+1).ToString();
        // All of these take the time since the train came to stand.
        public static float Open(double t){float a=Math.Min((float)(t-Opens),(float)(Shuts+1-t))/.95f;a=Math.Max(0,Math.Min(1,a));return a*a*(3-2*a);}
        public static bool Boards(double t)=>Open(t)>.98f;
        // What the lamps over the platform say: 0 wait, 1 it comes, 2 it is here, 3 the doors shut.
        public static int Says(double t,double round)=>t>round-14?1:t<Shuts-2.4?2:t<Stands+3?3:0;
        // Seconds until one can get on.
        public static double Wait(double t,double round)=>Boards(t)?0:(Opens+1-t+round)%round;
        // Seats of a car, from its middle: along it, across it, and whether they are for those who need them most.
        public const float SeatDeep=.56f,Inside=Half-.10f;
        public static readonly (float X,float Z,bool Kept)[] Seats=Chairs();
        private static (float,float,bool)[] Chairs()
        {
            var list=new System.Collections.Generic.List<(float,float,bool)>();foreach(int side in new[]{-1,1})for(int k=0;k<=CarDoors;k++){if(!Benched(k,side))continue;Bench(k,out float a,out float b);int n=SeatsOf(k);for(int i=0;i<n;i++)list.Add((a+(b-a)*(i+.5f)/n,side*(Half-.35f),k==0||k==CarDoors));}return list.ToArray();
        }
        // The benches of a side lie between the doors and at the ends; in one corner there is room for a wheelchair instead.
        public static void Bench(int k,out float from,out float to){const float room=Car*.5f-Gap-.10f;from=k==0?-room:DoorAt(k-1)+DoorHalf+.10f;to=k==CarDoors?room:DoorAt(k)-DoorHalf-.10f;}
        public static bool Benched(int k,int side)=>k!=0||side<0;
        public static int SeatsOf(int k)=>k==0||k==CarDoors?3:7;
        public static float DoorAt(int k)=>(k-(CarDoors-1)*.5f)*Pitch;
        // The car somebody is in who has come to a place along one, counted from its left end.
        public static int Next(int car,float along)=>along<0&&car>0?car-1:along>Car&&car<Cars-1?car+1:car;
        // What is heard of the trains at a time: by somebody in a train, or at a stop when that is below zero.
        // The train counts among those of its own track.
        public static void Hears(MetroTrack track,double time,int stop,int train,TrainSynth into)
        {
            bool rides=train>=0;double best=1e9,near=0;int which=train;if(!rides)for(int i=0;i<track.Trains;i++){double off=Math.IEEERemainder(track.Train(i,time,out _,out _,out _)-track.Mark[stop],track.Length);if(Math.Abs(off)<best){best=Math.Abs(off);near=off;which=i;}}
            double s=track.Train(which,time,out _,out _,out double speed);track.Train(which,time+.05,out _,out _,out double next);into.Speed=(float)speed;into.Pull=(float)((next-speed)/.05);into.Bend=(float)track.Bend(s);into.Inside=rides?1:0;into.Away=rides?0:(float)Math.Max(0,best-Car*Cars*.5);into.Side=rides?0:(float)Math.Max(-1,Math.Min(1,near/14));
        }
    }
}
