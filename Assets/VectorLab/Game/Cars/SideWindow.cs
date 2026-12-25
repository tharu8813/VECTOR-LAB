using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The glass of a door on its way down: it slides along itself, and what has gone
    // below the sill stays there, out of sight, instead of standing out of the door.
    public sealed class SideWindow
    {
        // The rear ones stop above the wheel.
        public const float RearShare=.85f,Sunk=.012f;
        public readonly int Which;
        public readonly float Travel;
        private readonly Vector3 up;
        private readonly float[] above;
        private readonly Vector3[] moved;
        private float drawn;
        private long bends=-1;
        // Null for glass that does not open. Doors are the panels 2 to 5.
        public static SideWindow Of(CarModel car,CarModel.Part glass,int panel)
        {
            if(panel<2||panel>5)return null;
            int pane=-1;foreach(byte p in glass.Pane)if(p<car.Windows.Length){pane=p;break;}
            return pane<0?null:new SideWindow(car.Windows[pane],glass,panel-2);
        }
        private SideWindow(CarModel.Window window,CarModel.Part glass,int which)
        {
            Which=which;var c=window.Corners;var along=(c[1]-c[0]).normalized;up=((c[3]-c[0])+(c[2]-c[1])).normalized;
            above=new float[glass.Vertices.Length];moved=new Vector3[above.Length];float slant=Vector3.Dot(along,up),most=0;
            for(int i=0;i<above.Length;i++)
            {
                // Height over the sill, measured along the way the glass takes.
                var d=glass.Vertices[i]-c[0];float a=Vector3.Dot(d,along),b=Vector3.Dot(d,up);
                above[i]=Math.Max(0,(b-a*slant)/(1-slant*slant)+Sunk);most=Math.Max(most,above[i]);
            }
            Travel=most*(which<2?1:RearShare);
        }
        // The glass at 0 shut to 1 open; null when it is drawn already.
        public Vector3[] Lower(Vector3[] bent,long bend,float open)
        {
            if(open==drawn&&(bend==bends||open==0))return null;
            drawn=open;bends=bend;float down=open*Travel;
            for(int i=0;i<moved.Length;i++)moved[i]=bent[i]-up*Math.Min(down,above[i]);
            return moved;
        }
    }
}
