using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using VectorLab.Research;

namespace VectorLab.Game
{
    public sealed class HdrpDaytimeRenderer:IDaytimeRenderer
    {
        private Light sun,moon;
        private HDAdditionalLightData sunData,moonData;
        private Volume volume;
        private VolumeProfile profile;
        private Exposure exposure;
        private Volume cloudVolume;
        private VolumeProfile cloudProfile;
        private CloudLayer clouds;
        private VolumetricClouds solid;
        private FogControlParameter mistControl;
        private Fog haze;private Bloom glow;
        private ColorAdjustments grade;
        private WhiteBalance balance;
        private PhysicallyBasedSky air;
        private ShadowsMidtonesHighlights lift;
        private Vignette corners;
        private FilmGrain grain;
        private Tonemapping curve;private SplitToning split;
        // Values tried from the command line: -vector-look exposure=-1,haze=2000
        internal static float Knob(string name,float set)=>PictureTrials.Get(name,set);
        // 1 by day, 0 once the sun is low; the evening and the night keep their own look.
        private static float High(in SpatialSkyClock.Look look)=>(float)SpatialSkyClock.Smooth((look.SunHeight-2)/22);
        private Texture2D cloudMap,rainMap;
        // Rain clouds show even where the player has switched the fair ones off.
        private Volume closedVolume;
        private VolumeProfile closedProfile;
        private Material puddles;
        // One for every road that is getting wet, by its picture.
        private sealed class WetPicture{public RenderTexture Mask;public int State=-1;}
        private readonly System.Collections.Generic.Dictionary<Texture,WetPicture> wetPictures=new System.Collections.Generic.Dictionary<Texture,WetPicture>();
        // Name of the second light in the sky, so nobody takes it for the sun.
        public const string MoonName="Moon";
        // Size of the picture made by tools/CloudMap/clouds.cjs, one byte per pixel.
        private const int CloudWidth=2048,CloudHeight=512;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {if(RenderMaterials.IsHdrp)RefinedSkinPreview.DaytimeRenderer=new HdrpDaytimeRenderer();}

