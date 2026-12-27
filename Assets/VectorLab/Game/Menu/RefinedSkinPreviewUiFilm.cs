#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // -vector-menu-check FOLDER -vector-ui-film: small pictures of everything that moves, at
    // even steps of time: the title, the choices of the main menu, the way to the car, views,
    // pause, reset. Prints how long the longest frame of each part was.
    public sealed partial class RefinedSkinPreview
    {
        private string filmFolder;
        private float filmLongest,filmFrames,filmTime;
        private bool filmTitle;
        // Called from the first frame on, as the title comes before any check can run.
        private void FilmTitle()
        {
            if(!uiFilm||filmTitle)return;filmTitle=true;var args=System.Environment.GetCommandLineArgs();filmFolder=args[System.Array.IndexOf(args,MenuCheckFlag)+1];Directory.CreateDirectory(filmFolder);
            Application.runInBackground=true;gameSettings.Language=MenuLanguage.Korean;StartCoroutine(Strip("01-title",14,.25f));
        }
        private IEnumerator Strip(string name,int count,float every)
        {
            filmLongest=filmFrames=filmTime=0;float next=0,begun=Time.unscaledTime;bool took=false;
            for(int i=0;i<count;)
            {
                yield return new WaitForEndOfFrame();if(!took)filmLongest=Mathf.Max(filmLongest,Time.unscaledDeltaTime);took=false;filmFrames++;
                if(Time.unscaledTime-begun<next)continue;next+=every;
                var full=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);full.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);full.Apply();
                RenderCapture.Save(full,Path.Combine(filmFolder,name+"-"+i.ToString("00")+".png"));Destroy(full);i++;took=true;
            }
            Debug.Log(System.FormattableString.Invariant($"VECTOR LAB UI FILM | {name}: {filmFrames} frames in {Time.unscaledTime-begun:F1} s, longest {filmLongest*1000:F0} ms"));
        }
        private IEnumerator UiFilm()
        {
            IEnumerator Wait(float s){float until=Time.unscaledTime+s;while(Time.unscaledTime<until)yield return null;}
            IEnumerator Settled(){while(Travelling)yield return null;}
            yield return Settled();if(Array.IndexOf(System.Environment.GetCommandLineArgs(),"-vector-people-film")>=0){yield return PeopleFilm();yield break;}yield return Wait(2);
            MenuCheckGo("Car");yield return Strip("02-car",4,.25f);MenuCheckGo("Weather");yield return Strip("03-weather",4,.3f);
            MenuCheckPick("Map");yield return Strip("04-pick",6,.1f);menu.Walk(1,0);yield return Strip("04-pick-other",4,.08f);menu.Cancel();MenuCheckChoose("Map","Seoul");yield return Strip("04-map",10,.5f);yield return Settled();yield return Wait(1.2f);yield return Strip("05-town",1,.1f);
            MenuCheckPick("Settings");yield return Strip("06-settings",4,.12f);menu.Turn(1);menu.Turn(1);yield return Strip("06-picture",3,.12f);menu.Cancel();yield return Wait(.5f);
            MenuCheckGo("Start");yield return Wait(1.5f);yield return Strip("07-menu",1,.1f);MenuSubmit();yield return Strip("07-start",12,.2f);
            scriptedDrive=true;scriptedThrottle=.6f;yield return Wait(2.5f);yield return Strip("08-drive",1,.1f);
            CycleDrivingCamera();yield return Strip("09-view",5,.14f);scriptedThrottle=0;scriptedBrake=1;yield return Wait(2);
            CycleDrivingCamera();yield return Wait(.8f);CycleDrivingCamera();yield return Strip("10-seat",9,.05f);yield return Wait(.6f);CycleDrivingCamera();yield return Wait(.6f);
            OpenMenu(MenuPage.Pause);yield return Strip("11-pause",4,.12f);MenuCheckPick("Resume");yield return Wait(.6f);
            spatialParkingBrake=true;scriptedBrake=0;scriptedThrottle=.6f;yield return Strip("12-notice",3,.12f);spatialParkingBrake=false;scriptedThrottle=0;
            OpenMenu(MenuPage.Town);yield return Wait(1);yield return Strip("12-town",1,.1f);menu.Cancel();yield return Wait(.5f);if(menu.Open)MenuCheckPick("Resume");
            wheelFilm=(true,1);yield return Wait(.5f);yield return Strip("12-radial",1,.1f);wheelFilm=(false,4);yield return Wait(.1f);yield return Strip("12-radial-trip",1,.1f);wheelFilm=null;
            AskReset();yield return Strip("13-reset",9,.3f);yield return Settled();yield return Wait(3);yield return Strip("13-stand",1,.1f);
            MenuCheckPickNow();yield return Strip("14-main",10,.4f);yield return Settled();
            Debug.Log("VECTOR LAB UI FILM DONE"+(menuCheckError==null?"":" | "+menuCheckError)+(failed?" | failed":""));Application.Quit(failed||menuCheckError!=null?1:0);
        }
        // The same of people: the player sets off, stops, turns and runs; somebody of the town walks, is spoken to, and is frightened.
        private IEnumerator PeopleFilm()
        {
            IEnumerator Wait(float s){float until=Time.unscaledTime+s;while(Time.unscaledTime<until)yield return null;}
            MenuCheckChoose("Map","Seoul");MenuCheckGo("Start");MenuSubmit();while(Travelling)yield return null;yield return Wait(3);
            AskFoot();for(float until=Time.unscaledTime+20;Time.unscaledTime<until&&(boardWay!=0||!OnFoot);)yield return null;yield return Wait(1);
            // Beside the player, looking across the way they go.
            cityFixed=true;footScript=(default,false);var ahead=TrafficVector.FromAngle(DrivingAngle);
            IEnumerator Beside(string name,int count,float every,System.Func<Vector3> who,Vector3 from){filmWho=()=>{var at=who();cityEye=at+from;cityAim=at+Vector3.up*.85f;};yield return Strip(name,count,every);}
            Vector3 Me(){var at=foot.Position;return new Vector3((float)at.X,SpatialGroundAt(at),(float)at.Z);}var left=new Vector3((float)-ahead.Z,.32f,(float)ahead.X)*2.6f+Vector3.up*.3f;
            footScript=(ahead,false);yield return Beside("p1-set-off",12,.09f,Me,left);footScript=(default,false);yield return Beside("p2-stop",10,.09f,Me,left);
            footScript=(ahead*-1,true);yield return Beside("p3-about-run",16,.09f,Me,left);footScript=(default,false);yield return Beside("p4-run-stop",10,.09f,Me,left);yield return Wait(11);yield return Beside("p5-stand",8,.5f,Me,left);
            CityLife.Person some=null;double best=1e9;foreach(var p in cityLife.People){double d=(p.Position-foot.Position).Length;if(p.Doing==CityLife.Doing.Walk&&p.Act==CityLife.Act.None&&p.Velocity.Length>.8&&d<best){best=d;some=p;}}
            if(some!=null)
            {
                Vector3 It(){var at=some.Position;return new Vector3((float)at.X,SpatialGroundAt(at),(float)at.Z);}var side=new Vector3((float)-System.Math.Sin(some.Heading),.3f,(float)System.Math.Cos(some.Heading))*2.5f+Vector3.up*.3f;
                yield return Beside("p6-walker",10,.1f,It,side);cityLife.Address(some,some.Position-TrafficVector.FromAngle(some.Heading)*3,4);yield return Beside("p7-spoken-to",16,.1f,It,side);
                yield return Wait(1);WalkerMotion.Frighten=true;yield return Beside("p8-fright",5,.1f,It,side);WalkerMotion.Frighten=false;yield return Beside("p9-calm",6,.15f,It,side);
            }
            filmWho=null;cityFixed=false;Debug.Log("VECTOR LAB UI FILM DONE");Application.Quit(0);
        }
        private System.Action filmWho;
        private double DrivingAngle=>System.Math.Atan2(DrivingHeading.z,DrivingHeading.x);
        private static float SpatialGroundAt(TrafficVector at)=>(float)SpatialCity.Height(at.X,at.Z,out _,out _);
        private void MenuCheckPickNow(){OpenMenu(MenuPage.Pause);MenuCheckPick("ToMain");}
    }
}
#endif
