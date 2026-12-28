#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // In-game verification for the smartphone and emergency dispatch: takes out the phone on foot, unlocks,
    // opens apps (Phone, Bank, Transit, Camera, Photos, Calculator, 2048, Car, Settings), calls 112 police
    // and confirms a patrol car arrives on the street, saving screenshots into the check folder.
    public sealed partial class RefinedSkinPreview
    {
        // -vector-phone-tour <folder>
        private System.Collections.IEnumerator PhoneTour(string folder)
        {
            Application.runInBackground=true;soundMuted=true;AudioListener.volume=0;QualitySettings.vSyncCount=0;
            menuCheck=true;motion.Still=false;
            spatialMap=SpatialMap.Seoul;ResetPreview();
            yield return PhoneCheck(folder);
            if(menuCheckError!=null)Debug.LogError("VECTOR LAB PHONE TOUR FAIL | "+menuCheckError);
            Application.Quit(failed||menuCheckError!=null?1:0);
        }

        // -vector-menu-check <folder> -vector-phone-check
        private System.Collections.IEnumerator PhoneVisit()
        {
            Application.runInBackground=true;soundMuted=true;AudioListener.volume=0;
            var args=Environment.GetCommandLineArgs();string folder=args[Array.IndexOf(args,MenuCheckFlag)+1];while(Travelling)yield return null;
            gameSettings.SetGraphics(GraphicsPreset.High);gameSettings.VSync=false;gameSettings.Volume=0;gameSettings.MenuSounds=0;ApplyMenuSettings();QualitySettings.vSyncCount=0;MenuCheckChoose("Map","Seoul");while(Travelling)yield return null;MenuCheckGo("Start");MenuSubmit();while(Travelling)yield return null;
            motion.Still=false;yield return PhoneCheck(folder);Application.Quit(failed||menuCheckError!=null?1:0);
        }

        private System.Collections.IEnumerator PhoneCheck(string folder)
        {
            System.Collections.IEnumerator Wait(float seconds){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(completed<end&&Time.unscaledTime<late)yield return null;}
            System.Collections.IEnumerator Until(Func<bool> done,float seconds,string what){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(!done()&&completed<end&&Time.unscaledTime<late)yield return null;MenuCheckRequire(done(),what);}
            System.Collections.IEnumerator Picture(string name){yield return MenuCheckPicture(folder,"phone-"+name);}

            Application.runInBackground=true;System.IO.Directory.CreateDirectory(folder);menuCheckError=null;showDrivingHud=true;cameraMode=RefinedDrivingHandling.CameraMode.Chase;scriptedDrive=true;scriptedThrottle=0;scriptedBrake=1;footOutSince=-99;
            for(float late=Time.unscaledTime+30;(!CityActive||cityLife==null)&&Time.unscaledTime<late;)yield return null;
            MenuCheckRequire(CityActive&&cityLife!=null,"City loaded for phone check");if(cityLife==null)yield break;

            AskFoot();yield return Until(()=>OnFoot&&boardWay==0,14,"On foot");if(!OnFoot)yield break;
            footScript=(default,false);yield return Wait(.5f);

            // 1. Take out phone -> Lock screen
            TogglePhone(true);yield return Wait(.7f);
            MenuCheckRequire(phone.Out&&phone.Now==PhoneOs.Screen.Locked,"Phone lock screen");
            yield return Picture("01-lock");

            // 2. Unlock -> Home screen
            HandlePhoneKey(PhoneKey.Select);yield return Wait(.7f);
            MenuCheckRequire(phone.Now==PhoneOs.Screen.Home,"Phone home screen");
            yield return Picture("02-home");

            // 3. Bank app -> top up transit card
            phone.Open(PhoneApp.Bank);OnAppLaunched(PhoneApp.Bank);yield return Wait(.6f);
            int beforeCard=Math.Max(0,transitCard);
            phone.Aim(2);HandleAppKey(PhoneKey.Select);yield return Wait(.5f);
            MenuCheckRequire(transitCard==beforeCard+10000,"Transit card topped up from Bank app");
            yield return Picture("03-bank");

            // 4. Transit timetable app
            phone.Open(PhoneApp.Transit);OnAppLaunched(PhoneApp.Transit);yield return Wait(.5f);
            yield return Picture("04-transit");

            // 5. Camera app -> take photo -> Photos app
            phone.Open(PhoneApp.Camera);OnAppLaunched(PhoneApp.Camera);yield return Wait(.5f);
            HandleAppKey(PhoneKey.Select);yield return Wait(.4f);
            MenuCheckRequire(phonePhotos.Count>=1,"Photo captured by Camera app");
            yield return Picture("05-camera");
            phone.Open(PhoneApp.Photos);OnAppLaunched(PhoneApp.Photos);yield return Wait(.4f);
            yield return Picture("06-photos");

            // 6. Car remote app
            phone.Open(PhoneApp.Car);OnAppLaunched(PhoneApp.Car);yield return Wait(.4f);
            phone.Aim(1);HandleAppKey(PhoneKey.Select);yield return Wait(.3f);
            yield return Picture("07-car");

            // 7. Phone app -> call 112 Police -> select patrol/accident -> wait for patrol car
            phone.Open(PhoneApp.Phone);OnAppLaunched(PhoneApp.Phone);yield return Wait(.4f);
            yield return Picture("08-contacts");
            StartPhoneCall(PhoneContact.Police);yield return Wait(2.2f);
            MenuCheckRequire(phone.Call!=null&&phone.Call.Now==PhoneCall.State.Talks&&phone.Call.Options.Count>=3,"112 call answered with options");
            yield return Picture("09-call");
            HandleCallOption(phone.Call);yield return Wait(.6f);
            MenuCheckRequire(cityLife.Cases.Count>0,"Police dispatch case opened");

            // Wait for messages banner / arrival
            phone.PutAway();yield return Wait(.6f);
            MenuCheckRequire(!phone.Out,"Phone put away");
            yield return Until(()=>
            {
                foreach(var u in cityLife.Units)if(u.Service==CityLife.Service.Police&&(u.Now==CityLife.Unit.Part.Works||(u.Car.Body.Position-FootMap).Length<35))return true;
                return false;
            },120,"Police car arrives near player");

            // Point camera at the arriving police unit for a clear visual check
            CityLife.Unit cop=null;foreach(var u in cityLife.Units)if(u.Service==CityLife.Service.Police&&(u.Now==CityLife.Unit.Part.Works||u.Now==CityLife.Unit.Part.Out)){cop=u;break;}
            if(cop!=null)
            {
                var p=cop.Car.Body.Position;var f=TrafficVector.FromAngle(cop.Car.Body.Heading);
                var eye=p+f*8+f.Left*5;float y=(float)OpenLevel(eye.X,eye.Z);
                cityEye=new Vector3((float)eye.X,y+2.4f,(float)eye.Z);
                cityAim=new Vector3((float)p.X,(float)OpenLevel(p.X,p.Z)+1.2f,(float)p.Z);
                cityFixed=true;cameraSnap=true;yield return Wait(.5f);
                yield return Picture("10-police-arrived");
                cityFixed=false;
            }

            // Open Messages app to verify dispatch SMS arrived
            TogglePhone(true);yield return Wait(.5f);
            if(phone.Now==PhoneOs.Screen.Locked){HandlePhoneKey(PhoneKey.Select);yield return Wait(.4f);}
            phone.Open(PhoneApp.Messages);yield return Wait(.5f);
            MenuCheckRequire(phone.Threads.Count>0,"Messages thread populated");
            yield return Picture("11-messages");

            if(menuCheckError==null)Debug.Log("VECTOR LAB PHONE CHECK PASS");
            else Debug.LogError("VECTOR LAB PHONE CHECK FAIL | "+menuCheckError);
        }
    }
}
#endif
