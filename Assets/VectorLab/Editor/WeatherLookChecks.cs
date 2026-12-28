using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using VectorLab.Game;
using VectorLab.Research;

namespace VectorLab
{
    // Water that stands in places, mist in the car, the eye, and how large the road looks from the seat.
    public static class WeatherLookChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Weather look: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private const string Pictures="Assets/VectorLab/Game/Hdrp/Resources/Surfaces/";

        // ---- the water on the road ----

        // Eight bits a channel, not interlaced: all that tools/SurfaceMaps writes.
        private static byte[] Png(string file,out int w,out int h,out int channels)
        {
            var d=File.ReadAllBytes(file);int I(int k)=>d[k]<<24|d[k+1]<<16|d[k+2]<<8|d[k+3];w=I(16);h=I(20);channels=d[25]==6?4:d[25]==2?3:d[25]==0?1:0;Require(d[24]==8&&channels>0&&d[28]==0,"Kind of picture "+file);
            var packed=new MemoryStream();for(int k=8;k<d.Length;){int n=I(k);if(d[k+4]=='I'&&d[k+5]=='D')packed.Write(d,k+8,n);k+=n+12;}
            packed.Position=2;var raw=new MemoryStream();using(var open=new DeflateStream(packed,CompressionMode.Decompress))open.CopyTo(raw);
            var r=raw.ToArray();int row=w*channels;var p=new byte[row*h];
            for(int y=0;y<h;y++)
            {
                int kind=r[y*(row+1)];
                for(int x=0;x<row;x++)
                {
                    int a=x>=channels?p[y*row+x-channels]:0,b=y>0?p[(y-1)*row+x]:0,c=x>=channels&&y>0?p[(y-1)*row+x-channels]:0,near=a;
                    if(kind==4){int q=a+b-c,da=Math.Abs(q-a),db=Math.Abs(q-b),dc=Math.Abs(q-c);near=da<=db&&da<=dc?a:db<=dc?b:c;}
                    p[y*row+x]=(byte)(r[y*(row+1)+1+x]+(kind==0?0:kind==1?a:kind==2?b:kind==3?(a+b)/2:near));
                }
            }
            return p;
        }
        public static void Water()
        {
            // The picture of the road and the wheels mean the same places. Blue is 0 in the middle of a hollow; pictures begin at the top.
            string Same(string name,Func<double,double,double> deep)
            {
                var p=Png(Pictures+name+".png",out int w,out int h,out int n);double worst=0,sum=0,covered=0;int step=Math.Max(1,w/256),count=0;
                for(int y=step/2;y<h;y+=step)for(int x=step/2;x<w;x+=step)
                {double shown=1-p[(y*w+x)*n+2]/255.0,told=deep((x+.5)/w,1-(y+.5)/h);worst=Math.Max(worst,Math.Abs(shown-told));sum+=Math.Abs(shown-told);covered+=told>0?1:0;count++;}
                string at=F($"{name}: {covered/count:P0} hollows, off by {sum/count:F4}, at most {worst:F3}");Require(sum/count<.006&&worst<.06&&covered>0,"Picture and wheels disagree, "+at);return at;
            }
            string pictures=Same("PuddleMask",GroundWater.AsphaltDeep)+"; "+Same("DirtPuddleMask",GroundWater.DirtDeep);
            // On a road in town, across and along it.
            var town=SpatialTerrain.CreateCity();var place=new List<(double X,double Z)>();var gutter=(0.0,0.0);double nearest=9;
            for(double x=-60;x<60;x+=.37)for(double z=-60;z<60;z+=.41){double k=SpatialCity.Curb(x,z,out _,out _);if(k>1)place.Add((x,z));if(k>.01&&k<nearest){nearest=k;gutter=(x,z);}}
            Require(place.Count>1000&&nearest<.1,"Road found");
            double Share(out double grip,out double lowest){int wet=0;double sum=0;lowest=9;foreach(var (x,z) in place){if(town.Standing(x,z)>.5f)wet++;double g=town.Grip(x,z)/town.DryGrip(x,z);sum+=g;lowest=Math.Min(lowest,g);}grip=sum/place.Count;return wet/(double)place.Count;}
            var rain=new SpatialWeather();rain.Settle(Weather.Clear);rain.Turn(Weather.Rain);var log=new System.Text.StringBuilder();double was=-1;
            void Now(string when){town.Soak(rain.Film,rain.Puddles,rain.Gutters);double s=Share(out double g,out double low);log.Append(F($" | {when}: water stands on {s:P1} of the road, grip {g:F3}, {low:F3} at least, gutter {town.Standing(gutter.Item1,gutter.Item2):F1} mm"));was=s;}
            void Wait(double s){for(double t=0;t<s;t+=.25)rain.Step(.25);}
            Wait(60);Now("after 1 min of rain");double early=was;Wait(240);Now("after 5 min");double full=was;Require(full>early&&full>.03&&full<.5,"Hollows fill"+log);
            Require(town.Standing(gutter.Item1,gutter.Item2)>8,"The gutter runs"+log);
            rain.Turn(Weather.Clear);Wait(240);Now("4 min after it began to clear");Require(!rain.Raining&&rain.Film<.02f&&was>.005&&was<full,"Water stays in places on a dry road"+log);
            // The four wheels of one car then have different grip, as the car asks for it: one place each.
            double most=0;foreach(var (x,z) in place){double a=town.Grip(x,z),b=town.Grip(x+1.6,z);if(SpatialCity.Curb(x+1.6,z,out _,out _)>1)most=Math.Max(most,Math.Abs(a-b));}
            Require(most>.05,"Left and right wheel differ: "+most);
            // The edge of a puddle is no step: grip over 1 cm.
            town.Soak(0,1,1);double jump=0;int looked=0;foreach(double z in new double[]{-31,-3,0,3,24})for(double x=-60;x<60;x+=.01){if(SpatialCity.Curb(x,z,out _,out _)<=.3||SpatialCity.Curb(x+.01,z,out _,out _)<=.3)continue;looked++;jump=Math.Max(jump,Math.Abs(town.Grip(x,z)-town.Grip(x+.01,z)));}Require(looked>3000&&jump>0,"Puddles crossed: "+looked);
            // From dry to full over 10 cm at least, about the length of the patch a tyre stands on.
            Require(jump<.04,"Edge of a puddle: "+jump);
            Wait(1200);Now("20 min later");Require(was==0&&town.Grip(3,3)==town.DryGrip(3,3),"Dry in the end"+log);
            // The meadow road holds water in its ruts, the grass beside it only a film.
            var hills=SpatialTerrain.CreateMeadow();hills.Soak(0,1,1);int ruts=0;for(double z=-100;z<100;z+=.5)for(double x=-4;x<=4;x+=.25)if(hills.Standing(SpatialMeadow.RoadX(z,out _)+x,z)>.5f)ruts++;
            Require(ruts>100&&hills.Standing(SpatialMeadow.RoadX(0,out _)+30,0)==0,"Ruts "+ruts);
            var watch=System.Diagnostics.Stopwatch.StartNew();double keep=0;for(int i=0;i<200000;i++)keep+=town.Water(i%97*.5,i%89*.5);double each=watch.Elapsed.TotalMilliseconds*1000/200000;Require(keep>=0&&each<20,"Cost "+each);
            Debug.Log("VECTOR LAB GROUND WATER PASS | "+pictures+log+F($" | wheels 1.6 m apart differ by {most:F2}, edge {jump:F4} per cm, {each:F2} us a look"));
        }

