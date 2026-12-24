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
        private bool RoadWet=>weather.Raining||weather.Film>.004f||weather.Puddles>.004f;
        private Color SkyWhite=>SpatialDaytime.White(skyLook,weather.Cover);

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
            Dampen();MirrorRoad();
        }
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
            if(carGlass!=null)carGlass.SetFloat(GlassLightId,skyLook.Mix(.95f,.45f,.10f));
        }

        // ---- Wet ground ----

        private float soakedFilm,soakedPuddles;
        private bool mirrored;
        private float mirroredShare=-1;
        private readonly Dictionary<Material,(Color Tint,float Smooth)> dryLook=new Dictionary<Material,(Color,float)>();
        private static readonly Color SoakedRoad=new Color(.52f,.53f,.55f);
        // New ground with new, dry materials.
        private void SoakAnew(){dryLook.Clear();soakedFilm=soakedPuddles=0;Dampen();}
        // Wet ground grips less, is darker and shines.
        private void Dampen()
        {
            var terrain=spatialSession?.Road?.Terrain;if(terrain!=null)terrain.Wetness=weather.Wetness;
            if(cityLife!=null)cityLife.Wetness=weather.Wetness;
            float film=Mathf.Round(weather.Film*200)/200,puddles=Mathf.Round(weather.Puddles*200)/200;
            if(film==soakedFilm&&puddles==soakedPuddles)return;
            bool was=soakedFilm>0||soakedPuddles>0,wet=film>0||puddles>0;soakedFilm=film;soakedPuddles=puddles;
            if(!MeadowActive&&RenderMaterials.IsHdrp&&roadMaterial!=null)SoakRoad(was,wet);else Soak(roadMaterial);
            Soak(spatialLowGripMaterial);foreach(var m in mapMaterials)Soak(m);if(trackMarkMaterials!=null)foreach(var m in trackMarkMaterials)Soak(m);
        }
        private Texture soakedMask;
        private void SoakRoad(bool was,bool wet)
        {
            if(was!=wet)
            {
                var look=Resources.Load<Material>("Surfaces/"+(wet?"WetAsphalt":"Asphalt"));if(look==null)return;
                roadMaterial.CopyPropertiesFromMaterial(look);if(wet)soakedMask=look.GetTexture("_MaskMap");
            }
            if(!wet)return;
            var mask=DaytimeRenderer?.WetMask(soakedMask,soakedFilm,soakedPuddles);if(mask!=null)roadMaterial.SetTexture("_MaskMap",mask);
            roadMaterial.SetColor("_BaseColor",Color.Lerp(Color.white,SoakedRoad,soakedFilm));
            roadMaterial.SetFloat("_DetailAlbedoScale",Mathf.Lerp(1,.8f,soakedFilm));roadMaterial.SetFloat("_DetailNormalScale",Mathf.Lerp(1,.55f,soakedFilm));roadMaterial.SetFloat("_DetailSmoothnessScale",Mathf.Lerp(1,.5f,soakedFilm));
        }
        private void Soak(Material m)
        {
            if(m==null||!m.HasProperty("_BaseColor")||!m.HasProperty("_Smoothness"))return;
            if(!dryLook.TryGetValue(m,out var dry))dryLook[m]=dry=(m.GetColor("_BaseColor"),m.GetFloat("_Smoothness"));
            bool front=m.HasProperty("_MaskMap")&&m.GetTexture("_MaskMap")!=null;float dark=Mathf.Lerp(1,front?.88f:.66f,soakedFilm);
            m.SetColor("_BaseColor",new Color(dry.Tint.r*dark,dry.Tint.g*dark,dry.Tint.b*dark,dry.Tint.a));
            if(!front&&!(m.HasProperty("_AlphaCutoffEnable")&&m.GetFloat("_AlphaCutoffEnable")>0))m.SetFloat("_Smoothness",Mathf.Lerp(dry.Smooth,Mathf.Lerp(dry.Smooth,.82f,dry.Smooth<.2f?.2f:.62f),soakedFilm));
        }
        // Reflections of the scene on the wet road come in with the water.
        private void MirrorRoad()
        {
            if(GraphicsRenderer==null)return;
            float share=(float)SpatialSkyClock.Smooth(Mathf.Max(soakedFilm,soakedPuddles)/.5);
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
            if(rain<0)return;
            SetRain(true);if(!Said(rain+1))return;
            double strength=Number(args[rain+1]);bool water=Said(rain+2)&&Said(rain+3);
            weather.Set(SpatialWeather.FrontFor(strength),water?Number(args[rain+2]):Math.Min(1,strength*2.2),water?Number(args[rain+3]):strength);WeatherJumped();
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
            var fronts=at+3<args.Length&&!args[at+3].StartsWith("-",StringComparison.Ordinal)?List(args[at+3]):new List<double>{0};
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
