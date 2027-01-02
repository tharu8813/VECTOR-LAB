using System;

namespace VectorLab.Game.Menu
{
    public enum GraphicsPreset { Lowest, Low, Medium, High, Ultra, Cinematic, Custom }
    public enum AntiAliasing { Off, Fast, Fine, Temporal }
    // NVIDIA's DLSS: draws fewer pixels and works out the rest from earlier frames. Auto goes by the size of the picture.
    public enum DlssMode { Off, Auto, Native, Quality, Balanced, Performance, UltraPerformance }
    public enum AnisotropyLevel { Off, X2, X4, X8, X16 }
    public enum DetailLevel { Off, Low, Medium, High }
    // Pictures of clouds on the sky, or clouds with a body that the sun shines through.
    public enum CloudStyle { Off, Painted, Solid }

    // What the player can choose about the picture. A preset fills in all of
    // it; changing one part by hand makes it Custom.
    public sealed class GraphicsOptions
    {
        public const float MinScale=.5f;
        // Rendered width and height against the window; the rest is scaled up.
        public float Scale=1;
        // Goes below Scale by itself while the graphics chip is too slow.
        public bool AutoScale;
        public AntiAliasing AntiAliasing=AntiAliasing.Temporal;
        public AnisotropyLevel Anisotropy=AnisotropyLevel.X8;
        public int AnisotropySamples=>Anisotropy==AnisotropyLevel.Off?0:1<<(int)Anisotropy;
        public DetailLevel Shadows=DetailLevel.High,Textures=DetailLevel.High,Grass=DetailLevel.High;
        public bool AmbientOcclusion=true,ContactShadows=true,Bloom=true;
        public CloudStyle Clouds=CloudStyle.Solid;
        // What moves blurs a little; mist lit by lamps and by the sun.
        public bool MotionBlur=true;
        public DetailLevel Mist=DetailLevel.Medium;
        // Another view of the scene for the mirrors, in the driver's seat only.
        public bool Mirrors=true;
        // Light that walls and ground throw on what is near them, and what paint and glass mirror of the surroundings.
        public DetailLevel BounceLight=DetailLevel.Low,Surroundings=DetailLevel.Medium;
        // How far away cars, people, street things and the shadows of houses are drawn, against what is usual.
        public const float MinDistance=.5f,MaxDistance=2;
        public float Distance=1;
        // Costly and only on some graphics cards, so only the preset for pictures turns it on.
        public bool RayTracing;

        public static GraphicsOptions For(GraphicsPreset preset)
        {
            switch(preset)
            {
                case GraphicsPreset.Lowest:return new GraphicsOptions{Anisotropy=AnisotropyLevel.Off,Distance=.65f,Scale=.6f,AutoScale=true,AntiAliasing=AntiAliasing.Fast,Shadows=DetailLevel.Off,Textures=DetailLevel.Low,
                    Grass=DetailLevel.Off,AmbientOcclusion=false,ContactShadows=false,Clouds=CloudStyle.Off,Bloom=false,Mirrors=false,MotionBlur=false,Mist=DetailLevel.Off,BounceLight=DetailLevel.Off,Surroundings=DetailLevel.Off};
                case GraphicsPreset.Low:return new GraphicsOptions{Anisotropy=AnisotropyLevel.X2,Distance=.8f,Clouds=CloudStyle.Painted,Scale=.8f,AutoScale=true,AntiAliasing=AntiAliasing.Fast,Shadows=DetailLevel.Low,Textures=DetailLevel.Medium,
                    Grass=DetailLevel.Low,AmbientOcclusion=false,ContactShadows=false,Bloom=false,MotionBlur=false,Mist=DetailLevel.Off,BounceLight=DetailLevel.Off,Surroundings=DetailLevel.Off};
                case GraphicsPreset.Medium:return new GraphicsOptions{Anisotropy=AnisotropyLevel.X4,Distance=.95f,Clouds=CloudStyle.Painted,Shadows=DetailLevel.Medium,Grass=DetailLevel.Medium,AntiAliasing=AntiAliasing.Fine,MotionBlur=false,Mist=DetailLevel.Off,ContactShadows=false,BounceLight=DetailLevel.Off,Surroundings=DetailLevel.Low};
                case GraphicsPreset.Ultra:return new GraphicsOptions{Anisotropy=AnisotropyLevel.X16,Distance=1.3f,Mist=DetailLevel.High,Clouds=CloudStyle.Solid,BounceLight=DetailLevel.Medium,Surroundings=DetailLevel.High};
                case GraphicsPreset.Cinematic:return new GraphicsOptions{Anisotropy=AnisotropyLevel.X16,Distance=1.6f,Mist=DetailLevel.High,Clouds=CloudStyle.Solid,BounceLight=DetailLevel.High,Surroundings=DetailLevel.High,RayTracing=true};
                default:return new GraphicsOptions();
            }
        }
    }