        private bool FindSky()
        {
            if(sun!=null)return true;
            foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(light.type==LightType.Directional&&light.name!=MoonName){sun=light;break;}
            if(sun==null)return false;
            if(!sun.TryGetComponent(out sunData))sunData=sun.gameObject.AddComponent<HDAdditionalLightData>();
            // Short shadows under small things that the shadow map misses.
            sunData.useContactShadow.useOverride=true;sunData.useContactShadow.@override=true;
            // The same kind of light a second time, so a night is lit as before.
            moon=Object.Instantiate(sun.gameObject).GetComponent<Light>();moon.name=MoonName;moonData=moon.GetComponent<HDAdditionalLightData>();moon.enabled=false;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();exposure=profile.Add<Exposure>();exposure.mode.Override(ExposureMode.Fixed);
            volume=new GameObject("Time of day").AddComponent<Volume>();volume.isGlobal=true;volume.priority=10;volume.sharedProfile=profile;
            CreateClouds();return true;
        }
        // A closed grey sky takes most of the sun; what is left comes from everywhere.
        private static readonly Color Veil=new Color(.86f,.92f,1);
        // Closed clouds let no beam of the low sun through; it would paint the streets red.
        private static float Veiled(in SpatialSkyClock.Look look,float cover)=>cover*(1-(float)SpatialSkyClock.Smooth((look.SunHeight-5)/20));
        private static float Dusk(in SpatialSkyClock.Look look,float cover)=>Veiled(look,cover)*(float)SpatialSkyClock.Smooth((look.SunHeight+6)/5);
        private float hourExposure,eyes;
        private SpatialSkyClock.Look shown=SpatialSkyClock.At(SpatialSkyClock.DayHour);private float shownCover;
        private void Expose(in SpatialSkyClock.Look look,float cover)
        {
            // The first clouds take little light, so the camera opens later than they come.
            hourExposure=Mathf.Lerp(look.Exposure,look.Covered,Mathf.Pow(cover,1.5f))+(Knob("exposure",-.85f)+.35f*(float)SpatialSkyClock.Smooth((look.SunHeight-45)/15))*High(look)*(1-cover)+(Knob("exposurelow",-.5f)*(1-High(look))*(1-look.Dark)+Knob("exposurenight",-.7f)*look.Dark
                // Just after sunset the sky is still far brighter than the streets: exposed for the sky, as one would take the picture.
                // Clouds with a body leave more of the low sky blue and give the streets less light than painted ones.
                +(HdrpGraphicsPreset.SolidClouds?Knob("solidlow",-.8f):0)*Mathf.Exp(-Mathf.Pow(((float)look.SunHeight-9)/6,2))
                +Knob("afterglow",1.7f)*Mathf.Exp(-Mathf.Pow(((float)look.SunHeight+2.6f)/2.6f,2)))*(1-cover);exposure.fixedExposure.Override(hourExposure+eyes);
        }
        public void Eyes(float stops)
        {if(exposure==null||Mathf.Abs(stops-eyes)<.002f)return;eyes=stops;exposure.fixedExposure.Override(hourExposure+eyes);}
        // Where the lamps shine: x to the right and y up, -1 to 1 over the cone. A low beam ends in a flat
        // line on the left, where the others come from, and climbs by 15 degrees on the own side.
        // After the pattern of the rules for lamps in right-hand traffic (ECE R112); the brightness inside it is drawn by eye.
        private Texture2D beam,spread,tall;
        private static Texture2D Pattern(string name,System.Func<float,float,float> at)
        {
            const int n=128;var map=new Texture2D(n,n,TextureFormat.RGBA32,false,true){name=name,wrapMode=TextureWrapMode.Clamp};var p=new Color32[n*n];
            for(int j=0;j<n;j++)for(int i=0;i<n;i++)
            {
                float x=(i+.5f)/n*2-1,y=(j+.5f)/n*2-1,rim=1-Mathf.SmoothStep(0,1,(Mathf.Sqrt(x*x+y*y)-.86f)/.12f);byte v=(byte)(255*Mathf.Clamp01(at(x,y))*rim);p[j*n+i]=new Color32(v,v,v,255);
            }
            map.SetPixels32(p);map.Apply(false,false);return map;
        }
        private static float Under(float y,float line,float soft)=>Mathf.SmoothStep(0,1,(line+soft*.5f-y)/soft);
        private const float LowCone=42,HighCone=26,NearCone=96;
        private void DrawBeams()
        {
            if(beam!=null)return;
            float Bell(float v,float wide)=>Mathf.Exp(-v*v/(wide*wide));
            // The lamp is tipped down; its cut lies this far above its axis (see Tilt).
            beam=Pattern("Low beam",(x,y)=>
            {
                float line=.065f+Mathf.Max(0,x)*Mathf.Tan(15*Mathf.Deg2Rad)*Mathf.Clamp01(1-Mathf.Max(0,x-.45f)*2),down=line-y;
                float hot=Bell(x-.08f,.34f)*Bell(down-.06f,.16f),wide=Bell(x,.66f)*Bell(down-.12f,.52f);
                return Under(y,line,.030f)*(.60f*hot+.40f*wide)+.02f;
                // The rest above the line reaches signs, which throw it back.
            });
            tall=Pattern("High beam",(x,y)=>.75f*Bell(x,.40f)*Bell(y,.34f)+.25f*Bell(x,.85f)*Bell(y+.15f,.55f));
            float high=Mathf.Tan(7.4f*Mathf.Deg2Rad)/Mathf.Tan(NearCone*.5f*Mathf.Deg2Rad);
            spread=Pattern("Near light",(x,y)=>Under(y,high,.10f)*(.35f+.65f*Bell(x,.75f)));
        }
        public void Show(in SpatialSkyClock.Look look,float cover)
        {
            if(!FindSky())return;
            GroundMist.Sky(look.SunHeight,look.SunAngle,cover);Expose(look,cover);bool night=look.SunHeight<=-SpatialSkyClock.MoonUp;
            Shine(sun,sunData,Quaternion.LookRotation(SpatialSkyClock.SunWay(look),Vector3.up),look.SunLux*Mathf.Pow(.22f,cover),Color.white,look.SunShare*(1-.95f*Veiled(look,cover)),!night);
            Shine(moon,moonData,Quaternion.Euler((float)look.MoonAngle,(float)SpatialSkyClock.Azimuth,0),look.MoonLux*Mathf.Pow(.45f,cover),new Color(.72f,.82f,1),1,night);
            void Shine(Light light,HDAdditionalLightData data,Quaternion turn,float lux,Color color,float share,bool main)
            {
                // Gone already while the game ends.
                if(light==null)return;
                bool on=lux>0;if(light.enabled!=on)light.enabled=on;
                // Only one light in the sky may cast shadows; it also lights the clouds.
                if((light.shadows!=LightShadows.None)!=main)data.EnableShadows(main);
                if(!on)return;
                light.transform.rotation=turn;light.intensity=lux;light.color=Color.Lerp(color,Veil,.6f*cover);data.lightDimmer=share;data.shadowDimmer=1-.45f*cover;
                // A closed sky has no disc to mirror: its glint would shine through the pale shadows, even under the cars.
                // It goes while the clouds draw in, before the roads are wet.
                data.affectSpecular=cover<.35f;
                if(data==moonData)SameShadows();
            }
            ShowClouds(look,cover);Bounce();
        }
        // The picture settings size the shadow of the sun; the moon follows.
        private void SameShadows()
        {
            var a=sunData.shadowResolution;var b=moonData.shadowResolution;
            if(a.useOverride==b.useOverride&&a.level==b.level&&a.@override==b.@override)return;
            moonData.SetShadowResolutionOverride(a.useOverride);moonData.SetShadowResolutionLevel(a.level);if(a.useOverride)moonData.SetShadowResolution(a.@override);
        }
        // Drifting clouds painted on the sky, lit by the sun or moon, and lower ones that bring the rain.
        private void CreateClouds()
        {
            var picture=Resources.Load<TextAsset>("VectorLabClouds");
            if(picture==null)return;
            Texture2D Map(string name,byte[] bytes)
            {
                var map=new Texture2D(CloudWidth,CloudHeight,TextureFormat.R8,false,true){name=name,wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
                map.LoadRawTextureData(bytes);map.Apply(false,true);return map;
            }
            var fair=picture.bytes;cloudMap=Map("Clouds",fair);for(int i=0;i<fair.Length;i++)fair[i]=(byte)(178+fair[i]*.30f);
            rainMap=Map("Rain clouds",fair);Resources.UnloadAsset(picture);
            cloudProfile=ScriptableObject.CreateInstance<VolumeProfile>();
            cloudProfile.Add<VisualEnvironment>().cloudType.Override((int)CloudType.CloudLayer);
            clouds=cloudProfile.Add<CloudLayer>();clouds.opacity.Override(1);
            void Layer(CloudLayer.CloudMap layer,Texture2D map,float altitude,float thickness,float wind)
            {
                layer.cloudMap.Override(map);layer.opacityR.Override(0);layer.opacityG.Override(0);layer.opacityB.Override(0);layer.opacityA.Override(0);
                layer.altitude.Override(altitude);layer.lighting.Override(true);layer.thickness.Override(thickness);layer.distortionMode.Override(CloudDistortionMode.Procedural);
                layer.scrollSpeed.Override(new WindParameter.WindParamaterValue{mode=WindParameter.WindOverrideMode.Custom,customValue=wind,multiplyValue=1});
            }
            Layer(clouds.layerA,cloudMap,2500,.45f,45);Layer(clouds.layerB,rainMap,1400,.7f,90);
            // The same sky with a body: heaps with flat feet at the height of summer clouds.
            solid=cloudProfile.Add<VolumetricClouds>();solid.enable.Override(false);solid.cloudControl.Override(VolumetricClouds.CloudControl.Simple);solid.cloudSimpleMode.Override(VolumetricClouds.CloudSimpleMode.Quality);
            solid.shapeScale.Override(5);solid.erosionScale.Override(80);solid.microErosion.Override(true);solid.microErosionFactor.Override(.6f);solid.microErosionScale.Override(260);
            solid.bottomAltitude.Override(1300);solid.ambientLightProbeDimmer.Override(1);
            solid.globalWindSpeed.Override(new WindParameter.WindParamaterValue{mode=WindParameter.WindOverrideMode.Custom,customValue=45,multiplyValue=1});
            solid.shadows.Override(true);solid.shadowResolution.Override(VolumetricClouds.CloudShadowResolution.High512);solid.shadowDistance.Override(6000);
            // Haze over the far hills, deeper corners and a little more contrast.
            glow=cloudProfile.Add<Bloom>();glow.highQualityFiltering=true;glow.threshold.Override(1.45f);glow.scatter.Override(.52f);
            haze=cloudProfile.Add<Fog>();haze.enabled.Override(true);haze.colorMode.Override(FogColorMode.SkyColor);haze.baseHeight.Override(0);haze.enableVolumetricFog.Override(false);
            foreach(var p in haze.parameters)if(p is FogControlParameter control)mistControl=control;
            var corner=cloudProfile.Add<ScreenSpaceAmbientOcclusion>();corner.intensity.Override(Knob("ao",1.3f));corner.radius.Override(Knob("aoradius",1.1f));corner.directLightingStrength.Override(Knob("aodirect",.12f));
            grade=cloudProfile.Add<ColorAdjustments>();balance=cloudProfile.Add<WhiteBalance>();
            // Air with dust in it: pale at the horizon, and light from the ground.
            air=cloudProfile.Add<PhysicallyBasedSky>();lift=cloudProfile.Add<ShadowsMidtonesHighlights>();corners=cloudProfile.Add<Vignette>();grain=cloudProfile.Add<FilmGrain>();
            // The curve of a camera and not that of a cinema: greys stay neutral, white walls get white and the sky keeps its blue.
            curve=cloudProfile.Add<Tonemapping>();curve.mode.Override(TonemappingMode.Custom);curve.toeStrength.Override(Knob("toe",.42f));curve.toeLength.Override(Knob("toelength",.42f));curve.shoulderStrength.Override(Knob("shoulder",.72f));
            curve.shoulderLength.Override(Knob("shoulderlength",2.2f));curve.shoulderAngle.Override(Knob("shoulderangle",.25f));curve.gamma.Override(1);split=cloudProfile.Add<SplitToning>();AirAndFilm.Begin();
            // Hardly any: with more of it a wall grew a fifth darker on its way from the middle of the picture to its edge.
            corners.intensity.Override(Knob("vignette",.06f));corners.smoothness.Override(.5f);grain.type.Override(FilmGrainLookup.Medium1);grain.response.Override(.8f);
            cloudVolume=new GameObject("Clouds").AddComponent<Volume>();cloudVolume.isGlobal=true;cloudVolume.priority=9;cloudVolume.sharedProfile=cloudProfile;
            closedProfile=ScriptableObject.CreateInstance<VolumeProfile>();closedProfile.Add<VisualEnvironment>().cloudType.Override((int)CloudType.CloudLayer);
            closedVolume=new GameObject("Closed sky").AddComponent<Volume>();closedVolume.isGlobal=true;closedVolume.priority=25;closedVolume.sharedProfile=closedProfile;
        }
        private void ShowClouds(in SpatialSkyClock.Look look,float cover)
        {
            if(cloudVolume==null)return;shown=look;shownCover=cover;
            // With the sun low only the sky lights a street; what the walls throw to each other was far too little and shade went black.
            float low=(1-High(look))*(float)SpatialSkyClock.Smooth((look.SunHeight+7)/6);if(Mathf.Abs(low-lowSun)>.004f||low==0&&lowSun!=0){lowSun=low;Bounce();}
            closedVolume.weight=cover>0?1:0;
            Shader.SetGlobalFloat("_VectorWind",1.3f*cover); // Leaves and grass sway harder under a front.
            Shader.SetGlobalFloat("_VectorDay",(1-look.Dark)*Mathf.Lerp(.35f,1,High(look))*(1-.45f*cover)); // Houses mirrored in windows are as bright as the day.
            Shader.SetGlobalFloat("_VectorRain",Mathf.Clamp01(cover*1.4f)); // Drops stand on the paint of the cars.
            clouds.layers.Override(cover>0?CloudMapMode.Double:CloudMapMode.Single);
            bool body=HdrpGraphicsPreset.SolidClouds;clouds.layerA.opacityR.Override(!body&&(HdrpGraphicsPreset.FairClouds||cover<=0)?.9f*(1-cover):0);
            // Under rain they close in before the grey sheet behind them.
            solid.enable.Override(body);solid.numPrimarySteps.Override((int)Knob("cloudsteps",64));solid.numLightSteps.Override((int)Knob("cloudlight",6));solid.shapeFactor.Override(Mathf.Lerp(Knob("cloudshape",.86f),.55f,cover));solid.densityMultiplier.Override(Mathf.Lerp(Knob("clouddensity",.30f),.5f,cover));solid.erosionFactor.Override(Mathf.Lerp(Knob("clouderosion",.90f),.6f,cover));
            solid.altitudeRange.Override(Mathf.Lerp(1800,2600,cover));solid.shadowOpacity.Override(Knob("cloudshade",.35f)*(1-cover));
            clouds.layerB.opacityR.Override(cover);clouds.layerA.rotation.Override(look.CloudTurn);clouds.layerB.rotation.Override(look.CloudTurn);
            float high=High(look)*(1-cover);
            air.aerosolDensity.Override(Mathf.Lerp(.0119f,Knob("dust",.045f),high));air.colorSaturation.Override(Mathf.Lerp(1,Knob("skycolor",.80f),high));
            air.groundTint.Override(Color.Lerp(new Color(.12f,.10f,.09f),new Color(.36f,.34f,.31f)*Knob("ground",1),high));air.exposure.Override(Knob("sky",.32f)*high);
            float raise=Knob("lift",.03f)*high,cool=Knob("cool",-.01f)*high;lift.shadows.Override(new Vector4(1,1,1+cool,raise));lift.midtones.Override(new Vector4(1,1,1,Knob("mid",0)*high));lift.highlights.Override(new Vector4(1,1,1,Knob("top",0)*high));
            // The disc of a high sun is so bright that its glow would cover the whole picture; low suns and lamps keep a controlled bloom.
            glow.intensity.Override(Knob("bloom",.13f)*Mathf.Lerp(1,Knob("bloomday",.32f),Mathf.Clamp01((float)look.SunHeight/6)));
            // Equal steps of cover add equal amounts of mist.
            haze.meanFreePath.Override(1/Mathf.Lerp(1/Mathf.Lerp(3200,Knob("haze",4200),high),1/420f,cover));haze.maximumHeight.Override(Mathf.Lerp(320,400,cover));haze.maxFogDistance.Override(Mathf.Lerp(8000,6000,cover));
            haze.enableVolumetricFog.Override(HdrpGraphicsPreset.Shafts);ShowMist(HdrpGraphicsPreset.Mist);haze.anisotropy.Override(.55f);haze.albedo.Override(new Color(.95f,.96f,1));haze.denoisingMode.Override(FogDenoisingMode.Both);haze.globalLightProbeDimmer.Override(.8f);haze.sliceDistributionUniformity.Override(.6f);
            Develop(look,cover,high);
        }
        // Colours and air of the hour. Day: clean white light and blue shade. Low sun: gold against a cool, slightly violet shade.
        // Night: deep blue over warm lamps, with the glow of the city along the horizon.
        private void Develop(in SpatialSkyClock.Look look,float cover,float high)
        {
            float dark=look.Dark,gold=(1-High(look))*(1-dark)*(1-cover),clear=1-cover;
            grade.contrast.Override(Knob("contrast",6)*high+Knob("contrastlow",5)*gold+Knob("contrastnight",10)*dark*clear+6*cover);
            grade.saturation.Override(Knob("saturation",-6)*high+Knob("saturationlow",0)*gold+Knob("saturationnight",2)*dark*clear-14*cover*(1-dark)-15*Dusk(look,cover));
            balance.temperature.Override((HdrpGraphicsPreset.SolidClouds?Knob("warmbody",7):Knob("warm",-3))*high+(HdrpGraphicsPreset.SolidClouds?Knob("warmsolid",-8):Knob("warmlow",-28))*gold+Knob("warmnight",-6)*dark*clear-10*cover-20*Dusk(look,cover));balance.tint.Override(Knob("tint",3)*high+Knob("tintlow",5)*gold);
            Color Tone(Vector3 day,Vector3 low,Vector3 night){var v=Vector3.one*.5f+(day*high+low*gold+night*dark*clear)*Knob("split",1);return new Color(v.x,v.y,v.z);}
            split.shadows.Override(Tone(new Vector3(-.02f,0,.03f),new Vector3(-.03f,-.01f,.06f),new Vector3(-.04f,0,.06f)));split.highlights.Override(Tone(new Vector3(.01f,.004f,-.012f),new Vector3(.04f,.008f,-.03f),new Vector3(.03f,.01f,-.02f)));split.balance.Override(-10);
            // Grain is applied at output resolution, after temporal reconstruction.
            // Average its amplitude for the larger pixel footprint of smaller displays.
            float grainScale=Mathf.Clamp(Screen.height/1080f,.4f,1f);
            grain.intensity.Override(Mathf.Lerp(Knob("grain",.07f),Knob("grainnight",.16f),dark)*grainScale);
            // Shares of red, green and blue that a metre of clear air takes, far stronger than on a mountain: this is the damp air of a river city.
            float blue=Knob("airblue",.75f)*Mathf.Lerp(1,.45f,cover)*Mathf.Lerp(1,.35f,dark),glow=look.Lamps*dark*Knob("cityglow",1)*(inTown?1:.35f)*(1+.8f*cover);
            AirAndFilm.Show(new AirAndFilm.Look{Clear=new Vector3(.00007f,.00015f,.00031f)*blue,Dust=Mathf.Lerp(Mathf.Lerp(.00022f,Knob("airdust",.00019f),High(look)),.0004f,cover),
                Tint=Vector3.Lerp(Vector3.one,new Vector3(.86f,.95f,1.08f),high),Light=Mathf.Lerp(Knob("airlightlow",.72f),Knob("airlight",.9f),High(look)),City=new Vector3(.74f,.44f,.27f)*glow,CityHigh=7,DustHigh=260,From=25,
                Contrast=Knob("local",.16f),Rim=Knob("halation",.25f)*Mathf.Lerp(.6f,1,Mathf.Max(dark,gold)),RimFrom=Mathf.Lerp(1.6f,.7f,dark)});
        }
        // How finely and how far the light in the mist is worked out; the middle one is what the pipeline balances by itself.
        private void ShowMist(Menu.DetailLevel level)
        {
            bool own=level==Menu.DetailLevel.Low||level==Menu.DetailLevel.High;
            haze.depthExtent.Override(level==Menu.DetailLevel.High?160:level==Menu.DetailLevel.Low?64:90);
            haze.quality.levelAndOverride=(1,own);if(mistControl==null)return;
            mistControl.value=own?FogControl.Manual:FogControl.Balance;mistControl.overrideState=own;
            haze.screenResolutionPercentage.value=level==Menu.DetailLevel.High?18:8;haze.volumeSliceCount.value=level==Menu.DetailLevel.High?112:40;haze.screenResolutionPercentage.overrideState=haze.volumeSliceCount.overrideState=own;
        }
        // Smoothness of a road that gets wet or dries: the film evenly, the puddles where the picture has them.
        public Texture WetMask(Texture soaked,float film,float puddle,float dry)
        {
            if(soaked==null||film<=0&&puddle<=0)return null;
            if(film>=1&&puddle>=1)return soaked;
            int state=Mathf.RoundToInt(film*40)*64+Mathf.RoundToInt(puddle*40);
            if(!wetPictures.TryGetValue(soaked,out var wet))wetPictures[soaked]=wet=new WetPicture();var wetMask=wet.Mask;
            if(wetMask!=null&&state==wet.State&&wetMask.IsCreated())return wetMask;
            if(puddles==null){var shader=Resources.Load<Shader>("VectorLabWetRoad");if(shader==null)return soaked;puddles=new Material(shader);}
            if(wetMask==null)
                wet.Mask=wetMask=new RenderTexture(soaked.width,soaked.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){name="Wet road",useMipMap=true,autoGenerateMips=true,wrapModeU=soaked.wrapModeU,wrapModeV=soaked.wrapModeV,filterMode=FilterMode.Trilinear,anisoLevel=12};
            puddles.SetVector("_Wet",new Vector4(film,puddle,dry,0));Graphics.Blit(soaked,wetMask,puddles);wet.State=state;return wetMask;
        }
        private IndirectLightingController bounce;private bool inTown;private float lowSun;
        public void Streets(bool town)
        {
            if(!FindSky()||cloudProfile==null)return;
            if(bounce==null){bounce=cloudProfile.Add<IndirectLightingController>();}
            inTown=town;Bounce();Develop(shown,shownCover,High(shown)*(1-shownCover));
        }
        // The picture settings may change after the map is there.
        private void Bounce()
        {
            // The sky's own light leaves out clouds with a body, which in truth fill the shade of a street with white light.
            float filled=HdrpGraphicsPreset.SolidClouds?Knob("filled",2f):1,filledLow=HdrpGraphicsPreset.SolidClouds?1.3f:1;
            if(bounce!=null)bounce.indirectDiffuseLightingMultiplier.Override(inTown?Mathf.Lerp(Knob("bounce",HdrpGraphicsPreset.Bounced?2f:1.6f)*filled,Knob("bouncelow",HdrpGraphicsPreset.Bounced?3.2f:2.6f)*filledLow,lowSun):1);
        }
        public Light CreateTailLight(Transform parent)=>
            Lamp(parent,"Tail light",LightType.Spot,new Color(1,.08f,.05f),0,165,8);
        public void SetTailLight(Light light,float strength)=>light.intensity=105*strength;
        public Light CreateFloodLight(Transform parent,Vector3 position,Vector3 direction,bool shadows=false)
        {
            var light=Lamp(parent,"Flood light",LightType.Spot,new Color(1,.84f,.6f),12000,130,60);
            light.transform.localPosition=position;light.transform.localRotation=Quaternion.LookRotation(direction,Vector3.up);
            if(shadows)LampShadows.Add(light);return light;
        }
        public void LampsShade(bool on)=>LampShadows.Off=!on;
        public Light CreateMarkerLight(Transform parent,Vector3 position,Color color)
        {
            var light=Lamp(parent,"Marker light",LightType.Point,color,14,0,7);
            light.transform.localPosition=position;return light;
        }
        private static Light Lamp(Transform parent,string name,LightType type,Color color,float candela,float angle,float range)
        {
            var light=new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent,false);light.type=type;
            var data=light.gameObject.AddComponent<HDAdditionalLightData>();
            // No mist around the many small lamps.
            data.affectsVolumetric=false;
            light.lightUnit=LightUnit.Candela;light.intensity=candela;light.color=color;light.range=range;light.shadows=LightShadows.None;
            if(type==LightType.Spot){light.spotAngle=angle;light.innerSpotAngle=angle*.25f;}
            return light;
        }
        public Light CreateHeadlight(Transform parent,string name,bool far)
        {
            var light=new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent,false);
            light.type=LightType.Spot;var data=light.gameObject.AddComponent<HDAdditionalLightData>();
            light.lightUnit=LightUnit.Candela;light.intensity=far?36000:2400;
            light.spotAngle=far?LowCone:NearCone;light.innerSpotAngle=far?2:60;DrawBeams();if(!far)data.SetCookie(spread);light.range=far?180:45;
            light.color=new Color(1,.95f,.86f);light.shadows=LightShadows.None;
            if(far)
            {
                // The near plane leaves out the car's own nose.
                data.SetShadowResolutionOverride(true);data.SetShadowResolution(512);data.shadowNearPlane=.7f;data.EnableShadows(true);
            }
            return light;
        }
        // Low beams end about 60 m ahead, high beams far down the road.
        public void SetBeam(Light far,bool high)
        {
            DrawBeams();if(far.cookie==(high?tall:beam)&&far.range>0&&Mathf.Approximately(far.range,high?260:140))return;
            far.spotAngle=high?HighCone:LowCone;far.innerSpotAngle=far.spotAngle*.95f;far.intensity=high?80000:36000;far.range=high?260:140;
            if(far.TryGetComponent<HDAdditionalLightData>(out var data))data.SetCookie(high?tall:beam);
        }
        public void Release()
        {
            AirAndFilm.End();
            if(sun!=null){Show(SpatialSkyClock.At(SpatialSkyClock.DayHour),0);sunData.EnableShadows(true);}
            foreach(var part in new Component[]{moon,volume,cloudVolume,closedVolume})if(part!=null)Object.Destroy(part.gameObject);
            foreach(var part in new Object[]{profile,cloudProfile,closedProfile,cloudMap,rainMap,puddles,beam,spread,tall})if(part!=null)Object.Destroy(part);
            foreach(var wet in wetPictures.Values)if(wet.Mask!=null){wet.Mask.Release();Object.Destroy(wet.Mask);}wetPictures.Clear();beam=spread=tall=null;
            sun=moon=null;sunData=moonData=null;volume=cloudVolume=closedVolume=null;profile=cloudProfile=closedProfile=null;exposure=null;clouds=null;haze=null;grade=null;balance=null;bounce=null;air=null;lift=null;corners=null;grain=null;curve=null;split=null;
            solid=null;glow=null;mistControl=null;eyes=0;hourExposure=0;lowSun=0;inTown=false;shownCover=0;
            cloudMap=rainMap=null;puddles=null;
        }
    }
}
