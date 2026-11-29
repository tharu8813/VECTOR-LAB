#if UNITY_5_3_OR_NEWER
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // Picks shaders and colour properties for the active render pipeline so
    // runtime materials work in HDRP, URP and the Built-in pipeline.
    public static class RenderMaterials
    {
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
        public static Shader Surface()
        {
            Shader shader=null;
            if(IsHdrp)shader=Shader.Find("HDRP/Lit");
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
        public static Material Create(Shader shader,string name,Color color)
        {
            var material=new Material(shader){name=name};
            SetColor(material,color);
            return material;
        }
    }
}
#endif
