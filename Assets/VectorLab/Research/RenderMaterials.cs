#if UNITY_5_3_OR_NEWER
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // Picks shaders and colour properties for the active render pipeline so
    // runtime materials work in HDRP, URP and the Built-in pipeline.
    public static class RenderMaterials
    {
        // Screen-relative HDR values shared by the player's car and traffic.
        // Keep the green and blue channels low so highlights stay red in bloom.
        public const float RunningLamp=.60f,BrakeLamp=8f;
        public static Color RearLamp(float level)=>new Color(level,level*.022f,level*.010f);
        public static readonly Color AmberLamp=new Color(11f,3.05f,.035f);
        public static bool IsHdrp
        {
            get
            {
                var asset=GraphicsSettings.currentRenderPipeline;
                return asset!=null&&asset.GetType().Name=="HDRenderPipelineAsset";
            }
        }
        public static bool IsUrp
        {
            get
            {
                var asset=GraphicsSettings.currentRenderPipeline;
                return asset!=null&&asset.GetType().Name=="UniversalRenderPipelineAsset";
            }
        }
        public static readonly int FadeProperty=Shader.PropertyToID("_InvPrimScale");
        private static Shader surfaceShader;
        private static MaterialPropertyBlock fadeBlock;
        public static Shader Surface()
        {
            Shader shader=null;
            if(IsHdrp)
            {
                if(surfaceShader==null)surfaceShader=Resources.Load<Shader>("VectorLabSurface");
                shader=surfaceShader!=null&&surfaceShader.isSupported?surfaceShader:Shader.Find("HDRP/Lit");
            }
            else if(IsUrp)shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)shader=Shader.Find("Standard");
            return shader;
        }
        public static Shader Unlit()
        {
            Shader shader=null;
            if(IsHdrp)shader=Shader.Find("HDRP/Unlit");
            else if(IsUrp)shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(shader==null)shader=Shader.Find("Unlit/Color");
            return shader;
        }
        // HDRP/Lit reads _BaseColor, HDRP/Unlit reads _UnlitColor and the
        // Built-in shaders read _Color; set every one the shader declares.
        public static void SetColor(Material material,Color color)
        {
            if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",color);
            if(material.HasProperty("_UnlitColor"))material.SetColor("_UnlitColor",color);
            if(material.HasProperty("_Color"))material.SetColor("_Color",color);
        }
        // Glow in screen brightness: 1 is white at any exposure. HDRP only.
        public static void SetGlow(Material material,Color color)
        {
            if(material==null||!material.HasProperty("_EmissiveExposureWeight"))return;
            material.SetFloat("_EmissiveExposureWeight",0);material.SetColor("_EmissiveColor",color);
        }
        public static Material Create(Shader shader,string name,Color color)
        {
            var material=new Material(shader){name=name};
            SetColor(material,color);Moving(material);
            // A material made while running lacks the marks that let HDRP reflect on it.
            if(IsHdrp&&material.HasProperty("_StencilRefDepth"))
            {
                foreach(var mark in new[]{("_StencilWriteMaskDepth",9),("_StencilWriteMaskGBuffer",15),("_StencilWriteMaskMV",41)})
                    material.SetFloat(mark.Item1,mark.Item2);
                Mark(material);made.RemoveAll(m=>m==null);made.Add(material);
            }
            return material;
        }
        // Curved bodies would find themselves in reflections that only know the
        // picture on the screen. Then these materials keep to the sky; the ground does not.
        private static readonly System.Collections.Generic.List<Material> made=new System.Collections.Generic.List<Material>();
        private static bool mirrors=true;
        public static void Mirrors(bool on)
        {
            if(mirrors==on)return;mirrors=on;
            foreach(var material in made)if(material!=null)Mark(material);
        }
        // For what walks, drives or is carried: it tells the picture how it moved, or the filters over time take it for something new in every
        // picture and show the bare grain of the single rays. HDRP leaves that out of its materials. What stands still costs nothing by it.
        public static Material Moving(Material material){if(IsHdrp&&material!=null&&material.shader!=null&&(material.shader.name=="HDRP/Lit"||material.shader.name=="VectorLab/Surface"))material.SetShaderPassEnabled("MotionVectors",true);return material;}
        // Upgrades a cloned HDRP/Lit material to VectorLab/Surface so it supports smooth distance/shadow dissolve
        // and (optionally) the camera-overlap translucent silhouette filter while staying SRP-batcher compatible.
        public static Material AdoptFade(Material material,bool cameraFilter=false)
        {
            if(!IsHdrp||material==null)return material;
            // Never swap transparent HDRP/Lit overlays (such as Wear/Rubber road films) onto opaque VectorLab/Surface.
            if(material.renderQueue>=3000||material.HasProperty("_SurfaceType")&&material.GetFloat("_SurfaceType")>.5f)return material;
            if(material.shader!=null&&material.shader.name=="HDRP/Lit")
            {
                if(surfaceShader==null)surfaceShader=Resources.Load<Shader>("VectorLabSurface");
                if(surfaceShader!=null&&surfaceShader.isSupported)
                {
                    int queue=material.renderQueue;
                    bool mv=material.GetShaderPassEnabled("MotionVectors");
                    material.shader=surfaceShader;
                    material.renderQueue=queue;
                    material.SetShaderPassEnabled("MotionVectors",mv);
                }
            }
            if(cameraFilter&&material.HasProperty(FadeProperty))
                material.SetVector(FadeProperty,new Vector4(1f,1f,1f,0f));
            return material;
        }
        // Applies per-renderer visual/shadow dissolve and camera-overlap filter with zero GC allocation.
        // Clears the property block when at steady state so the renderer remains SRP-batched.
        public static void SetFade(Renderer renderer,float visualFade,float shadowFade=1f,float cameraFilter=0f,bool defaultCameraFilter=false)
        {
            if(renderer==null)return;
            bool steady=visualFade>=.999f&&shadowFade>=.999f&&((cameraFilter>.5f)==defaultCameraFilter);
            if(steady)
            {
                if(renderer.HasPropertyBlock())renderer.SetPropertyBlock(null);
                return;
            }
            fadeBlock??=new MaterialPropertyBlock();
            fadeBlock.Clear();
            fadeBlock.SetVector(FadeProperty,new Vector4(Mathf.Clamp01(visualFade),Mathf.Clamp01(shadowFade),cameraFilter,0f));
            renderer.SetPropertyBlock(fadeBlock);
        }
        // For a copy of a saved material on a curved body.
        public static void Adopt(Material material){if(!IsHdrp||!material.HasProperty("_StencilRefDepth"))return;Mark(material);made.RemoveAll(m=>m==null);made.Add(material);}
        private static void Mark(Material material)
        {
            int trace=mirrors?8:0;
            material.SetFloat("_StencilRefDepth",trace);material.SetFloat("_StencilRefGBuffer",2+trace);material.SetFloat("_StencilRefMV",32+trace);
        }
    }
}
#endif
