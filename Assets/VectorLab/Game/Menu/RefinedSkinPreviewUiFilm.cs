#if UNITY_5_3_OR_NEWER
using System.Collections;
using System.IO;
using UnityEngine;
using VectorLab.Game.Menu;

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
            yield return Settled();yield return Wait(2);
            MenuCheckGo("Car");yield return Strip("02-car",4,.25f);MenuCheckGo("Weather");yield return Strip("03-weather",4,.3f);
            MenuCheckGo("Map");while(gameSettings.LastMap!="City")menu.Adjust(1);yield return Strip("04-map",10,.5f);yield return Settled();yield return Wait(1.2f);yield return Strip("05-town",1,.1f);
            MenuCheckPick("Settings");yield return Strip("06-settings",4,.12f);menu.Turn(1);menu.Turn(1);yield return Strip("06-picture",3,.12f);menu.Cancel();yield return Wait(.5f);
            MenuCheckGo("Start");yield return Wait(1.5f);yield return Strip("07-menu",1,.1f);MenuSubmit();yield return Strip("07-start",12,.2f);
            scriptedDrive=true;scriptedThrottle=.6f;yield return Wait(2.5f);yield return Strip("08-drive",1,.1f);
            CycleDrivingCamera();yield return Strip("09-view",5,.14f);scriptedThrottle=0;scriptedBrake=1;yield return Wait(2);
            CycleDrivingCamera();yield return Wait(.8f);CycleDrivingCamera();yield return Strip("10-seat",9,.05f);yield return Wait(.6f);CycleDrivingCamera();yield return Wait(.6f);
            OpenMenu(MenuPage.Pause);yield return Strip("11-pause",4,.12f);MenuCheckPick("Resume");yield return Wait(.6f);
            spatialParkingBrake=true;scriptedBrake=0;scriptedThrottle=.6f;yield return Strip("12-notice",3,.12f);spatialParkingBrake=false;scriptedThrottle=0;
            OpenMenu(MenuPage.Town);yield return Wait(1);yield return Strip("12-town",1,.1f);menu.Cancel();yield return Wait(.5f);if(menu.Open)MenuCheckPick("Resume");
            radialOpen=true;radialPick=1;yield return Wait(.5f);radialOpen=true;yield return Strip("12-radial",1,.1f);radialOpen=false;
            AskReset();yield return Strip("13-reset",9,.3f);yield return Settled();yield return Wait(3);yield return Strip("13-stand",1,.1f);
            MenuCheckPickNow();yield return Strip("14-main",10,.4f);yield return Settled();
            Debug.Log("VECTOR LAB UI FILM DONE"+(menuCheckError==null?"":" | "+menuCheckError)+(failed?" | failed":""));Application.Quit(failed||menuCheckError!=null?1:0);
        }
        private void MenuCheckPickNow(){OpenMenu(MenuPage.Pause);MenuCheckPick("ToMain");}
    }
}
#endif
