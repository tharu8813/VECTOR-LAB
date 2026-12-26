using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab
{
    // What moves on the screen: values that glide, the curtain between scenes, and the
    // camera on its way from one view of the car to another.
    public static class ScreenMotionChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Screen motion: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        public static void Run()
        {
            // The same way at any frame rate, never past the goal.
            float Glide(int fps){var m=new UiMotion();float at=0;for(int i=0;i<fps/4;i++){m.Step(1f/fps);float next=m.To("x",0,1,12,0);Require(next>=at&&next<=1,"Never back or beyond");at=next;}return at;}
            Require(Math.Abs(Glide(60)-Glide(240))<1e-3f&&Glide(60)>.9f,"Frame rate does not matter: "+Glide(60)+" "+Glide(240));
            var motion=new UiMotion();motion.Step(3);Require(motion.Dt<=.05f,"A hitch is not motion");motion.Step(float.NaN);Require(motion.Dt==0,"No time from nonsense");
            motion.Still=true;Require(motion.To("y",1,5,1,0)==5,"At once when asked");
            foreach(Func<float,float> curve in new Func<float,float>[]{UiMotion.Out,UiMotion.Smooth}){Require(curve(0)==0&&curve(1)==1&&curve(-4)==0&&curve(9)==1&&curve(float.NaN)==0,"Ends of a curve");for(int i=0;i<100;i++)Require(curve((i+1)/100f)>=curve(i/100f),"Only forwards");}
            Curtain();Moves();Grain();
            Debug.Log("VECTOR LAB SCREEN MOTION PASS");
        }
        private static void Curtain()
        {
            foreach(SceneCurtain.Kind kind in Enum.GetValues(typeof(SceneCurtain.Kind)))
            {
                var c=new SceneCurtain();Require(c.Cover==0,"Nothing in the way at first");c.Close(kind);float cover=c.Cover;int frames=0;
                while(!c.Covered){c.Step(1/60f);Require(c.Cover>=cover-1e-6f,"Only closes");cover=c.Cover;Require(++frames<90,"Closes in time");}
                Require(c.Cover==1,"Whole");while(!c.Rested){c.Step(1/60f);Require(++frames<200,"Rests in time");}
                // A long step behind it does not swallow the opening.
                c.Open();c.Step(4);Require(c.Now==SceneCurtain.Phase.Opening&&c.Cover>.3f,"Seen to open after a hitch: "+kind+" "+c.Cover);cover=c.Cover;
                while(c.Now!=SceneCurtain.Phase.Open){c.Step(1/60f);Require(c.Cover<=cover+1e-6f,"Only opens");cover=c.Cover;Require(++frames<300,"Opens in time");}
                Require(c.Cover==0,"Gone");
            }
            var again=new SceneCurtain();again.Close(SceneCurtain.Kind.Travel);while(!again.Covered)again.Step(1/60f);again.Open();for(int i=0;i<20;i++)again.Step(1/60f);
            float was=again.Cover;again.Close(SceneCurtain.Kind.Again);Require(Math.Abs(again.Cover-was)<.08f,F($"No jump when it turns round: {was:F2} {again.Cover:F2}"));
            var still=new SceneCurtain{Still=true};still.Close(SceneCurtain.Kind.Travel);Require(still.Rested,"At once");still.Open();Require(still.Cover==0,"And open at once");
        }
        private static void Moves()
        {
            var centre=new Vector3(12,3,-40);
            CameraMoves.View Of(RefinedDrivingHandling.CameraMode mode,Vector3 heading){var p=RefinedDrivingHandling.CameraTarget(centre,heading,0,mode);return CameraMoves.Into(p.Position,p.Look,p.Fov,centre,heading);}
            for(int i=0;i<16;i++)
            {
                double a=i*Math.PI/8;var heading=new Vector3((float)Math.Sin(a),0,(float)Math.Cos(a));var pose=RefinedDrivingHandling.CameraTarget(centre,heading,0,RefinedDrivingHandling.CameraMode.Chase);
                var own=CameraMoves.Into(pose.Position,pose.Look,pose.Fov,centre,heading);CameraMoves.OutOf(own,centre,heading,out var eye,out var look);
                Require((eye-pose.Position).magnitude<1e-4f&&(look-pose.Look).magnitude<1e-4f&&Math.Abs(own.Eye.x)<1e-4f&&own.Eye.z<0,"There and back");
            }
            var chase=Of(RefinedDrivingHandling.CameraMode.Chase,Vector3.forward);var moves=new CameraMoves();
            Require(moves.Step(chase,1/60f).Eye.Equals(chase.Eye),"Exactly the view asked for when nothing changes");
            // From the front of the car to behind it: round it at a distance, in even steps.
            var front=new CameraMoves.View(new Vector3(4.5f,1.6f,6.5f),new Vector3(0,.35f,0),42);moves.Begin(front,2.4f);var last=front;float nearest=99,step=0,seconds=0;
            while(moves.Busy){var v=moves.Step(chase,1/60f);seconds+=1/60f;nearest=Math.Min(nearest,(float)Math.Sqrt(v.Eye.x*v.Eye.x+v.Eye.z*v.Eye.z));step=Math.Max(step,(v.Eye-last.Eye).magnitude);last=v;}
            Require((last.Eye-chase.Eye).magnitude<1e-4f&&nearest>5&&nearest>-chase.Eye.z-.01f&&step<.35f&&seconds<2.45f,F($"Round the car: {nearest:F1} m, {step:F2} m a frame, {seconds:F2} s"));
            // Hurried, it is there soon and without a jump.
            moves.Begin(front,2.4f);last=front;step=0;seconds=0;for(int i=0;i<30;i++)last=moves.Step(chase,1/60f);moves.Hurry();while(moves.Busy){var v=moves.Step(chase,1/60f);step=Math.Max(step,(v.Eye-last.Eye).magnitude);last=v;seconds+=1/60f;}
            Require(seconds<.5f&&step<1.6f,F($"Hurried: {seconds:F2} s, {step:F2} m a frame"));
            var above=Of(RefinedDrivingHandling.CameraMode.Overhead,Vector3.forward);for(int i=0;i<=20;i++){var v=CameraMoves.Between(chase,above,i/20f);Require(Math.Abs(v.Eye.x)<1e-3f&&v.Eye.y>=chase.Eye.y-1e-3f,"Straight up from behind");}
        }
        // The tremble is not a machine: it does not come back after any short time.
        private static void Grain()
        {
            const int n=4000;var x=new float[n];double square=0;for(int i=0;i<n;i++){x[i]=CameraShake.Noise(i*.05f,3);square+=x[i]*x[i];Require(Math.Abs(x[i])<=1,"Noise stays within one");if(i>0)Require(Math.Abs(x[i]-x[i-1])<.25f,"Smooth");}
            double most=0;for(int lag=60;lag<1500;lag+=7){double sum=0;for(int i=0;i+lag<n;i++)sum+=x[i]*x[i+lag];most=Math.Max(most,sum/(n-lag)/(square/n));}
            Require(most<.4,F($"Repeats itself: {most:F2}"));
        }
    }
}
