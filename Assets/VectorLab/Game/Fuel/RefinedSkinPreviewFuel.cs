#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Petrol: what the engine burns, and filling up on foot at the station of the town.
    public sealed partial class RefinedSkinPreview
    {
        private const float PumpReach=1.35f,FlapReach=1.15f,HoseLength=4.3f;
        private readonly FuelTank fuel=new FuelTank();
        private readonly FuelVisit fuelVisit=new FuelVisit();
        private bool fuelToldLow,fuelToldEmpty,fuelTrigger;
        private int fuelPump=-1,fuelHosePump;
        private float fuelHoseSide;
        private bool fuelAtFlap;
        // The flap in the left rear wing, in the frame of the car as it was made.
        private Vector3 flapPlace;
        private bool flapReady;
        private float flapOpen,fuelShown;
        private readonly System.Collections.Generic.List<Mesh> fuelMeshes=new System.Collections.Generic.List<Mesh>();
        private GameObject fuelRoot,fuelLid,fuelNozzle;
        // Seconds left to walk to where the feet belong; how far the nozzle is on its way into the neck, 0 to 1; it rests in the neck.
        private float fuelStand,fuelIn,fuelWaits,fuelFlapHand,fuelLean,fuelSettle;
        private bool fuelRests,fuelPosed,fuelLeft,fuelBends;
        private NozzleHold.Pose fuelLast;
        private LineRenderer fuelHose;
        private readonly Vector3[] hosePoints=new Vector3[40];
        private AudioSource fuelVoice;
        private Vector3 snatchFrom;
        private bool fuelHoldsCar;
        private float fuelReceipt=-99;

        // With every tick of the drive.
        private void StepFuel()
        {
            float dt=RefinedSpatialDrivingSession.Dt;
            if(controls.EngineOn)fuel.Burn(2*Math.Max(0,powertrain.WheelTorque*Math.Sign(DrivingForwardSpeed))*Math.Abs(DrivingForwardSpeed)/.33/880,powertrain.EngineRpm,dt);
            if(fuel.Empty&&controls.EngineOn){controls.SwitchOff();if(!fuelToldEmpty){fuelToldEmpty=true;Toast(UiIcon.Fuel,PlayerText("FuelEmpty"));}}
            if(!fuelToldLow&&fuel.Litres<FuelTank.Low&&controls.EngineOn){fuelToldLow=true;Toast(UiIcon.Fuel,PlayerText(CityActive?"FuelLowTown":"FuelLow"));}
            if(fuel.Litres>FuelTank.Low+1)fuelToldLow=fuelToldEmpty=false;
            fuelVisit.Step(fuelTrigger&&OnFoot&&fuelAtFlap,controls.EngineOn,fuel,dt);
            if(fuelVisit.Clicked){FootNoise(FootSound.Kind.Click,.5f);Toast(UiIcon.Fuel,PlayerText(fuel.Litres>=FuelTank.Capacity-.01?"FuelFull":"FuelPaidOut"));}
            if(fuelVisit.Nozzle==FuelVisit.Place.Car)
            {
                var at=FlapNow(out _);if(!fuelHoldsCar){fuelHoldsCar=true;snatchFrom=at;}
                if((at-snatchFrom).magnitude>.6f)
                {
                    bool wasPaid=fuelVisit.Paid;
                    fuelVisit.Snatch();FootNoise(FootSound.Kind.Fall,.6f);Toast(UiIcon.Warning,PlayerText("FuelSnatched"));
                    if(!wasPaid&&fuelVisit.LastWon>0)
                    {
                        int due=Math.Min(wallet.Account,fuelVisit.LastWon);
                        if(due>0){phonePaidAt=Say("주유소","Fuel station");wallet.Pay(due);spent+=due;SaveCareer();FootNoise(FootSound.Kind.Paid,.28f);}
                    }
                }
            }
            else fuelHoldsCar=false;
        }
        private void ResetFuel(){fuel.Set(FuelTank.Start);fuelVisit.Reset();flapOpen=fuelStand=fuelIn=fuelWaits=fuelFlapHand=fuelLean=fuelSettle=0;fuelRests=fuelPosed=false;fuelToldLow=fuelToldEmpty=fuelTrigger=false;fuelReceipt=-99;fuelHoseSide=0;}
        private GameObject fuelGap,fuelLining;
        // Pieces that lie on the bodywork, by the triangle under each of their corners: they bend with it.
        private readonly List<(Mesh Mesh,(int A,int B,int C,float J,float K)[] On,float Above,float Along)> flapSkins=new List<(Mesh,(int,int,int,float,float)[],float,float)>();
        private long flapBends;
        private void BendFlap()
        {
            if(carView.Bends==flapBends)return;flapBends=carView.Bends;var v=carView.ShellVertices;var n=carView.ShellNormals;
            foreach(var skin in flapSkins)
            {
                var place=new Vector3[skin.On.Length];var way=new Vector3[place.Length];
                for(int i=0;i<place.Length;i++)
                {
                    var (a,b,c,j,k)=skin.On[i];way[i]=(n[a]*(1-j-k)+n[b]*j+n[c]*k).normalized;
                    place[i]=v[a]*(1-j-k)+v[b]*j+v[c]*k-flapPlace+new Vector3(0,0,skin.Along)+way[i]*skin.Above;
                }
                skin.Mesh.vertices=place;skin.Mesh.normals=way;skin.Mesh.RecalculateBounds();
            }
        }
        // A round piece of the bodywork at the flap, bent as the wing is there and so far outside it. Seen from the flap, its middle moved along the car.
        private Mesh FlapSkin(string name,float inner,float outer,float above,float along)
        {
            const int around=48;int rings=inner>0?1:7;var body=carView.Shell;Vector3 Way(Vector3 a,Vector3 b,Vector3 c)=>Vector3.Cross(b-a,c-a);
            var near=new List<(int A,int B,int C)>();
            foreach(var g in body.Groups)
            {
                if(g.Role!=CarModel.Role.Paint&&g.Name!="Body trim")continue;
                for(int t=0;t<g.Indices.Length;t+=3)
                {
                    int a=g.Indices[t],b=g.Indices[t+1],c=g.Indices[t+2];Vector3 lo=Vector3.Min(body.Vertices[a],Vector3.Min(body.Vertices[b],body.Vertices[c]))-flapPlace,hi=Vector3.Max(body.Vertices[a],Vector3.Max(body.Vertices[b],body.Vertices[c]))-flapPlace;
                    if(lo.y<outer&&hi.y>-outer&&lo.z<outer&&hi.z>-outer&&lo.x<.12f&&Way(body.Vertices[a],body.Vertices[b],body.Vertices[c]).x<0)near.Add((a,b,c));
                }
            }
            var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var list=new List<int>();var on=new List<(int,int,int,float,float)>();float last=0;
            void Point(float r,float angle)
            {
                float y=r*Mathf.Sin(angle),z=r*Mathf.Cos(angle);float best=float.MaxValue;var way=Vector3.left;var at=Vector2.zero;var under=on.Count>0?on[on.Count-1]:default;
                foreach(var (a,b,c) in near)
                {
                    Vector3 p=body.Vertices[a]-flapPlace,q=body.Vertices[b]-flapPlace,s=body.Vertices[c]-flapPlace;float all=(q.y-p.y)*(s.z-p.z)-(q.z-p.z)*(s.y-p.y);if(Mathf.Abs(all)<1e-12f)continue;
                    float j=((y-p.y)*(s.z-p.z)-(z-p.z)*(s.y-p.y))/all,k=((q.y-p.y)*(z-p.z)-(q.z-p.z)*(y-p.y))/all;if(j<-1e-4f||k<-1e-4f||j+k>1.0001f)continue;
                    float x=p.x+(q.x-p.x)*j+(s.x-p.x)*k;if(x>=best)continue;best=x;under=(a,b,c,j,k);way=(body.Normals[a]*(1-j-k)+body.Normals[b]*j+body.Normals[c]*k).normalized;
                    if(body.U!=null)at=new Vector2(body.U[a]*(1-j-k)+body.U[b]*j+body.U[c]*k,body.V[a]*(1-j-k)+body.V[b]*j+body.V[c]*k);
                }
                if(best==float.MaxValue)best=last;last=best;v.Add(new Vector3(best,y,z+along)+way*above);n.Add(way);uv.Add(at);on.Add(under);
            }
            for(int r=0;r<=rings;r++)for(int i=0;i<=around;i++)Point(inner+(outer-inner)*r/rings,i*2*Mathf.PI/around);
            for(int r=0;r<rings;r++)for(int i=0;i<around;i++)
            {
                int a=r*(around+1)+i,b=a+around+1;
                foreach(var (x,y,z) in new[]{(a,b,b+1),(a,b+1,a+1)}){bool turned=Way(v[x],v[y],v[z]).x>0;list.Add(x);list.Add(turned?z:y);list.Add(turned?y:z);}
            }
            var mesh=new Mesh{name=name,vertices=v.ToArray(),normals=n.ToArray(),uv=uv.ToArray(),triangles=list.ToArray()};mesh.RecalculateBounds();
            if(near.Count>0){flapSkins.Add((mesh,on.ToArray(),above,along));flapBends=-1;}return mesh;
        }
        // Middle of the flap on the map, and the way out of the car there.
        private Vector3 FlapNow(out Vector3 outward)
        {
            if(!flapReady)
            {
                flapReady=true;flapPlace=carView.Filler?.Middle??carView.Model.Flap;
            }
            carView.Cabin(out var origin,out var turn);outward=turn*FlapOut;return origin+turn*(flapPlace+carView.FillerMoved);
        }
        private Vector3 FlapOut=>carView.Filler?.Out??Vector3.left;
        // The nozzle with its spout so deep in the neck, on the map.
        private NozzleHold.Pose NozzleIn(float deep)
        {
            var at=FlapNow(out var outward);carView.Cabin(out _,out var turn);var f=carView.Filler;
            return f==null?NozzleHold.In(at,(outward*-1+Vector3.down*.5f).normalized,deep):NozzleHold.In(at+turn*(f.Mouth-f.Middle),turn*f.Way,deep);
        }
        // Where the feet belong to reach the filler with the right hand, and the way to look.
        private TrafficVector FuelSpot(out TrafficVector look)
        {
            var handle=NozzleIn(NozzleHold.Depth).Handle;FlapNow(out var o);var flat=new Vector3(o.x,0,o.z).normalized;var right=Vector3.Cross(Vector3.up,flat*-1);
            var p=handle+flat*NozzleHold.Stand(footView.Who,FuelHandle(handle))-right*NozzleHold.Aside;look=new TrafficVector(-flat.x,-flat.z);return new TrafficVector(p.x,p.z);
        }
        private double FuelHandle(Vector3 handle)=>handle.y-FootGround(foot.Position.X,foot.Position.Z);
        // Goes there by itself, unless the player walks.
        private void StandAtFlap()
        {
            fuelPosed=false;if(footView==null||!fuelAtFlap)return;var spot=FuelSpot(out var look);var gap=spot-foot.Position;double far=gap.Length,off=Math.IEEERemainder(look.Angle-foot.Heading,2*Math.PI);
            fuelPosed=far<.30&&Math.Abs(off)<.6;if(fuelStand<=0)return;fuelStand-=Time.deltaTime;if(footWish.Length>.3||!footWorld.Free(spot)){fuelStand=0;return;}
            footRun=false;footWish=default;if(far>.13){footWish=gap*(Math.Min(.8,far*1.5+.2)/far);fuelPosed=false;return;}
            // The last bit is a shift of the weight.
            if(foot.Speed<.25)foot.Position+=gap*Math.Min(1,Time.deltaTime*4);if(Math.Abs(off)>.07){footWish=look*.06;fuelPosed=false;return;}if(far<.03)fuelStand=0;
        }
        // Once a frame on foot, before the keys of the door. True when the key was for the pump.
        private bool UpdateFuel(bool pressed)
        {
            fuelPump=-1;fuelAtFlap=false;fuelTrigger=false;if(!CityActive||!OnFoot||boardWay!=0||carView==null||foot.State!=FootPlayer.Doing.Upright)return false;
            for(int k=0;k<SpatialCityStation.Pumps.Length;k++)
            {var p=SpatialCityStation.Pumps[k];if((foot.Position-new TrafficVector(p.x,p.z)).Length<PumpReach)fuelPump=k;}
            var flap=FlapNow(out _);var hub=SpatialCityStation.Pumps[Math.Max(0,fuelVisit.Pump)];
            fuelAtFlap=footWorld.Car.Velocity.Length<.3&&(foot.Position-new TrafficVector(flap.x,flap.z)).Length<FlapReach;
            StandAtFlap();
            if(fuelVisit.Choosing)
            {
                // The choice takes the keys that turn.
                bool pad=gamepadEnabled&&gamepadArmed;float side=pad?PadAxis(0,0):0;int by=(KeyPressed(DriveKey.Right)||side>.6f&&fuelSide<=.6f?1:0)-(KeyPressed(DriveKey.Left)||side<-.6f&&fuelSide>=-.6f?1:0);fuelSide=side;
                if(by!=0){fuelVisit.Turn(by);FootNoise(FootSound.Kind.Click,.2f);}if(fuelPump<0||KeyPressed(DriveKey.Reverse))fuelVisit.Cancel();footWish=default;
            }
            // The hose is only so long.
            if(fuelVisit.Nozzle==FuelVisit.Place.Hand)
            {
                var away=foot.Position-new TrafficVector(hub.x,hub.z);if(away.Length>HoseLength){var way=away.Normalized;double out_=TrafficVector.Dot(footWish,way);if(out_>0)footWish-=way*out_;}
                footRun=false;
            }
            fuelTrigger=fuelVisit.Nozzle==FuelVisit.Place.Car&&(Input.GetKey(KeyCode.Space)||Input.GetMouseButton(0)||gamepadEnabled&&gamepadArmed&&padThrottle>.4f)||fuelScript;
            if(fuelTrigger){if(!fuelPosed&&fuelStand<=0&&fuelAtFlap)fuelStand=3;fuelTrigger=fuelRests&&fuelPosed&&footView!=null&&footView.GripMiss<.08f;}
            if(!pressed)return false;
            var next=fuelVisit.Next(fuelPump,fuelAtFlap,controls.EngineOn);
            if(next==FuelVisit.Act.Confirm&&wallet.Account<FuelVisit.Price)
            {
                fuelVisit.Cancel();
                FootNoise(FootSound.Kind.Click,.2f);
                Toast(UiIcon.Warning,Say("잔액이 부족합니다","Not enough money"));
                return true;
            }
            var act=fuelVisit.Do(fuelPump,fuelAtFlap,controls.EngineOn);
            switch(act)
            {
                case FuelVisit.Act.None:
                    if(fuelVisit.Busy&&foot.CanEnter(footWorld)){Toast(UiIcon.Fuel,PlayerText("FuelNozzleFirst"));return true;}
                    return false;
                case FuelVisit.Act.EngineOff:Toast(UiIcon.Ignition,PlayerText("FuelEngineOff"));break;
                case FuelVisit.Act.Confirm:FootNoise(FootSound.Kind.Click,.4f);Toast(UiIcon.Fuel,PlayerText("FuelApproved"));break;
                case FuelVisit.Act.Take:
                    {
                        var takePump=SpatialCityStation.Pumps[fuelVisit.Pump];
                        fuelHoseSide=foot.Position.X<takePump.x?-1f:1f;
                        FootNoise(FootSound.Kind.Click,.5f);
                    }
                    break;
                case FuelVisit.Act.HangUp:
                    fuelHoseSide=0;
                    FootNoise(FootSound.Kind.Click,.6f);
                    if(!fuelVisit.Paid)
                    {
                        fuelReceipt=Time.unscaledTime;
                        int due=Math.Min(wallet.Account,fuelVisit.LastWon);
                        if(due>0){phonePaidAt=Say("주유소","Fuel station");wallet.Pay(due);spent+=due;SaveCareer();FootNoise(FootSound.Kind.Paid,.28f);Toast(UiIcon.Fuel,Say("주유 결제 · ","Fuel paid · ")+Won(due));}
                    }
                    break;
                case FuelVisit.Act.OpenFlap:case FuelVisit.Act.ShutFlap:case FuelVisit.Act.Insert:case FuelVisit.Act.Remove:fuelStand=3.5f;fuelWaits=0;if(act!=FuelVisit.Act.Insert)FootNoise(FootSound.Kind.Click,.4f);break;
                default:FootNoise(FootSound.Kind.Click,act==FuelVisit.Act.Pay?.2f:.5f);break;
            }
            return true;
        }
        private float fuelSide;
        private bool fuelScript;

        // ---- For checks and pictures ----

        private System.Collections.IEnumerator FuelCheck(string folder)
        {
            System.Collections.IEnumerator Wait(float seconds){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(completed<end&&Time.unscaledTime<late)yield return null;}
            Application.runInBackground=true;System.IO.Directory.CreateDirectory(folder);menuCheckError=null;showDrivingHud=true;cameraMode=RefinedDrivingHandling.CameraMode.Chase;footOutSince=-99;
            // Beside the pump of the first station; the way in is driven by the check of the station itself.
            var bay=SpatialCityStation.Sites[0].Move(SpatialCityStation.BayX,0,SpatialCityStation.StopZ);spatialSession.Relocate(bay.x,bay.z);cameraSnap=true;fuel.Set(8.5);yield return Wait(.5f);yield return MenuCheckPicture(folder,"fuel-01-low");
            scriptedDrive=true;scriptedThrottle=scriptedSteer=0;scriptedBrake=1;yield return Wait(.5f);yield return MenuCheckPicture(folder,"fuel-03-there");
            fuel.Set(60);AskFoot();for(int end=completed+120*8;completed<end&&(boardWay!=0||!OnFoot);)yield return null;MenuCheckRequire(OnFoot,"Out at the pump");if(!OnFoot){Debug.LogError("VECTOR LAB FUEL CHECK FAIL | "+menuCheckError);yield break;}
            System.Collections.IEnumerator Go(double x,double z,Func<bool> done,string what)
            {
                var to=new TrafficVector(x,z);for(int end=completed+120*14;completed<end&&!((to-foot.Position).Length<.16||(to-foot.Position).Length<.5&&done());){footScript=((to-foot.Position).Normalized*Math.Min(1,(to-foot.Position).Length*1.6+.25),false);yield return null;}
                footScript=(default,false);yield return Wait(.6f);MenuCheckRequire(done(),what+" at "+foot.Position.X.ToString("F2")+" "+foot.Position.Z.ToString("F2"));
            }
            // From behind, from the front and from above, near.
            System.Collections.IEnumerator Close(string name)
            {
                var at=FlapNow(out var o);var back=-spatialSession.Heading;foreach(var (n,eye,aim) in new[]{("a",o*.55f+back*2.1f+Vector3.up*.75f,o*.35f+Vector3.up*.15f),("b",o*.75f-back*1.7f+Vector3.up*.7f,o*.3f+Vector3.up*.1f),("c",o*1.0f+back*.75f+Vector3.up*.45f,Vector3.zero)})
                {cityEye=at+eye;cityAim=at+aim;cityFixed=true;cameraSnap=true;yield return MenuCheckPicture(folder,name+"-"+n);}cityFixed=false;cameraSnap=true;
            }
            FuelVisit.Act Now()=>fuelVisit.Next(fuelPump,fuelAtFlap,controls.EngineOn);
            const int Mine=2;var pump=SpatialCityStation.Pumps[Mine];var flap=FlapNow(out _);double alley=(pump.x+.55+flap.x)*.5;
            footScript=(default,false);yield return Go(alley,pump.z+.25,()=>fuelPump==Mine,"At the pump");yield return MenuCheckPicture(folder,"fuel-04-pump");
            if(controls.EngineOn){MenuCheckRequire(Now()==FuelVisit.Act.EngineOff,"The engine must be off");UpdateFuel(true);TurnKey();yield return Wait(.3f);}
            MenuCheckRequire(!controls.EngineOn&&Now()==FuelVisit.Act.Pay,"Pays first: "+Now());UpdateFuel(true);yield return null;yield return MenuCheckPicture(folder,"fuel-05-choose");UpdateFuel(true);
            yield return Wait(.4f);MenuCheckRequire(Now()==FuelVisit.Act.Take,"Then the nozzle: "+Now());UpdateFuel(true);yield return Wait(.8f);yield return MenuCheckPicture(folder,"fuel-06-nozzle");yield return Close("fuel-06-nozzle");
            yield return Go(flap.x-.55,flap.z,()=>fuelAtFlap,"At the flap");foot.Heading=foot.HeadingBefore=0;MenuCheckRequire(Now()==FuelVisit.Act.OpenFlap,"Opens the flap: "+Now());UpdateFuel(true);yield return Wait(.5f);yield return Close("fuel-07-hand");for(int end=completed+120*8;completed<end&&flapOpen<1;)yield return null;MenuCheckRequire(flapOpen>=1,"The flap is open");yield return Wait(.4f);yield return MenuCheckPicture(folder,"fuel-07-flap");yield return Close("fuel-07-open");
            MenuCheckRequire(Now()==FuelVisit.Act.Insert,"Puts it in: "+Now());UpdateFuel(true);yield return Wait(.9f);yield return Close("fuel-07-lined-up");for(int end=completed+120*8;completed<end&&!fuelRests;)yield return null;MenuCheckRequire(fuelRests,"The nozzle is in");fuelScript=true;yield return Wait(4);MenuCheckRequire(fuelVisit.Flow>.5&&fuelVisit.Litres>1.5,"Pours: "+fuelVisit.Litres);MenuCheckRequire(fuelVisit.Flow>0&&footView.GripMiss<.03f,"The hand is on the handle: "+footView.GripMiss.ToString("F3"));yield return MenuCheckPicture(folder,"fuel-08-pour");yield return Close("fuel-08-pour");
            for(int end=completed+120*30;completed<end&&!fuelVisit.Stopped;)yield return null;fuelScript=false;MenuCheckRequire(fuelVisit.Stopped&&fuel.Litres>FuelTank.Capacity-.05,"Stops by itself when full: "+fuel.Litres);yield return Wait(.3f);yield return MenuCheckPicture(folder,"fuel-09-full");
            MenuCheckRequire(Now()==FuelVisit.Act.Remove,"Takes it out: "+Now());UpdateFuel(true);yield return Wait(2.2f);yield return Close("fuel-09-out");
            yield return Go(alley,pump.z+.25,()=>fuelPump==Mine,"Back at the pump");
            MenuCheckRequire(Now()==FuelVisit.Act.HangUp,"Hangs it up: "+Now());UpdateFuel(true);yield return Wait(.3f);yield return MenuCheckPicture(folder,"fuel-10-receipt");
            yield return Go(flap.x-.55,flap.z,()=>fuelAtFlap,"At the flap again");MenuCheckRequire(Now()==FuelVisit.Act.ShutFlap,"Shuts the flap: "+Now());UpdateFuel(true);yield return Wait(.6f);
            var door=FootPlayer.Door(footWorld.Car,1);yield return Go(door.X,door.Z,()=>foot.CanEnter(footWorld),"At the door");footScript=null;AskFoot();for(int end=completed+120*10;completed<end&&OnFoot;)yield return null;
            MenuCheckRequire(!OnFoot,"In again");TurnKey();yield return Wait(1.5f);MenuCheckRequire(controls.EngineOn,"The engine starts");yield return MenuCheckPicture(folder,"fuel-11-ready");
            if(menuCheckError==null)Debug.Log(FormattableString.Invariant($"VECTOR LAB FUEL CHECK PASS | {fuelVisit.LastLitres:F2} l, {fuelVisit.LastWon} won"));else Debug.LogError("VECTOR LAB FUEL CHECK FAIL | "+menuCheckError);
        }

        // ---- What is seen ----

        private void DrawFuel(float dt)
        {
            if(carView==null){cityView?.TakeNozzle(-1,false);if(fuelRoot!=null)fuelRoot.SetActive(false);return;}
            if(fuelRoot==null)
            {
                fuelText=null;FlapNow(out _);
                fuelRoot=new GameObject("Refuelling");fuelRoot.transform.SetParent(transform,false);
                GameObject Part(Transform parent,string name,Material look,Mesh mesh)
                {
                    var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;fuelMeshes.Add(mesh);
                    g.AddComponent<MeshRenderer>().sharedMaterial=look;return g;
                }
                Mesh Turned(string name,Action<MapBuilder> make)
                {var b=new MapBuilder();make(b);var data=b.ToMesh();var m=new Mesh{name=name,vertices=data.Vertices,normals=data.Normals,triangles=data.High};m.RecalculateBounds();return m;}
                var black=new Color(.03f,.03f,.035f);var plastic=FuelMaterial("Fuel plastic",black);var metal=FuelMaterial("Fuel metal",new Color(.6f,.6f,.62f));
                if(metal.HasProperty("_Metallic"))metal.SetFloat("_Metallic",.9f);
                fuelLid=new GameObject("Fuel flap");fuelLid.transform.SetParent(fuelRoot.transform,false);var paint=carView.Paint;
                Part(fuelLid.transform,"Fuel lid",paint!=null?paint:FuelMaterial("Fuel lid",new Color(.5f,.5f,.5f)),FlapSkin("Fuel lid",0,.0765f,.0016f,-.08f));
                fuelGap=Part(fuelRoot.transform,"Fuel gap",plastic,FlapSkin("Fuel gap",.0755f,.0792f,.0007f,0));
                // Inside of the lid: its lining, the arm of the hinge and the cap in its holder.
                fuelLining=Part(fuelLid.transform,"Lining",plastic,Turned("Fuel lining",b=>
                {
                    // Square to the way out of the wing, just under the skin of the lid.
                    var o=FlapOut;var c=new Vector3(0,0,-.08f);var side=Vector3.Cross(Vector3.up,o).normalized;b.Rod(c-o*.0035f,c-o*.0065f,.0735f,.070f,40);b.Rod(c+side*(side.z>0?.045f:-.045f)-o*.009f,new Vector3(0,0,.004f)-o*.022f,.009f,.009f,10);
                    b.Rod(c-o*.0065f,c-o*.026f,.034f,.032f,28);b.Rod(c-o*.030f+Vector3.up*.024f,c-o*.030f+Vector3.down*.024f,.0055f,.0055f,10);
                }));
                var tool=CityView.Things()?.Find("Nozzle")?.Body;fuelNozzle=new GameObject("Nozzle");fuelNozzle.transform.SetParent(fuelRoot.transform,false);
                if(tool!=null)
                {
                    // Points along +z with the spout, the lever hangs below.
                    var look=FuelMaterial("Nozzle",Color.white);var picture=Resources.Load<Texture2D>("Fleet/Pump");foreach(string slot in new[]{"_BaseColorMap","_MainTex"})if(picture!=null&&look.HasProperty(slot))look.SetTexture(slot,picture);
                    Part(fuelNozzle.transform,"Nozzle",look,CityView.Shape(tool));
                }
                fuelHose=new GameObject("Hose").AddComponent<LineRenderer>();fuelHose.transform.SetParent(fuelRoot.transform,false);fuelHose.useWorldSpace=false;fuelHose.positionCount=hosePoints.Length;
                fuelHose.widthMultiplier=.030f;fuelHose.numCornerVertices=3;fuelHose.sharedMaterial=FuelMaterial("Hose",black);
            }
            fuelRoot.SetActive(true);BendFlap();var flap=FlapNow(out var outward);carView.Cabin(out _,out var turn);
            WorkFlap(dt,flap,turn);DrawFigures();HoldNozzle(dt);if(foot==null||boardWay!=0)LayNozzle(dt);
        }
        // The left hand opens and shuts the flap; it turns about its front edge.
        private void WorkFlap(float dt,Vector3 flap,Quaternion turn)
        {
            float to=fuelVisit.Flap?1:0;bool moves=flapOpen!=to,by=moves&&OnFoot&&fuelAtFlap&&footView!=null&&(fuelPosed||fuelStand>0);var axis=Vector3.Cross(FlapOut,Vector3.back).normalized;if(axis.y<0)axis*=-1;
            if(!by)fuelFlapHand=0;else if(fuelPosed)fuelFlapHand+=dt;
            if(moves&&(!by||fuelFlapHand>.42f))flapOpen=Mathf.MoveTowards(flapOpen,to,dt*1.7f);float open=flapOpen*flapOpen*(3-2*flapOpen);
            var swing=turn*Quaternion.AngleAxis(105*open,axis);var hinge=flap+turn*new Vector3(0,0,.08f);
            fuelLid.transform.localPosition=hinge;fuelLid.transform.localRotation=swing;fuelLid.SetActive(open>.02f||CityActive);fuelLining.SetActive(open>.02f);carView.OpenFiller(open>.02f);
            fuelGap.transform.localPosition=flap;fuelGap.transform.localRotation=turn;fuelGap.SetActive(CityActive);
            // The wrist stays a hand's length away from the edge the fingers are on.
            bool hand=by&&fuelPosed;if(hand)footView.LeftHand(hinge+swing*new Vector3(0,0,-.155f)+turn*FlapOut*.13f+Vector3.up*.05f);else if(fuelLeft)footView.LeftHand(null);fuelLeft=hand;
        }
        // What the right hand does with the nozzle.
        private void HoldNozzle(float dt)
        {
            bool out_=fuelVisit.Busy;fuelNozzle.SetActive(out_);fuelHose.gameObject.SetActive(out_);
            if(footView!=null)footView.Hand(out_&&!fuelRests?(Vector3?)null:PlaceHand);
            void Bent(float lean,float sink)
            {
                if(footView==null)return;fuelLean=Mathf.MoveTowards(fuelLean,lean,dt*50);if(fuelLean>0){footView.Stoop=fuelLean;fuelBends=true;}else if(fuelBends){fuelBends=false;footView.Stoop=0;}footView.Sink=sink;
            }
            if(!out_){fuelRests=false;fuelIn=fuelWaits=fuelSettle=0;footView?.LetGo();Bent(0,0);cityView?.TakeNozzle(-1,false);PumpNoise(0);return;}
            void Take(NozzleHold.Pose p){NozzleHold.Aslant(p.Forward,p.Up*-1,NozzleHold.Slant,out var way,out var along);footView.Grasp(p.Handle,way,along,NozzleHold.BarRadius);}
            bool car=fuelVisit.Nozzle==FuelVisit.Place.Car,there=OnFoot&&boardWay==0&&footView!=null&&fuelAtFlap,still=footWish.Length<.3;
            if(!there&&!fuelRests&&car)fuelRests=true;
            float deep=Mathf.Lerp(NozzleHold.Before,NozzleHold.Depth,Mathf.SmoothStep(0,1,(fuelIn-.4f)/.6f));var low=NozzleIn(NozzleHold.Depth).Handle;bool busy=false;
            if(car&&!fuelRests)
            {
                // Lined up before the neck, then in.
                if((fuelPosed||fuelStand<=0)&&flapOpen>.95f){busy=true;fuelIn=Mathf.Min(1,fuelIn+dt/(fuelIn<.4f?1.35f:.95f));Take(NozzleIn(deep));if(fuelIn>=1&&((fuelWaits+=dt)>.6f||footView.GripMiss<.015f)){fuelRests=true;fuelSettle=1;fuelWaits=0;FootNoise(FootSound.Kind.Click,.35f);}}
            }
            else if(!car&&fuelRests)
            {
                // The hand first goes to it.
                busy=there;if(!there)fuelRests=false;else if(fuelPosed||fuelStand<=0){Take(NozzleIn(NozzleHold.Depth));if((fuelWaits+=dt)>1||footView.GripMiss<.02f){fuelRests=false;fuelIn=1;fuelWaits=0;}}
            }
            else if(!car&&fuelIn>0)
            {
                fuelIn=there&&still?Mathf.Max(0,fuelIn-dt/.8f):0;if(fuelIn>.4f){busy=true;Take(NozzleIn(deep));}
            }
            else if(car){busy=there&&fuelPosed&&still;if(busy)Take(NozzleIn(NozzleHold.Depth));else footView?.LetGo();}
            if(footView!=null&&!busy&&!fuelRests)footView.Grasp(NozzleHold.CarryBar,CarryWay(out var fingers),fingers,NozzleHold.BarRadius,true);
            double handle=OnFoot&&foot!=null?FuelHandle(low):1;Bent(busy?NozzleHold.Lean(footView.Who,handle):0,busy?NozzleHold.Sink(footView.Who,handle):0);PumpNoise(fuelVisit.Flow>0?1:0);
        }
        private static Vector3 CarryWay(out Vector3 along){NozzleHold.Aslant(NozzleHold.CarryForward,NozzleHold.CarryDown,NozzleHold.Slant*.5,out var way,out along);return way;}
        // The nozzle in the neck, or in the hand as that was drawn, and its hose.
        private void LayNozzle(float dt)
        {
            if(fuelRoot==null||!fuelVisit.Busy||carView==null)return;var p=NozzleIn(NozzleHold.Depth);
            if(!fuelRests&&footView!=null)
            {
                footView.Held(NozzleHold.BarRadius,out var bar,out var way,out var along);bool carried=fuelIn<=.0f;double a=(carried?NozzleHold.Slant*.5:NozzleHold.Slant);fuelSlant=Mathf.MoveTowards(fuelSlant,(float)a,dt*90);
                float c=Mathf.Cos(fuelSlant*Mathf.Deg2Rad),s=Mathf.Sin(fuelSlant*Mathf.Deg2Rad);p=new NozzleHold.Pose{Forward=way*c+along*s,Up=way*s-along*c};p.At=bar-p.Point(NozzleHold.Bar);
            }
            else if(fuelSettle>0){fuelSettle=Mathf.Max(0,fuelSettle-dt*7);p.At=Vector3.Lerp(p.At,fuelLast.At,fuelSettle);p.Forward=Vector3.Slerp(p.Forward,fuelLast.Forward,fuelSettle);p.Up=Vector3.Slerp(p.Up,fuelLast.Up,fuelSettle);}
            if(!fuelRests)fuelLast=p;fuelNozzle.transform.localPosition=p.At;fuelNozzle.transform.localRotation=Quaternion.LookRotation(p.Forward,p.Up);
            // From the top of the pump on the side the nozzle was taken from, hanging through.
            var pump=SpatialCityStation.Pumps[fuelVisit.Pump];
            if(fuelHoseSide==0){fuelHoseSide=Math.Sign(p.At.x-pump.x);if(fuelHoseSide==0)fuelHoseSide=1;}
            float side=fuelHoseSide;cityView?.TakeNozzle(fuelVisit.Pump,side>0);
            var top=new Vector3(pump.x+side*.08f,(float)SpatialCity.CurbHeight+SpatialCityStation.Island+1.92f,pump.z+.565f);var tail=p.Point(new Vector3(0,0,-.36f));var aside=Vector3.Cross(Vector3.up,new Vector3(p.Forward.x,0,p.Forward.z)).normalized;var back=tail+aside*.15f+Vector3.down*.30f-p.Forward*.06f;var me=OnFoot&&foot!=null?new Vector2((float)foot.Position.X,(float)foot.Position.Z):new Vector2(1e6f,0);
            float gap=(back-top).magnitude,slack=Mathf.Sqrt(Mathf.Max(0,(HoseLength+1)*(HoseLength+1)-gap*gap))*.42f;
            for(int i=0;i<hosePoints.Length;i++)
            {
                // It leaves the handle straight and then hangs.
                float t=i/(hosePoints.Length-1f),end=Mathf.InverseLerp(.80f,1,t);var q=Vector3.Lerp(top,back,t)+Vector3.down*(4*t*(1-t)*slack);q=Vector3.Lerp(q,tail,end*end*(3-2*end));
                // Round whoever holds it, not through them.
                var off=new Vector2(q.x,q.z)-me;float near=off.magnitude;if(near<.27f&&q.y<1.5f&&t<.985f){var by=near>.02f?off/near:new Vector2(aside.x,aside.z);by=(by+new Vector2(aside.x,aside.z)*.6f).normalized;var to=me+by*.27f;q.x=to.x;q.z=to.y;}q.y=Mathf.Max(q.y,(float)FootGround(q.x,q.z)+.018f);hosePoints[i]=q;
            }
            fuelHose.SetPositions(hosePoints);
        }
        private float fuelSlant=(float)NozzleHold.Slant*.5f;
        // What the four pumps show: won and litres, on both faces.
        private string fuelText;
        private Mesh fuelFigures;
        private void DrawFigures()
        {
            if(!CityActive){if(fuelFigureItem!=null)fuelFigureItem.SetActive(false);return;}
            int used=fuelVisit.Pump;string won=fuelVisit.Won.ToString(CultureInfo.InvariantCulture),litres=fuelVisit.Litres.ToString("F2",CultureInfo.InvariantCulture),now=used+" "+won+" "+litres;
            if(fuelFigureItem==null)
            {
                fuelFigureItem=new GameObject("Pump figures");fuelFigureItem.transform.SetParent(fuelRoot.transform,false);if(fuelFigures==null)fuelFigures=new Mesh{name="Pump figures"};
                fuelFigureItem.AddComponent<MeshFilter>().sharedMesh=fuelFigures;var item=fuelFigureItem.AddComponent<MeshRenderer>();item.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var m=FuelMaterial("Pump figures",new Color(.9f,.62f,.2f));RenderMaterials.SetGlow(m,new Color(.95f,.6f,.16f));item.sharedMaterial=m;
            }
            fuelFigureItem.SetActive(true);if(now==fuelText)return;fuelText=now;
            var points=new System.Collections.Generic.List<Vector3>();var corners=new System.Collections.Generic.List<int>();
            for(int k=0;k<SpatialCityStation.Pumps.Length;k++)foreach(float s in new[]{-1f,1f})
            {
                var p=SpatialCityStation.Pumps[k];float x=p.x+s*.247f,y=(float)SpatialCity.CurbHeight+SpatialCityStation.Island+1.317f,z=p.z;
                void Line(string text,float at)=>SpatialCityScenery.Figures(text,.042f,.86f,(u,v,w,h)=>
                {
                    int n=points.Count;foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)})points.Add(new Vector3(x,y+at+v+b*h*.5f,z+s*(u+a*w*.5f)));
                    corners.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                });
                Line(k==used?won:"0",.055f);Line(k==used?litres:"0.00",0);Line(FuelVisit.Price.ToString(CultureInfo.InvariantCulture),-.055f);
            }
            fuelFigures.Clear();fuelFigures.SetVertices(points);fuelFigures.SetTriangles(corners,0);fuelFigures.RecalculateNormals();fuelFigures.RecalculateBounds();
        }
        private GameObject fuelFigureItem;
        private readonly System.Collections.Generic.Dictionary<string,Material> fuelMaterials=new System.Collections.Generic.Dictionary<string,Material>();
        private Material FuelMaterial(string name,Color color){if(!fuelMaterials.TryGetValue(name,out var m)||m==null)fuelMaterials[name]=m=MakeMaterial(name,color);return m;}
        private void PumpNoise(float on)
        {
            fuelShown=Mathf.MoveTowards(fuelShown,on,Time.unscaledDeltaTime*4);if(Application.isBatchMode)return;
            if(fuelVoice==null)
            {
                if(on<=0)return;var g=new GameObject("FuelPump");g.transform.SetParent(transform,false);fuelVoice=g.AddComponent<AudioSource>();fuelVoice.playOnAwake=false;fuelVoice.loop=true;fuelVoice.spatialBlend=.88f;fuelVoice.dopplerLevel=0;fuelVoice.minDistance=1.5f;fuelVoice.maxDistance=18f;fuelVoice.rolloffMode=AudioRolloffMode.Logarithmic;
                var data=FootSound.Pump();fuelVoice.clip=AudioClip.Create("Pump",data.Length,1,FootSound.Rate,false);fuelVoice.clip.SetData(data,0);
            }
            if(fuelVoice!=null)
            {
                if(fuelNozzle!=null&&fuelNozzle.activeInHierarchy)fuelVoice.transform.position=fuelNozzle.transform.position;
                else if(fuelRoot!=null&&fuelVisit.Pump>=0&&fuelVisit.Pump<SpatialCityStation.Pumps.Length)fuelVoice.transform.position=fuelRoot.transform.TransformPoint(SpatialCityStation.Pumps[fuelVisit.Pump]+Vector3.up*1.1f);
            }
            fuelVoice.volume=soundMuted||!running?0:.34f*fuelShown;if(fuelShown>0&&!fuelVoice.isPlaying)fuelVoice.Play();else if(fuelShown<=0&&fuelVoice.isPlaying)fuelVoice.Stop();
        }
        private void ReleaseFuel()
        {
            if(fuelRoot!=null){fuelRoot.SetActive(false);Destroy(fuelRoot);}fuelRoot=fuelFigureItem=null;if(fuelFigures!=null)Destroy(fuelFigures);fuelFigures=null;foreach(var m in fuelMeshes)if(m!=null)Destroy(m);fuelMeshes.Clear();flapSkins.Clear();flapReady=false;foreach(var m in fuelMaterials.Values)if(m!=null)Destroy(m);fuelMaterials.Clear();
            if(fuelVoice!=null)fuelVoice.Stop();
        }

        // ---- The display ----

        private string Won(int won)=>won.ToString("#,0",CultureInfo.InvariantCulture)+(PlayerKorean?" 원":" KRW");
        private string FuelKeyName=>menuPadUsed?MenuText.PadButton(gameSettings.PadButton(PadAction.Foot),PlayerKorean):MenuText.KeyLabel(gameSettings.Key(DriveKey.Foot),PlayerKorean);
        // True when it took the place of the prompt for the door.
        private bool DrawFuelStation(float w,float h)
        {
            bool receipt=Time.unscaledTime-fuelReceipt<7;
            if(receipt&&!fuelVisit.Busy&&!fuelVisit.Choosing)Meter(w-300,h*.5f-90,PlayerText("FuelReceipt"),fuelVisit.LastWon,fuelVisit.LastLitres);
            if(fuelVisit.Busy)Meter(w-300,h*.5f-90,PlayerText("FuelPump")+" "+(fuelVisit.Pump%SpatialCityStation.Each+1),fuelVisit.Won,fuelVisit.Litres);
            if(boardWay!=0||foot.State!=FootPlayer.Doing.Upright)return false;
            if(fuelVisit.Choosing)
            {
                const float width=470;float x=w*.5f-width*.5f,y=h-210;UiBox(x,y,width,150,UiPanel,14);UiLabel(Scaled(x,y+10,width,26),PlayerText("FuelChoose"),menuValue,UiText);
                for(int i=0;i<FuelVisit.Amounts.Length;i++)
                {
                    float cx=x+18+i*110;bool here=i==fuelVisit.Choice;UiBox(cx,y+46,102,44,here?UiMark:new Color(1,1,1,.08f),8);
                    UiLabel(Scaled(cx,y+46,102,43),FuelVisit.Amounts[i]==0?PlayerText("FuelFill"):Won(FuelVisit.Amounts[i]),menuValue,here?UiInk:UiText);
                }
                float kx=UiKey(x+18,y+108,menuPadUsed?PlayerText("FootStick"):MenuText.KeyLabel(gameSettings.Key(DriveKey.Left),PlayerKorean)+" "+MenuText.KeyLabel(gameSettings.Key(DriveKey.Right),PlayerKorean),PlayerText("FuelPick"));
                UiKey(kx,y+108,FuelKeyName,PlayerText("FuelPay"));return true;
            }
            var act=fuelVisit.Next(fuelPump,fuelAtFlap,controls.EngineOn);if(act==FuelVisit.Act.None)return false;
            string text=PlayerText("Fuel."+act);float cap=Mathf.Max(26,UiCalcWidth(menuKey,FuelKeyName)/menuScale+14),wide=cap+UiCalcWidth(menuLabel,text)/menuScale*.86f+40;
            bool pour=fuelVisit.Nozzle==FuelVisit.Place.Car&&!fuelVisit.Stopped;string hold=PlayerText("FuelHold"),key=menuPadUsed?MenuText.PadAxis(GameSettings.AxisOf(padProfile,1),PlayerKorean):MenuText.KeyLabel("Space",PlayerKorean);
            float more=pour?Mathf.Max(26,UiCalcWidth(menuKey,key)/menuScale+14)+UiCalcWidth(menuLabel,hold)/menuScale*.86f+36:0,left=w*.5f-(wide+more)*.5f;
            UiBox(left,h-96,wide+more,40,UiPanel,10);float at=left+14;if(pour)at=UiKey(at,h-88,key,hold);UiKey(at,h-88,FuelKeyName,text);return true;
        }
        // The figures of the pump.
        private void Meter(float x,float y,string title,int won,double litres)
        {
            UiBox(x,y,270,180,UiPanel,14);UiLabel(Scaled(x+18,y+10,234,26),title,menuLabel,UiMark);UiBox(x+18,y+40,234,1.5f,UiLine,1);
            void Row(int i,string name,string value,Color c){float at=y+48+i*42;UiLabel(Scaled(x+18,at,90,36),name,menuLabel,UiMuted);UiLabel(Scaled(x+92,at,160,36),value,menuRight,c);}
            Row(0,PlayerText("FuelSum"),Won(won),UiText);Row(1,PlayerText("FuelLitres"),litres.ToString("F2",CultureInfo.InvariantCulture)+" L",UiText);Row(2,PlayerText("FuelPrice"),Won(FuelVisit.Price),UiMuted);
        }
        private void DrawFuelGauge(float x,float y,float width)
        {
            bool low=fuel.Litres<FuelTank.Low;UiPicture(UiIcon.Fuel,x-2,y-4,15,low?UiCaution:UiMuted);UiBox(x+18,y+2,width-18,4,UiLine,2);
            UiBox(x+18,y+2,(width-18)*(float)(FuelTank.Low/FuelTank.Capacity),4,new Color(1,.6f,.15f,.6f),2);UiBox(x+16+(width-18)*(float)fuel.Share,y-1,4,10,low?UiCaution:UiText,2);
        }
        // Low on petrol in the town: where the station is.
        private static Vector3 NearestStation(Vector3 from)
        {var best=default(Vector3);float far=float.MaxValue;foreach(var s in SpatialCityStation.Sites){var p=s.Move(270.5f,6.5f,(float)SpatialCityStation.MiddleZ);float d=new Vector2(p.x-from.x,p.z-from.z).magnitude;if(d<far){far=d;best=p;}}return best;}
        private void DrawStationMark(float w,float h)
        {
            if(!CityActive||fuel.Litres>=FuelTank.Low||drivingCamera==null)return;var c=DrivingCenter;var at=NearestStation(c);
            float away=new Vector2(at.x-c.x,at.z-c.z).magnitude;if(away<22)return;
            var p=drivingCamera.WorldToScreenPoint(transform.TransformPoint(at));float x=p.x/menuScale,y=h-p.y/menuScale;if(p.z<0){x=w-x;y=90;if(Mathf.Abs(x-w*.5f)<w*.42f)x=x<w*.5f?0:w;}
            x=Mathf.Clamp(x,64,w-64);y=Mathf.Clamp(y,70,h-240);string text=gameSettings.Mph?Mathf.RoundToInt(away*1.0936f)+" yd":Mathf.RoundToInt(away)+" m";
            float wide=UiCalcWidth(menuLabel,text)/menuScale+42;UiBox(x-wide*.5f,y-14,wide,28,UiPanel,14);UiPicture(UiIcon.Fuel,x-wide*.5f+9,y-8,16,UiCaution);UiLabel(Scaled(x-wide*.5f+30,y-14,wide-34,27),text,menuLabel,UiText);
        }
    }
}
#endif
