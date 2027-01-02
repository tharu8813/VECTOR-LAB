using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab.Game
{
    // Turns the player's choices into camera features, shadow limits and the
    // rendered resolution.
    public sealed class HdrpGraphicsPreset:IGraphicsPresetRenderer
    {
        private Volume volume;
        private VolumeProfile profile;
        private HDShadowSettings shadows,smallShadows;
        private VisualEnvironment sky;
        private ScreenSpaceReflection reflections;
        private RayTracingSettings rays;
        private HDAdditionalLightData sun;
        private int sunLevel,sunSize;
        private bool sunOwnSize;
        private static float percent=100;
        // Whether the player wants the clouds of a fair sky, and with a body.
        public static bool FairClouds { get; private set; }=true;
        public static bool SolidClouds { get; private set; }
        // Whether walls and ground throw light: then less of it has to be made up.
        public static bool Bounced { get; private set; }
        // Whether lamps and the sun light up the mist.
        public static bool Shafts=>Mist!=DetailLevel.Off;
        public static DetailLevel Mist { get; private set; }
        // How many lamps of the map throw shadows, and the camera of the game.
        public static int ShadowLamps { get; private set; }
        public static Camera Eye { get; private set; }
        // Where the player is: the car, or whoever walks.
        public static Vector3 Middle { get; private set; }
        // Whether the picture goes through the film: with the glow, as both are what a lens does.
        public static bool Filmed { get; private set; }
        private ScreenSpaceAmbientOcclusion occlusion;
        private MotionBlur blur;
        private ContactShadows touch;
        private GlobalIllumination glow;
        private readonly HdrpSurroundings around=new HdrpSurroundings();
        private readonly GroundMist mist=new GroundMist();
        private float fullShadowRange;
        private int raySteps,contactSteps,fullCascadeCount;
        private bool lightBudget,secondPass,nearShadows;
        public void Surround(Vector3 at,float dt,float pressure)
        {
            Middle=at;FilterMoving();
            // Keep the near splits in metres while shrinking the far shadow coverage gently under load.
            if(fullShadowRange>420 && shadows!=null)
            {
                float far=Mathf.Lerp(fullShadowRange,420,pressure);
                if(!Mathf.Approximately(far,shadows.maxShadowDistance.value))
                {
                    shadows.maxShadowDistance.Override(far);
                    shadows.cascadeShadowSplit0.Override(Mathf.Lerp(8,20,pressure)/far);
                    shadows.cascadeShadowSplit1.Override(28/far);
                    shadows.cascadeShadowSplit2.Override(Mathf.Min(140/far,.92f));
                }
            }
            // Hysteresis keeps lighting kernels stable through small timing fluctuations.
            bool reduce=pressure>(lightBudget ? .32f : .72f);
            bool nearOnly=pressure>(nearShadows ? .65f : .96f);
            if((reduce!=lightBudget || nearShadows!=nearOnly) && glow!=null && touch!=null)
            {
                lightBudget=reduce;nearShadows=nearOnly;
                if(fullCascadeCount==4)
                {
                    shadows.cascadeShadowSplitCount.Override(nearOnly?2:reduce?3:4);
                    shadows.cascadeShadowBorder1.Override(nearOnly ? .2f : .08f);
                    shadows.cascadeShadowBorder2.Override(reduce ? .2f : .08f);
                }
                glow.maxRaySteps=reduce?Mathf.Min(raySteps,16):raySteps;
                glow.secondDenoiserPassSS=secondPass&&!reduce;
                touch.sampleCount=reduce?Mathf.Min(contactSteps,12):contactSteps;
            }
            around.Follow(at,dt,pressure);mist.Follow(at,dt);
        }
        // Optional experimental moving-object temporal filter override (opt-in via -vector-moving-filter only).
        // Default keeps Unity's supported HDRP temporal filter to avoid private-reflection breakage across HDRP updates.
        private RenderPipeline filtered;private bool filterFailed;private ComputeShader movingFilterShader;
        private void FilterMoving()
        {
            var pipeline=RenderPipelineManager.currentPipeline;if(pipeline==null||pipeline==filtered||filterFailed)return;filtered=pipeline;
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-vector-moving-filter")<0)return;
            if(!(pipeline is HDRenderPipeline)){filterFailed=true;return;}
            const System.Reflection.BindingFlags hidden=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
            try
            {
                if(movingFilterShader==null)movingFilterShader=Resources.Load<ComputeShader>("VectorLabMovingFilter");
                var shader=movingFilterShader;var filter=pipeline.GetType().GetMethod("GetTemporalFilter",hidden)?.Invoke(pipeline,null);var field=filter?.GetType().GetField("m_TemporalFilterCS",hidden);
                if(shader==null||field==null||!(field.GetValue(filter) is ComputeShader own))throw new System.InvalidOperationException("Not found: "+(shader==null?"shader":filter==null?"filter":"field"));
                foreach(string name in new[]{"ValidateHistory","TemporalAccumulationSingle","TemporalAccumulationColor","CopyHistory","OutputHistoryArray"})
                    if(shader.FindKernel(name)!=own.FindKernel(name)||!shader.IsSupported(shader.FindKernel(name)))throw new System.InvalidOperationException("Kernel "+name);
                field.SetValue(filter,shader);Debug.Log("VECTOR LAB GRAPHICS | opt-in moving filter active");
            }
            catch(System.Exception e){filterFailed=true;Debug.LogWarning("VECTOR LAB GRAPHICS | HDRP default filter kept: "+e.Message);}
        }
        private float mirror=1;
        private bool tracing;
        public void Mirror(float share){mirror=share;ShowMirror();}
        // At first only the smoothest things reflect the scene, in full rain all that are smooth enough.
        private void ShowMirror()
        {
            if(reflections==null)return;float share=tracing?1:mirror;
            reflections.minSmoothness=Mathf.Lerp(.98f,.55f,share);reflections.smoothnessFadeStart=Mathf.Lerp(1,.7f,share);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if(!RenderMaterials.IsHdrp)return;
            var renderer=new HdrpGraphicsPreset();RefinedSkinPreview.GraphicsRenderer=renderer;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(renderer.RayTracing)RayTracingQuit.Install();
#endif
            DynamicResolutionHandler.SetDynamicResScaler(()=>percent,DynamicResScalePolicyType.ReturnsPercentage);
        }
        // Direct3D 12 only, on cards that trace rays.
        public bool RayTracing=>SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D12&&SystemInfo.supportsRayTracing&&
            GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset asset&&asset.currentPlatformRenderPipelineSettings.supportRayTracing;
        public bool DlssAvailable=>HDDynamicResolutionPlatformCapabilities.DLSSDetected;
        private DlssMode dlss;
        public DlssMode Dlss{set=>dlss=value;}
        // The ground right before the feet moves just as fast as blurring begins, and blurred here and there from one picture to the next.
        // (To leave out only the motion of the camera does not help: the pipeline takes away its turning, but not its way.)
        public bool Walks{set{if(walks==value)return;walks=value;if(blur!=null)blur.intensity.Override(Blurring);}}
        // Nought and not switched off: without this the strength of the pipeline itself would hold, which is more.
        private float Blurring=>walks?0:.18f;
        private bool walks;
        private static uint Quality(DlssMode mode)=>(uint)(mode==DlssMode.Native?UnityEngine.NVIDIA.DLSSQuality.DLAA:mode==DlssMode.Balanced?UnityEngine.NVIDIA.DLSSQuality.Balanced:
            mode==DlssMode.Performance?UnityEngine.NVIDIA.DLSSQuality.MaximumPerformance:mode==DlssMode.UltraPerformance?UnityEngine.NVIDIA.DLSSQuality.UltraPerformance:UnityEngine.NVIDIA.DLSSQuality.MaximumQuality);
        public void SetScale(float scale){percent=Mathf.Clamp(scale*100,GraphicsOptions.MinScale*100,100);}
        public void ResetHistory(Camera camera){if(camera!=null)HDCamera.GetOrCreate(camera)?.Reset();}
        // Without the last steps of the picture: the mirror's glass goes through them with the rest of the scene.
        public void ApplyMirror(Camera mirror,Camera camera)
        {
            if(!mirror.TryGetComponent<HDAdditionalCameraData>(out var data))data=mirror.gameObject.AddComponent<HDAdditionalCameraData>();
            if(camera.TryGetComponent<HDAdditionalCameraData>(out var own))own.CopyTo(data);
            data.antialiasing=HDAdditionalCameraData.AntialiasingMode.None;data.allowDynamicResolution=false;data.customRenderingSettings=true;
            foreach(var field in new[]{FrameSettingsField.Postprocess,FrameSettingsField.SSAO,FrameSettingsField.SSR,FrameSettingsField.ContactShadows,FrameSettingsField.MotionVectors,FrameSettingsField.RayTracing,
                FrameSettingsField.Volumetrics,FrameSettingsField.VolumetricClouds,FrameSettingsField.Bloom,FrameSettingsField.MotionBlur,FrameSettingsField.Refraction,FrameSettingsField.Distortion})
            {data.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=true;data.renderingPathCustomFrameSettings.SetEnabled(field,false);}
            data.volumeLayerMask|=1<<HdrpSurroundings.SmallLayer;
        }
        public void CabinLight(Light light,float candela)
        {
            if(!light.TryGetComponent<HDAdditionalLightData>(out var data))
            {data=light.gameObject.AddHDLight(LightType.Point);data.EnableShadows(false);data.affectsVolumetric=false;data.affectSpecular=false;light.range=1.35f;data.shapeRadius=.25f;}
            light.lightUnit=LightUnit.Candela;light.intensity=candela;
        }
        public void Apply(GraphicsOptions picture,Camera camera,bool rain)
        {
            if(camera==null)return;Eye=camera;Filmed=picture.Bloom;ShadowLamps=picture.Shadows==DetailLevel.High?2:picture.Shadows==DetailLevel.Medium?1:0;
            if(!camera.TryGetComponent<HDAdditionalCameraData>(out var data))data=camera.gameObject.AddComponent<HDAdditionalCameraData>();
            // DLSS takes the place of smoothing over time; named all the same, it lets the grain of shadows change from frame to frame, which DLSS then evens out.
            bool dlssOn=dlss!=DlssMode.Off&&DlssAvailable;data.allowDeepLearningSuperSampling=dlssOn;data.deepLearningSuperSamplingUseCustomQualitySettings=true;data.deepLearningSuperSamplingQuality=Quality(dlss);
            data.deepLearningSuperSamplingUseCustomAttributes=true;data.deepLearningSuperSamplingUseOptimalSettings=true;
            data.antialiasing=dlssOn?HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing:picture.AntiAliasing==AntiAliasing.Off?HDAdditionalCameraData.AntialiasingMode.None:
                picture.AntiAliasing==AntiAliasing.Fast?HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing:
                picture.AntiAliasing==AntiAliasing.Temporal?HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing:HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            // Moving things carry their motion with them; only sheet metal that is just bending does not, and there the older picture is dropped.
            data.TAAQuality=HDAdditionalCameraData.TAAQualityLevel.High;data.taaSharpenStrength=.10f;data.taaHistorySharpening=0f;data.taaAntiFlicker=.95f;data.taaMotionVectorRejection=.18f;data.taaAntiHistoryRinging=true;data.taaBaseBlendFactor=.92f;
            data.SMAAQuality=HDAdditionalCameraData.SMAAQualityLevel.High;
            data.allowDynamicResolution=dlssOn||picture.AutoScale||picture.Scale<1;
            data.customRenderingSettings=true;
            void Feature(FrameSettingsField field,bool on)
            {
                data.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=true;
                data.renderingPathCustomFrameSettings.SetEnabled(field,on);
            }
            Feature(FrameSettingsField.DepthPrepassWithDeferredRendering,HdrpDaytimeRenderer.Knob("prepass",0)>0);
            bool traced=picture.RayTracing&&RayTracing;
            // Wet streets mirror what the camera sees; small computers do without.
            bool mirrored=!traced&&rain&&picture.AmbientOcclusion;
            Mist=picture.Mist;SolidClouds=picture.Clouds==CloudStyle.Solid&&GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset made&&made.currentPlatformRenderPipelineSettings.supportVolumetricClouds;
            Feature(FrameSettingsField.VolumetricClouds,SolidClouds);Feature(FrameSettingsField.Volumetrics,Shafts);Feature(FrameSettingsField.MotionBlur,picture.MotionBlur);
            Feature(FrameSettingsField.ContactShadows,picture.ContactShadows);
            // Only the ambient occlusion looks back at earlier frames.
            Feature(FrameSettingsField.SSAO,picture.AmbientOcclusion);Feature(FrameSettingsField.MotionVectors,picture.AmbientOcclusion||traced||mirrored);
            Feature(FrameSettingsField.RayTracing,traced);Feature(FrameSettingsField.SSR,traced||mirrored);
            Bounced=picture.BounceLight!=DetailLevel.Off;Feature(FrameSettingsField.SSGI,Bounced);if(dlssOn||Bounced||picture.MotionBlur||picture.AntiAliasing==AntiAliasing.Temporal)Feature(FrameSettingsField.MotionVectors,true);
            bool lowSpec=picture.Shadows<=DetailLevel.Low&&!picture.AmbientOcclusion;
            Feature(FrameSettingsField.Bloom,picture.Bloom);Feature(FrameSettingsField.LensFlareScreenSpace,picture.Bloom&&picture.Mist!=DetailLevel.Off);around.Set(picture.Surroundings);
            Feature(FrameSettingsField.ShadowMaps,picture.Shadows!=DetailLevel.Off);
            Feature(FrameSettingsField.Refraction,!lowSpec);Feature(FrameSettingsField.Distortion,!lowSpec);
            Feature(FrameSettingsField.SubsurfaceScattering,!lowSpec);Feature(FrameSettingsField.Decals,!lowSpec);
            Feature(FrameSettingsField.TransparentPrepass,!lowSpec);Feature(FrameSettingsField.TransparentPostpass,!lowSpec);
            Feature(FrameSettingsField.LowResTransparent,lowSpec);
            if(volume==null)
            {
                profile=ScriptableObject.CreateInstance<VolumeProfile>();shadows=profile.Add<HDShadowSettings>();sky=profile.Add<VisualEnvironment>();
                reflections=profile.Add<ScreenSpaceReflection>(true);rays=profile.Add<RayTracingSettings>();
                reflections.tracing.value=RayCastingMode.RayTracing;reflections.mode.value=RayTracingMode.Performance;reflections.quality.levelAndOverride=(0,true);
                // Paint, chrome, glass-like lamps and rims; not asphalt, rubber or grass.
                reflections.rayLength=120;reflections.fullResolution=true;
                // Looks back at earlier frames, but without holding on to them: the bending of the body has no motion vectors.
                reflections.denoise=true;reflections.denoiserAntiFlickeringStrength=.85f;reflections.minSmoothness=.35f;reflections.smoothnessFadeStart=.55f;
                rays.cullingDistance.Override(300);
                glow=profile.Add<GlobalIllumination>();glow.tracing.Override(RayCastingMode.RayMarching);glow.rayMiss.Override(RayMarchingFallbackHierarchy.ReflectionProbesAndSky);
                glow.quality.levelAndOverride=(0,true);glow.denoiseSS=true;glow.depthBufferThickness.Override(.12f);
                // Short and finely stepped: a few long steps left a dotted edge under every ledge.
                touch=profile.Add<ContactShadows>(true);touch.length.Override(.1f);touch.distanceScaleFactor.Override(.35f);touch.rayBias.Override(.2f);touch.maxDistance.Override(45);touch.fadeDistance.Override(12);touch.quality.levelAndOverride=(0,true);
                // An open shutter of a fifth of the frame, high quality tiles so edges beside the small map do not show patchy blur.
                occlusion=profile.Add<ScreenSpaceAmbientOcclusion>();
                blur=profile.Add<MotionBlur>();blur.intensity.Override(Blurring);blur.maximumVelocity.Override(40);blur.minimumVelocity.Override(4f);blur.quality.levelAndOverride=(2,true);
                // What the lens itself adds round something glaring: subtle streak that won't blind oncoming headlights or sunset roads.
                var lens=profile.Add<ScreenSpaceLensFlare>();lens.intensity.Override(HdrpDaytimeRenderer.Knob("lens",.045f));lens.tintColor.Override(new Color(1,.94f,.86f));lens.bloomMip.Override(2);
                lens.firstFlareIntensity.Override(0);lens.secondaryFlareIntensity.Override(0);lens.warpedFlareIntensity.Override(0);lens.samples.Override(2);lens.vignetteEffect.Override(1);
                lens.streaksIntensity.Override(HdrpDaytimeRenderer.Knob("streaks",.10f));lens.streaksLength.Override(.16f);lens.streaksThreshold.Override(2.4f);
                volume=new GameObject("Graphics options").AddComponent<Volume>();
                volume.isGlobal=true;volume.priority=20;volume.sharedProfile=profile;
                // Mirrors and what glass reflects are small pictures: shadows near by do, or the town would be drawn four more times for each.
                var small=ScriptableObject.CreateInstance<VolumeProfile>();smallShadows=small.Add<HDShadowSettings>();
                var other=new GameObject("Small pictures"){layer=HdrpSurroundings.SmallLayer}.AddComponent<Volume>();other.isGlobal=true;other.priority=21;other.sharedProfile=small;
            }
            bool low=picture.Shadows<=DetailLevel.Low,reduced=picture.Shadows!=DetailLevel.High;
            // The first steps are small and sharp; the last one, for the houses far away, fades out at its end.
            float far=(low?320:reduced?600:HdrpDaytimeRenderer.Knob("shadowfar",1100))*picture.Distance;shadows.maxShadowDistance.Override(far);
            // What may cast a shadow is picked by the shorter of this and the project's own distance, which is 150 m.
            fullShadowRange=reduced?0:far;
            QualitySettings.shadowDistance=far;
            fullCascadeCount=low?2:reduced?3:(int)HdrpDaytimeRenderer.Knob("cascades",4);
            shadows.cascadeShadowSplitCount.Override(fullCascadeCount);
            shadows.cascadeShadowSplit0.Override((low?24:reduced?14:8)/far);shadows.cascadeShadowSplit1.Override((reduced?65:28)/far);shadows.cascadeShadowSplit2.Override(140/far);
            shadows.cascadeShadowBorder0.Override(.08f);shadows.cascadeShadowBorder1.Override(low?.2f:.08f);shadows.cascadeShadowBorder2.Override(reduced?.2f:.08f);shadows.cascadeShadowBorder3.Override(.2f);
            smallShadows.maxShadowDistance.Override(Mathf.Min(far,HdrpDaytimeRenderer.Knob("aroundshadow",130)));smallShadows.cascadeShadowSplitCount.Override(2);smallShadows.cascadeShadowSplit0.Override(.22f);smallShadows.cascadeShadowBorder0.Override(.15f);smallShadows.cascadeShadowBorder1.Override(.3f);
            sky.cloudType.Override(0);sky.active=picture.Clouds==CloudStyle.Off;FairClouds=picture.Clouds!=CloudStyle.Off;tracing=traced;ShowMirror();
            RenderMaterials.Mirrors(!mirrored);
            // Avoid half-resolution occlusion bleeding across fine silhouettes.
            occlusion.quality.Override(picture.Shadows==DetailLevel.High?2:1);
            touch.active=picture.ContactShadows;touch.enable.Override(true);touch.sampleCount=picture.Shadows==DetailLevel.High?(int)HdrpDaytimeRenderer.Knob("touchsteps",24):16;touch.thicknessScale.Override(.15f);
            blur.active=picture.MotionBlur;rays.active=traced;reflections.active=traced||mirrored;
            glow.active=Bounced;glow.enable.Override(true);glow.fullResolutionSS.Override(picture.BounceLight==DetailLevel.High);
            // Trace at the selected scale, but resolve indirect light against full-resolution edges.
            glow.maxRaySteps=picture.BounceLight==DetailLevel.Low?(int)HdrpDaytimeRenderer.Knob("glowsteps",32):picture.BounceLight==DetailLevel.Medium?64:96;glow.halfResolutionDenoiserSS=false;glow.denoiserRadiusSS=.85f;glow.secondDenoiserPassSS=HdrpDaytimeRenderer.Knob("glowsecond",1)>0;
            raySteps=glow.maxRaySteps;secondPass=glow.secondDenoiserPassSS;contactSteps=touch.sampleCount;lightBudget=nearShadows=false;
            reflections.enabled.Override(true);reflections.tracing.value=traced?RayCastingMode.RayTracing:RayCastingMode.RayMarching;
            // Fine enough that a house still throws its shadow at the end of the last step; the scene itself was made with only 512.
            SizeSunShadow(low?512:reduced?1024:(int)HdrpDaytimeRenderer.Knob("shadowmap",2048));
        }
        // Zero gives back the size the scene was made with.
        private void SizeSunShadow(int size)
        {
            if(sun==null)
            {
                foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if(light.type==LightType.Directional&&light.name!=HdrpDaytimeRenderer.MoonName&&light.TryGetComponent(out sun))break;
                if(sun==null)return;
                sunOwnSize=sun.shadowResolution.useOverride;sunLevel=sun.shadowResolution.level;sunSize=sun.shadowResolution.@override;
            }
            sun.SetShadowResolutionOverride(size>0||sunOwnSize);
            if(size>0)sun.SetShadowResolution(size);
            else if(sunOwnSize)sun.SetShadowResolution(sunSize);
            else sun.SetShadowResolutionLevel(sunLevel);
        }
    }
}
