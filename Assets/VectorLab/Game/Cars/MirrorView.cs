using System;
using UnityEngine;

namespace VectorLab.Research
{
    // What an eye sees in a flat mirror, as the picture of a camera at the
    // eye's place behind the glass, looking out through its frame.
    public struct MirrorView
    {
        // Place of that camera, the way it looks, and the sides of its picture.
        public Vector3 Eye,Forward,Right,Up;
        // Edges of the picture on the near plane, which is the glass itself.
        public float Left,Rightmost,Bottom,Top,Near;

        // Half the way between the eye and what it is meant to see.
        public static Vector3 Facing(Vector3 centre,Vector3 eye,Vector3 way)=>((eye-centre).normalized+way.normalized).normalized;
        // Along the glass to the right and up of someone looking out of the mirror.
        public static void Axes(Vector3 normal,out Vector3 right,out Vector3 up)
        {right=Vector3.Cross(new Vector3(0,1,0),normal).normalized;up=Vector3.Cross(normal,right);}
        // Wide above 1 is the bulge of an outer mirror: more in the same glass.
        public static bool Through(Vector3 eye,Vector3 centre,Vector3 normal,float halfWidth,float halfHeight,float wide,out MirrorView view)
        {
            view=default;float before=Vector3.Dot(eye-centre,normal);
            if(before<.05f)return false;
            view.Forward=normal;Axes(normal,out view.Right,out view.Up);
            view.Eye=eye-normal*(2*before);view.Near=before;
            var to=centre-view.Eye;float x=Vector3.Dot(to,view.Right),y=Vector3.Dot(to,view.Up);
            view.Left=x-halfWidth*wide;view.Rightmost=x+halfWidth*wide;view.Bottom=y-halfHeight*wide;view.Top=y+halfHeight*wide;
            return true;
        }
        // The bulge of a mirror with that radius shows so many times more than a flat one of
        // the same size, across and up. Looked at from the side it shrinks the picture more across.
        public static void Bulge(Vector3 eye,Vector3 centre,Vector3 normal,float radius,out float across,out float upward)
        {
            across=upward=1;if(!(radius>0))return;
            var to=eye-centre;float far=to.magnitude,slant=Math.Max(.2f,Vector3.Dot(to,normal)/Math.Max(far,1e-6f));
            across=1+2*far/(radius*slant);upward=1+2*far*slant/radius;
        }
        // The way back that the middle of a mirror shows. Outer ones look down a little, the far one more, and, by so many degrees, more outward.
        public static Vector3 OuterWay(bool left,float outward=0){float x=(float)Math.Tan(.07+outward*Math.PI/180);return new Vector3(left?-x:x,left?-.075f:-.095f,-1);}
        public static readonly Vector3 InnerWay=new Vector3(.008f,-.008f,-1);
        // Radius of the bulge of the outer mirrors, m. UN R46 allows no less than 1.2; that of the real car is not known.
        public const float OuterRadius=1.4f;
        // The mirror under the roof is flat: middle and half size, m.
        public static readonly Vector3 Inner=new Vector3(0,1.165f,.40f);
        public const float InnerWidth=.125f,InnerHeight=.031f;
        // Where something is seen in the picture, 0..1 from the lower left.
        public bool See(Vector3 point,out float u,out float v)
        {
            var d=point-Eye;float deep=Vector3.Dot(d,Forward);u=v=0;
            if(deep<Near)return false;
            float s=Near/deep;
            u=(Vector3.Dot(d,Right)*s-Left)/(Rightmost-Left);v=(Vector3.Dot(d,Up)*s-Bottom)/(Top-Bottom);
            return true;
        }
    }

    // The flat faces of a car that show a picture: both outer mirrors and the
    // two screens of the dashboard, found by what they are made of.
    public sealed class CarFace
    {
        // Three vertices of the part for every triangle.
        public int[] Indices;
        public Vector3 Centre,Normal;
        public float HalfWidth,HalfHeight;
        public Vector3 Right,Up;
        // Seen from the front, not out of it.
        public readonly bool Screen;
        private CarFace(bool screen)=>Screen=screen;

        public static CarFace Mirror(CarModel.Part part,bool left)=>
            Find(part,"Mirror glass",false,(p,n)=>(p.x<0)==left)??Find(part,"Chrome",false,(p,n)=>(p.x<0)==left&&Math.Abs(p.x)>.76f&&p.y>.90f&&p.z>.62f&&p.z<.70f&&n.z<-.8f);
        public static CarFace Display(CarModel.Part part,bool driver)=>
            Find(part,"Screen",true,(p,n)=>(p.x<-.17f)==driver&&n.z<-.6f);
        private static CarFace Find(CarModel.Part part,string group,bool screen,Func<Vector3,Vector3,bool> belongs)
        {
            var found=new System.Collections.Generic.List<int>();
            foreach(var g in part.Groups)if(g.Name==group)
                for(int i=0;i<g.Indices.Length;i+=3)
                {
                    bool all=true;for(int k=0;k<3&&all;k++){int at=g.Indices[i+k];all=belongs(part.Vertices[at],part.Normals[at]);}
                    if(all)for(int k=0;k<3;k++)found.Add(g.Indices[i+k]);
                }
            if(found.Count==0)return null;
            var face=new CarFace(screen){Indices=found.ToArray()};face.Fit(part.Vertices,true);return face;
        }
        // Four corners: lower left, lower right, upper left, upper right of its picture.
        public static CarFace Plate(Vector3[] corners)
        {var face=new CarFace(false){Indices=new[]{0,1,2,2,1,3}};face.Fit(corners,true);return face;}
        // Follows the bent body. The size stays as it was made.
        public void Fit(Vector3[] vertices,bool measure=false)
        {
            var normal=Vector3.zero;var centre=Vector3.zero;float area=0;
            for(int i=0;i<Indices.Length;i+=3)
            {
                Vector3 a=vertices[Indices[i]],b=vertices[Indices[i+1]],c=vertices[Indices[i+2]];
                var n=Vector3.Cross(b-a,c-a);float s=n.magnitude;normal+=n;centre+=(a+b+c)*(s/3);area+=s;
            }
            if(area<1e-9f||normal.magnitude<1e-9f)return;
            Normal=normal.normalized;Centre=centre*(1/area);
            if(Normal.z>0)Normal=-Normal;
            MirrorView.Axes(Screen?-Normal:Normal,out Right,out Up);
            if(!measure)return;
            float left=9,right=-9,low=9,high=-9;
            foreach(int i in Indices)
            {
                var d=vertices[i]-Centre;float x=Vector3.Dot(d,Right),y=Vector3.Dot(d,Up);
                left=Math.Min(left,x);right=Math.Max(right,x);low=Math.Min(low,y);high=Math.Max(high,y);
            }
            HalfWidth=Math.Max(right,-left);HalfHeight=Math.Max(high,-low);
        }
        public void Mark(Vector3 p,out float u,out float v)
        {var d=p-Centre;u=.5f+.5f*Vector3.Dot(d,Right)/HalfWidth;v=.5f+.5f*Vector3.Dot(d,Up)/HalfHeight;}
    }
}
