#if UNITY_5_3_OR_NEWER
using System;
using System.IO;
using UnityEngine;

namespace VectorLab.Research
{
    // Saves a captured player frame and looks whether there is a scene in it: see FrameLook.
    public static class RenderCapture
    {
        public readonly struct Result
        {
            public readonly FrameLook Look;public readonly int Pixels;
            public Result(FrameLook look,int pixels){Look=look;Pixels=pixels;}
            public double MeanLuminance=>Look.Mean;
            public double SceneLuminance=>Look.Scene;
            public int ErrorPixels=>(int)Math.Round(Look.Magenta*Pixels);
        }
        public static Result Save(Texture2D frame,string path)
        {
            if(frame==null)throw new ArgumentNullException(nameof(frame));
            if(string.IsNullOrEmpty(path))throw new ArgumentException("Missing capture path");
            var directory=Path.GetDirectoryName(Path.GetFullPath(path));
            if(!string.IsNullOrEmpty(directory))Directory.CreateDirectory(directory);
            var pixels=frame.GetPixels32();var rgb=new byte[pixels.Length*3];
            for(int i=0;i<pixels.Length;i++){rgb[i*3]=pixels[i].r;rgb[i*3+1]=pixels[i].g;rgb[i*3+2]=pixels[i].b;}
            File.WriteAllBytes(path,frame.EncodeToPNG());
            return new Result(FrameLook.Of(rgb,frame.width,frame.height),pixels.Length);
        }
        // The frame the player shows now; only at the end of a frame.
        public static Result Screen(string path)
        {
            var frame=new Texture2D(UnityEngine.Screen.width,UnityEngine.Screen.height,TextureFormat.RGB24,false);
            try{frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0);frame.Apply();return Save(frame,path);}finally{UnityEngine.Object.Destroy(frame);}
        }
    }
}
#endif
