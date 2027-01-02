#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // From one scene to another: the title at the start, another map, the car anew, a blink
    // between two views. The next scene is built in pieces, so that the screen goes on moving;
    // until it stands, a softened picture of the last one fills the screen.
    public sealed partial class RefinedSkinPreview
    {
        // How far the building is, and whether it waits for work beside the game.
        private readonly struct Loading
        {
            public readonly string Id;public readonly float Share;public readonly bool Waits;
            public Loading(string id,float share,bool waits=false){Id=id;Share=share;Waits=waits;}
        }
        private sealed class Journey
        {
            public SceneCurtain.Kind Kind;public Action Before,After;public bool Builds,Started,Done;public int Warm,Told;public string Title,Line;
        }
        private readonly SceneCurtain curtain=new SceneCurtain();
        private readonly UiMotion motion=new UiMotion();
        private Journey journey;
        private IEnumerator<Loading> building;
        private Loading loadAt;
        private Task beside;
        private float loadBegan,loadShown,loadSlowest;
        private string loadSlow;
        // The last picture of the scene before, sharp behind an open menu and soft behind the loading screen.
        private RenderTexture lastPicture,softPicture;
        private bool lastShown;
        private int motionFrame=-1;
        // A film of the moving parts instead of still pictures.
        private bool uiFilm;
        private bool BuildingScene=>building!=null;
        private bool Travelling=>journey!=null||building!=null||curtain.Now!=SceneCurtain.Phase.Open;
        private bool Calm=>gameSettings.CalmMotion;

        // ---- Asking for another scene ----

        private void BeginGame()
        {
            curtain.Still=motion.Still=menuCheck&&!uiFilm;running=false;
            curtain.Close(SceneCurtain.Kind.Boot);ShowDrivingCamera(false);
            journey=new Journey{Kind=SceneCurtain.Kind.Boot,Builds=true,Before=()=>{if(!SizeGiven&&(gameSettings.Width>0||gameSettings.Fullscreen))ApplyDisplay();}};
        }
        // A size given on the command line, or by the check, wins for this run.
        private bool SizeGiven
        {
            get{if(menuCheck)return true;foreach(string arg in Environment.GetCommandLineArgs())if(arg.StartsWith("-screen-",StringComparison.Ordinal))return true;return false;}
        }
        private void Travel(SceneCurtain.Kind kind,Action before,Action after,bool builds=true)
        {
            if(journey!=null)return;
            string map=GameMenu.Known(MapNames,gameSettings.LastMap);
            journey=new Journey{Kind=kind,Before=before,After=after,Builds=builds,Title=PlayerText("Map."+map)};
            if(kind!=SceneCurtain.Kind.Blink){if(running)PausePreview();if(building==null)KeepPicture();}
            curtain.Close(kind);
        }
        private void AskReset()
        {
            if(menu==null){ResetPreview();return;}
            Travel(SceneCurtain.Kind.Again,()=>cameraOrbit.Center(),null);
        }
        private void AskNextMap()
        {
            if(menu==null){NextMap();return;}
            if(!SpatialFlatRoad||journey!=null)return;
            string next=MapNames[(Array.IndexOf(MapNames,GameMenu.Known(MapNames,PlaceNow))+1)%MapNames.Length];
            Travel(SceneCurtain.Kind.Travel,()=>{ChoosePlace(next);gameSettings.LastMap=next;MarkMenuDirty();cameraOrbit.Center();},()=>Intro());
            journey.Title=PlayerText("Map."+next);
        }
        // Another view of the car. Into the cabin and out of it there is no way through the roof: a blink.
        private void ShowView(RefinedDrivingHandling.CameraMode next)
        {
            void Set(){cameraMode=next;cameraOrbit.Center();cameraSnap=true;}
            bool inside=next==RefinedDrivingHandling.CameraMode.Driver||cameraMode==RefinedDrivingHandling.CameraMode.Driver;
            if(menu==null||motion.Still||Calm&&!inside){cameraMoves.Stop();Set();return;}
            if(inside){Travel(SceneCurtain.Kind.Blink,null,()=>{cameraMoves.Stop();Set();},false);return;}
            introducing=false;cameraMoves.Begin(viewShown,.55f);Set();
        }

        // ---- Once a frame ----

        // True while the scene is not to be played: it is going, or not there yet.
        private bool WorkScenes()
        {
            if(menu==null)return false;
            if((uiFilm||journey?.Kind==SceneCurtain.Kind.Boot)&&Time.unscaledDeltaTime>.35f)Debug.Log(FormattableString.Invariant($"VECTOR LAB UI FILM | {Time.unscaledDeltaTime*1000:F0} ms frame, {curtain.What} {curtain.Now}, building {BuildingScene} {loadAt.Id} {loadAt.Share:F2}"));
            FilmTitle();curtain.Step(Time.unscaledDeltaTime);StepMenuSound();
            if(journey==null)
            {
                // The scene behind the open main menu.
                if(building!=null&&StepBuilding(.012f)&&!failed)SceneBehindMenu();
                return false;
            }
            var j=journey;bool blink=j.Kind==SceneCurtain.Kind.Blink;
            if(!curtain.Covered)return !blink;
            if(!j.Started)
            {
                j.Started=true;loadShown=0;
                if(j.Builds){DropBuilding();j.Before?.Invoke();BeginBuilding();return true;}
                j.Before?.Invoke();
            }
            if(building!=null){if(j.Kind==SceneCurtain.Kind.Boot)WarnFirst(false);StepBuilding(.018f);return true;}
            if(j.Kind==SceneCurtain.Kind.Boot&&!j.Done&&WarnFirst(true))return true;
            if(!j.Done)
            {
                // The title and the name of a place are there long enough to be read.
                if(!curtain.Rested)return true;
                // The first picture of all can take seconds: the graphics card makes its programs. The title says so before it.
                if(j.Kind==SceneCurtain.Kind.Boot){if(j.Told++<3)return true;ShowDrivingCamera(true);}
                j.Done=true;j.After?.Invoke();lastShown=false;j.Warm=blink||motion.Still?1:3;return false;
            }
            // Shadows and reflections settle behind the curtain.
            if(j.Warm-->0)return false;
            if(j.Builds&&(j.Kind==SceneCurtain.Kind.Boot||j.Kind==SceneCurtain.Kind.Travel))MenuPlay(MenuSound.Kind.Arrive);
            journey=null;curtain.Open();return false;
        }
#if UNITY_EDITOR
        private Camera loadingCamera;
#endif
        private void ShowDrivingCamera(bool show)
        {
            if(drivingCamera==null)return;
            drivingCamera.enabled=show;
#if UNITY_EDITOR
            // Keep Game View rendering behind the loading UI without drawing unfinished scenery.
            if(!show&&loadingCamera==null)
            {
                loadingCamera=new GameObject("Loading background").AddComponent<Camera>();
                loadingCamera.transform.SetParent(transform,false);
                loadingCamera.clearFlags=CameraClearFlags.SolidColor;
                loadingCamera.backgroundColor=Color.black;
                loadingCamera.cullingMask=0;
                loadingCamera.targetDisplay=drivingCamera.targetDisplay;
            }
            if(loadingCamera!=null)loadingCamera.enabled=!show;
#endif
        }
        private void BeginBuilding()
        {
            loadBegan=Time.realtimeSinceStartup;loadSlowest=0;loadSlow="";running=false;loadAt=new Loading("Ground",0);
            ShowDrivingCamera(false);building=Build(true);
        }
        // A little of the building; true when it is finished, or has failed.
        private bool StepBuilding(float seconds)
        {
            float until=Time.realtimeSinceStartup+seconds;
            try
            {
                while(true)
                {
                    float from=Time.realtimeSinceStartup;string at=loadAt.Id+" "+loadAt.Share.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
                    bool more=building.MoveNext();float took=Time.realtimeSinceStartup-from;if(took>loadSlowest){loadSlowest=took;loadSlow=at;}
                    if(took>.12f)Debug.Log(FormattableString.Invariant($"VECTOR LAB LOAD | {at} took {took*1000:F0} ms in one piece"));
                    if(!more)break;
                    loadAt=building.Current;if(loadAt.Waits||Time.realtimeSinceStartup>=until)return false;
                }
            }
            catch(Exception e){failed=true;running=false;Debug.LogException(e,this);SaveDrivingDiagnostic("load-failure",e);DropBuilding();Release();return true;}
            building=null;loadAt=new Loading("Finish",1);ShowDrivingCamera(journey==null||journey.Kind!=SceneCurtain.Kind.Boot);
            Debug.Log(FormattableString.Invariant($"VECTOR LAB LOAD | {spatialMap} in {Time.realtimeSinceStartup-loadBegan:F2} s, longest piece {loadSlowest*1000:F0} ms ({loadSlow})"));
            return true;
        }
        private void DropBuilding()
        {
            if(building==null)return;
            // What still works beside the game reads the same lists the next scene is made of.
            if(beside!=null)try{beside.Wait();}catch(AggregateException){}
            building.Dispose();building=null;
        }
        // Work that touches nothing of Unity, on another thread while a scene is built in pieces.
        private Task Beside(bool staged,Action work)
        {
            if(!staged){work();return Task.CompletedTask;}
            return beside=Task.Run(work);
        }

        // ---- The scene behind the main menu ----

        private void ChangeSceneBehindMenu()
        {
            if(journey!=null)return;
            if(building==null){KeepPicture();lastShown=true;}else DropBuilding();
            ChoosePlace(gameSettings.LastMap);carName=gameSettings.LastCar;BeginBuilding();
        }
        private void SceneBehindMenu(){PausePreview();SettleClock();FollowMenuSky();lastShown=false;}
        private void FollowMenuSky()
        {
            if(WeatherNames[(int)weather.Mode]!=gameSettings.LastWeather)SetWeather((Weather)Enum.Parse(typeof(Weather),gameSettings.LastWeather));
            if(TimeNames[(int)TimeOfDay]!=gameSettings.LastTime)SetTimeOfDay((SpatialDaytime.Time)Enum.Parse(typeof(SpatialDaytime.Time),gameSettings.LastTime));
        }

        // ---- The last picture ----

        private void KeepPicture()
        {
            if(drivingCamera==null||!drivingCamera.enabled||motion.Still){lastShown=false;return;}
            RenderTexture a=null,b=null,c=null;var prevActive=RenderTexture.active;
            try
            {
                var request=new RenderPipeline.StandardRequest();
                if(!RenderPipeline.SupportsRenderRequest(drivingCamera,request))return;
                int w=Mathf.Max(1,Screen.width),h=Mathf.Max(1,Screen.height);
                if(lastPicture==null||lastPicture.width!=w||lastPicture.height!=h)
                {
                    foreach(var old in new[]{lastPicture,softPicture})if(old!=null)Destroy(old);
                    lastPicture=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Last picture"};
                    softPicture=new RenderTexture(Mathf.Max(1,w/8),Mathf.Max(1,h/8),0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Soft picture",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                }
                request.destination=lastPicture;RenderPipeline.SubmitRenderRequest(drivingCamera,request);
                // Down and up again a few times: soft without a pattern.
                a=RenderTexture.GetTemporary(Mathf.Max(1,w/2),Mathf.Max(1,h/2),0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);b=RenderTexture.GetTemporary(Mathf.Max(1,w/4),Mathf.Max(1,h/4),0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                c=RenderTexture.GetTemporary(Mathf.Max(1,w/16),Mathf.Max(1,h/16),0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);a.filterMode=b.filterMode=c.filterMode=FilterMode.Bilinear;
                Graphics.Blit(lastPicture,a);Graphics.Blit(a,b);Graphics.Blit(b,softPicture);for(int i=0;i<3;i++){Graphics.Blit(softPicture,c);Graphics.Blit(c,softPicture);}
                softReady=true;
            }
            catch(Exception e){Debug.LogWarning("VECTOR LAB SCENES | no picture of the last scene: "+e.Message);softReady=false;}
            finally
            {
                RenderTexture.active=prevActive;
                if(a!=null)RenderTexture.ReleaseTemporary(a);
                if(b!=null)RenderTexture.ReleaseTemporary(b);
                if(c!=null)RenderTexture.ReleaseTemporary(c);
            }
        }
        private bool softReady;
        private void ReleaseScenes()
        {
            DropBuilding();foreach(var item in new[]{lastPicture,softPicture})if(item!=null)Destroy(item);lastPicture=softPicture=null;softReady=false;
        }

        // ---- Drawing ----

        private void StepMotion()
        {
            if(Event.current.type!=EventType.Repaint||motionFrame==Time.frameCount)return;
            motionFrame=Time.frameCount;motion.Step(Time.unscaledDeltaTime);
            if(menu!=null&&menu.Open)motion.Set("hud",0,0);StepMapMove();
            // What belongs to the scene goes before it does, and comes after it.
            float cover=curtain.Cover;uiAlpha=curtain.What==SceneCurtain.Kind.Blink?1:1-UiMotion.Unit(cover*1.9f);
        }
        // Behind the menu while its scene is built.
        private void DrawLastPicture()
        {
            if(!Painting)return;float seen=motion.To("last",0,BuildingScene||lastShown?1:0,BuildingScene?60:5,0);if(seen<=0)return;
            var old=GUI.color;
            if(softReady&&lastPicture!=null){GUI.color=new Color(1,1,1,seen);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),lastPicture);}
            else HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(UiInk.r,UiInk.g,UiInk.b,seen));
            GUI.color=old;
        }
        private void DrawScenes()
        {
            if(menu==null||Event.current.type!=EventType.Repaint)return;
            float cover=curtain.Cover;if(cover<=0)return;
            var matrix=GUI.matrix;var color=GUI.color;var content=GUI.contentColor;float keep=uiAlpha;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.contentColor=Color.white;uiAlpha=1;PrepareUiPictures();PrepareMenuStyles();
                var whole=new Rect(0,0,Screen.width,Screen.height);
                if(curtain.What==SceneCurtain.Kind.Blink){HudFill(whole,new Color(.012f,.013f,.015f,cover));return;}
                bool boot=curtain.What==SceneCurtain.Kind.Boot;
                if(boot||!softReady)HudFill(whole,new Color(UiInk.r,UiInk.g,UiInk.b,cover));
                else
                {
                    // The place left behind, soft and dim, slowly coming nearer.
                    float near=1+.05f*UiMotion.Unit((motion.Now-coverSince)/7),cut=(1-1/near)*.5f;if(Calm)cut=0;GUI.color=new Color(1,1,1,cover);
                    GUI.DrawTextureWithTexCoords(whole,softPicture,new Rect(cut,cut,1-cut*2,1-cut*2));GUI.color=Color.white;
                    HudFill(whole,new Color(UiInk.r,UiInk.g,UiInk.b,cover*(curtain.What==SceneCurtain.Kind.Again?.45f:.66f)));
                }
                if(curtain.Now==SceneCurtain.Phase.Closing&&cover<.02f)coverSince=motion.Now;
                if(boot){if(startWarning.Seen<1)DrawTitle(cover);DrawWarning();}else DrawPlaceCard(cover);
            }
            finally{uiAlpha=keep;GUI.matrix=matrix;GUI.color=color;GUI.contentColor=content;}
        }
        private float coverSince;
        private float LoadShown()
        {
            // Never backwards, and never as if it had stopped.
            float to=journey!=null&&journey.Started?Mathf.Max(loadAt.Share,.02f):curtain.Now==SceneCurtain.Phase.Opening||journey!=null&&journey.Done?1:0;if(building==null&&journey!=null&&journey.Started)to=1;
            loadShown=Mathf.Max(loadShown,Mathf.Lerp(loadShown,to,1-Mathf.Exp(-5*motion.Dt)));if(building!=null)loadShown=Mathf.Min(.97f,loadShown+.008f*motion.Dt);return motion.Still?to:loadShown;
        }
        private float titleClock;
        // The game's own title: the mark, its name letter by letter, and a line that fills as the first scene is built.
        private void DrawTitle(float cover)
        {
            titleClock+=motion.Dt;float t=motion.Still?9:titleClock,w=UiWidth,h=UiHeight,go=curtain.Now==SceneCurtain.Phase.Opening?UiMotion.Smooth((1-cover)*1.6f):0;
            uiAlpha=1-go;const string name="VECTOR LAB";const float gap=9;
            float width=TrackedWidth(name,titleStyle,gap),left=w*.5f-(width+74)*.5f,y=h*.5f-34;
            float mark=UiMotion.Out((t-.10f)/.7f);
            var still=GUI.matrix;float size=1+(Calm?0:.22f*(1-mark));GUIUtility.ScaleAroundPivot(Vector2.one*size,new Vector2(left+24,y+24)*menuScale);
            UiPicture(UiIcon.Mark,left,y,48,new Color(UiMark.r,UiMark.g,UiMark.b,mark));GUI.matrix=still;
            float x=left+74;
            for(int i=0;i<name.Length;i++)
            {
                string letter=name.Substring(i,1);float a=UiMotion.Out((t-.32f-i*.045f)/.55f);
                UiLabel(Scaled(x,y+(Calm?0:7*(1-a)),60,48),letter,titleStyle,new Color(UiText.r,UiText.g,UiText.b,a));x+=TrackedWidth(letter,titleStyle,gap);
            }
            float line=UiMotion.Out((t-.75f)/.6f),wide=260*line,share=LoadShown(),lx=w*.5f-130;
            UiBox(lx,y+92,wide,1.5f,new Color(1,1,1,.16f),0);UiBox(lx,y+92,wide*share,1.5f,UiMark,0);
            var old=stateStyle.alignment;stateStyle.alignment=TextAnchor.MiddleCenter;
            UiLabel(Scaled(lx-60,y+104,380,20),menu.Text("Load."+(building!=null?loadAt.Id:"Picture")),stateStyle,new Color(UiMuted.r,UiMuted.g,UiMuted.b,line*.85f));stateStyle.alignment=old;
            UiLabel(Scaled(w-MenuLeft-200,h-52,200,22),Application.version+" "+menu.Text("Alpha"),smallRight,new Color(1,1,1,.26f*line));
        }
        // Where the way goes: the name of the place, its light, and how far it is built.
        private void DrawPlaceCard(float cover)
        {
            float w=UiWidth,h=UiHeight,a=UiMotion.Unit(cover*2.2f-1.2f),up=Calm?0:10*(1-a);uiAlpha=a;float share=LoadShown();
            bool again=curtain.What==SceneCurtain.Kind.Again;
            if(again)
            {
                UiLabel(Scaled(MenuLeft,h-86,500,24),menu.Text("Load.Again"),menuLabel,UiText);
            }
            else
            {
                string time=menu.Text("Time."+GameMenu.Known(TimeNames,gameSettings.LastTime)),weather=menu.Text("Weather."+GameMenu.Known(WeatherNames,gameSettings.LastWeather)),car=menu.Text("Car."+GameMenu.Known(CarView.Names,gameSettings.LastCar));
                UiLabel(Scaled(MenuLeft,h-178+up,900,58),journey?.Title??cardTitle,placeStyle,UiText);if(journey?.Title!=null)cardTitle=journey.Title;
                UiLabel(Scaled(MenuLeft+2,h-116+up,900,26),time+"   ·   "+weather+"   ·   "+car,menuLabel,UiMuted);
                UiLabel(Scaled(w-MenuLeft-320,h-86,320,24),menu.Text("Load."+(building!=null?loadAt.Id:"Finish")),smallRight,UiMuted);
            }
            UiBox(MenuLeft,h-54,w-2*MenuLeft,1.5f,new Color(1,1,1,.16f),0);UiBox(MenuLeft,h-54,(w-2*MenuLeft)*share,1.5f,UiMark,0);
        }
        private string cardTitle="";

        // ---- The camera between views ----

        private readonly CameraMoves cameraMoves=new CameraMoves();
        // As last shown, in the car's own frame and without the shaking.
        private CameraMoves.View viewShown;
        private RefinedDrivingHandling.CameraPose MoveView(RefinedDrivingHandling.CameraPose view,Vector3 center,Vector3 heading)
        {
            heading.y=0;heading=heading.sqrMagnitude>1e-6f?heading.normalized:Vector3.forward;
            var own=CameraMoves.Into(view.Position,view.Look,view.Fov,center,heading);
            if(cameraMoves.Busy)
            {
                if(Mathf.Max(lastThrottle,lastReverse)>.12f||lastBrake>.12f)cameraMoves.Hurry();
                own=cameraMoves.Step(own,running?Time.unscaledDeltaTime:0);CameraMoves.OutOf(own,center,heading,out var eye,out var look);view=new RefinedDrivingHandling.CameraPose(eye,look,own.Fov);
                if(spatialSession?.Road!=null)view=RefinedDrivingHandling.ConstrainCamera(view,spatialSession.Road);drivingCamera.fieldOfView=view.Fov;
            }
            viewShown=own;return view;
        }
        // The first look at the car, from the front and round to its place behind.
        private void Intro(bool fromMenu=false)
        {
            if(motion.Still||Calm||cameraMode==RefinedDrivingHandling.CameraMode.Driver)return;
            introducing=true;cameraMoves.Begin(fromMenu?viewShown:new CameraMoves.View(new Vector3(-4.6f,1.25f,5.4f),new Vector3(0,.35f,.2f),40),fromMenu?2.1f:2.6f);
        }
        // The instruments come once the camera is nearly in its place.
        private bool introducing;
        private float HudShare=>motion.To("hud",0,introducing&&cameraMoves.Busy&&!cameraMoves.Arriving?0:1,7,0);
    }
}
#endif
