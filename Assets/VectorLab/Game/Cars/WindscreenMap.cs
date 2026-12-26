using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Finds the place on the windscreen of a car that belongs to a mark on its
    // pane, so that wipers follow the curved and the bent glass.
    public sealed class WindscreenMap
    {
        public readonly int Pane=-1;
        public readonly CarModel.Part Part;
        public bool Found=>triangles.Count>0;
        private readonly List<int> triangles=new List<int>();
        private const int Columns=30,Rows=16;
        private readonly List<int>[] cells=new List<int>[Columns*Rows];
        private float left=9,low=9,wide,high;
        // Part is the piece of glass as drawn; by default all of the car's.
        public WindscreenMap(CarModel car,CarModel.Part part=null)
        {
            Part=part??car.Glass;
            for(int i=0;i<car.Windows.Length;i++)if(car.Windows[i].Laminated){Pane=i;break;}
            if(Pane<0)return;
            float right=-9,top=-9;
            foreach(var group in Part.Groups)for(int i=0;i<group.Indices.Length;i+=3)
            {
                int a=group.Indices[i];if(Part.Pane[a]!=Pane)continue;
                for(int k=0;k<3;k++){int v=group.Indices[i+k];triangles.Add(v);left=Math.Min(left,Part.U[v]);right=Math.Max(right,Part.U[v]);low=Math.Min(low,Part.V[v]);top=Math.Max(top,Part.V[v]);}
            }
            if(!Found)return;
            wide=right-left;high=top-low;
            for(int i=0;i<cells.Length;i++)cells[i]=new List<int>();
            for(int t=0;t<triangles.Count;t+=3)
            {
                int a=triangles[t],b=triangles[t+1],c=triangles[t+2];
                int x0=Column(Math.Min(Part.U[a],Math.Min(Part.U[b],Part.U[c]))),x1=Column(Math.Max(Part.U[a],Math.Max(Part.U[b],Part.U[c])));
                int y0=Row(Math.Min(Part.V[a],Math.Min(Part.V[b],Part.V[c]))),y1=Row(Math.Max(Part.V[a],Math.Max(Part.V[b],Part.V[c])));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)cells[y*Columns+x].Add(t);
            }
        }
        private int Column(float u)=>Math.Max(0,Math.Min(Columns-1,(int)((u-left)/wide*Columns)));
        private int Row(float v)=>Math.Max(0,Math.Min(Rows-1,(int)((v-low)/high*Rows)));
        // Corners and their shares. Beside the glass, the nearest triangle carries on.
        private bool Best(float u,float v,bool all,out int at,out float x,out float y)
        {
            at=-1;x=y=0;float best=float.MaxValue;var cell=cells[Row(v)*Columns+Column(u)];int n=all?triangles.Count/3:cell.Count;
            for(int i=0;i<n;i++)
            {
                int t=all?3*i:cell[i],a=triangles[t],b=triangles[t+1],c=triangles[t+2];
                float bu=Part.U[b]-Part.U[a],bv=Part.V[b]-Part.V[a],cu=Part.U[c]-Part.U[a],cv=Part.V[c]-Part.V[a],d=bu*cv-bv*cu;
                if(Math.Abs(d)<1e-9f)continue;
                float pu=u-Part.U[a],pv=v-Part.V[a],p=(pu*cv-pv*cu)/d,q=(bu*pv-bv*pu)/d;
                float off=Math.Max(0,Math.Max(Math.Max(-p,-q),p+q-1))*(float)Math.Sqrt(Math.Abs(d));
                if(off<best){best=off;at=t;x=p;y=q;if(off<=0)return true;}
            }
            return false;
        }
        public void At(float u,float v,Vector3[] vertices,Vector3[] normals,out Vector3 place,out Vector3 normal)
        {
            if(!Best(u,v,false,out int t,out float x,out float y))Best(u,v,true,out t,out x,out y);
            int a=triangles[t],b=triangles[t+1],c=triangles[t+2];
            place=vertices[a]+(vertices[b]-vertices[a])*x+(vertices[c]-vertices[a])*y;
            normal=(normals[a]+(normals[b]-normals[a])*Mathf.Clamp01(x)+(normals[c]-normals[a])*Mathf.Clamp01(y)).normalized;
        }
        // How far a mark lies beside the glass, m.
        public float Outside(float u,float v)
        {
            if(Best(u,v,true,out _,out _,out _))return 0;
            float best=float.MaxValue;
            for(int t=0;t<triangles.Count;t+=3)for(int k=0;k<3;k++)
            {
                int a=triangles[t+k],b=triangles[t+(k+1)%3];float du=Part.U[b]-Part.U[a],dv=Part.V[b]-Part.V[a],s=Mathf.Clamp01(((u-Part.U[a])*du+(v-Part.V[a])*dv)/Math.Max(1e-12f,du*du+dv*dv));
                float x=Part.U[a]+du*s-u,y=Part.V[a]+dv*s-v;best=Math.Min(best,x*x+y*y);
            }
            return (float)Math.Sqrt(best);
        }
    }
}
