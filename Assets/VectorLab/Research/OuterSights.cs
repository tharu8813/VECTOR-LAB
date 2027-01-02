using System;

namespace VectorLab.Research
{
    // The places outside by name: what the maps show and lead to, and where a drive may begin.
    public static partial class OuterLand
    {
        public sealed class Sight{public string Id,Korean,English;public double X,Z,GoalX,GoalZ;}
        // Each is reached over a road; the goal lies on a lane.
        public static readonly Sight[] Sights=
        {
            new Sight{Id="Circuit",Korean="서율 레이싱 서킷",English="Seoyul racing circuit",X=CircuitX,Z=CircuitZ-120,GoalX=CircuitX+140,GoalZ=CircuitZ-540},
            new Sight{Id="Proving",Korean="주행·충돌 시험장",English="Proving ground",X=ProvingX,Z=ProvingZ+120,GoalX=ProvingX,GoalZ=ProvingZ+644},
            new Sight{Id="Village",Korean="햇살마을",English="Sunny village",X=SunnyX,Z=SunnyZ,GoalX=3680,GoalZ=1270},
            new Sight{Id="Village",Korean="솔밭마을",English="Pine village",X=PineX,Z=PineZ,GoalX=3720,GoalZ=-1930},
            new Sight{Id="Square",Korean="청룡 신도시",English="Cheongryong New Town",X=NewTownX,Z=NewTownZ,GoalX=NewTownX,GoalZ=NewTownZ+60},
            new Sight{Id="Village",Korean="인만 해안타운",English="Inman Waterfront",X=WaterfrontX,Z=WaterfrontZ,GoalX=-980,GoalZ=-260},
            new Sight{Id="Airport",Korean="인만공항",English="Inman airport",X=-5360+AirportShiftX,Z=AirportShiftZ,GoalX=-5262+AirportShiftX,GoalZ=AirportShiftZ},
        };
        // Where a drive begins: on which spot and which way, in quarters of a turn to the right from +z.
        public struct Start{public string Name;public double X,Z;public int Quarters;}
        public static readonly Start[] Starts=
        {
            new Start{Name="Seoul"},new Start{Name="Meadow",X=3401.6,Z=130},new Start{Name="Circuit",X=CircuitX,Z=CircuitZ,Quarters=2},
            new Start{Name="CrashArea",X=ProvingX,Z=ProvingZ},new Start{Name="Runway",X=RunwayX,Z=IslandZ-RunwayHalfLength},
        };
        public static Start StartAt(string name){foreach(var s in Starts)if(s.Name==name)return s;return Starts[0];}
    }
    // The whole world from above, coarser than the streets of the city: water, fields, woods and everything paved.
    public static class OuterPicture
    {
        public const double Metre=.25;
        public static double X0=>OuterLand.West;
        public static double Z0=>OuterLand.South;
        public static int Width=>(int)((OuterLand.East-OuterLand.West)*Metre);
        public static int Height=>(int)((OuterLand.North-OuterLand.South)*Metre);
        public static byte[] Paint()
        {
            int w=Width,h=Height;var p=new byte[w*h*4];
            System.Threading.Tasks.Parallel.For(0,h,y=>
            {
                double z=Z0+(y+.5)/Metre;for(int x=0;x<w;x++)
                {
                    double at=X0+(x+.5)/Metre;int k=(y*w+x)*4;double r=34,g=46,b=42;
                    if(OuterLand.Beyond(at,z))
                    {
                        double high=OuterLand.Ground(at,z),pond=Math.Sqrt((at-OuterLand.PondX)*(at-OuterLand.PondX)+(z-OuterLand.PondZ)*(z-OuterLand.PondZ));
                        if(at<OuterLand.ShoreX(z)+120&&high<OuterLand.Sea||pond<OuterLand.PondR-14||OuterLand.RiverDistance(at,z)<OuterLand.RiverHalfWidth){r=24;g=44;b=66;}else if(at<OuterLand.ShoreX(z)+120&&high<-.4){r=74;g=72;b=58;}
                        else{int kind=SpatialCityScenery.FieldNear(at,z);if(kind==1||kind==3){r=44;g=66;b=42;}else if(kind==2){r=74;g=70;b=40;}else if(kind==4){r=66;g=74;b=76;}else{double up=Math.Min(1,Math.Max(0,(high-6)/90));r=36-8*up;g=52-10*up;b=44-6*up;}}
                        double edge=OuterLand.Edge(at,z,out _,out _),paved=Math.Max(0,Math.Min(1,.5-edge*Metre));
                        if(OuterLand.OnCircuit(at,z)){OuterLand.ToCircuit(at,z,out double lx,out double lz);if(Circuit.InPit(lx,lz))paved=1;else if(Circuit.Nearest(lx,lz,out var on))paved=Math.Max(paved,Math.Max(0,Math.Min(1,.5-(Math.Abs(on.Side)-7)*Metre)));}
                        r+=(104-r)*paved;g+=(113-g)*paved;b+=(126-b)*paved;
                    }
                    p[k]=(byte)r;p[k+1]=(byte)g;p[k+2]=(byte)b;p[k+3]=255;
                }
            });
            return p;
        }
    }
}