        // The car itself brakes over it: each wheel with the grip under it.
        public static void PuddleBraking()
        {
            var stop=new double[4];System.Threading.Tasks.Parallel.For(0,4,i=>stop[i]=WeatherChecks.Stop(i<2?0:1,i%2));
            string log=F($"from 20 m/s: dry {stop[0]:F2} m, dry with puddles {stop[1]:F2} m, wet film {stop[2]:F2} m, film and puddles {stop[3]:F2} m");
            Require(stop[1]>stop[0]+.2&&stop[1]<stop[2]&&stop[3]>stop[2]+.1&&stop[3]<stop[2]*1.25,log);Debug.Log("VECTOR LAB PUDDLE BRAKING PASS | "+log);
        }

        // ---- mist in the car ----

        public static void Mist()
        {
            Require(Math.Abs(CabinAir.Holds(20)-17.3)<.15&&Math.Abs(CabinAir.Holds(0)-4.85)<.1,"Water in full air at 20 and 0 degrees");
            double Reach(CabinAir a,bool defrost,double speed,double rain,double outside,Func<CabinAir,bool> done,double most){double damp=CabinAir.Damp(rain,rain>0?1:0);for(double t=0;t<most;t+=.25){a.Step(.25,outside,damp,rain,speed,defrost);if(done(a))return t;}return -1;}
            double wet=CabinAir.Outside(40,1),clear=CabinAir.Outside(40,0);
            var dry=new CabinAir();dry.Reset(clear,.6);Reach(dry,false,14,0,clear,a=>false,900);Require(dry.Mean<.02,F($"No mist on a dry drive: {dry.Mean:F3}"));
            var car=new CabinAir{Heated=1};car.Reset(wet,CabinAir.Damp(1,1));double comes=Reach(car,false,0,1,wet,a=>a.Mean>.4f,900);Require(comes>30,F($"Mist comes slowly in the rain: {comes:F0} s, {car.Mean:F2}, {car.Vapour:F1} g/m3, {car.Warmth:F1} C"));
            Reach(car,false,0,1,wet,a=>false,300);float worst=car.Clear,rear=car.Pane(1);double jump=0;var grid=new float[CabinAir.Across*CabinAir.Up];car.Copy(grid);var before=(float[])grid.Clone();
            double half=-1,all=-1,low=0,high=0;
            for(double t=0;t<600;t+=.25)
            {
                car.Step(.25,wet,CabinAir.Damp(1,1),1,0,true);car.Copy(grid);for(int i=0;i<grid.Length;i++){jump=Math.Max(jump,Math.Abs(grid[i]-before[i]));before[i]=grid[i];}
                if(half<0&&car.Clear>=.5f){half=t;for(int x=0;x<CabinAir.Across;x++){low+=car.Front(x,0);high+=car.Front(x,CabinAir.Up-1);}}
                if(all<0&&car.Clear>=1)all=t;
            }
            string log=F($"rain, standing: mist after {comes:F0} s, {worst:P0} of the windscreen clear after 5 more min; defroster: half after {half:F0} s, all after {all:F0} s, rear window {rear:F2} to {car.Pane(1):F2}, largest change in 1/4 s {jump:F3}");
            Require(worst<.3f&&half>3&&half<120&&all>half&&all<400&&high>low*1.3&&rear>.3&&car.Pane(1)<.1&&jump<.1,log);
            double back=Reach(car,false,0,1,wet,a=>a.Mean>.4f,1200);Require(back>30,"Mist comes back when it is off: "+back);
            string switches=Switches();
            Debug.Log("VECTOR LAB CABIN MIST PASS | "+log+F($", back after {back:F0} s | ")+switches);
        }
        // The mist with the switches of the car.
        private static string Switches()
        {
            double wet=CabinAir.Outside(40,1),damp=CabinAir.Damp(1,1);
            CabinAir Drive(double seconds,Action<CarControls> set,double rain=1)
            {
                var c=new CarControls();if(!c.Ignition)c.Crank();for(int i=0;i<200&&!c.EngineOn;i++)c.Step(.05,0,0);set(c);var air=new CabinAir{Heated=1};air.Blown[3]=true;air.Reset(wet,damp);air.Settle(600,wet,damp,1,0,false);double outside=CabinAir.Outside(40,rain),moist=CabinAir.Damp(rain,rain);
                for(double t=0;t<seconds;t+=.05){c.Step(.05,0,0);air.Step(.05,outside,moist,rain,0,c.FrontDefrost,c.RearDefrost,c.Opening);}return air;
            }
            var none=Drive(150,c=>{});var front=Drive(150,c=>c.FrontDefroster=true);var behind=Drive(150,c=>c.RearDefroster=true);var shut=Drive(150,c=>{},0);var open=Drive(150,c=>{for(int i=0;i<CarControls.Windows;i++)c.HoldWindow(i,1);},0);
            string text=F($"after 150 s mist in front {none.Mean:F2}, defroster {front.Mean:F2}, after the rain {shut.Mean:F2} with the windows shut and {open.Mean:F2} open; behind {none.Pane(1):F2}, wires {behind.Pane(1):F2}; front side window {none.Pane(3):F2}, defroster {front.Pane(3):F2}");
            Require(none.Mean>.5&&front.Mean<none.Mean*.25&&open.Mean<shut.Mean*.7&&none.Pane(1)>.3&&behind.Pane(1)<none.Pane(1)*.3&&behind.Mean>none.Mean*.7&&none.Pane(3)>.3&&front.Pane(3)<none.Pane(3)*.3,"The switches clear their own glass: "+text);return text;
        }

