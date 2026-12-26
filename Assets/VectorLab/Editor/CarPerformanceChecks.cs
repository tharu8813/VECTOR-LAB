#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Threading.Tasks;
using VectorLab.Research;

namespace VectorLab
{
    // Each car of the list goes, stops and turns in its own way, near what cars of its kind do.
    public static class CarPerformanceChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Cars: "+what);}
        private sealed class Result{public double To100,Top,Stop,Grip;public bool Whole;public int Gears,Down;}
        // Seconds to 100 km/h, km/h at most, metres from 100 km/h: what is right for it, each give or take a share.
        private static readonly (string Name,double To100,double Top,double Stop)[] Right=
        {
            ("Gourami",5.9,255,41),("Sedan",8.3,212,43),("Hatchback",9.4,192,43),("Compact",14,160,46),("Coupe",5.3,248,39),("Minivan",8.4,205,45),("Suv",6.6,235,44),
            ("Offroad",8.7,190,47),("Pickup",8.5,200,46),("Sport",4.1,300,36),("Wagon",7.8,217,42),("Taxi",10.9,188,45),("Van",12.4,158,49)
        };
        private static Result Drive(CarSpec car)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,experimentalAbs:true,experimentalTcs:true,car:car);s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=90;
            void Step(float gas,float brake=0,float steer=0)=>s.Step(new RefinedSpatialDrivingSession.Input(gas,0,brake,steer));
            var r=new Result();for(int i=0;i<120;i++)Step(0,1);
            for(int t=1;t<=120*38;t++){Step(1);if(r.To100==0&&s.ForwardSpeed>=27.78f)r.To100=t/120.0;r.Top=Math.Max(r.Top,s.ForwardSpeed*3.6);r.Gears=Math.Max(r.Gears,s.Powertrain.Gear);}
            for(int t=0;t<120*60&&s.ForwardSpeed>27.78f;t++)Step(0,.35f);
            var from=s.Center;double v=s.ForwardSpeed;for(int t=0;t<120*12&&s.ForwardSpeed>.3f;t++)Step(0,1);r.Stop=(s.Center-from).magnitude*27.78*27.78/(v*v);
            // Round a bend at 70 km/h with the wheel held over.
            for(int t=0;t<120*30&&s.ForwardSpeed<19.4f;t++)Step(1);for(int t=0;t<240;t++)Step(s.ForwardSpeed<19.4f?1:0,0,1);double a=Math.Atan2(s.Heading.x,s.Heading.z);for(int t=0;t<60;t++)Step(s.ForwardSpeed<19.4f?1:0,0,1);
            r.Grip=Math.Abs(Math.IEEERemainder(Math.Atan2(s.Heading.x,s.Heading.z)-a,2*Math.PI))*2*s.ForwardSpeed/9.81;r.Whole=s.Rig.BrokenGuideCount==0&&s.Rig.DetachedWheelCount==0;return r;
        }
        public static void Run()
        {
            var all=CarCatalog.All;var got=new Result[all.Length];Parallel.For(0,all.Length,new ParallelOptions{MaxDegreeOfParallelism=6},i=>got[i]=Drive(all[i].Spec));string wrong="";
            for(int i=0;i<all.Length;i++)
            {
                var r=got[i];int at=Array.FindIndex(Right,q=>q.Name==all[i].Name);Require(at>=0,"What is right for "+all[i].Name);var q=Right[at];
                string text=F($"{all[i].Name}: {all[i].Spec.Mass:F0} kg {all[i].Spec.PeakPower/735.5:F0} PS, 0-100 {r.To100:F1} s, top {r.Top:F0} km/h in {r.Gears}, stop {r.Stop:F1} m, bend {r.Grip:F2} g");Console.WriteLine(text);
                if(!r.Whole||r.Gears<all[i].Spec.Gears-1||Math.Abs(r.To100/q.To100-1)>.12||Math.Abs(r.Top/q.Top-1)>.09||Math.Abs(r.Stop/q.Stop-1)>.10)wrong+=" | "+text;
                for(int k=0;k<i;k++)Require(Math.Abs(r.To100-got[k].To100)>.05||Math.Abs(r.Stop-got[k].Stop)>.5,all[i].Name+" drives like "+all[k].Name);
            }
            Require(wrong=="","Out of its kind"+wrong);Console.WriteLine("VECTOR LAB CAR PERFORMANCE PASS | "+all.Length+" cars");
        }
    }
}
#endif
