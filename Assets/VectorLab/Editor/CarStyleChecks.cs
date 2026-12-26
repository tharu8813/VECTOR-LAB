#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // No two cars are alike inside, in what one hears, or on the screen in the middle.
    public static class CarStyleChecks
    {
        private const int Rate=24000;
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Cars: "+what);}
        private static float[] Engine(CarKind car,double rpm,double load,int seconds=2,bool horn=false)
        {
            var synth=new DrivingSynth(Rate);synth.Set(new DrivingSynth.State{Active=true,Rpm=rpm,Load=load,Speed=0,Contact=1,Cylinders=car.Spec.Cylinders,Voice=car.Style.Engine,Horn=horn?1:0});
            var all=new float[Rate*seconds];var block=new float[480*2];for(int i=0;i+480<=all.Length;i+=480){synth.Fill(block,2);for(int k=0;k<480;k++){float v=(block[2*k]+block[2*k+1])*.5f;Require(Math.Abs(v)<=1&&!float.IsNaN(v),"Bounded sound of "+car.Name);all[i+k]=v;}}
            var end=new float[Rate*(seconds-1)];Array.Copy(all,Rate,end,0,end.Length);return end;
        }
        private static double Loud(float[] x){double s=0;foreach(float v in x)s+=v*v;return Math.Sqrt(s/x.Length);}
        // Share of the sound in bands a third of an octave wide, dB, and how much it beats.
        private static double[] Colour(float[] x)
        {
            var r=new List<double>();double all=Loud(x)+1e-9;
            for(double f=50;f<7000;f*=1.26)
            {double w=2*Math.PI*f/Rate,q=2*Math.Cos(w)*(1-w*.06),d=(1-w*.06)*(1-w*.06),a=0,b=0,g=0,h=0,sum=0;foreach(float v in x){double y=v+q*a-d*b,step=y-a;b=a;a=y;double z=step+q*g-d*h;h=g;g=z;sum+=z*z;}double gain=1/Math.Max(1e-6,w*.06*2*Math.Sin(w));gain*=gain*2*Math.Sin(w*.5);r.Add(10*Math.Log10(sum/x.Length/(all*all)/(gain*gain)+1e-6));}
            return r.ToArray();
        }
        private static double Apart(double[] a,double[] b){double s=0;for(int i=0;i<a.Length;i++)s+=(a[i]-b[i])*(a[i]-b[i]);return Math.Sqrt(s/a.Length);}
        // As much of one in the other as fits best: 1 for the same.
        private static double Alike(float[] a,float[] b){double ab=0,aa=0,bb=0;int n=Math.Min(a.Length,b.Length);for(int i=0;i<n;i++){ab+=a[i]*b[i];aa+=a[i]*a[i];bb+=b[i]*b[i];}return Math.Abs(ab)/Math.Sqrt(aa*bb+1e-12);}
        public static void Run()
        {
            var cars=CarCatalog.All;int n=cars.Length;var colour=new double[n][];var loud=new double[n,3];
            Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=4},i=>
            {
                var idle=Engine(cars[i],850,.08);var pull=Engine(cars[i],3600,.95);var high=Engine(cars[i],6000,1);loud[i,0]=Loud(idle);loud[i,1]=Loud(pull);loud[i,2]=Loud(high);
                var c=new List<double>(Colour(idle));c.AddRange(Colour(pull));c.AddRange(Colour(high));colour[i]=c.ToArray();
            });
            double nearest=99;string which="",text="";
            for(int i=0;i<n;i++)
            {
                text+=F($" | {cars[i].Name} {loud[i,0]:F3} {loud[i,1]:F3} {loud[i,2]:F3}");Require(loud[i,0]>.01&&loud[i,0]<.25&&loud[i,1]>loud[i,0]*1.2&&loud[i,2]<.65,"Loudness of "+cars[i].Name+text);
                for(int k=0;k<i;k++){double d=Apart(colour[i],colour[k]);if(d<nearest){nearest=d;which=cars[k].Name+" and "+cars[i].Name;}}
            }
            if(Environment.GetEnvironmentVariable("CARDBG")!=null)foreach(int q in new[]{3,12,8})Console.WriteLine(cars[q].Name+" "+string.Join(" ",Array.ConvertAll(colour[q],v=>v.ToString("F0"))));
            Console.WriteLine(F($"engines: nearest {which} {nearest:F1} dB apart")+text);Require(nearest>1.0,"Every engine has its own sound: "+which+" "+nearest);
            // ---- Tones ----
            double most=0;string pair="";
            foreach(var kind in new[]{RefinedDrivingSound.Kind.Welcome,RefinedDrivingSound.Kind.Goodbye,RefinedDrivingSound.Kind.Chime,RefinedDrivingSound.Kind.Reverse,RefinedDrivingSound.Kind.SensorRear,RefinedDrivingSound.Kind.SensorFront,RefinedDrivingSound.Kind.Notice,RefinedDrivingSound.Kind.Alert,RefinedDrivingSound.Kind.Collision,RefinedDrivingSound.Kind.Lock,RefinedDrivingSound.Kind.Unlock})
            {
                var made=new float[n][];for(int i=0;i<n;i++)
                {
                    var pcm=made[i]=RefinedDrivingSound.Generate(kind,cars[i].Style.Chimes);foreach(float v in pcm)Require(Math.Abs(v)<=1&&!float.IsNaN(v),"Bounded tone");Require(Math.Abs(pcm[0])<.02f&&Math.Abs(pcm[pcm.Length-1])<.02f&&Loud(pcm)>.05,"No click in "+kind+" of "+cars[i].Name);
                    if(kind!=RefinedDrivingSound.Kind.Lock&&kind!=RefinedDrivingSound.Kind.Unlock)for(int k=0;k<i;k++){double a=Alike(pcm,made[k]);if(a>most){most=a;pair=kind+" of "+cars[k].Name+" and "+cars[i].Name;}}
                }
            }
            var first=RefinedDrivingSound.Generate(RefinedDrivingSound.Kind.Welcome,CarStyle.First.Chimes);var old=RefinedDrivingSound.Generate(RefinedDrivingSound.Kind.Welcome);Require(Alike(first,old)>.9999,"The first car keeps its tones");
            Require(most<.8,"Every car has its own tones: "+pair+" "+most);
            // ---- Inside ----
            var pages=new HashSet<ScreenDesign>();var signs=new HashSet<int>();var looks=new HashSet<string>();
            foreach(var car in cars)
            {
                var s=car.Style;Require(pages.Add(s.Page),"A page of its own: "+car.Name);if(!s.Original)Require(signs.Add(s.Sign),"A sign of its own: "+car.Name);
                Require(looks.Add(F($"{s.Seat.x:F2} {s.Seat.y:F2} {s.Seat.z:F2} {s.Vents} {s.Climate} {s.Wheel} {s.Lever} {s.Seats} {s.More}")),"Another inside: "+car.Name);
                // The hand reaches the screen, and nothing of it hides the road or the steering wheel.
                if(!s.Original){float top=s.Screen.y+s.ScreenHigh*(float)Math.Cos(s.ScreenLean*Math.PI/180);Require(top<.985f&&s.Screen.x-s.ScreenWide>-.175f&&s.Screen.x+s.ScreenWide<.32f,"Place of the screen in "+car.Name+": "+top);}
                var shape=CarCatalogChecks.Load(car);var body=CarModel.TakeSteering(CarModel.Only(shape.Body,255),out _);var inside=CarCabin.Inside(body,shape.Plain,s);var wheel=CarCabin.Wheel(s);var lever=CarCabin.Lever(s);
                foreach(var p in new[]{inside,wheel,lever})foreach(var v in p.Vertices)Require(!float.IsNaN(v.x+v.y+v.z)&&v.magnitude<3,"Whole inside of "+car.Name);
                foreach(var v in lever.Vertices)Require(v.y>-.03f&&v.y<.125f,"Lever of "+car.Name+" "+v);
                int part=0;foreach(var p in new[]{CarCabin.Trim(shape),CarCabin.Door(CarModel.Only(shape.Body,2),2,s),CarCabin.Door(CarModel.Only(shape.Body,3),3,s),CarCabin.Frame(shape,2),CarCabin.Frame(shape,3)})
                {Require(p!=null,"Trim, doors and frames of "+car.Name+" "+(++part));foreach(var v in p.Vertices)Require(!float.IsNaN(v.x+v.y+v.z)&&v.magnitude<3,"Whole trim of "+car.Name);}
                var face=CarFace.Display(body,false);Require(face!=null,"Screen of "+car.Name);
                // Seen by the driver: nothing stands before the middle of the screen.
                var eye=new DriverSeat().Eye;var way=face.Centre-eye;float far=way.magnitude;float before=Math.Min(CarCabin.Hit(inside,eye,way/far),CarCabin.Hit(body,eye,way/far));Require(before>far-.012f,F($"The driver of {car.Name} sees the screen: {before:F2} of {far:F2}"));
            }
            string file=Environment.GetEnvironmentVariable("VECTOR_LAB_CAR_DEMO");if(!string.IsNullOrEmpty(file))
            {
                var mix=new List<float>();foreach(var car in cars){foreach(double rpm in new[]{850.0,3000,5500})mix.AddRange(Engine(car,rpm,rpm<1000?.05:.9));mix.AddRange(new float[Rate/3]);foreach(var k in new[]{RefinedDrivingSound.Kind.Welcome,RefinedDrivingSound.Kind.Chime,RefinedDrivingSound.Kind.Reverse}){var pcm=RefinedDrivingSound.Generate(k,car.Style.Chimes);for(int i=0;i<pcm.Length;i+=2)mix.Add(pcm[i]*.4f);}mix.AddRange(new float[Rate/2]);}
                var all=mix.ToArray();File.WriteAllBytes(file,WaveFile.Encode(all,all.Length,1,Rate));
            }
            Console.WriteLine(F($"VECTOR LAB CAR STYLES PASS | {n} cars, engines at least {nearest:F1} dB apart, most alike tones {most:F2} ({pair})"));
        }
    }
}
#endif
