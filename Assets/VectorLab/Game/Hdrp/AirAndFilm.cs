using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using VectorLab.Research;

namespace VectorLab.Game
{
    // The haze between the eye and the city, and the film behind the lens. HDRP's own fog takes all colours alike and turns
    // the distance grey; here every colour has its own reach, as in real air. See VectorLabAir.shader.
    public static class AirAndFilm
    {
        private static readonly int ClearId=Shader.PropertyToID("_AirClear"),LightId=Shader.PropertyToID("_AirLight"),CityId=Shader.PropertyToID("_AirCity"),ShapeId=Shader.PropertyToID("_AirShape"),FilmId=Shader.PropertyToID("_Film"),DepthId=Shader.PropertyToID("_AirDepth");
        private static Material material;
        private static CameraDepth cameraDepth;private static Air air;private static Film film;
        // Values for the hour: set with the sky.
        public struct Look{public Vector3 Clear,Tint,City;public float Dust,Light,CityHigh,DustHigh,From,Contrast,Rim,RimFrom;}
        public static void Begin()
        {
            End();var shader=Resources.Load<Shader>("VectorLabAir");if(shader==null||!shader.isSupported){if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)Debug.LogWarning("VECTOR LAB AIR | shader not supported");return;}
            material=new Material(shader){name="Air and film",hideFlags=HideFlags.HideAndDontSave};
            cameraDepth=new CameraDepth{name="Camera depth for reprojection",targetColorBuffer=CustomPass.TargetBuffer.None,targetDepthBuffer=CustomPass.TargetBuffer.None};
            CustomPassVolume.RegisterGlobalCustomPass(CustomPassInjectionPoint.AfterOpaqueDepthAndNormal,cameraDepth);
            air=new Air{name="Air"};film=new Film{name="Film"};
            CustomPassVolume.RegisterGlobalCustomPass(CustomPassInjectionPoint.AfterOpaqueAndSky,air);
            CustomPassVolume.RegisterGlobalCustomPass(CustomPassInjectionPoint.BeforePostProcess,film);
        }
        public static void End()
        {
            if(cameraDepth!=null)CustomPassVolume.UnregisterGlobalCustomPass(cameraDepth);cameraDepth=null;
            if(air!=null)CustomPassVolume.UnregisterGlobalCustomPass(air);if(film!=null)CustomPassVolume.UnregisterGlobalCustomPass(film);air=null;film=null;
            if(material!=null)Object.Destroy(material);material=null;
        }
        public static void Show(in Look l)
        {
            if(material==null)return;
            material.SetVector(ClearId,new Vector4(l.Clear.x,l.Clear.y,l.Clear.z,l.Dust));material.SetVector(LightId,new Vector4(l.Tint.x,l.Tint.y,l.Tint.z,l.Light));
            material.SetVector(CityId,new Vector4(l.City.x,l.City.y,l.City.z,l.CityHigh));material.SetVector(ShapeId,new Vector4(l.DustHigh,l.From,0,0));material.SetVector(FilmId,new Vector4(l.Contrast,l.Rim,l.RimFrom,.5f));
        }
        // HDRP reconstructs camera velocity from the global depth texture after this
        // injection point. A reflection face may have bound its own depth earlier.
        private sealed class CameraDepth:CustomPass
        {
            private static readonly int CameraDepthId=Shader.PropertyToID("_CameraDepthTexture");
            protected override void Execute(CustomPassContext ctx)
            {
                if(ctx.hdCamera.camera!=HdrpGraphicsPreset.Eye||!ctx.hdCamera.frameSettings.IsEnabled(FrameSettingsField.MotionVectors))return;
                ctx.cmd.SetGlobalTexture(CameraDepthId,ctx.cameraDepthBuffer.nameID,RenderTextureSubElement.Depth);
            }
        }
        private sealed class Air:CustomPass
        {
            protected override void Execute(CustomPassContext ctx)
            {
                // The mirrors see the same air; the small pictures for reflections do without.
                if(material==null||ctx.hdCamera.camera.cameraType!=CameraType.Game)return;
                ctx.propertyBlock.SetTexture(DepthId,ctx.cameraDepthBuffer);
                CoreUtils.SetRenderTarget(ctx.cmd,ctx.cameraColorBuffer);CoreUtils.DrawFullScreen(ctx.cmd,material,ctx.propertyBlock,0);CoreUtils.DrawFullScreen(ctx.cmd,material,ctx.propertyBlock,1);
            }
        }
        private sealed class Film:CustomPass
        {
            protected override void Execute(CustomPassContext ctx)
            {
                // It reads the blurred steps of the picture, which are only made where things can be seen through rough glass.
                var settings=ctx.hdCamera.frameSettings;
                if(material==null||ctx.hdCamera.camera!=HdrpGraphicsPreset.Eye||!HdrpGraphicsPreset.Filmed||!settings.IsEnabled(FrameSettingsField.Refraction))return;
                CoreUtils.SetRenderTarget(ctx.cmd,ctx.cameraColorBuffer);CoreUtils.DrawFullScreen(ctx.cmd,material,ctx.propertyBlock,2);
            }
        }
    }
}
