#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Implemented for HDRP outside this assembly, like the time of day.
    public interface IGraphicsPresetRenderer
    {
        void Apply(GraphicsOptions picture,Camera camera,bool rain);
        // How far the reflections of a wet road have come in, 0 to 1.
        void Mirror(float share);
        // Rendered width and height against the window.
        void SetScale(float scale);
        // A camera for a mirror, like the game's own but simpler.
        void ApplyMirror(Camera mirror,Camera camera);
        // Daylight thrown around in the cabin.
        void CabinLight(Light light,float candela);
        // On foot nothing blurs because the view turns or walks along.
        bool Walks { set; }
        // What paint and glass mirror follows this place, in the world.
        void Surround(Vector3 at,float dt,float pressure);
        // Clears temporal history (TAA/DLSS/SSR/SSGI) on sharp camera cuts/turns such as looking backward.
        void ResetHistory(Camera camera);
        // Whether this computer can trace reflections.
        bool RayTracing { get; }
        // Whether the graphics card has DLSS, and which kind of it to use from the next Apply on.
        bool DlssAvailable { get; }
        DlssMode Dlss { set; }
    }
    // The player's picture settings at work: details, frame limit, automatic
    // resolution and the frame counter.
    public sealed partial class RefinedSkinPreview
    {
        public static IGraphicsPresetRenderer GraphicsRenderer { get; set; }
        private const int AutoScaleTarget=60;
        private readonly AdaptiveScale autoScale=new AdaptiveScale();
        private readonly FrameTiming[] frameTimings=new FrameTiming[1];
        // Zero where the driver does not tell.
        private float gpuMs,shownFps,shownGpu,countedTime;
        private int countedFrames,countedGpu;
        private bool pictureAsked,pictureApplied;
        private float ownLodBias=-1;
        private string fpsText="";

        // -vector-graphics <preset> and -vector-graphics-set name=value,... for runs without the menu.
        private void ReadPictureFlags(string[] args)
        {
            // Checks and pictures go without DLSS unless they ask for it: -vector-dlss <mode>
            int dlss=Array.IndexOf(args,"-vector-dlss");gameSettings.Dlss=dlss>=0&&dlss+1<args.Length?(DlssMode)Enum.Parse(typeof(DlssMode),args[dlss+1],true):DlssMode.Off;
            int preset=Array.IndexOf(args,"-vector-graphics");
            if(preset>=0&&preset+1<args.Length){gameSettings.SetGraphics((GraphicsPreset)Enum.Parse(typeof(GraphicsPreset),args[preset+1],true));pictureAsked=true;}
            int parts=Array.IndexOf(args,"-vector-graphics-set");
            if(parts<0||parts+1>=args.Length)return;
            foreach(string part in args[parts+1].Split(','))
            {
                int at=part.IndexOf('=');string text=part.Substring(at+1);
                object value=text=="true"?true:text=="false"?false:double.TryParse(text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out double number)?(object)number:text;
                if(at<1||!gameSettings.SetPicture(part.Substring(0,at),value))throw new ArgumentException("Unknown graphics option "+part);
            }
            pictureAsked=true;
        }
        private static GraphicsPreset AdvisedPreset()=>GraphicsAdvice.For(SystemInfo.graphicsDeviceName,SystemInfo.graphicsDeviceVendorID,SystemInfo.graphicsMemorySize);
        private int GrassReach=>gameSettings.Picture.Grass==DetailLevel.Off?-1:gameSettings.Picture.Grass==DetailLevel.Low?2:gameSettings.Picture.Grass==DetailLevel.Medium?3:SpatialMeadowGrassView.Radius;
        private GraphicsOptions PictureNow=>gameSettings.Picture;
        private DlssMode dlssShown;
        private DlssMode DlssNow=>GraphicsRenderer!=null&&GraphicsRenderer.DlssAvailable?DlssChoice.For(gameSettings.Dlss,Screen.height):DlssMode.Off;
        private void ApplyPicture()
        {
            pictureApplied=true;
            var picture=gameSettings.Picture;
            autoScale.Reset(picture.Scale);
            dlssShown=DlssNow;if(GraphicsRenderer!=null)GraphicsRenderer.Dlss=dlssShown;
            GraphicsRenderer?.SetScale(picture.Scale);GraphicsRenderer?.Apply(picture,drivingCamera,RoadWet);carView?.RenewMirrors();
            QualitySettings.globalTextureMipmapLimit=picture.Textures==DetailLevel.High?0:picture.Textures==DetailLevel.Medium?1:2;
            bool lowest=picture.Shadows==DetailLevel.Off&&!picture.AmbientOcclusion;
            bool low=!lowest&&picture.Shadows<=DetailLevel.Low&&!picture.AmbientOcclusion;
            bool medium=!lowest&&!low&&picture.Shadows==DetailLevel.Medium;
            // High and better keep what the project is set to.
            if(ownLodBias<0)ownLodBias=QualitySettings.lodBias;
            QualitySettings.lodBias=(lowest?.55f:low?.75f:medium?ownLodBias*.7f:ownLodBias)*(lowest||low||medium?Mathf.Max(1,picture.Distance):picture.Distance);
            CityView.ViewScale=picture.Distance;
            int samples=picture.AnisotropySamples;
            if(samples>0)Texture.SetGlobalAnisotropicFilteringLimits(samples,samples);
            QualitySettings.anisotropicFiltering=samples==0?AnisotropicFiltering.Disable:AnisotropicFiltering.ForceEnable;
            CityView.DetailScale=lowest?.45f:low?.70f:medium?.90f:1f;
            CityView.ShopLightsEnabled=!lowest&&!low;
            if(drivingCamera!=null)
            {
                // How far one sees belongs to the map: houses cost little, and nothing may end in the air.
                CityView.Watcher=drivingCamera;
            }
            QualitySettings.vSyncCount=gameSettings.VSync?1:0;
            Application.targetFrameRate=gameSettings.VSync||gameSettings.FrameLimit==0?-1:gameSettings.FrameLimit;
            meadowGrass?.SetReach(GrassReach);
            // Clouds, haze and the light in the shade go by these settings too; with a clock that stands still nothing else would draw them anew.
            if(DaytimeRenderer!=null&&drivingCamera!=null){ShowSky();DaytimeRenderer.Streets(CityActive);}
        }
        // Every frame, in the menu as well.
        private void UpdatePicture()
        {
            // Another size of the picture may want another kind of DLSS.
            if(pictureApplied&&drivingCamera!=null&&DlssNow!=dlssShown)ApplyPicture();
            if(pictureAsked&&drivingCamera!=null){pictureAsked=false;ApplyPicture();}
            FrameTimingManager.CaptureFrameTimings();
            gpuMs=FrameTimingManager.GetLatestTimings(1,frameTimings)>0?(float)frameTimings[0].gpuFrameTime:0;
            float dt=Time.unscaledDeltaTime;
            if(pictureApplied&&gameSettings.Picture.AutoScale&&DlssNow==DlssMode.Off)
            {
                int target=!gameSettings.VSync&&gameSettings.FrameLimit>0?gameSettings.FrameLimit:AutoScaleTarget;
                // Some integrated GPU drivers report 0 for gpuFrameTime; fall back to wall-clock frame time while driving.
                float measured=gpuMs>0?gpuMs:(running&&Time.timeScale>0?Mathf.Min(dt*1000f,100f):0);
                if(autoScale.Next(measured,dt,1000f/target,gameSettings.Picture.Scale))GraphicsRenderer?.SetScale(autoScale.Scale);
            }
            if(GraphicsRenderer!=null)GraphicsRenderer.Walks=OnFoot&&!RidingCar;
            if(drivingCamera!=null)GraphicsRenderer?.Surround(SurroundedAt(),dt,cityView?.DetailPressure??0);
            countedTime+=dt;countedFrames++;if(gpuMs>0){shownGpu+=gpuMs;countedGpu++;}
            if(countedTime<.5f)return;
            shownFps=countedFrames/countedTime;
            fpsText=FormattableString.Invariant($"{shownFps:F0} FPS   GPU {(countedGpu>0?(shownGpu/countedGpu).ToString("F1",System.Globalization.CultureInfo.InvariantCulture):"-")} ms   {(DlssNow!=DlssMode.Off?"DLSS ":"")}{(DlssNow!=DlssMode.Off?DlssChoice.Share(DlssNow):gameSettings.Picture.AutoScale?autoScale.Scale:gameSettings.Picture.Scale)*100:F0}%");
            countedTime=0;countedFrames=countedGpu=0;shownGpu=0;
        }
        // Light that bounces takes its colour from what stands around here. So it belongs to the person or the car, never to the eye:
        // else walls turn red as soon as the eye swings past a red post. In a workshop its middle, away from the posts.
        private Vector3 SurroundedAt()
        {
            if(tourPerson is Vector3 there)return Room(there);
            if(cityFixed||solver==null)return drivingCamera.transform.position;
            if(OnFoot&&footView!=null&&!Below&&UnderRoof&&!oldAir)return transform.TransformPoint(OpenAir());
            return Room(OnFoot&&footView!=null?transform.TransformPoint(footView.InFront(Vector3.zero))+Vector3.up*.9f:transform.TransformPoint(DrivingCenter));
            Vector3 Room(Vector3 at)=>CityActive&&SpatialCityStation.InWorkshop(at,out var middle)?middle+Vector3.up*.6f:at;
        }
        // Under a roof the picture is taken before the house all the same: it lights and is mirrored by everything for 70 m around,
        // so one of a dim room turned the whole street behind the window black, up to where the picture ends. Rooms glow by themselves.
        private readonly bool oldAir=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-old-air")>=0;
        private Vector3 OpenAir()
        {
            var at=FootStands;float up=at.y+.9f;
            if(InTower){var middle=SpatialCityTower.Top;var off=new Vector3(at.x-middle.x,0,at.z-middle.z);off=off.sqrMagnitude>.01f?off.normalized:Vector3.right;return new Vector3(middle.x,up,middle.z)+off*(SpatialCityTower.StepOut+3);}
            Vector3 front,way;if(indoor?.Shop!=null){front=indoor.Shop.Door;way=indoor.Shop.Way*-1;}
            else if(indoor?.Site!=null){var s=indoor.Site;front=s.At(s.HallWide*.5f,0);way=s.Out;}
            else return new Vector3(at.x,up,at.z);
            front+=way*5;return new Vector3(front.x,SpatialCityScenery.Base+.9f,front.z);
        }
        private Vector3? tourPerson;
        private void DrawFrameCounter()
        {
            if(!gameSettings.ShowFps||Event.current.type!=EventType.Repaint)return;
            PrepareMenuStyles();
            var area=Scaled(Screen.width/menuScale-284,12,272,28);
            UiRound(area,UiPanel,6*menuScale);UiLabel(area,fpsText,menuKey,UiText);
        }
    }
}
#endif
