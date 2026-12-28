using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The underground: its six stops on a ring, the times of the train and the measures the station and the train share.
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
        public const int Count=6;
        private static readonly string[] korean={"서율중앙","새솔공원","한빛시장","푸른숲","별마루","한누리대"},english={"Seoyul Central","Saesol Park","Hanbit Market","Pureun Forest","Byeolmaru","Hannuri Univ."};
        public static string Name(int stop,bool ko)=>ko?korean[stop%Count]+"역":english[stop%Count];
        // Which stop on the line a house is.
        public static int Stop(SpatialCityVenues.Site s)=>Math.Max(0,MetroTrack.Current?.Stop(s)??0);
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
        public static void Hears(MetroTrack track,double time,int stop,int train,TrainSynth into)
        {
            bool rides=train>=0;double best=1e9,near=0;int which=train;if(!rides)for(int i=0;i<track.Trains;i++){double off=Math.IEEERemainder(track.Train(i,time,out _,out _,out _)-track.Mark[stop],track.Length);if(Math.Abs(off)<best){best=Math.Abs(off);near=off;which=i;}}
            double s=track.Train(which,time,out _,out _,out double speed);track.Train(which,time+.05,out _,out _,out double next);into.Speed=(float)speed;into.Pull=(float)((next-speed)/.05);into.Bend=(float)track.Bend(s);into.Inside=rides?1:0;into.Away=rides?0:(float)Math.Max(0,best-Car*Cars*.5);into.Side=rides?0:(float)Math.Max(-1,Math.Min(1,near/14));
        }
    }
}
