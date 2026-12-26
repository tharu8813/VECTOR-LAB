using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Where the paint of a car was rubbed off: what touched it, how hard and which way it slid. It only watches the session.
    // The skin keeps it with its vertices, so it bends and flies off together with the piece.
    public sealed class CarScrapes
    {
        private const float Dt=RefinedSpatialDrivingSession.Dt;
        // Slower than this nothing is rubbed off, m/s; and the work at which two thirds of the paint are gone, J.
        public const float Slowest=.6f,Hardest=900;
        private readonly RefinedSpatialDrivingSession session;
        private readonly Vector3[] impulses,speeds;
        // Since the last look, in the world: work, the way things slid over the car, and out of the car at the spot.
        private readonly float[] work;
        private readonly Vector3[] slides,outward;
        private int ticks;
        public bool Fresh{get;private set;}
        // Counts up when the car is whole again.
        public int Renewed{get;private set;}
        public CarScrapes(RefinedSpatialDrivingSession session)
        {
            this.session=session??throw new ArgumentNullException(nameof(session));int n=session.Rig.Solver.NodeCount;
            impulses=new Vector3[n];speeds=new Vector3[n];work=new float[n];slides=new Vector3[n];outward=new Vector3[n];Clear();
        }
        private Vector3 Touch(int i)=>session.Rig.Solver.NodeStaticImpulse(i)+session.Rig.Solver.NodeConstraintImpulse(i);
        public void Clear()
        {
            ticks=session.Ticks;for(int i=0;i<impulses.Length;i++){impulses[i]=Touch(i);speeds[i]=session.Rig.Solver.Velocity(i);}Taken();Renewed++;
        }
        public void Taken(){Array.Clear(work,0,work.Length);Array.Clear(slides,0,slides.Length);Array.Clear(outward,0,outward.Length);Fresh=false;}
        public void Step()
        {
            if(session.Ticks==ticks)return;if(session.Ticks<ticks){Clear();return;}ticks=session.Ticks;
            var solver=session.Rig.Solver;var model=session.Rig.Model;var road=session.Road;bool ground=road!=null&&road.UseBodyTerrainContact&&session.LastTick.BodyTerrainHits>0;
            for(int i=0;i<impulses.Length;i++)
            {
                var total=Touch(i);var push=total-impulses[i];impulses[i]=total;var before=speeds[i];var now=solver.Velocity(i);speeds[i]=now;
                if(push.sqrMagnitude>0)Rub(i,before,push);
                if(!ground)continue;var at=solver.Position(i);var contact=road.ContactAt(at);
                push=SpatialBodyTerrainContact.Evaluate(at,now,model.Node(i).Mass,model.Node(i).Radius,contact,Dt/4,road.BodyTerrainFriction).Impulse*4;if(push.sqrMagnitude>0)Rub(i,now,push);
            }
        }
        private void Rub(int i,Vector3 speed,Vector3 push)
        {
            float pace=speed.magnitude,done=push.magnitude*pace;if(pace<Slowest||!(done>1)||!(done<1e9f))return;
            var n=push.normalized;work[i]+=done;slides[i]+=(speed-n*Vector3.Dot(speed,n))*done;outward[i]-=n*done;Fresh=true;
        }
        // Marks the vertices that stood out most where something touched. Worn: 0..1 for each; way: direction of the scratches, 0..1 for half a turn
        // from the horizontal line of the surface. True when anything was added.
        private float[] far=new float[0];private Vector3[] outs,ways;private float[] much;
        public bool Mark(CarBodySkin skin,float[] worn,float[] way)
        {
            if(!Fresh)return false;int n=work.Length;if(far.Length!=n){far=new float[n];outs=new Vector3[n];ways=new Vector3[n];much=new float[n];}
            bool any=false;
            for(int i=0;i<n;i++)
            {
                far[i]=float.NegativeInfinity;much[i]=0;if(work[i]<=0)continue;var o=skin.Frame.Back(outward[i]);if(o.sqrMagnitude<1e-6f)continue;
                outs[i]=o.normalized;ways[i]=skin.Frame.Back(slides[i]/work[i]);
                // Straight on it dents more than it scratches.
                float slide=ways[i].magnitude;much[i]=(1-(float)Math.Exp(-work[i]/Hardest))*(.35f+.65f*Math.Min(1,slide/3));any=true;
            }
            if(!any)return false;const int near=4;
            for(int v=0;v<skin.VertexCount;v++)
                for(int k=0;k<near;k++){int id=skin.Ids[v*CarBodySkin.Influences+k];if(much[id]<=0||skin.Weights[v*CarBodySkin.Influences+k]<.06f)continue;far[id]=Math.Max(far[id],Vector3.Dot(skin.Vertices[v],outs[id]));}
            bool changed=false;
            for(int v=0;v<skin.VertexCount;v++)
            {
                // Spread between the nodes as their movement is, so that no patch has a straight edge.
                float share=0,sum=0,reach=0;Vector3 o=Vector3.zero,s=Vector3.zero;
                for(int k=0;k<CarBodySkin.Influences;k++)
                {int id=skin.Ids[v*CarBodySkin.Influences+k];if(much[id]<=0||float.IsInfinity(far[id]))continue;float w=skin.Weights[v*CarBodySkin.Influences+k];sum+=w;share+=w*much[id];reach+=w*far[id];o+=outs[id]*w;s+=ways[id]*w;}
                if(sum<.05f||o.sqrMagnitude<1e-6f)continue;o=o.normalized;reach/=sum;
                float facing=Vector3.Dot(skin.Normals[v],o);if(facing<.25f)continue;float below=reach-Vector3.Dot(skin.Vertices[v],o);
                float most=Math.Min(1,share*2)*Math.Max(0,Math.Min(1,1.25f-below/.055f))*Math.Min(1,(facing-.25f)*2.5f);if(!(most>.01f))continue;
                s/=sum;if(s.sqrMagnitude>.01f&&worn[v]<.5f)
                {
                    var normal=skin.Normals[v];var level=Vector3.Cross(new Vector3(0,1,0),normal);if(level.sqrMagnitude<.01f)level=new Vector3(1,0,0);level=level.normalized;var rise=Vector3.Cross(normal,level);
                    float turn=(float)(Math.Atan2(Vector3.Dot(s,rise),Vector3.Dot(s,level))/Math.PI);
                    // Along the car is the same way forwards and back: kept near the middle of the scale, where it does not jump.
                    turn+=.5f;way[v]=turn-(float)Math.Floor(turn);
                }
                worn[v]=1-(1-worn[v])*(1-most);changed=true;
            }
            return changed;
        }
    }
}
