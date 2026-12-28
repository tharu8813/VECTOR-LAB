using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Street trees as they grow: a stem that gets thinner, limbs that fork off it one after the other round the stem and fork again,
    // and flat sprays of leaves at the ends of the last twigs, with air between them. Four kinds, each in a few shapes and three
    // degrees of detail. Everything is measured for a tree one metre high; the same number always gives the same tree.
    public static class TreeShape
    {
        public enum Kind { Zelkova, Ginkgo, Plane, Cherry }
        public const int Kinds=4,Shapes=3,Levels=3;
        // One tree: wood and leaves apart near by. Far away both are in the leaves, whose picture has a piece of bark as well.
        public sealed class Model{public MapBuilder Wood,Leaves;}
        // Which of the four bunches in the picture of the bushes: 0 in the shade, 1 and 2 in the light, 3 thin and yellowish.
        public static int Tone(float lit,float dice)=>dice<.07f?3:lit<.12f+.3f*(dice-.5f)?0:lit<.52f+.6f*(dice-.5f)?1:2;

        private sealed class Habit
        {
            // Height of the bare stem and thickness at breast height; how many limbs, how steeply they leave the stem, how long they are
            // compared with the height, how much they turn up again, and the size of a spray.
            public float Bare,Thick,Steep,Long,Lift,Spray;public int Limbs,Row;
            // Length of a limb by where it leaves the stem, 0 at the lowest one.
            public Func<float,float> Reach;
            // The stem ends in the crown, forking, or goes on to the top.
            public bool Forks;
        }
        private static readonly Habit[] Habits=
        {
            // A vase: all limbs rise steeply from one place and arch over.
            new Habit{Bare=.31f,Thick=.0175f,Steep=.62f,Long=.60f,Lift=-.20f,Spray=.125f,Limbs=8,Row=0,Reach=t=>1-.22f*t,Forks=true},
            // A narrow cone round one straight stem.
            new Habit{Bare=.31f,Thick=.0150f,Steep=1.02f,Long=.29f,Lift=.24f,Spray=.110f,Limbs=17,Row=1,Reach=t=>(float)Math.Pow(1-t,.72)*.92f+.14f},
            // Tall and broad, with few thick limbs.
            new Habit{Bare=.36f,Thick=.0195f,Steep=.92f,Long=.38f,Lift=.16f,Spray=.135f,Limbs=11,Row=2,Reach=t=>(float)Math.Sin(Math.PI*(.24+.66*t))},
            // Low and wide.
            new Habit{Bare=.27f,Thick=.0205f,Steep=.98f,Long=.56f,Lift=.05f,Spray=.130f,Limbs=8,Row=0,Reach=t=>1-.45f*t,Forks=true},
        };
        private struct Tip{public Vector3 At,Way;public float Size,Dice;}
        private static readonly Model[] made=new Model[Kinds*Shapes*Levels];
        public static Model Of(Kind kind,int shape,int level)
        {
            int key=((int)kind*Shapes+shape)*Levels+level;lock(made)
            {
                if(made[key]==null)Grow(kind,shape);return made[key];
            }
        }
        private static void Grow(Kind kind,int shape)
        {
            var habit=Habits[(int)kind];uint state=unchecked((uint)((int)kind*7919+shape*104729+37)*2654435761u);
            float Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}Next();Next();Next();
            var tips=new List<Tip>();var bones=new List<(Vector3[] Line,float R0,float R1,int Deep)>();
            // A branch in pieces that bend a little each; it hands back the way it went.
            Vector3[] Branch(Vector3 from,Vector3 way,float length,float r0,float r1,int pieces,float wild,float lift,int deep)
            {
                var line=new Vector3[pieces+1];line[0]=from;way=way.normalized;
                for(int i=1;i<=pieces;i++)
                {
                    way=(way+new Vector3(Next()-.5f,(Next()-.5f)*.7f,Next()-.5f)*wild+Vector3.up*(lift/pieces)).normalized;line[i]=line[i-1]+way*(length/pieces);
                }
                bones.Add((line,r0,r1,deep));return line;
            }
            Vector3 On(Vector3[] line,float t,out Vector3 way)
            {float f=t*(line.Length-1);int i=Math.Min(line.Length-2,(int)f);way=(line[i+1]-line[i]).normalized;return line[i]+(line[i+1]-line[i])*(f-i);}
            // A way that leaves another one at an angle, round it by "turn".
            Vector3 Off(Vector3 way,float angle,float turn)
            {
                var x=Vector3.Cross(way,Math.Abs(way.y)<.95f?Vector3.up:Vector3.right).normalized;var z=Vector3.Cross(x,way);
                return way*(float)Math.Cos(angle)+(x*(float)Math.Cos(turn)+z*(float)Math.Sin(turn))*(float)Math.Sin(angle);
            }
            void Spray(Vector3 at,Vector3 way,float size)=>tips.Add(new Tip{At=at,Way=way,Size=size,Dice=Next()});
            // Side twigs on a branch, by turns to the left and right, longest in the middle; the last ones carry leaves.
            void Dress(Vector3[] line,float length,float r,int deep,float from)
            {
                int count=deep==1?5+(int)(length*9):3;float turn=Next()*6.283f;
                for(int i=0;i<count;i++)
                {
                    float t=from+(1-from)*(i+.35f+.4f*Next())/count;var at=On(line,t,out var way);turn+=2.39996f+(Next()-.5f)*.7f;
                    float l=length*(deep==1?.44f:.40f)*(1.12f-.62f*t)*(.72f+.5f*Next());var out_=Off(way,.78f+.32f*Next(),turn);out_.y=out_.y*.72f+.10f;
                    if(deep==1)
                    {
                        float k=r*(1-.72f*t)*.55f;var twig=Branch(at,out_,l,k,k*.35f,3,.34f,habit.Lift*.6f,2);Dress(twig,l,k,2,.30f);
                    }
                    else Spray(at,out_,habit.Spray*(.82f+.42f*Next()));
                }
                var end=On(line,1,out var last);Spray(end-last*(habit.Spray*.18f),last,habit.Spray*(.9f+.35f*Next()));
            }
            float lean=.030f*(Next()-.5f),side=.030f*(Next()-.5f),high=habit.Forks?habit.Bare+.17f:.93f;
            var stem=Branch(Vector3.zero,new Vector3(lean,1,side),high,habit.Thick,habit.Forks?habit.Thick*.62f:habit.Thick*.16f,habit.Forks?5:9,habit.Forks?.05f:.035f,.05f,0);
            float round=Next()*6.283f;
            for(int i=0;i<habit.Limbs;i++)
            {
                float t=(i+.5f*Next())/habit.Limbs,up=habit.Forks?habit.Bare/high+(1-habit.Bare/high)*t:(habit.Bare+(high-habit.Bare)*t)/high;var at=On(stem,Math.Min(.995f,up),out var way);round+=2.39996f+(Next()-.5f)*.5f;
                // Whole trees are never even: some limbs were cut, some had more light.
                float luck=.74f+.46f*Next(),length=habit.Long*habit.Reach(t)*luck,angle=habit.Steep*(habit.Forks?1-.62f*t:1-.42f*t)*(.86f+.28f*Next()),r=habit.Thick*(habit.Forks?.50f:.36f*(1-.6f*t))*(.8f+.3f*luck);
                var limb=Branch(at,Off(way,angle,round),length,r,r*.24f,5,.20f,habit.Lift,1);Dress(limb,length,r,1,habit.Forks?.34f:.22f);
            }
            if(!habit.Forks){var top=On(stem,1,out var up);Spray(top-up*.02f,up,habit.Spray);Spray(top-up*.05f,Off(up,.5f,round),habit.Spray*.9f);}
            // Light falls through a crown: whole bunches are missing here and there, not single leaves.
            float a0=Next()*9,a1=Next()*9,a2=Next()*9;
            float Air(Vector3 p){p=p*(1/habit.Long);return (float)(Math.Sin(p.x*9.1+a0+1.3*Math.Sin(p.y*6.3+a1))+Math.Sin(p.y*10.3+a1+1.1*Math.Sin(p.z*7.7+a2))+Math.Sin(p.z*8.7+a2+1.2*Math.Sin(p.x*5.9+a0)))/3;}
            tips.RemoveAll(p=>Air(p.At)+(p.Dice-.5f)*.5f<-.20f);
            // Exactly one metre high, whatever grew.
            float most=0;foreach(var p in tips)most=Math.Max(most,p.At.y+p.Way.y*p.Size*.8f);float all=1/most;
            var heart=Vector3.zero;foreach(var p in tips)heart+=p.At;heart=heart*(1f/tips.Count);float wide=0;foreach(var p in tips)wide+=(p.At-heart).magnitude;wide/=tips.Count;
            for(int level=0;level<Levels;level++)
            {
                var wood=new MapBuilder();var leaves=new MapBuilder();var bark=level==2?leaves:wood;
                foreach(var b in bones)
                {
                    if(b.Deep>(level==0?2:level==1?1:0))continue;int sides=level==2?5:b.Deep==0?level==0?11:7:b.Deep==1?level==0?6:4:3;
                    Tube(bark,b.Line,b.R0,b.R1,sides,all,b.Deep==0,level==2,level==0?1:b.Deep==0?2:level==1?2:1);
                }
                // Fewer and larger sprays further away, the same ones first, so that the crown keeps its outline.
                int count=level==0?tips.Count:Math.Min(tips.Count,level==1?tips.Count*46/100:tips.Count*15/100);float grow=level==0?1:level==1?1.36f:2.15f;
                var order=new int[tips.Count];for(int i=0;i<order.Length;i++)order[i]=i;var by=new float[tips.Count];for(int i=0;i<by.Length;i++)by[i]=tips[i].Dice;Array.Sort(by,order);
                for(int k=0;k<count;k++)
                {
                    var p=tips[order[k]];float dice=k*.61803f%1;Leaf(leaves,p.At*all,p.Way,p.Size*all*grow*(level==2?.92f:1),habit.Row,heart*all,wide*all,p.Dice*7919%1,dice,level==0);
                }
                made[((int)kind*Shapes+shape)*Levels+level]=new Model{Wood=level==2?null:wood,Leaves=leaves};
            }
        }
        // The picture: rows are kinds from the bottom, columns are two in the light, one for the shade, and a thin one.
        private static void Leaf(MapBuilder b,Vector3 at,Vector3 way,float size,int row,Vector3 heart,float wide,float turn,float dice,bool crossed)
        {
            var off=at-heart;float deep=off.magnitude/wide;
            // Leaves turn their faces to the light: up and outwards, never quite the same.
            var face=(Vector3.up*(.75f+.5f*turn)+off.normalized*.75f+new Vector3(turn*7%1-.5f,0,turn*13%1-.5f)*1.1f).normalized;var out_=(way+off.normalized*.25f-Vector3.up*.12f).normalized;
            var across=Vector3.Cross(face,out_);if(across.sqrMagnitude<.02f)across=Vector3.Cross(Vector3.right,out_);across=across.normalized;face=Vector3.Cross(out_,across).normalized;if(face.y<0){face=face*-1;}
            int column=deep<.62f||off.y<-.42f*wide&&dice<.6f?2:dice<.05f?3:dice<.55f?0:1;
            // Lit mostly by itself, partly as a piece of the whole crown.
            var light=(face*.60f+off.normalized*.55f+Vector3.up*.22f).normalized;
            b.Spray(at-out_*(size*.10f),out_,across,size,column*.25f,row*.25f,.25f,light,face,.16f);
            if(crossed)
            {
                var tilt=(across*.42f+face*.9f).normalized;b.Spray(at,(out_+face*.35f).normalized,tilt,size*.86f,((column==2?2:1-column%2)*.25f),row*.25f,.25f,(light+tilt*.25f).normalized,across,-.12f);
            }
        }
        // Round wood along a line, smooth all round, thicker at the foot of the stem where the roots begin.
        private static void Tube(MapBuilder b,Vector3[] line,float r0,float r1,int sides,float all,bool stem,bool far,int step)
        {
            var points=new List<Vector3>();for(int i=0;i<line.Length;i+=step)points.Add(line[i]);if((line.Length-1)%step!=0)points.Add(line[line.Length-1]);
            var radii=new List<float>();for(int i=0;i<points.Count;i++){float t=i/(float)(points.Count-1);radii.Add(r0+(r1-r0)*(float)Math.Pow(t,.8));}
            if(stem&&!far)
            {
                // The foot: roots spread into the ground.
                var foot=points[0];var up=points[1]-foot;points.Insert(1,foot+up.normalized*.014f);radii.Insert(1,r0*1.22f);points.Insert(2,foot+up.normalized*.052f);radii.Insert(2,r0*1.04f);radii[0]=r0*1.85f;points[0]=foot-up.normalized*.006f;
            }
            else if(stem)points[0]-=Vector3.up*.006f;
            b.Tube(points,radii,sides,all,stem&&!far?.13f:0,far);
        }
    }
}