        // ---- the eye ----

        public static void Eyes()
        {
            // What a camera shows of a scene that is some stops brighter than usual.
            float Shown(float stops,float offset)=>(float)Math.Min(1,EyeAdaptation.Usual*Math.Pow(2,(stops-offset)*.45));
            var eye=new EyeAdaptation();float jump=0;
            float Run(float seconds,float stops,int frames){float was=eye.Offset;for(int i=0;i<seconds*frames;i++){if(i%(frames/5)==0)eye.Look(Shown(stops,eye.Offset),eye.Offset);eye.Step(1f/frames);jump=Math.Max(jump,Math.Abs(eye.Offset-was));was=eye.Offset;}return eye.Offset;}
            Require(Math.Abs(Run(20,0,60))<.01f,"Nothing to do in the usual light");
            // Whatever one usually looks at, the picture keeps its brightness.
            foreach(float seen in new[]{.17f,.20f,.31f,.41f,.47f,.52f}){eye.Reset();for(int i=0;i<600;i++){eye.Look(seen,eye.Offset);eye.Step(1f/60);}Require(eye.Offset==0,F($"A view of brightness {seen:F2} moves the eye by {eye.Offset:F2}"));}
            eye.Reset();
            // Into a tunnel three stops darker, and out again. There is none in the maps, so only here.
            float early=Run(1,-3,60),dark=Run(20,-3,60),quick=Run(1,0,60),open=Run(20,0,60);
            string log=F($"tunnel: {early:F2} after 1 s, {dark:F2} settled; out: {quick:F2} after 1 s, {open:F2} settled");
            Require(dark<-.3f&&dark>=-EyeAdaptation.Opens&&early>dark*.4f&&Math.Abs(open)<.02f,log);
            Require(Math.Abs(quick)<Math.Abs(early-dark)*.5f,"Closes faster than it opens: "+log);
            float glare=Run(5,4,60);Require(glare>.25f&&glare<=EyeAdaptation.Closes&&jump<.06f,F($"Glare {glare:F2}, largest step {jump:F3}"));
            // Steady, and the same at any frame rate.
            eye.Reset();float a=Run(10,3.6f,60),swing=0;for(int i=0;i<300;i++){float w=eye.Offset;Run(1/5f,3.6f,60);swing=Math.Max(swing,Math.Abs(eye.Offset-w));}eye.Reset();float b=Run(10,3.6f,20);
            Require(swing<.004f&&Math.Abs(a-b)<.02f,F($"Swings {swing:F4}, {a:F3} and {b:F3}"));
            float held=eye.Offset;eye.Look(float.NaN,0);eye.Look(-1,0);eye.Look(5,0);eye.Step(0);eye.Step(float.NaN);Require(eye.Offset==held,"Nonsense is ignored");
            Debug.Log("VECTOR LAB EYE PASS | "+log+F($", glare {glare:F2}, largest step in a frame {jump:F3} EV"));
        }

