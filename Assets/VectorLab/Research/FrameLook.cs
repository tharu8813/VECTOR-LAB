using System;

namespace VectorLab.Research
{
    // Whether a captured picture shows a scene: light enough, not one plain colour, with edges in
    // it and without the magenta of a missing shader. Three bytes per pixel, the rows from below.
    public readonly struct FrameLook
    {
        // Mean light 0 to 255 of the frame and of its middle, which panels do not cover; spread of the light there.
        public readonly double Mean,Scene,Spread;
        // Of 512 mixed colours, how many cover a thousandth of the frame or more, and the share of the commonest.
        public readonly int Colours;public readonly double Commonest;
        // Share of the middle where neighbours differ, and of the 48 fields of the frame that have such places.
        public readonly double Edges,Filled;
        public readonly double Magenta;
        private FrameLook(double mean,double scene,double spread,int colours,double commonest,double edges,double filled,double magenta)
        {Mean=mean;Scene=scene;Spread=spread;Colours=colours;Commonest=commonest;Edges=edges;Filled=filled;Magenta=magenta;}
        public const double Black=6,White=246;
        // Null when the picture is good, otherwise what is wrong with it.
        public string Fault(bool night=false)
        {
            if(Magenta>.002)return "missing shader";
            if(Scene<(night?Black:20))return "black";
            if(Scene>White)return "white";
            if(Spread<(night?3:5)||Commonest>.97)return "one plain colour";
            if(Colours<(night?2:4))return "too few colours";
            if(Edges<.002||Filled<.25)return "nothing in it";
            return null;
        }
        public static FrameLook Of(byte[] rgb,int width,int height)
        {
            if(rgb==null||width<16||height<16||rgb.Length<width*height*3)throw new ArgumentException("Not a picture");
            int x0=(int)(width*.30f),x1=(int)(width*.70f),y0=(int)(height*.35f),y1=(int)(height*.72f),magenta=0,edges=0,count=0;
            double all=0,scene=0,square=0;var colours=new int[512];var fields=new int[48];var row=new double[width];
            for(int y=0;y<height;y++)
            {
                double left=0;
                for(int x=0;x<width;x++)
                {
                    int i=(y*width+x)*3;byte r=rgb[i],g=rgb[i+1],b=rgb[i+2];double l=.2126*r+.7152*g+.0722*b;all+=l;
                    colours[r>>5<<6|g>>5<<3|b>>5]++;if(r>200&&b>200&&g<60)magenta++;
                    bool edge=x>0&&Math.Abs(l-left)>6||y>0&&Math.Abs(l-row[x])>6;if(edge)fields[y*6/height*8+x*8/width]++;
                    if(x>=x0&&x<x1&&y>=y0&&y<y1){scene+=l;square+=l*l;count++;if(edge)edges++;}
                    left=l;row[x]=l;
                }
            }
            int pixels=width*height,used=0,most=0,filled=0;foreach(int n in colours){if(n>=pixels/1000)used++;most=Math.Max(most,n);}
            foreach(int n in fields)if(n>pixels/48/500)filled++;
            scene/=count;return new FrameLook(all/pixels,scene,Math.Sqrt(Math.Max(0,square/count-scene*scene)),used,(double)most/pixels,(double)edges/count,filled/48.0,(double)magenta/pixels);
        }
        public override string ToString()=>FormattableString.Invariant($"mean {Mean:F1} scene {Scene:F1} spread {Spread:F1} colours {Colours} commonest {Commonest:P0} edges {Edges:P1} filled {Filled:P0} magenta {Magenta:P2}");
    }
}
