#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // One world: what used to be maps of their own are places around the city. The menu offers where a drive begins.
    public sealed partial class RefinedSkinPreview
    {
        // Where the drive began; the city itself by default.
        private string worldPlace=nameof(SpatialMap.Seoul);
        private bool InWorld=>spatialMap==SpatialMap.Seoul&&SpatialFlatRoad;
        private bool FromProving=>InWorld&&worldPlace==nameof(SpatialMap.CrashArea);
        private void ChoosePlace(string name){spatialMap=SpatialMap.Seoul;worldPlace=GameMenu.Known(MapNames,name);}
        private bool AtPlace(string name)=>InWorld&&worldPlace==name;

        // ---- where the car stands at first ----

        private RefinedDrivingTrack worldCourse;private Vector3 worldCourseAt;
        private void StandAtStart()
        {
            worldCourse=null;if(!InWorld||!OuterLand.Here||spatialSession==null)return;var s=OuterLand.StartAt(worldPlace);
            if(FromProving&&spatialSession.Rig.ExperimentalDriftMode&&spatialDriftCourse!=RefinedDrivingTrack.DriftCourse.None)
                foreach(var (course,x,z) in SpatialCityScenery.Courses)if(course==spatialDriftCourse){worldCourse=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Free,course);s.X+=x;s.Z+=z;worldCourseAt=new Vector3((float)s.X,0,(float)s.Z);}
            if(s.X==0&&s.Z==0)return;PutCarAt(s.X,s.Z,Math.PI*.5-s.Quarters*Math.PI*.5);
        }
        // Only for initial placement. Never move a live driver out of a genuine collision.
        private readonly int[] spawnBoxes=new int[48];
        private bool SpawnFits(double x,double z,double heading)
        {
            var field=spatialSession.ObstacleField;
            if(field==null)return true;
            int n=field.Select(x,z,5,spawnBoxes);
            double y=SpatialCityHill.Rise(x,z);
            double c=Math.Abs(Math.Cos(heading)),s=Math.Abs(Math.Sin(heading));
            double rx=c*2.55+s*1.05,rz=s*2.55+c*1.05;
            for(int i=0;i<n;i++)
            {
                var box=field.Box(spawnBoxes[i]);
                if(box.Max.y<y+.09 || box.Min.y>y+1.65)continue;
                if(box.Min.x<x+rx && box.Max.x>x-rx && box.Min.z<z+rz && box.Max.z>z-rz)return false;
            }
            return n<spawnBoxes.Length;
        }

        private void PutCarAt(double x,double z,double heading)
        {
            if(!SpawnFits(x,z,heading))
            {
                // Search along the original lane, keeping the selected road and heading.
                for(int d=1;d<=8;d++)
                {
                    double a=x-d*Math.Cos(heading),b=z-d*Math.Sin(heading);
                    if(!SpawnFits(a,b,heading))continue;
                    x=a;z=b;break;
                }
            }
            spatialSession.Put(new Vector3((float)x,(float)SpatialCityHill.Rise(x,z),(float)z),heading,0);driveHeading=spatialSession.Heading;spatialSnapshots?.Invalidate();cameraSnap=true;
        }

        // ---- what belongs to one place only ----

        private bool OnRaceCourse=>CircuitActive||InWorld&&spatialSession!=null&&OuterLand.OnCircuit(spatialSession.Center.x,spatialSession.Center.z);
        private bool wasOnCourse;
        // Once a step: hubs may break off on the proving ground, laps begin again whenever the course is entered.
        private void StepWorld()
        {
            if(!InWorld||spatialSession==null)return;var c=spatialSession.Center;spatialSession.Rig.MayBreak(spatialBreakable||OuterLand.OnProving(c.x,c.z));
            bool on=OnRaceCourse;if(on&&!wasOnCourse)RestartLap();wasOnCourse=on;
        }

        // ---- its map ----

        private Texture2D worldMap;private Task<byte[]> worldPaint;
        private void ReadyWorldMap()
        {
            if(worldMap!=null||!OuterLand.Here)return;if(worldPaint==null){worldPaint=Task.Run(()=>Mips(OuterPicture.Paint(),OuterPicture.Width,OuterPicture.Height));return;}
            if(!worldPaint.IsCompleted)return;if(worldPaint.IsFaulted){Debug.LogError("VECTOR LAB MAP | "+worldPaint.Exception);worldPaint=Task.FromResult(Mips(new byte[OuterPicture.Width*OuterPicture.Height*4],OuterPicture.Width,OuterPicture.Height));return;}
            worldMap=new Texture2D(OuterPicture.Width,OuterPicture.Height,TextureFormat.RGBA32,true){name="World from above",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};worldMap.LoadRawTextureData(worldPaint.Result);worldMap.Apply(false,true);worldPaint=null;
        }
        private void ForgetWorldMap(){if(worldPaint!=null){try{worldPaint.Wait();}catch(AggregateException){}worldPaint=null;}if(worldMap!=null)Destroy(worldMap);worldMap=null;}
        // A part of a picture of the land, already turned.
        private static void LayPicture(Texture2D picture,double x0,double z0,double metre,Vector2 middle,Vector2 centre,float reach,float px)
        {
            float across=(float)(picture.width/metre),high=(float)(picture.height/metre),ax=Mathf.Max(centre.x-reach,(float)x0),bx=Mathf.Min(centre.x+reach,(float)x0+across),az=Mathf.Max(centre.y-reach,(float)z0),bz=Mathf.Min(centre.y+reach,(float)z0+high);if(bx<=ax||bz<=az)return;
            GUI.DrawTextureWithTexCoords(new Rect(middle.x+(ax-centre.x)*px,middle.y-(bz-centre.y)*px,(bx-ax)*px,(bz-az)*px),picture,new Rect((ax-(float)x0)/across,(az-(float)z0)/high,(bx-ax)/across,(bz-az)/high));
        }
        // The roads out there as lines, sharp at every size.
        private void PaintOuterRoads(Func<double,double,Vector2> at,Vector2 centre,float reach,float px)
        {
            if(!OuterLand.Here||px/menuScale<.12f||!OuterLand.Beyond(centre.x-reach,0)&&!OuterLand.Beyond(centre.x+reach,0))return;var ink=new Color(104/255f,113/255f,126/255f);
            foreach(var w in OuterLand.Ways)
            {
                float wide=(float)w.Half*2*px;int step=px/menuScale>.7f?2:5,n=w.Points.Length;for(int i=0;i<n-1;i+=step)
                {
                    var a=w.Points[i];var b=w.Points[Math.Min(n-1,i+step)];if(Math.Abs(a.X-centre.x)>reach+30||Math.Abs(a.Z-centre.y)>reach+30||!OuterLand.Beyond(a.X,a.Z))continue;
                    // As far as the road goes straight on.
                    while(i+2*step<n-1){var c=w.Points[i+2*step];if(a.Dx*c.Dx+a.Dz*c.Dz<.99999||Math.Abs(c.X-centre.x)>reach+30||Math.Abs(c.Z-centre.y)>reach+30)break;i+=step;b=c;}
                    Stroke(at(a.X,a.Z),at(b.X,b.Z),wide,ink);
                }
            }
        }
    }
}
#endif