        // ---- true sizes ----

        public static void Sizes()
        {
            // Widths of everything painted on the streets, from the finished meshes.
            var widths=new SortedDictionary<int,int>();int bad=0;
            foreach(var piece in SpatialCityScenery.CreateMeshes())
            {
                if(piece.Part!=SpatialCityScenery.Part.LineWhite&&piece.Part!=SpatialCityScenery.Part.LineYellow)continue;var v=piece.Mesh.Vertices;
                for(int i=0;i+3<v.Length;i+=4){double a=(v[i+1]-v[i]).magnitude,b=(v[i+2]-v[i+1]).magnitude;if(piece.Mesh.Normals[i].y<.9f||Math.Min(a,b)<.03)continue;int cm=(int)Math.Round(Math.Min(a,b)*100);widths[cm]=widths.TryGetValue(cm,out int n)?n+1:1;if(cm>100)bad++;}
            }
            var log=new System.Text.StringBuilder();foreach(var w in widths)if(w.Value>=20)log.Append(F($" {w.Key} cm x{w.Value}"));
            // What they fill of the driver's view, who sits 1.11 m above the road.
            const double eye=1.11;double Down(double ahead)=>Math.Atan(eye/ahead)*180/Math.PI;double Wide(double size,double at)=>2*Math.Atan(size*.5/Math.Sqrt(at*at+eye*eye))*180/Math.PI;
            string seen=F($"at 10 m: lane {Wide(SpatialCity.LaneWidth,10):F1} deg, line of 15 cm {Wide(.15,10):F2} deg, kerb {Down(10)-Math.Atan((eye-SpatialCity.CurbHeight)/10)*180/Math.PI:F2} deg high; round sign of 60 cm at 50 m {Wide(.6,50):F2} deg");
            int boards=0;float small=9,large=0;foreach(var s in SpatialCityScenery.Stands)foreach(var b in s.Boards)if(b.Plate==SpatialCityScenery.Plate.Round){boards++;small=Math.Min(small,b.Size);large=Math.Max(large,b.Size);}
            Require(SpatialCity.LaneWidth>=3.0&&SpatialCity.LaneWidth<=3.75&&SpatialCity.NarrowLane>=2.75,"Lanes");Require(SpatialCity.CurbHeight>=.1&&SpatialCity.CurbHeight<=.25,"Kerb");
            Require(boards>0&&small>=.55f&&large<=.95f,F($"Round signs {small:F2} to {large:F2} m"));
            Require(widths.Count>0&&!widths.ContainsKey(0),"Lines"+log);
            Debug.Log("VECTOR LAB TRUE SIZES PASS | lines:"+log+F($" | {boards} round signs of {small:F2} to {large:F2} m | ")+seen);
        }

