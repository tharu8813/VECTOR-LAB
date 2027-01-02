#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The clock and the weather of the drive, and everything that follows them:
    // the sky, lamps of the map, wet ground and the lamps of the car that switch
    // themselves on. Both stand still while the game is paused.
    public sealed partial class RefinedSkinPreview
    {
        private double hour=SpatialSkyClock.DayHour,shownHour=SpatialSkyClock.DayHour;
        private SpatialSkyClock.Look skyLook=SpatialSkyClock.At(SpatialSkyClock.DayHour);
        private readonly SpatialWeather weather=new SpatialWeather(Environment.TickCount&0xffff);
        private float shownCover;
        private bool lampsWanted,lampsAlone;
        public SpatialDaytime.Time TimeOfDay { get; private set; }
        public double Hour=>hour;
        public bool Raining=>weather.Raining;
        // Rain or its traces: the road mirrors.
        private bool RoadWet=>weather.Raining||weather.Film>.004f||weather.Puddles>.004f||weather.Gutters>.004f;
        private Color SkyWhite=>SpatialDaytime.White(skyLook,weather.Cover)*EyeShare;

        private void SetTimeOfDay(SpatialDaytime.Time time)=>SetHour(SpatialDaytime.Hour(time));
        // A jump of the clock. The car's lamps then fit the light, whatever they were.
        private void SetHour(double to)
        {
            if(DaytimeRenderer==null)return;
            hour=SpatialSkyClock.Wrap(to);ShowSky();DaytimeRenderer.Streets(CityActive);
            lampsWanted=lampsAlone=WantsLamps;SetHeadlights(lampsWanted);
        }
        public void SetRain(bool rain)=>SetWeather(rain?Weather.Rain:Weather.Clear);
        // The weather as it is in the middle of it, at once.
        private void SetWeather(Weather to){weather.Settle(to);WeatherJumped();}
        private void WeatherJumped(){SetHour(hour);Dampen();MirrorRoad();}
        private bool WantsLamps=>Raining||skyLook.SunHeight<SpatialSkyClock.PlayerLamps;
        private void ShowSky()
        {
            shownHour=hour;shownCover=weather.Cover;skyLook=SpatialSkyClock.At(hour);TimeOfDay=SpatialDaytime.At(hour);
            DaytimeRenderer.Show(skyLook,shownCover);ShowMapLights();
        }
        // Once a frame, before anything is drawn.
        private void StepSky()
        {
            float dt=running&&Time.timeScale>0?Mathf.Min(Time.deltaTime,.25f):0;
            if(dt<=0)return;
            weather.Step(dt);
            if(DaytimeRenderer!=null)
            {
                hour=SpatialSkyClock.Pass(hour,dt,gameSettings.Flow);float cover=weather.Cover;
                if(SpatialSkyClock.Moved(shownHour,hour)||Mathf.Abs(cover-shownCover)>=.003f||cover!=shownCover&&(cover==0||cover==1))ShowSky();
                WatchLamps();
            }
            Dampen();MirrorRoad();StepEyes(dt);
        }

        // ---- The eye ----

        private readonly EyeAdaptation eyes=new EyeAdaptation();
        private bool eyesOpen,eyesAsked;
        private RenderTexture eyePicture;
        // Things with a brightness of their own follow the exposure too.
        private float EyeShare=>Mathf.Pow(2,-eyes.Offset);
        // Pictures for comparison keep the exposure of the hour, unless -vector-eyes asks for more.
        private void StepEyes(float dt)
        {
            if(!eyesAsked)
            {
                eyesAsked=true;var args=Environment.GetCommandLineArgs();bool picture=(Array.IndexOf(args,"-vector-render-png")>=0||Array.IndexOf(args,"-vector-render-tour")>=0)&&Array.IndexOf(args,"-vector-render-frames")<0;
                eyesOpen=DaytimeRenderer!=null&&SystemInfo.supportsAsyncGPUReadback&&!Application.isBatchMode&&Array.IndexOf(args,"-vector-eyes-off")<0&&(!picture||Array.IndexOf(args,"-vector-eyes")>=0);
                if(eyesOpen){ShowSky();StartCoroutine(LookAround());}
            }
            if(!eyesOpen)return;
            eyes.Step(dt);DaytimeRenderer.Eyes(eyes.Offset);
        }
        // Five times a second the finished picture, made small, comes back from the graphics card.
        private System.Collections.IEnumerator LookAround()
        {
            var end=new WaitForEndOfFrame();var rest=new WaitForSeconds(.2f);
            while(true)
            {
                yield return rest;yield return end;
                if(!running||Screen.width<64)continue;
                if(eyePicture==null||eyePicture.width!=Screen.width||eyePicture.height!=Screen.height)
                {
                    if(eyePicture!=null){eyePicture.Release();Destroy(eyePicture);}
                    eyePicture=new RenderTexture(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){name="What the eye sees",useMipMap=true,autoGenerateMips=false};
                }
                float with=eyes.Offset;ScreenCapture.CaptureScreenshotIntoRenderTexture(eyePicture);eyePicture.GenerateMips();
                int mip=Mathf.Min(6,eyePicture.mipmapCount-1);
                UnityEngine.Rendering.AsyncGPUReadback.Request(eyePicture,mip,TextureFormat.RGBA32,answer=>
                {
                    if(answer.hasError||this==null)return;
                    var seen=answer.GetData<Color32>();int w=answer.width,h=answer.height;double sum=0,all=0;
                    for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                    {
                        // The middle counts most. The instruments below count little.
                        float u=(x+.5f)/w*2-1,v=(y+.5f)/h*2-1,weight=Mathf.Exp(-2*(u*u+v*v));var c=seen[y*w+x];
                        sum+=weight*(.2126*c.r+.7152*c.g+.0722*c.b)/255;all+=weight;
                    }
                    seenBrightness=(float)(sum/all);eyes.Look(seenBrightness,with);
                });
            }
        }
        private float seenBrightness;
        private void CloseEyes(){if(eyePicture!=null){eyePicture.Release();Destroy(eyePicture);eyePicture=null;}}

        // The lamps come on by themselves at dusk and in the rain, and go off again only
        // if they did. Whoever has used the switch since then keeps his choice.
        private void WatchLamps()
        {
            bool off=controls.Lamps==CarControls.Beam.Off,want=WantsLamps;if(off)lampsAlone=false;
            if(want==lampsWanted)return;
            lampsWanted=want;
            if(want){if(off){SetHeadlights(true);lampsAlone=true;}}
            else if(lampsAlone){SetHeadlights(false);lampsAlone=false;}
        }
        // Back at the main menu a clock that stands still shows the named time again.
        private void SettleClock(){if(gameSettings.Flow==TimeFlow.Still&&hour!=SpatialDaytime.Hour(TimeOfDay))SetTimeOfDay(TimeOfDay);}

        // Part of the startup check: what the clock and the weather do to the car and the road.
        private void SkySmoke()
        {
            void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
            void Till(double to){hour=to;ShowSky();WatchLamps();}
            SetHour(16);Require(!HeadlightsOn,"Lamps off in the afternoon");Till(17.6);Require(HeadlightsOn,"Lamps come on at dusk");Till(2);Till(9);Require(!HeadlightsOn,"And go off in the morning");
            SetHeadlights(true);Till(20);Till(9);Require(HeadlightsOn,"Lamps switched on by the driver stay on");
            Till(20);SetHeadlights(false);WatchLamps();Till(23);Require(!HeadlightsOn,"Lamps switched off by the driver stay off");Till(9);
            weather.Set(SpatialWeather.FrontFor(.5),.5,.2);WatchLamps();Dampen();MirrorRoad();var terrain=spatialSession.Road.Terrain;
            Require(HeadlightsOn&&Raining&&Mathf.Approximately(terrain.Wetness,weather.Wetness)&&terrain.Wetness>.4f,"Half a rain");
            SetRain(false);Require(!terrain.Wet&&!HeadlightsOn&&!RoadWet,"Dry again");SetTimeOfDay(SpatialDaytime.Time.Day);
        }

        // ---- Lamps of the map ----

        private readonly Dictionary<Light,float> mapLightFull=new Dictionary<Light,float>();
        private void ShowMapLights()
        {
            if(mapLights.Count==0){mapLightFull.Clear();return;}
            float share=skyLook.Lamps;
            foreach(var light in mapLights)
            {
                if(light==null)continue;
                if(!mapLightFull.TryGetValue(light,out float full))mapLightFull[light]=full=light.intensity;
                light.enabled=share>0;light.intensity=full*share;
            }
        }
        private Color WindowGlow=>new Color(.62f,.44f,.22f)*skyLook.Lamps;

        // ---- Glass of the car ----

        private static readonly int GlassLightId=Shader.PropertyToID("_Light");
        private CarView glassOf;
        private Material carGlass;
        // The car's glass knows the three looks; here it gets the light between them.
        private void LightGlass()
        {
            if(carView!=glassOf)
            {
                glassOf=carView;carGlass=null;
                if(carView!=null)foreach(var part in GetComponentsInChildren<Renderer>(true))foreach(var m in part.sharedMaterials)
                    if(m!=null&&m.shader.name.EndsWith("CarGlass",StringComparison.Ordinal))carGlass=m;
            }
            if(carGlass!=null)carGlass.SetFloat(GlassLightId,skyLook.Mix(.95f,.45f,.10f)*EyeShare);
            MistGlass();
        }

        // ---- Inside of the glass ----

        private readonly CabinAir cabinAir=new CabinAir();
        private bool mistTold;
        private double AirOutside=>CabinAir.Outside(skyLook.SunHeight,weather.Rain);
        private double AirDamp=>CabinAir.Damp(weather.Rain,weather.Cover);
        // Before this frame's pose of the camera; a frame late does not show.
        private void MistGlass()
        {
            if(running&&Time.timeScale>0)
            {
                cabinAir.Step(Mathf.Min(Time.deltaTime,.25f),AirOutside,AirDamp,weather.Rain,DrivingForwardSpeed,controls.FrontDefrost,controls.RearDefrost,controls.Opening);
                if(cabinAir.Mean<.05f)mistTold=false;
                else if(!mistTold&&carView!=null&&cabinAir.Clear<.6f&&!controls.FrontDefroster&&controls.Ignition)
                {
                    // Said once each time. A pad has no button for it, so there it comes on by itself.
                    mistTold=true;if(menuPadUsed)controls.FrontDefroster=true;
                    Toast(UiIcon.Heat,PlayerText("Misted")+"  ·  "+(menuPadUsed?PlayerText("Key.Defroster")+"  "+PlayerText("Defroster.Front"):MenuText.KeyLabel(gameSettings.Key(DriveKey.Defroster),PlayerKorean)+"  "+PlayerText("Key.Defroster")));
                }
            }
            // A low sun shines under the roof edge onto the glass.
            float sun=skyLook.SunHeight>0&&skyLook.SunHeight<40?skyLook.SunShare*(1-weather.Cover)*(1-(float)skyLook.SunHeight/40):0;var way=transform.TransformDirection(-SpatialSkyClock.SunWay(skyLook));
            carView?.Mist(cabinAir,new Vector4(way.x,way.y,way.z,sun*EyeShare));
        }

        // ---- Wet ground ----

        private float soakedFilm,soakedPuddles,soakedGutters;
        // Surfaces with a picture of where the water stands: their dry and wet materials and the shine without water.
        private sealed class WetRoad{public Material Material;public string Dry,Wet;public float Shine;public Color Soaked;public bool Gutter,IsWet;public Texture Mask;}
        private readonly List<WetRoad> wetRoads=new List<WetRoad>();
        private bool mirrored;
        private float mirroredShare=-1;
        private readonly Dictionary<Material,(Color Tint,float Smooth)> dryLook=new Dictionary<Material,(Color,float)>();
        // New ground with new, dry materials.
        private void SoakAnew()
        {
            dryLook.Clear();wetRoads.Clear();soakedFilm=soakedPuddles=soakedGutters=0;
            if(RenderMaterials.IsHdrp&&roadMaterial!=null)
            {
                wetRoads.Add(MeadowActive?new WetRoad{Material=roadMaterial,Dry="DirtRoad",Wet="WetDirtRoad",Shine=.12f,Soaked=new Color(.56f,.52f,.48f)}:
                    new WetRoad{Material=roadMaterial,Dry="Asphalt",Wet="WetAsphalt",Shine=.18f,Soaked=new Color(.52f,.53f,.55f)});
                foreach(var m in mapMaterials)if(m!=null&&m.name=="Town Gutter")wetRoads.Add(new WetRoad{Material=m,Dry="Gutter",Wet="WetGutter",Shine=.16f,Soaked=new Color(.55f,.55f,.55f),Gutter=true});
            }
            carView?.Soak(0);Dampen();
        }
        // Wet ground grips less, is darker and shines.
        private void Dampen()
        {
            var terrain=spatialSession?.Road?.Terrain;if(terrain!=null)terrain.Soak(weather.Film,weather.Puddles,weather.Gutters);
            Shader.SetGlobalFloat("_VectorWetRoad",weather.Wetness);Shader.SetGlobalFloat("_VectorColder",20-(float)AirOutside);
            if(cityLife!=null){cityLife.Wetness=weather.Wetness;cityLife.Hour=hour;}
            float film=Mathf.Round(weather.Film*200)/200,puddles=Mathf.Round(weather.Puddles*200)/200,gutters=Mathf.Round(weather.Gutters*200)/200;
            if(film==soakedFilm&&puddles==soakedPuddles&&gutters==soakedGutters)return;
            bool filmed=film!=soakedFilm;soakedFilm=film;soakedPuddles=puddles;soakedGutters=gutters;
            foreach(var road in wetRoads)SoakRoad(road);
            if(!filmed)return;
            carView?.Soak(film);if(wetRoads.Count==0)Soak(roadMaterial);
            Soak(spatialLowGripMaterial);foreach(var m in mapMaterials)if(!wetRoads.Exists(r=>r.Material==m))Soak(m);if(trackMarkMaterials!=null)foreach(var m in trackMarkMaterials)Soak(m);
        }
        private void SoakRoad(WetRoad road)
        {
            var roadMaterial=road.Material;if(roadMaterial==null)return;
            bool wet=soakedFilm>0||(road.Gutter?soakedGutters:soakedPuddles)>0;
            if(road.IsWet!=wet)
            {
                var look=Resources.Load<Material>("Surfaces/"+(wet?road.Wet:road.Dry));if(look==null)return;
                roadMaterial.CopyPropertiesFromMaterial(look);if(wet)road.Mask=look.GetTexture("_MaskMap");
                road.IsWet=wet;
            }
            if(!wet)return;
            var mask=DaytimeRenderer?.WetMask(road.Mask,soakedFilm,road.Gutter?soakedGutters:soakedPuddles,road.Shine);if(mask!=null)roadMaterial.SetTexture("_MaskMap",mask);
            roadMaterial.SetColor("_BaseColor",Color.Lerp(Color.white,road.Soaked,soakedFilm));
            roadMaterial.SetFloat("_DetailAlbedoScale",Mathf.Lerp(1,.8f,soakedFilm));roadMaterial.SetFloat("_DetailNormalScale",Mathf.Lerp(1,.55f,soakedFilm));roadMaterial.SetFloat("_DetailSmoothnessScale",Mathf.Lerp(1,.5f,soakedFilm));
        }
        private void Soak(Material m)
        {
            if(m==null||m.name=="Town Dark"||!m.HasProperty("_BaseColor")||!m.HasProperty("_Smoothness"))return;
            if(!dryLook.TryGetValue(m,out var dry))dryLook[m]=dry=(m.GetColor("_BaseColor"),m.GetFloat("_Smoothness"));
            bool front=m.HasProperty("_MaskMap")&&m.GetTexture("_MaskMap")!=null;float dark=Mathf.Lerp(1,front?.88f:.66f,soakedFilm);
            m.SetColor("_BaseColor",new Color(dry.Tint.r*dark,dry.Tint.g*dark,dry.Tint.b*dark,dry.Tint.a));
            if(!front&&!(m.HasProperty("_AlphaCutoffEnable")&&m.GetFloat("_AlphaCutoffEnable")>0))m.SetFloat("_Smoothness",Mathf.Lerp(dry.Smooth,Mathf.Lerp(dry.Smooth,.82f,dry.Smooth<.2f?.2f:.62f),soakedFilm));
        }
        // Reflections of the scene on the wet road come in with the water.
        private void MirrorRoad()
        {
            if(GraphicsRenderer==null)return;
            float share=(float)SpatialSkyClock.Smooth(Mathf.Max(soakedFilm,Mathf.Max(soakedPuddles,soakedGutters))/.5);
            if(share!=mirroredShare){mirroredShare=share;GraphicsRenderer.Mirror(share);}
            if(RoadWet!=mirrored){mirrored=RoadWet;GraphicsRenderer.Apply(PictureNow,drivingCamera,mirrored);}
        }

        // ---- Pictures ----

        // -vector-render-time <name or hour> [-vector-render-flow <speed>] [-vector-render-rain [strength [film puddles]]]
        private void SkyFromCommandLine(string[] args)
        {
            double Number(string text)=>double.Parse(text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture);
            bool Said(int i)=>i<args.Length&&double.TryParse(args[i],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out _);
            int time=Array.IndexOf(args,"-vector-render-time"),flow=Array.IndexOf(args,"-vector-render-flow"),rain=Array.IndexOf(args,"-vector-render-rain");
            if(time>=0){if(Said(time+1))SetHour(Number(args[time+1]));else SetTimeOfDay((SpatialDaytime.Time)Enum.Parse(typeof(SpatialDaytime.Time),args[time+1],true));}
            if(flow>=0)gameSettings.Flow=(TimeFlow)Enum.Parse(typeof(TimeFlow),args[flow+1],true);
            if(rain>=0)
            {
                SetRain(true);
                if(Said(rain+1))
                {
                    double strength=Number(args[rain+1]);bool water=Said(rain+2)&&Said(rain+3);
                    weather.Set(SpatialWeather.FrontFor(strength),water?Number(args[rain+2]):Math.Min(1,strength*2.2),water?Number(args[rain+3]):strength);WeatherJumped();
                }
            }
            // -vector-mist <seconds without> [seconds with the defroster]: mist on the inside of the windows, as after so long.
            int mist=Array.IndexOf(args,"-vector-mist");
            if(mist>=0)
            {
                carView?.Mist(cabinAir,Vector4.zero);cabinAir.Reset(AirOutside,AirDamp);cabinAir.Settle(Number(args[mist+1]),AirOutside,AirDamp,weather.Rain,0,false);
                if(Said(mist+2)){cabinAir.Settle(Number(args[mist+2]),AirOutside,AirDamp,weather.Rain,0,true);controls.FrontDefroster=true;}
                Debug.Log(FormattableString.Invariant($"VECTOR LAB MIST | outside {AirOutside:F1} C, cabin {cabinAir.Warmth:F1} C {cabinAir.Vapour:F1} g/m3, mean {cabinAir.Mean:F2}, clear {cabinAir.Clear:P0}"));
            }
        }
        // -vector-render-compare <folder>: the same view on a dry day, in a wet night, just after the rain and later, with the exposure of the hour.
        private System.Collections.IEnumerator CompareWeather(string folder)
        {
            Application.runInBackground=true;
            foreach(var (name,at,strength,film,water) in new[]{("dry-day",SpatialSkyClock.DayHour,0.0,0.0,0.0),("wet-day",SpatialSkyClock.DayHour,1,1,1),("wet-night",SpatialSkyClock.NightHour,1,1,1),("after-rain-day",SpatialSkyClock.DayHour,0,.45,.95),
                ("later-day",SpatialSkyClock.DayHour,0,0,.6),("after-rain-night",SpatialSkyClock.NightHour,0,.45,.95),("dry-night",SpatialSkyClock.NightHour,0,0,0)})
            {
                weather.Settle(strength>0?Weather.Rain:Weather.Clear);weather.Set(SpatialWeather.FrontFor(strength),film,water);hour=at;WeatherJumped();SetHeadlights(WantsLamps);
                if(strength>0){controls.Wiping=CarControls.Wipers.Slow;}else{controls.Reset();carView?.DryGlass();SetHeadlights(WantsLamps);}
                for(double t=0;t<7;t+=Time.deltaTime)yield return null;
                yield return new WaitForEndOfFrame();
                var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);frame.Apply();
                var result=RenderCapture.Save(frame,System.IO.Path.Combine(folder,name+".png"));Destroy(frame);var terrain=spatialSession.Road.Terrain;
                Debug.Log(FormattableString.Invariant($"VECTOR LAB COMPARE | {name} | exposure {Mathf.Lerp(skyLook.Exposure,skyLook.Covered,Mathf.Pow(weather.Cover,1.5f)):F2} | luminance {result.MeanLuminance:F1} | film {weather.Film:F2} hollows {weather.Puddles:F2} gutters {weather.Gutters:F2} | grip under the car {terrain.Grip(DrivingCenter.x,DrivingCenter.z):F3}"));
            }
            Application.Quit(0);
        }
        // -vector-render-sky <folder> <from:to:step or a,b,c hours> [front values]: one picture each, and how bright they are.
        private System.Collections.IEnumerator SkySeries(string[] args,int at)
        {
            var culture=System.Globalization.CultureInfo.InvariantCulture;
            List<double> List(string text)
            {
                var list=new List<double>();var range=text.Split(':');
                if(range.Length==3){double to=double.Parse(range[1],culture),step=double.Parse(range[2],culture);for(double x=double.Parse(range[0],culture);x<=to+1e-9;x+=step)list.Add(x);}
                else foreach(string part in text.Split(','))list.Add(double.Parse(part,culture));
                return list;
            }
            Application.runInBackground=true;var fronts=at+3<args.Length&&!args[at+3].StartsWith("-",StringComparison.Ordinal)?List(args[at+3]):new List<double>{0};
            foreach(double front in fronts)foreach(double when in List(args[at+2]))
            {
                double wet=Math.Max(0,Math.Min(1,(front-.4)/.5));weather.Settle(front>0?Weather.Rain:Weather.Clear);weather.Set(front,wet,wet);hour=SpatialSkyClock.Wrap(when);WeatherJumped();
                for(int i=0;i<24;i++)yield return null;
                yield return new WaitForEndOfFrame();
                var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);frame.Apply();
                var result=RenderCapture.Save(frame,System.IO.Path.Combine(args[at+1],FormattableString.Invariant($"f{front:F2}-h{when:00.000}.png")));Destroy(frame);
                Debug.Log(FormattableString.Invariant($"VECTOR LAB SKY | front {front:F2} hour {when:F3} sun {skyLook.SunHeight:F1} exposure {skyLook.Exposure:F2} luminance {result.MeanLuminance:F1} scene {result.SceneLuminance:F1} error {result.ErrorPixels}"));
            }
            Application.Quit(0);
        }
    }
}
#endif
