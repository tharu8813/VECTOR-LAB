#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The racing circuit in the game: its drawing and lights, the clock and the small map of the course.
    public sealed partial class RefinedSkinPreview
    {
        private bool CircuitActive=>spatialMap==SpatialMap.Circuit&&SpatialFlatRoad;
        private readonly LapTimer lapTimer=new LapTimer();
        private string lapCar;
        private Texture2D circuitMap;

        // ---- Drawing ----

        private IEnumerator<Loading> CreateCircuit(Func<string,SpatialDrivingRoadPreset.SurfaceMesh,Material,Transform,Renderer> piece,bool staged)
        {
            roadObject=new GameObject("Circuit (visual only)");roadObject.transform.SetParent(transform,false);
            spatialLowGripMaterial=MapMaterial("Grass","Circuit grass",new Color(.21f,.31f,.13f));
            Material Plain(string surface,string name,Color color,Color? tint=null){var m=surface!=null?MapMaterial(surface,name,color,tint):MakeMaterial(name,color);mapMaterials.Add(m);return m;}
            Material Painted(string name,Color color)=>Plain("Paint",name,color,color);
            Material Clad(string name,Color color)=>Plain("Cladding",name,color,new Color(color.r*1.2f,color.g*1.2f,color.b*1.2f));
            var look=new Dictionary<CircuitScenery.Part,Material>
            {
                {CircuitScenery.Part.Grass,spatialLowGripMaterial},{CircuitScenery.Part.Verge,spatialLowGripMaterial},{CircuitScenery.Part.Road,roadMaterial},
                {CircuitScenery.Part.Gravel,Plain("Sand","Circuit gravel",new Color(.55f,.50f,.42f),new Color(.66f,.74f,.84f))},
                {CircuitScenery.Part.White,Painted("Circuit white",new Color(.80f,.81f,.80f))},{CircuitScenery.Part.Red,Painted("Circuit red",new Color(.62f,.05f,.04f))},
                {CircuitScenery.Part.Yellow,Painted("Circuit yellow",new Color(.80f,.58f,.10f))},{CircuitScenery.Part.Black,Painted("Circuit black",new Color(.03f,.03f,.035f))},
                {CircuitScenery.Part.Blue,Painted("Circuit blue",new Color(.05f,.16f,.42f))},{CircuitScenery.Part.Concrete,Plain("Concrete","Circuit concrete",new Color(.52f,.51f,.48f),Color.white)},
                {CircuitScenery.Part.Tyre,Plain(null,"Circuit tyres",new Color(.045f,.045f,.05f))},{CircuitScenery.Part.Cladding,Clad("Circuit cladding",new Color(.66f,.67f,.68f))},
                {CircuitScenery.Part.Roof,Clad("Circuit roof",new Color(.26f,.29f,.33f))},{CircuitScenery.Part.Glass,Plain(null,"Circuit glass",new Color(.09f,.16f,.21f))},
                {CircuitScenery.Part.Steel,Plain(null,"Circuit steel",new Color(.40f,.42f,.45f))},{CircuitScenery.Part.Trunk,Plain("Bark","Circuit trunks",new Color(.36f,.26f,.18f))},
                {CircuitScenery.Part.Leaves,Plain("LeafClump","Circuit leaves",new Color(.17f,.34f,.14f))},
            };
            var lamp=MakeMaterial("Circuit lamps",new Color(.1f,1,.3f),true);mapMaterials.Add(lamp);look.Add(CircuitScenery.Part.Lamp,lamp);windowMaterial=look[CircuitScenery.Part.Glass];
            List<CircuitScenery.Piece> meshes=null;int done=0;
            var making=Beside(staged,()=>meshes=new List<CircuitScenery.Piece>(CircuitScenery.CreateMeshes()));while(!making.IsCompleted)yield return new Loading("Scenery",.4f,true);making.GetAwaiter().GetResult();
            foreach(var p in meshes)
            {yield return new Loading("Scenery",.6f+.3f*done++/meshes.Count);var drawn=piece("Circuit "+p.Part,p.Mesh,look[p.Part],null);if(p.Flat)drawn.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
            mapLights.Clear();mapLightFull.Clear();if(DaytimeRenderer==null)yield break;
            // Under the roofs on both sides of the main straight.
            foreach(float z in new[]{-90f,0,90})
            {
                mapLights.Add(DaytimeRenderer.CreateFloodLight(roadObject.transform,new Vector3(-15.8f,10.3f,z),new Vector3(1.4f,-1,0).normalized,true));
                mapLights.Add(DaytimeRenderer.CreateFloodLight(roadObject.transform,new Vector3(27.2f,7.9f,z),new Vector3(-1.4f,-1,0).normalized,true));
            }
            ShowMapLights();
        }
        // The fine ground of a meadow tile near the camera, a coarse one far away.
        private static void NearAndFar(Transform under,Renderer near,Renderer far)
        {
            var tile=new GameObject("Grass tile");tile.transform.SetParent(under,false);tile.transform.localPosition=near.bounds.center-under.position;
            near.transform.SetParent(tile.transform,true);far.transform.SetParent(tile.transform,true);
            var group=tile.AddComponent<LODGroup>();group.SetLODs(new[]{new LOD(.32f,new[]{near}),new LOD(.0001f,new[]{far})});group.RecalculateBounds();
        }

        // ---- The clock ----

        private string LapKey=>"VectorLab.Circuit.Best."+carName;
        private void RestartLap()
        {
            if(lapCar!=carName){lapCar=carName;lapTimer.Forget();if(menu!=null&&!menuCheck)lapTimer.Decode(PlayerPrefs.GetString(LapKey,""));}
            lapTimer.Restart();
        }
        private void StepLap()
        {
            if(!OnRaceCourse||spatialSession==null)return;int laps=lapTimer.Laps;var c=spatialSession.Center;double cx=c.x,cz=c.z;if(InWorld)OuterLand.ToCircuit(cx,cz,out cx,out cz);lapTimer.Sample(Dt,cx,cz);
            if(lapTimer.Laps!=laps&&lapTimer.Record&&menu!=null&&!menuCheck&&!scriptedDrive){PlayerPrefs.SetString(LapKey,lapTimer.Encode());PlayerPrefs.Save();}
        }
        private void DrawLap(float middle,float y)
        {
            if(!OnRaceCourse||OnFoot)return;const float width=360;UiBox(middle-width*.5f,y,width,74,UiPanel,10);
            bool ended=lapTimer.ShowsLap,wrong=lapTimer.WrongWay,record=ended&&lapTimer.Record;
            string big=wrong?PlayerText("Lap.Wrong"):ended?LapTimer.Text(lapTimer.LastLap)+(lapTimer.LastValid?"":"   "+PlayerText("Lap.Void")):lapTimer.Running?LapTimer.Text(lapTimer.Current):PlayerText("Lap.Wait");
            var align=menuCard.alignment;menuCard.alignment=TextAnchor.MiddleCenter;
            UiLabel(Scaled(middle-width*.5f,y+8,width,32),big,menuCard,wrong||ended&&!lapTimer.LastValid?UiCaution:record?UiMark:UiText);
            menuCard.alignment=align;
            string best=lapTimer.Best>0?string.Format(PlayerText("Lap.Best"),LapTimer.Text(lapTimer.Best)):PlayerText("Lap.None"),low;var color=UiMuted;
            if(record){low=PlayerText("Lap.Record");color=UiMark;}
            else if(lapTimer.Running&&!lapTimer.Valid&&!ended){low=PlayerText("Lap.Left")+"   ·   "+best;color=UiCaution;}
            else if(lapTimer.ShowsDelta){low=(lapTimer.Delta<0?"−":"+")+Math.Abs(lapTimer.Delta).ToString("0.000",System.Globalization.CultureInfo.InvariantCulture)+"   ·   "+best;color=lapTimer.Delta<0?UiMark:UiCaution;}
            else low=best+(lapTimer.Laps>0&&!ended?"   ·   "+string.Format(PlayerText("Lap.Last"),LapTimer.Text(lapTimer.LastLap)):"");
            UiLabel(Scaled(middle-width*.5f,y+43,width,22),low,stateStyle,color);
        }

        // ---- The small map ----

        // North is up; the whole course fits.
        private static readonly Vector2 circuitMiddle=new Vector2(20,0);private const float CircuitMetre=.108f;
        private bool DrawCircuitMap(float h)
        {
            if(!CircuitActive)return false;const float x=28;float y=h-28-MapTall;if(circuitMap==null)circuitMap=PaintCircuit();
            GUI.DrawTexture(Scaled(x,y,MapWide,MapTall),circuitMap,ScaleMode.StretchToFill,true,0,new Color(1,1,1,uiAlpha),0,12*menuScale);UiOutline(x,y,MapWide,MapTall,MapRim,12,1.5f);
            var me=DrawnPlace;float u=x+MapWide*.5f+((float)me.X-circuitMiddle.x)*CircuitMetre,v=y+MapTall*.5f-((float)me.Z-circuitMiddle.y)*CircuitMetre;
            u=Mathf.Clamp(u,x+7,x+MapWide-7);v=Mathf.Clamp(v,y+7,y+MapTall-7);UiBox(u-6,v-6,12,12,new Color(.03f,.04f,.05f,.9f),6);UiBox(u-4.5f,v-4.5f,9,9,UiMark,4.5f);return true;
        }
        private static Texture2D PaintCircuit()
        {
            const int fine=2;int w=(int)MapWide*fine,h=(int)MapTall*fine;var t=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Circuit from above",wrapMode=TextureWrapMode.Clamp};var pixels=new Color[w*h];float metre=1/(CircuitMetre*fine);
            for(int j=0;j<h;j++)for(int i=0;i<w;i++)
            {
                double x=circuitMiddle.x+(i+.5-w*.5)*metre,z=circuitMiddle.y+(j+.5-h*.5)*metre;var color=new Color(.05f,.065f,.08f,.86f);
                if(Circuit.Nearest(x,z,out var at))
                {
                    float off=(float)Math.Abs(at.Side);color=Color.Lerp(color,new Color(.86f,.88f,.90f,1),Mathf.Clamp01((15-off)/metre+.5f));
                    double line=Math.Abs(at.Along-Circuit.LineAt);if(line<9&&off<34)color=new Color(.95f,.25f,.2f,1);
                }
                pixels[j*w+i]=color;
            }
            t.SetPixels(pixels);t.Apply(false,true);return t;
        }
        private void ReleaseCircuitMap(){if(circuitMap!=null)Destroy(circuitMap);circuitMap=null;}
        // Steering and pedals along the course, for pictures and measurements.
        private void FollowCircuit(float fastest)
        {
            if(!Circuit.Nearest(DrivingCenter.x,DrivingCenter.z,out var at)){scriptedThrottle=0;scriptedBrake=1;return;}
            float v=Mathf.Max(0,DrivingForwardSpeed);Circuit.At(at.Along+6+v*.55,0,out double x,out double z,out _,out _);
            float error=Mathf.DeltaAngle(Mathf.Atan2(DrivingHeading.x,DrivingHeading.z)*Mathf.Rad2Deg,Mathf.Atan2((float)x-DrivingCenter.x,(float)z-DrivingCenter.z)*Mathf.Rad2Deg)*Mathf.Deg2Rad;scriptedSteer=Mathf.Clamp(4*error,-1,1);
            double want=fastest;foreach(var p in Circuit.Pieces)
            {if(p.Bend==0)continue;double to=p.From-at.Along;if(to<-p.Length)to+=Circuit.Length;if(to>400)continue;want=Math.Min(want,Math.Sqrt(5/Math.Abs(p.Bend)+8*Math.Max(0,to-5)));}
            scriptedThrottle=Mathf.Clamp01((float)(want-v)*.8f);scriptedBrake=Mathf.Clamp01((float)(v-want-.5)*.35f);
        }
        // For pictures: -vector-render-circuit <metres along the course> [x y z, looking at x y z]
        private void CircuitFromCommandLine(string[] args)
        {
            int at=Array.IndexOf(args,"-vector-render-circuit");if(at<0)return;
            float Number(int i)=>float.Parse(args[at+i],System.Globalization.CultureInfo.InvariantCulture);
            bool said(int i)=>at+i<args.Length&&float.TryParse(args[at+i],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out _);
            spatialMap=SpatialMap.Circuit;ResetPreview();PausePreview();float to=said(1)?Number(1):0;
            for(int i=0;i<120*300&&Circuit.Nearest(DrivingCenter.x,DrivingCenter.z,out var spot)&&(i<120||spot.Along<to||spot.Along>Circuit.Length-60);i++)
            {FollowCircuit(40);StepDrivingForSmoke(scriptedThrottle>.05f,false,scriptedBrake>.3f,scriptedSteer,null,null);if(to<=0&&i>240)break;}
            scriptedThrottle=scriptedSteer=scriptedBrake=0;cameraSnap=true;RunPreview();
            if(said(7)){cityEye=new Vector3(Number(2),Number(3),Number(4));cityAim=new Vector3(Number(5),Number(6),Number(7));cityFixed=true;showDrivingHud=false;}
        }
    }
}
#endif
