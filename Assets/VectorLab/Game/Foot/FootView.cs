#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Draws the player on foot with one of the town's people.
    public sealed class FootView
    {
        private readonly FootPose pose;
        private readonly FootStance stance;
        private readonly GameObject root;
        private readonly Transform[] bones=new Transform[TownPeople.Bones];
        private readonly SkinnedMeshRenderer renderer;
        private readonly Mesh mesh;
        private readonly List<Mesh> meshes=new List<Mesh>();
        private readonly Func<string,Color,Material> make;
        private readonly TownPeople.Person who;
        private readonly TownPeople all;
        private Transform umbrella;
        private int umbrellaLook;
        // Which of the colours of the town it has.
        public int UmbrellaKind=1;
        public bool UmbrellaShown=>umbrella!=null&&umbrella.gameObject.activeSelf;
        // Seen out of their own eyes: without the head, whose shadow stays.
        public bool First;
        private GameObject shade;
        // Between the eyes as drawn last, in the frame the figure stands in.
        public Vector3 Eyes { get; private set; }
        private readonly List<Material> materials=new List<Material>();
        private readonly TownPeople.Turn[] turns=new TownPeople.Turn[TownPeople.Bones];
        private readonly PoseEase ease=new PoseEase();
        private bool wasSits,wasDown;
        // How long they have been standing about, and what they do meanwhile.
        private double stood;private TownPeople.Kind idle;
        private readonly Breath breath=new Breath();
        private float lookYawSmooth,lookPitchSmooth;
        public FootView(TownPeople all,int person,Transform parent,Func<string,Color,Material> make)
        {
            this.make=make;this.all=all;who=all.People[person];pose=new FootPose(all,who);stance=new FootStance(pose);
            root=new GameObject("Player on foot");root.transform.SetParent(parent,false);
            var shape=who.Shapes[0];int n=shape.Vertices.Length;var uv=new Vector2[n];var weights=new BoneWeight[n];var joints=new Matrix4x4[bones.Length];
            for(int i=0;i<n;i++)
            {
                uv[i]=new Vector2(shape.U[i],shape.V[i]);int k=i*4;
                weights[i]=new BoneWeight{boneIndex0=shape.Bones[k],boneIndex1=shape.Bones[k+1],boneIndex2=shape.Bones[k+2],boneIndex3=shape.Bones[k+3],
                    weight0=shape.Shares[k]/255f,weight1=shape.Shares[k+1]/255f,weight2=shape.Shares[k+2]/255f,weight3=shape.Shares[k+3]/255f};
            }
            for(int i=0;i<bones.Length;i++)
            {
                joints[i]=Matrix4x4.Translate(-who.Joints[i]);int up=TownPeople.Parent[i];
                bones[i]=new GameObject(((TownPeople.Bone)i).ToString()).transform;bones[i].SetParent(up<0?root.transform:bones[up],false);bones[i].localPosition=who.Joints[i]-(up<0?Vector3.zero:who.Joints[up]);
            }
            bool hair=shape.Triangles[2].Length>0;
            mesh=new Mesh{name="Player "+who.Name,vertices=shape.Vertices,normals=shape.Normals,uv=uv,boneWeights=weights,bindposes=joints,subMeshCount=hair?3:2};
            for(int p=0;p<mesh.subMeshCount;p++)mesh.SetTriangles(shape.Triangles[p],p,false);
            mesh.RecalculateBounds();mesh.RecalculateTangents();
            // Both hands closed round a steering wheel.
            foreach(bool left in new[]{true,false})
            {
                var closed=(Vector3[])shape.Vertices.Clone();var turned=(Vector3[])shape.Normals.Clone();new GripHand(who,shape,left).Close(closed,turned);
                for(int i=0;i<n;i++){closed[i]-=shape.Vertices[i];turned[i]-=shape.Normals[i];}mesh.AddBlendShapeFrame(left?"Left grip":"Right grip",100,closed,turned,null);
            }
            foreach(string part in hair?new[]{"body","head","opacity"}:new[]{"body","head"})
            {
                var saved=RenderMaterials.IsHdrp?Resources.Load<Material>("Surfaces/"+(part=="opacity"?"PersonHair":"Person")):null;
                var m=saved!=null?new Material(saved):make(who.Name,new Color(.6f,.5f,.45f));m.name="Player "+part;materials.Add(RenderMaterials.Moving(RenderMaterials.AdoptFade(m,true)));
                var picture=Resources.Load<Texture2D>("People/"+who.Name+"_"+part+"_color");foreach(string slot in new[]{"_BaseColorMap","_MainTex"})if(picture!=null&&m.HasProperty(slot))m.SetTexture(slot,picture);
                if(part=="opacity")continue;
                if(saved!=null)m.SetTexture("_NormalMap",Resources.Load<Texture2D>("People/"+who.Name+"_"+part+"_normal"));
                if(part=="head"&&m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.36f);
            }
            renderer=root.AddComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;renderer.bones=bones;renderer.rootBone=root.transform;renderer.sharedMaterials=materials.ToArray();
            renderer.localBounds=new Bounds(new Vector3(0,.9f,.3f),new Vector3(2.4f,2.6f,4.2f));
            // Arms and legs swing against the body: seen from this close every point has to be found again by itself.
            renderer.skinnedMotionVectors=true;
        }
        // The head by itself, only for its shadow.
        private void Shade(bool on)
        {
            if(shade==null)
            {
                if(!on)return;const int head=(int)TownPeople.Bone.Head;var shape=who.Shapes[0];var points=(Vector3[])shape.Vertices.Clone();for(int i=0;i<points.Length;i++)points[i]-=who.Joints[head];var list=new List<int>();
                bool Of(int i){for(int k=0;k<4;k++)if(shape.Bones[i*4+k]==head&&shape.Shares[i*4+k]>127)return true;return false;}
                foreach(var part in shape.Triangles)for(int t=0;t+2<part.Length;t+=3)if(Of(part[t])&&Of(part[t+1])&&Of(part[t+2])){list.Add(part[t]);list.Add(part[t+1]);list.Add(part[t+2]);}
                var m=new Mesh{name="Head of the shadow",vertices=points,normals=shape.Normals};m.SetTriangles(list,0);meshes.Add(m);
                shade=new GameObject("Head of the shadow");shade.transform.SetParent(bones[head].parent,false);shade.AddComponent<MeshFilter>().sharedMesh=m;var r=shade.AddComponent<MeshRenderer>();r.sharedMaterial=materials[0];r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            if(shade.activeSelf!=on)shade.SetActive(on);if(!on)return;var from=bones[(int)TownPeople.Bone.Head];shade.transform.localPosition=from.localPosition;shade.transform.localRotation=from.localRotation;
        }
        private Material[] streetLook,roomLook;
        // In rooms the light is not cast by any lamp: the figure brings its share of it, as the people in the shops do. Below zero in the open.
        // Deep in the ground the sun, which knows nothing of the street over it, must not reach them: day is its share.
        public void Indoors(float glow,float day=1)
        {
            if(streetLook==null)streetLook=renderer.sharedMaterials;if(glow<0){if(renderer.sharedMaterials[0]!=streetLook[0])renderer.sharedMaterials=streetLook;return;}
            var saved=RenderMaterials.IsHdrp?Resources.Load<Material>("Surfaces/PersonLit"):null;if(saved==null)return;
            if(roomLook==null)
            {
                roomLook=(Material[])streetLook.Clone();for(int i=0;i<2;i++){var from=streetLook[i];var m=roomLook[i]=new Material(saved){name=from.name+" indoors"};materials.Add(RenderMaterials.Moving(RenderMaterials.AdoptFade(m,true)));var picture=from.GetTexture("_BaseColorMap");m.SetTexture("_BaseColorMap",picture);m.SetTexture("_EmissiveColorMap",picture);m.SetTexture("_NormalMap",from.GetTexture("_NormalMap"));m.SetFloat("_Smoothness",from.GetFloat("_Smoothness"));}
            }
            float k=glow*.62f;for(int i=0;i<2;i++){RenderMaterials.SetGlow(roomLook[i],new Color(k,k*.97f,k*.92f));roomLook[i].SetColor("_BaseColor",new Color(day,day,day));}if(renderer.sharedMaterials[0]!=roomLook[0])renderer.sharedMaterials=roomLook;
        }
        // At once at the height of where it is put.
        // Carried along in something that moves; everything here is told in its own numbers.
        public void Ride(Transform by){if(root!=null&&root.transform.parent!=by)root.transform.SetParent(by,false);}
        public void Carry(float up)=>stance.Carry(up);
        public void Settle(){stance.Reset();ease.Reset();stood=0;idle=TownPeople.Kind.Idle;}
        public FootSteps Steps()=>new FootSteps(all,who);
        private CarBoarding boarding;
        private CarModel.Hinged boardingDoor;
        private Vector3? handAim;
        // In the frame of the figure, so that the hand goes along with whoever walks and glides from one aim to the next.
        private Vector3 handAt;
        private float handShare;
        // Where the right hand should go, in the frame the figure stands in; null lets it hang.
        public void Hand(Vector3? aim)=>handAim=aim;
        // The left one, when both are needed.
        private Vector3? leftAim;private Vector3 leftAt;private float leftShare;
        public void LeftHand(Vector3? aim)=>leftAim=aim;
        // The right hand round a bar: where its middle is, the way it runs to the thumb and the way of the fingers; in the frame of the figure when carried.
        private bool grips,gripOwn;
        private Vector3 gripAt,gripWay,gripAlong,gripNow,gripWayNow,gripAlongNow;
        private float gripShare,gripRadius;
        private GripHand gripHand;
        public float GripMiss { get; private set; }
        public float GripShare=>gripShare;
        public TownPeople.Person Who=>who;
        // Knees bent that far, m.
        public float Sink;
        private float sinks,stoops;
        public void Grasp(Vector3 bar,Vector3 way,Vector3 along,float radius,bool own=false){grips=true;gripOwn=own;gripAt=bar;gripWay=way;gripAlong=along;gripRadius=radius;}
        public void LetGo()=>grips=false;
        // Where the thing in the closed right hand is as drawn last: the middle of its bar, the way to the thumb and the way of the fingers.
        public void Held(float radius,out Vector3 bar,out Vector3 way,out Vector3 along)
        {
            gripHand??=new GripHand(who,who.Shapes[0],false);var hand=bones[(int)TownPeople.Bone.RightHand];var space=root.transform.parent;
            bar=space.InverseTransformPoint(hand.TransformPoint(gripHand.Along*gripHand.BarAlong+gripHand.Palm*(GripHand.BarOut+radius-GripHand.BarRadius)));way=space.InverseTransformDirection(hand.TransformDirection(gripHand.Across));along=space.InverseTransformDirection(hand.TransformDirection(gripHand.Along));
        }
        // A palm on a door: where, in the frame the figure stands in, the way it pushes, and which hand; null lets it go.
        private Vector3? pressAim;private Vector3 pressInto,pressAt,pressWay;private bool pressLeft;private float pressShare;private GripHand pressHandL,pressHandR;
        public float PressShare=>pressShare;
        public bool PressLeft=>pressLeft;
        // The right hand has something else to do.
        public bool RightBusy=>holds||grips||handAim.HasValue||handShare>.05f||gripShare>.05f;
        public void Press(Vector3? at,Vector3 into=default,bool left=false){pressAim=at;if(at.HasValue){pressInto=into;if(pressShare<=0)pressLeft=left;}}
        private static Vector3 Nearer(Vector3 from,Vector3 to,float share,float dt)=>share<.02f?to:from+(to-from)*(1-Mathf.Exp(-11*dt));
        public Vector3 InFront(Vector3 local)=>root.transform.localPosition+root.transform.localRotation*local;
        // The palm of the right hand as it was drawn last, and the way the figure looks.
        public void Palm(out Vector3 at,out Vector3 ahead)
        {
            var hand=bones[(int)TownPeople.Bone.RightHand];var space=root.transform.parent;var fore=bones[(int)TownPeople.Bone.RightForearm];
            var way=(hand.position-fore.position).normalized;at=space.InverseTransformPoint(hand.position+way*.075f);ahead=root.transform.localRotation*Vector3.forward;
        }
        // On a seat, 0 standing to 1.
        public double Seat;
        // Degrees bent forwards from the hips, to reach something low.
        public float Stoop;
        // How lame they are, 0 to 1.
        public double Limp;
        private float limps;
        private Transform tin;
        private Mesh tinShape;
        private Material tinLook;
        private GripHand tinHand;
        // Something round in the right hand.
        public void Tin(Mesh[] parts,Material[] look,bool shown)
        {
            if(parts!=null&&(tinShape!=parts[0]||tinLook!=look[0]||tin==null))
            {
                if(tin!=null)UnityEngine.Object.Destroy(tin.gameObject);tinShape=parts[0];tinLook=look[0];tin=new GameObject("Drink").transform;tin.SetParent(bones[(int)TownPeople.Bone.RightHand],false);for(int i=0;i<parts.Length;i++){var g=new GameObject("Part");g.transform.SetParent(tin,false);g.AddComponent<MeshFilter>().sharedMesh=parts[i];g.AddComponent<MeshRenderer>().sharedMaterial=look[i];}
                tinHand=new GripHand(who,who.Shapes[0],false);tin.localPosition=tinHand.Along*.075f+tinHand.Palm*.052f;tin.localRotation=Quaternion.LookRotation(tinHand.Across,tinHand.Palm);
            }
            holds=shown&&tin!=null;if(tin!=null&&tin.gameObject.activeSelf!=holds)tin.gameObject.SetActive(holds);
        }
        private bool holds;
        // How far the eyes look round to the right of the body, degrees: they go round the neck with the head, and out over the shoulder.
        public float EyeTurn;
        public Vector3 Hip { get; private set; }
        public void Hide(){if(root.activeSelf)root.SetActive(false);}
        // In the seat, or on the way out of the car. The car's place and turn, and how far the figure still is from that way.
        public void DrawInCar(CarModel.Hinged door,double t,double steering,double seconds,Vector3 car,Quaternion turn,Vector3 off,float offTurn,float ground,bool head,DriverSeat place=default,DriverBody body=default,double entering=0)
        {
            if(!root.activeSelf)root.SetActive(true);
            if(boarding==null||boardingDoor!=door){boardingDoor=door;boarding=new CarBoarding(all,who,door);}boarding.Pose(t,steering,seconds,ground,turns,out var pelvis,place,body,entering);Close(boarding.LeftHold,boarding.RightHold);stance.Reset();
            if(umbrella!=null&&umbrella.gameObject.activeSelf)umbrella.gameObject.SetActive(false);
            var about=CarBoarding.Beside;var extra=Quaternion.Euler(0,offTurn,0);
            root.transform.localRotation=turn*extra;root.transform.localPosition=car+turn*(about-extra*about)+off;renderer.enabled=true;RenderMaterials.SetFade(renderer,1f,1f,head?1f:0f,true);ease.Reset();stood=0;idle=TownPeople.Kind.Idle;Place(pelvis,head);Shade(false);
        }
        private void Close(float left,float right){renderer.SetBlendShapeWeight(0,left*100);renderer.SetBlendShapeWeight(1,right*100);}
        private void Place(Vector3 pelvis,bool head)
        {
            Hip=root.transform.localPosition+root.transform.localRotation*pelvis;lastHip=pelvis;drawn=true;
            bones[0].localPosition=pelvis;for(int i=0;i<bones.Length;i++){var t=turns[i];bones[i].localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);}
            // The driver does not see the own head from inside.
            bones[(int)TownPeople.Bone.Head].localScale=head?Vector3.one:Vector3.one*.001f;
            Eyes=root.transform.parent.InverseTransformPoint(bones[(int)TownPeople.Bone.Head].position)+root.transform.localRotation*(Quaternion.Euler(0,EyeTurn,0)*new Vector3(0,.085f+.03f*Mathf.InverseLerp(50,110,Mathf.Abs(EyeTurn)),.10f+.07f*Mathf.InverseLerp(50,110,Mathf.Abs(EyeTurn))));
        }
        // The body of somebody who was struck: it moves the figure instead of any recording.
        public LivingBody Body;
        private Vector3 lastHip;private bool drawn;
        // Out of the posture in which the figure is seen now.
        public LivingBody Flesh(double x,double y,double z,double heading)
        {
            var hip=lastHip;var local=(TownPeople.Turn[])turns.Clone();if(!drawn)pose.Pose(0,0,0,0,local,out hip);return new LivingBody(all,who,1,x,y,z,heading,local,hip);
        }
        private float Tumble(double x,double z,double heading,double share,float dt,Func<double,double,double> ground,Vector3 eye)
        {
            float body=(float)ground(x,z);Body.Show(share,x,body,z,heading,turns,out var pelvis);ease.Reset();ease.Apply(turns,ref pelvis,0);stance.Reset();wasDown=true;stood=0;idle=TownPeople.Kind.Idle;limps=sinks=handShare=gripShare=leftShare=pressShare=0;
            if(umbrella!=null&&umbrella.gameObject.activeSelf)umbrella.gameObject.SetActive(false);Close(0,holds?.55f:0);
            root.transform.localPosition=new Vector3((float)x,body,(float)z);root.transform.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)));Place(pelvis,!First);Shade(First);renderer.enabled=true;RenderMaterials.SetFade(renderer,1f,1f,First?0f:1f,true);return body;
        }
        // Gives back the height of the ground the figure stands on, smoothed over kerbs.
        public float Draw(double x,double z,double heading,double stride,double speed,double lying,double seconds,float dt,Func<double,double,double> ground,Vector3 eye,bool rain=false,double lean=0,double bank=0,double gaze=0,bool rising=false,FootSteps steps=null,double part=1,double lookYaw=0,double lookPitch=0,double lift=0,double dip=0)
        {
            if(!root.activeSelf)root.SetActive(true);if(Body!=null)return Tumble(x,z,heading,part,dt,ground,eye);
            breath.Step(speed,dt);
            lookYawSmooth=Mathf.Lerp(lookYawSmooth,(float)lookYaw,1-Mathf.Exp(-dt*7f));
            lookPitchSmooth=Mathf.Lerp(lookPitchSmooth,(float)lookPitch,1-Mathf.Exp(-dt*7f));
            bool sits=Seat>0&&lying<=0;
            // Nobody stands like a post: after a while they shift about and look round.
            stood=speed<.05&&lying<=0&&!sits&&!handAim.HasValue&&!grips&&!holds&&!rain&&Math.Abs(lookYawSmooth)<25?stood+dt:0;double turn_=stood%26;
            var does=stood<9?TownPeople.Kind.Idle:turn_<13?TownPeople.Kind.Waiting:turn_<20?TownPeople.Kind.Idle:TownPeople.Kind.Look;if(does!=idle){ease.Break(does==TownPeople.Kind.Idle&&stood<=0?.35f:.8f);idle=does;}
            if(sits!=wasSits||lying<=0&&wasDown)ease.Break(.4f);wasSits=sits;wasDown=lying>0;
            pose.Pose(stride,speed,seconds,lying,turns,out var pelvis,rising,idle);bool? standL=null,standR=null;
            if(sits)all.Pose(who,stride,0,seconds,0,turns,out pelvis,TownPeople.Kind.Idle,false,Seat);
            if(steps!=null&&!sits){steps.Lay(turns,ref pelvis,part,lying);lean*=1-steps.Share(part);if(lying<=0&&steps.Stands(out bool onL,out bool onR)){standL=onL;standR=onR;}}
            // Before the feet are put down: what comes after may not move them any more.
            if(lying>0)ease.Reset();else ease.Apply(turns,ref pelvis,dt);
            if(lying<=0&&(!sits||Stoop>0))FootPose.Carry(turns,(sits?0:lean)+Stoop,sits?0:bank,sits?0:gaze);
            if(lying<=0&&!sits&&Stoop>0)pose.Bow(turns,ref pelvis,Stoop);sinks=lying>0||sits?0:Mathf.MoveTowards(sinks,Sink,dt*.45f);pose.Sink(turns,ref pelvis,sinks+(lying>0||sits?0:(float)dip));bool flies=lift>0&&!sits&&lying<=0;if(flies)FootPose.Air(turns,lift,speed);
            if(lying<=0)FootPose.BreatheAndLook(turns,ref pelvis,seconds,sits?0:speed,breath,sits?lookYawSmooth*.5f:lookYawSmooth,lookPitchSmooth);
            limps=lying>0?0:Mathf.MoveTowards(limps,(float)Limp,dt*.8f);if(lying<=0&&!sits)pose.Limp(turns,ref pelvis,stride,speed,limps*Math.Max(0,1-Stoop/20),1,!handAim.HasValue&&!grips&&!holds&&!rain);
            Close(0,Mathf.Max(holds?.55f:0,gripShare*.86f));if(sits)stance.Reset();else if(flies)stance.Fly(x,z,heading,speed,dt,ground);else stance.Stand(x,z,heading,speed,lying,dt,ground,turns,ref pelvis,standL,standR);
            float body=sits?(float)ground(x,z):stance.Body+(float)lift;
            // One hand cannot hold two things.
            float lie=(float)(lying*lying*(3-2*lying));bool open=rain&&lying<=0&&!handAim.HasValue&&!grips&&pressShare<=0;var stand=new Vector3((float)x,body,(float)z);var face=Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)));var unface=Quaternion.Inverse(face);
            if(handAim.HasValue)handAt=Nearer(handAt,unface*(handAim.Value-stand),handShare,dt);handShare=Mathf.MoveTowards(handShare,handAim.HasValue&&lying<=0?1:0,dt*3.2f);
            if(handShare>0)
            {
                pose.Hand(turns,pelvis,handAt,handShare*handShare*(3-2*handShare));
            }
            if(grips)
            {
                Vector3 to=gripOwn?gripAt:unface*(gripAt-stand),way=gripOwn?gripWay:unface*gripWay,along=gripOwn?gripAlong:unface*gripAlong;
                gripNow=Nearer(gripNow,to,gripShare,dt);gripWayNow=Nearer(gripWayNow,way,gripShare,dt);gripAlongNow=Nearer(gripAlongNow,along,gripShare,dt);
            }
            gripShare=Mathf.MoveTowards(gripShare,grips&&lying<=0?1:0,dt*3.2f);GripMiss=9;
            if(gripShare>0)
            {
                gripHand??=new GripHand(who,who.Shapes[0],false);float k=gripShare*gripShare*(3-2*gripShare);pose.Grip(turns,pelvis,gripNow,gripWayNow,gripAlongNow,gripHand,gripRadius,k);
            }
            if(leftAim.HasValue)leftAt=Nearer(leftAt,unface*(leftAim.Value-stand),leftShare,dt);leftShare=Mathf.MoveTowards(leftShare,leftAim.HasValue&&lying<=0?1:0,dt*3.2f);
            if(leftShare>0)
            {
                pose.Hand(turns,pelvis,leftAt,leftShare*leftShare*(3-2*leftShare),true);
            }
            if(lying<=0)ArmRoom.Of(who).Keep(turns,pelvis);
            // In its own numbers once let go, so that the hand comes down beside them.
            if(pressAim.HasValue){pressAt=unface*(pressAim.Value-stand);pressWay=unface*pressInto;}pressShare=Mathf.MoveTowards(pressShare,pressAim.HasValue&&lying<=0&&!sits?1:0,dt*(pressAim.HasValue?3.6f:3));
            if(pressShare>0)
            {
                var hand=pressLeft?pressHandL??=new GripHand(who,who.Shapes[0],true):pressHandR??=new GripHand(who,who.Shapes[0],false);pose.Press(turns,pelvis,pressAt,pressWay,hand,pressShare*pressShare*(3-2*pressShare),pressLeft);
            }
            if(open&&umbrella!=null&&umbrellaLook!=UmbrellaKind){UnityEngine.Object.Destroy(umbrella.gameObject);umbrella=null;}
            if(open&&umbrella==null)umbrella=new UmbrellaView(make,meshes,materials).New(umbrellaLook=UmbrellaKind,root.transform);
            if(open)UmbrellaView.Hold(umbrella,who,turns,pelvis,First);
            root.transform.localPosition=new Vector3((float)x,body,(float)z);
            root.transform.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)));
            Place(pelvis,!First);Shade(First);if(grips&&gripShare>.98f){Held(gripRadius,out var bar,out _,out _);GripMiss=((gripOwn?stand+face*gripAt:gripAt)-bar).magnitude;}
            // When the camera approaches or overlaps the player in third-person, smoothly apply the optical silhouette filter
            // instead of hiding the mesh or letting the camera clip into hollow geometry.
            float away=(eye-(lying>0?Hip:root.transform.localPosition+Vector3.up*1.5f)).magnitude;
            if(!renderer.enabled)renderer.enabled=true;
            RenderMaterials.SetFade(renderer,1f,1f,First?0f:1f,true);
            // Umbrella also uses the camera-overlap filter in third-person and renders solid in first-person.
            if(umbrella!=null)
            {
                bool shown=open;
                if(umbrella.gameObject.activeSelf!=shown)umbrella.gameObject.SetActive(shown);
                if(shown)
                {
                    for(int ui=0;ui<umbrella.childCount;ui++)
                    {
                        var ur=umbrella.GetChild(ui).GetComponent<Renderer>();
                        if(ur!=null)RenderMaterials.SetFade(ur,1f,1f,First?0f:1f,true);
                    }
                }
            }
            return body;
        }
        public void Release()
        {
            if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            if(mesh!=null)UnityEngine.Object.Destroy(mesh);foreach(var m in meshes)UnityEngine.Object.Destroy(m);foreach(var m in materials)UnityEngine.Object.Destroy(m);
        }
    }
}
#endif