    public static class DlssChoice
    {
        // Small pictures have few pixels to work from; large ones have plenty.
        public static DlssMode For(DlssMode mode,int height)=>mode!=DlssMode.Auto?mode:height<=1200?DlssMode.Quality:height<=1600?DlssMode.Balanced:DlssMode.Performance;
        // Drawn width and height against the picture's, as NVIDIA gives them.
        public static float Share(DlssMode mode)=>mode==DlssMode.Quality?2f/3:mode==DlssMode.Balanced?.58f:mode==DlssMode.Performance?.5f:mode==DlssMode.UltraPerformance?1f/3:1;
    }

    // Starting preset for a graphics chip nobody has chosen settings for yet.
    // By name first: a built-in chip borrows main memory and may report a lot.
    public static class GraphicsAdvice
    {
        private static readonly string[] Discrete={"RTX","GTX","QUADRO","RX ","ARC(TM) A","ARC(TM) B","ARC A","ARC B","RADEON PRO W"};
        private static readonly string[] BuiltInFast={"680M","760M","780M","860M","880M","890M","8060S","ARC(TM)","ARC "};
        public static bool BuiltIn(string name,int vendor)
        {
            name=(name??"").ToUpperInvariant();
            foreach(string part in Discrete)if(name.Contains(part))return false;
            // Intel, Qualcomm, Microsoft's software renderer; AMD names its built-in chips without a model or with an M.
            if(vendor==0x8086||vendor==0x5143||vendor==0x4D4F4351||vendor==0x1414)return true;
            return vendor==0x1002&&(name.Contains("GRAPHICS")||name.Contains("VEGA 3")||name.Contains("VEGA 6")||name.Contains("VEGA 7")||name.Contains("VEGA 8")||name.Contains("VEGA 1")||Fast(name));
        }
        private static bool Fast(string name)
        {
            foreach(string part in BuiltInFast)if(name.Contains(part))return true;
            return false;
        }
        public static GraphicsPreset For(string name,int vendor,int memoryMb)
        {
            if(BuiltIn(name,vendor))return Fast((name??"").ToUpperInvariant())?GraphicsPreset.Low:GraphicsPreset.Lowest;
            return memoryMb<2500?GraphicsPreset.Lowest:memoryMb<3700?GraphicsPreset.Low:memoryMb<5700?GraphicsPreset.Medium:GraphicsPreset.High;
        }
    }

    // Render scale that keeps the graphics chip within the time of a frame.
    // Quick to give way, slow to come back, and still in between.
    public sealed class AdaptiveScale
    {
        public const float Step=.05f,Lowest=GraphicsOptions.MinScale;
        private const float Settle=.5f;
        private float sum,time;private int count;
        public float Scale { get; private set; }=1;
        public void Reset(float scale){Scale=scale;sum=time=0;count=0;}
        // gpuMs is zero where the driver does not tell; the scale then stays.
        public bool Next(float gpuMs,float dt,float targetMs,float most)
        {
            float before=Scale;
            if(Scale>most)Scale=most;
            if(gpuMs>0){sum+=gpuMs;count++;}
            time+=dt;
            if(time<Settle)return Scale!=before;
            if(count>0)
            {
                float mean=sum/count;
                if(mean>targetMs*.95f)
                {
                    // Work grows with the number of pixels.
                    float fit=Scale*(float)Math.Sqrt(targetMs*.85f/mean);
                    Scale=Math.Max(Math.Min(Lowest,most),Math.Min(Scale-Step,(float)Math.Floor(fit/Step)*Step));
                }
                else if(mean*(Scale+Step)*(Scale+Step)/(Scale*Scale)<targetMs*.75f)Scale=Math.Min(most,Scale+Step);
                Scale=(float)Math.Round(Scale/Step)*Step;if(Scale>most)Scale=most;
            }
            sum=time=0;count=0;
            return Math.Abs(Scale-before)>1e-4f;
        }
    }
}
