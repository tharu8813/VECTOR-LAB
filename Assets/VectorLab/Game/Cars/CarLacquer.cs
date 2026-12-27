#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace VectorLab.Research
{
    // Paint of every car, the player's and the town's: colour with metal in it under clear lacquer.
    // The numbers go to Hdrp/VectorLabCarPaint.hlsl.
    internal static class CarLacquer
    {
        // Colour as in a picture (gamma). Metal 0..1; dust on the lower body 0..1. The picture, if any, is either grey and
        // takes the colour, or has colours of its own. Null without HDRP.
        public static Material Make(string name,Color colour,float metal,float dust=0,Texture picture=null,bool ownColours=false)
        {
            var saved=RenderMaterials.IsHdrp?Resources.Load<Material>("Surfaces/CarPaint"):null;if(saved==null)return null;
            var m=new Material(saved){name=name};RenderMaterials.SetColor(m,colour);if(picture!=null)m.SetTexture("_BaseColorMap",picture);
            m.SetFloat("_Metallic",ownColours?0:.55f*metal);m.SetFloat("_Smoothness",ownColours?.62f:Mathf.Lerp(.42f,.60f,metal));
            m.SetFloat("_Anisotropy",ownColours?0:metal);m.SetFloat("_IridescenceMask",picture!=null&&!ownColours?1:0);m.SetFloat("_IridescenceThickness",dust);
            m.SetFloat("_Thickness",0);m.SetShaderPassEnabled("MotionVectors",true);RenderMaterials.Adopt(m);return m;
        }
        // The other parts that the same shader knows.
        public enum Part { Tyre=1, Disc=2, Lens=3 }
        public static Material Make(string name,Part part,Color colour,float smooth)
        {
            var m=Make(name,colour,0);if(m==null)return null;
            m.SetFloat("_Thickness",(int)part*.25f);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",0);
            if(part==Part.Tyre){var side=Resources.Load<Texture2D>("Tyre.Side");if(side!=null)m.SetTexture("_BaseColorMap",side);}
            return m;
        }
    }
}
#endif