        // ---- wiped glass, and what the wipers leave ----

        public static void Wiped()
        {
            var car=CarModel.Parse(File.ReadAllBytes(CarModelChecks.File));int front=-1;
            for(int w=0;w<car.Windows.Length;w++){var c=car.Windows[w].Corners;if(car.Windows[w].Laminated&&Math.Abs((c[1]-c[0]).normalized.z)<.6f)front=w;}
            var drops=new GlassDrops(car);var controls=new CarControls();for(int i=0;i<25*60;i++)drops.Step(1/60f,.8f,10,0,0,0);
            void Count(out int inside,out int outside,out int other)
            {
                inside=outside=other=0;
                for(int i=0;i<drops.Count;i++)
                {
                    if(drops.Pane(i)!=front){other++;continue;}bool fan=false;
                    foreach(var b in CarControls.Blades){float x=b.Along-drops.Drops[i].X,y=drops.Drops[i].Y-b.Up,r=(float)Math.Sqrt(x*x+y*y),s=((float)Math.Atan2(y,x)-b.Rest)/b.Turn;fan|=r>b.Length*CarControls.Rubber&&r<b.Length&&s>0&&s<1;}
                    if(fan)inside++;else outside++;
                }
            }
            Count(out int a,out int b0,out int c0);controls.Wiping=CarControls.Wipers.Fast;double least=9;int left=0,beside=0,elsewhere=0;
            for(int i=0;i<4*60;i++){controls.Step(1/60.0,0,.8);drops.Step(1/60f,.8f,10,0,0,controls.Sweep);if(i<60)continue;Count(out int x,out int y,out int z);if(x<least){least=x;left=x;beside=y;elsewhere=z;}}
            string log=F($"in the fans {a} drops, then {left}; beside them {b0}, then {beside}; other windows {c0}, then {elsewhere}");
            Require(a>40&&left<a*.5&&beside>b0*.6&&elsewhere>c0*.7,log);Debug.Log("VECTOR LAB WIPED AREA PASS | "+log);
        }
    }
}
