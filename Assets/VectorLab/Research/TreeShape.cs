using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Broad-leaved trees of the town: a trunk that forks into limbs, and a bunch of leaves around the end of each.
    public static class TreeShape
    {
        // Which of the four bunches in the picture: 0 in the shade, 1 and 2 in the light, 3 thin and yellowish.
        public static int Tone(float lit,float dice)=>dice<.07f?3:lit<.12f+.3f*(dice-.5f)?0:lit<.52f+.6f*(dice-.5f)?1:2;
        public static void Draw(MapBuilder bark,MapBuilder leaves,Vector3 foot,float h,float half,Func<float> next)
        {
            // Two kinds: spread wide from a low fork, or tall around one stem.
            bool tall=next()<.35f,small=h<5.2f;float lean=(next()-.5f)*.05f*h,side=(next()-.5f)*.05f*h,turn=next()*6.283f;
            var fork=foot+new Vector3(lean*.5f,h*(tall?.34f:.30f),side*.5f);var heart=foot+new Vector3(lean,h*.66f,side);
            bark.Rod(foot-Vector3.up*.3f,foot+Vector3.up*.25f,half*1.35f,half*.92f,8,false);bark.Rod(foot+Vector3.up*.25f,fork,half*.92f,half*.70f,7,false);
            int limbs=small?5:7;float bunch=h*(small?.155f:.135f);
            if(tall)
            {
                var top=foot+new Vector3(lean,h*.90f,side);bark.Rod(fork,top,half*.8f,half*.16f,6,false);int rings=small?6:9;
                for(int i=0;i<rings;i++)
                {
                    float t=(i+.4f)/rings,a=turn+i*2.39996f,r=h*(.205f-.13f*t)*(.75f+.5f*next());var at=fork+(top-fork)*(.06f+.94f*t)+new Vector3((float)Math.Cos(a)*r,h*.02f,(float)Math.Sin(a)*r);
                    bark.Rod(fork+(top-fork)*(t*.86f),at,half*.26f,half*.08f,4,false);
                    float k=(1.12f-.42f*t)*(.85f+.3f*next());leaves.Crown(at,bunch*k*1.08f,bunch*k*1.1f,small?20:30,bunch*.80f*k,next,heart);
                }
                leaves.Crown(top,bunch*.6f,bunch*.95f,18,bunch*.62f,next,heart);return;
            }
            for(int i=0;i<limbs;i++)
            {
                // One limb goes on upwards, the others out and up at different heights.
                float a=turn+i*2.39996f+.5f*(next()-.5f),r=i==0?h*.05f:h*(.13f+.13f*next()),up=i==0?.84f:.52f+.27f*next();
                var at=foot+new Vector3(lean+(float)Math.Cos(a)*r,h*up,side+(float)Math.Sin(a)*r);var knee=fork+(at-fork)*.5f+new Vector3((float)Math.Cos(a)*r*.10f,-h*.015f,(float)Math.Sin(a)*r*.10f);
                var bend=(knee-fork).normalized*(half*.07f);bark.Rod(fork,knee+bend,half*.52f,half*.33f,6,false);bark.Rod(knee-(at-knee).normalized*(half*.12f),at,half*.34f,half*.10f,4,false);
                float k=.85f+.4f*next();leaves.Crown(at,bunch*k*1.2f,bunch*k*.92f,small?26:38,bunch*.76f*k,next,heart);
                // Smaller bunches beside it break up the round shape.
                for(int q=0;q<2;q++){
                float b=a+1.1f+q*2.6f+next();var beside=at+new Vector3((float)Math.Cos(b),.35f*(next()-.6f),(float)Math.Sin(b))*(bunch*(1.05f+.25f*q));leaves.Crown(beside,bunch*.62f,bunch*.50f,small?10:14,bunch*.60f,next,heart);}
            }
        }
    }
}
