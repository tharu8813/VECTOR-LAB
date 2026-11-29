#if UNITY_5_3_OR_NEWER
using System;
using System.IO;
using UnityEngine;

namespace VectorLab.Research
{
    // Saves a captured player frame and checks it is a lit image: not black,
    // not saturated, and not the magenta missing-shader colour.
    public static class RenderCapture
    {
        public readonly struct Result
        {
            // Mean over the whole frame and over the central 3D view, which the
            // HUD panels do not cover; a bright HUD must not hide a black scene.
            public readonly double MeanLuminance,SceneLuminance;
            public readonly int ErrorPixels,Pixels;
            public Result(double luminance,double scene,int error,int pixels)
            {MeanLuminance=luminance;SceneLuminance=scene;ErrorPixels=error;Pixels=pixels;}
            public bool Plausible=>SceneLuminance>=25&&SceneLuminance<=240&&ErrorPixels<=Pixels/200;
        }
        // Writes the frame and measures it: mean Rec.709 luminance (0-255) of
        // the frame and its centre, and pixels matching the magenta missing-shader colour.
        public static Result Save(Texture2D frame,string path)
        {
            if(frame==null)throw new ArgumentNullException(nameof(frame));
            if(string.IsNullOrEmpty(path))throw new ArgumentException("Missing capture path");
            var directory=Path.GetDirectoryName(Path.GetFullPath(path));
            if(!string.IsNullOrEmpty(directory))Directory.CreateDirectory(directory);
            var pixels=frame.GetPixels32();
            int width=frame.width,height=frame.height;
            int x0=(int)(width*.30f),x1=(int)(width*.70f),y0=(int)(height*.35f),y1=(int)(height*.72f);
            double luminance=0,scene=0;int error=0,sceneCount=0;
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                var p=pixels[y*width+x];
                double l=.2126*p.r+.7152*p.g+.0722*p.b;
                luminance+=l;
                if(x>=x0&&x<x1&&y>=y0&&y<y1){scene+=l;sceneCount++;}
                if(p.r>200&&p.b>200&&p.g<60)error++;
            }
            File.WriteAllBytes(path,frame.EncodeToPNG());
            return new Result(luminance/pixels.Length,sceneCount>0?scene/sceneCount:0,error,pixels.Length);
        }
    }
}
#endif
