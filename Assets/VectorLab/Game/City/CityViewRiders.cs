#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // Who sits in the cars of the traffic: seen through the glass near by, with hands on the wheel,
    // and on the way out through the door and back in.
    public sealed partial class CityView
    {
        private const float FarRider=32,DropRider=52;
        // The inside of one kind of car as meshes.
        private sealed class Inside{public TownCabin Shape;public Mesh Shell,Door,Lining,DoorLining,Seats,Wheel;public int[] ShellLooks,DoorLooks;
            // The same with the door of the rear seat cut out, made when it first opens.
            public Mesh RearShell,RearDoor,RearLining,RearDoorLining;public int[] RearShellLooks,RearDoorLooks;
            // Bonnet and boot, and what lies under each.
            public TownLids Lids;public readonly Mesh[] Lid=new Mesh[2],LidLining=new Mesh[2],Under=new Mesh[2];public readonly int[][] LidLooks=new int[2][];public readonly Material[][] UnderLooks=new Material[2][];}
        private sealed class Riding
        {
            public GameObject Root;
            public Transform Leaf,Wheel;
            public MeshRenderer Door,Lining,Back,BackLining;public Transform BackLeaf;public bool BackOpen;
            public DrawnPerson Driver,Beside,Fare;
            public int FareLook,FareFigure,DriverLook;
            public readonly WheelHands Hands=new WheelHands();
            public readonly LidDrawn[] Lids=new LidDrawn[2];public bool LidsOpen;
            public bool Open,Fresh;
            public float Turned;
        }
        private readonly Dictionary<Body,Inside> insides=new Dictionary<Body,Inside>();
        private readonly Dictionary<int,CarBoarding> ways=new Dictionary<int,CarBoarding>();
        private CarModel playersCar;
        private Material clearGlass,lining,leather;
        private int newRiders;
        private readonly TownPeople.Turn[] rest=new TownPeople.Turn[TownPeople.Bones];

        private void StageRiders()
        {
            playersCar=CarView.Load("Gourami");if(playersCar==null||playersCar.Panels.Length<3||figures==null)return;
            var shader=Resources.Load<Shader>("VectorLabShopGlass");if(shader==null||!shader.isSupported)return;
            clearGlass=new Material(shader){name="Town car window"};clearGlass.SetFloat("_Tint",.34f);materials.Add(clearGlass);
            lining=Make("Town car lining",new Color(.10f,.10f,.105f),0,.18f);leather=Make("Town car seats",new Color(.075f,.072f,.07f),0,.32f);
        }
        // Cutting a body into its parts takes longer than ten pictures. It touches nothing of the engine: it is done beside the drawing,
        // for one kind of car at a time and before the first of them is near enough to be looked into.
        private const float AheadRider=70;
        private readonly Dictionary<Body,System.Threading.Tasks.Task<(TownLids Lids,TownCabin Cabin)>> cutting=new Dictionary<Body,System.Threading.Tasks.Task<(TownLids Lids,TownCabin Cabin)>>();
        private System.Threading.Tasks.Task<(TownLids Lids,TownCabin Cabin)> lastCut;
        private void CutAhead(DrawnCar d)
        {
            if(insides.ContainsKey(d.Body)||cutting.ContainsKey(d.Body)||lastCut!=null&&!lastCut.IsCompleted)return;
            lastCut=Cut(d);cutting.Add(d.Body,lastCut);
        }
        // Apart from the question above, which is asked for every car in every picture.
        private static System.Threading.Tasks.Task<(TownLids Lids,TownCabin Cabin)> Cut(DrawnCar d)
        {
            var body=d.Body.Shapes[0];var seat=TownFleet.Seat(d.Body.Hubs==null?TownFleet.Saloon:d.Car.Model);var kind=TownFleet.Models[d.Car.Model];int cylinders=kind.Spec.Cylinders;bool behind=kind.EngineBehind,guests=CityLife.TakesGuests(d.Car.Model);
            return System.Threading.Tasks.Task.Run(()=>{var lids=TownLids.Of(body,seat,cylinders,behind);var cabin=TownCabin.Of(lids.Shell,seat,null,body);if(guests)cabin.CutRear(body);return (lids,cabin);});
        }
        // Nothing until its parts are cut; the car keeps its dark windows that long.
        private Inside InsideOf(DrawnCar d)
        {
            if(insides.TryGetValue(d.Body,out var known))return known;
            if(!cutting.TryGetValue(d.Body,out var work)){CutAhead(d);return null;}if(!work.IsCompleted)return null;cutting.Remove(d.Body);
            if(work.IsFaulted){Debug.LogException(work.Exception);insides.Add(d.Body,null);return null;}var (lids,c)=work.Result;
            var kept=new Inside{Shape=c,Shell=Build(c.Shell,out var a),Door=Build(c.Door,out var b),Lining=Wide(c.Lining),DoorLining=Wide(c.DoorLining),Seats=Wide(c.Seats),Wheel=Wide(c.Wheel)};kept.ShellLooks=a;kept.DoorLooks=b;Lids(kept,lids);insides.Add(d.Body,kept);return kept;
        }
        private Mesh Wide(SpatialDrivingRoadPreset.SurfaceMesh data)
        {
            var mesh=new Mesh{name="Town car inside",indexFormat=IndexFormat.UInt32};mesh.vertices=data.Vertices;mesh.normals=data.Normals;mesh.SetUVs(0,data.Uv);mesh.SetTriangles(data.High,0);mesh.RecalculateBounds();meshes.Add(mesh);return mesh;
        }
        // The panes of a car whose inside is there are clear.
        private Material[] Panes(int[] looks,DrawnCar d)
        {
            int look=Math.Max(0,d.Lit);var list=new Material[looks.Length];for(int i=0;i<list.Length;i++)list[i]=(TownCar.Look)looks[i]==TownCar.Look.Glass?clearGlass:Of(d.Body,looks[i],d.Paint,look/2,look%2);return list;
        }
        private static void See(DrawnPerson who,bool seen){if(!seen&&who?.StillLook!=null&&who.StillLook.enabled)who.StillLook.enabled=false;if(who!=null&&who.Renderer.enabled!=seen)who.Renderer.enabled=seen;if(who!=null)ShowWorn(who,seen,false);}
        private void Ride(DrawnCar d,int number,double alpha,Vector3 eye)
        {
            if(clearGlass==null||d.Car.Model==TownFleet.Sport)return;
            var car=d.Car;float away=(d.Root.transform.localPosition-eye).magnitude;bool near=d.Root.activeSelf&&d.Level==0&&away<FarRider;var r=d.Riding;if(away<AheadRider&&d.Root.activeSelf)CutAhead(d);
            if(!near)
            {
                if(r==null)return;
                if(r.Root.activeSelf){r.Root.SetActive(false);if(r.Open)Shut(d);if(d.Root.activeSelf&&d.Level==0)d.Level=-1;}
                if(away>DropRider||!d.Root.activeSelf){Drop(ref r.Driver);Drop(ref r.Beside);Drop(ref r.Fare);}
                return;
            }
            if(!insides.TryGetValue(d.Body,out var inside)&&newRiders<1){inside=InsideOf(d);if(inside!=null)newRiders++;}if(inside==null)return;
            if(r==null)
            {
                r=d.Riding=new Riding{Root=new GameObject("Inside")};r.Root.transform.SetParent(d.Root.transform,false);
                r.Lining=Item("Lining",r.Root.transform,inside.Lining,new[]{lining});Item("Seats",r.Root.transform,inside.Seats,new[]{leather});
                r.Wheel=Item("Wheel",r.Root.transform,inside.Wheel,new[]{leather}).transform;r.Wheel.localPosition=CarModel.SteeringMiddle+inside.Shape.Shift;
                r.Leaf=new GameObject("Door").transform;r.Leaf.SetParent(r.Root.transform,false);r.Leaf.localPosition=inside.Shape.Hinge;
                r.Door=Item("Skin",r.Leaf,inside.Door,Panes(inside.DoorLooks,d));r.Door.transform.localPosition=inside.Shape.Hinge*-1;r.Door.enabled=false;
                var back=Item("Lining",r.Leaf,inside.DoorLining,new[]{lining}).transform;back.localPosition=inside.Shape.Hinge*-1;
                foreach(var part in r.Root.GetComponentsInChildren<MeshRenderer>())if(part!=r.Door)part.shadowCastingMode=ShadowCastingMode.Off;
                r.Root.SetActive(false);
            }
            if(!r.Root.activeSelf){r.Root.SetActive(true);d.Glazed=-1;}
            // Inside a crushed body the lining no longer fits.
            bool whole=d.Bent==null;if(r.Lining.enabled!=whole)r.Lining.enabled=whole;
            var out_=car.Out;double t=out_==null?0:out_.Boarding<0?-1:out_.BoardingBefore<0?out_.Boarding:out_.BoardingBefore+(out_.Boarding-out_.BoardingBefore)*alpha;
            var guest=car.Fare?.Who??car.Guest;double aboard=guest!=null&&guest.Doing==CityLife.Doing.Aboard?guest.BoardingBefore+(guest.Boarding-guest.BoardingBefore)*alpha:0;float back_=aboard>0&&whole&&inside.Shape.RearDoor!=null?CarBoarding.Door(aboard):0;bool rear=back_>.002f;if(rear&&inside.RearShell==null)MakeRear(inside);
            float swing=t>0&&whole?CarBoarding.Door(t):0;bool lids=whole&&(car.Lid[0]>0||car.Lid[1]>0||car.LidBefore[0]>0||car.LidBefore[1]>0),open=swing>.002f||lids||rear;
            if(open!=r.Open||rear!=r.BackOpen||d.Glazed!=d.Lit+100*d.Changes)
            {
                r.Open=open;if(rear!=r.BackOpen)Backs(d,r,inside,rear);d.Glazed=d.Lit+100*d.Changes;r.Door.enabled=open;
                if(open){d.Filter.sharedMesh=rear?inside.RearShell:inside.Shell;d.Renderer.sharedMaterials=Panes(rear?inside.RearShellLooks:inside.ShellLooks,d);if(rear)r.Back.sharedMaterials=Panes(inside.RearDoorLooks,d);r.Door.sharedMaterials=Panes(inside.DoorLooks,d);}
                else{d.Filter.sharedMesh=whole?d.Body.Meshes[0]:d.Bent;d.Renderer.sharedMaterials=Panes(d.Body.Looks[0],d);}
                Lids(d,r,inside,open);
            }
            if(open)TurnLids(d,r,inside,alpha);
            r.Leaf.localRotation=Quaternion.Euler(0,swing*Mathf.Rad2Deg,0);if(rear)r.BackLeaf.localRotation=Quaternion.Euler(0,-back_*Mathf.Rad2Deg,0);
            float turned=d.Steer*CarView.SteeringRatio;if(car.Rig!=null)turned=car.Rig.Session.Steering*CarView.SteeringRatio;r.Turned=Mathf.Lerp(r.Turned,turned,1-Mathf.Exp(-10*step));
            r.Wheel.localRotation=Quaternion.AngleAxis(-r.Turned,CarModel.SteeringColumn);
            bool there=car.Manned&&t>=0;See(r.Driver,there);See(r.Beside,!car.Owned&&car.Company);
            int level=away<7?0:away<16?1:2;
            if(there)
            {
                if(r.Driver!=null&&r.DriverLook!=car.Who){Drop(ref r.Driver);Drop(ref r.Beside);}
                if(r.Driver==null){if(newRiders++>0)return;r.Driver=Seated(car.Who,r,car.Unit);r.DriverLook=car.Who;}
                r.Hands.Step(step,r.Turned);
                // Those who hardly move need no new pose every time.
                if(r.Fresh||t>0||away<12||(turn+number)%4==0)
                {
                    var way=WayOf(car.Who);var shift=inside.Shape.Shift;double side=Mathf.Clamp(-(float)(car.Body.Speed*car.Body.YawRate)*.55f,-5,5);
                    var body=new DriverBody{Hands=r.Hands,Side=(float)side,Look=(float)(Math.Sin(clock*.31+number*2.1)*Math.Max(0,Math.Sin(clock*.17+number))*22),Knob=new Vector3(0,.55f,.2f),Screen=new Vector3(0,.8f,.6f)};
                    way.Pose(t,r.Turned,clock+car.Who*1.7,-shift.y,turns,out var pelvis,default,body,out_!=null&&!out_.Leaving?1:0);Place(r.Driver,shift,pelvis,level);
                }
            }
            if(!car.Owned&&car.Company)
            {
                if(r.Beside==null){if(newRiders++>0)return;r.Beside=Seated(car.Who+5,r,car.Unit);}
                if(r.Fresh||away<9||(turn+number)%4==1)
                {
                    // Sits like the driver, the hands in the lap or at a telephone.
                    int who=car.Who+5;var shift=inside.Shape.Shift;WayOf(who).Pose(0,0,clock+who*1.3,-shift.y,turns,out var pelvis,new DriverSeat(),new DriverBody{Look=(float)(Math.Sin(clock*.23+number)*Math.Max(0,Math.Sin(clock*.11+number*1.9))*-38)});
                    figures.Pose(r.Beside.Look,0,0,clock+who*2.1,0,rest,out _,TownPeople.Kind.Idle,false,1);
                    for(int b=(int)TownPeople.Bone.LeftClavicle;b<=(int)TownPeople.Bone.RightHand;b++)turns[b]=rest[b];
                    ArmRoom.Of(r.Beside.Look).Keep(turns,pelvis);Telephone(r.Beside,who%3==0?TownPeople.Kind.Text:TownPeople.Kind.Idle,true);ShowPhone(r.Beside,pelvis);Place(r.Beside,new Vector3(.74f-shift.x,shift.y,shift.z),pelvis,level);
                }
            }
            var passenger=guest;
            if(passenger==null||passenger.Doing!=CityLife.Doing.Aboard)Drop(ref r.Fare);
            else
            {
                if(r.Fare!=null&&(r.FareLook!=passenger.Look||r.FareFigure!=passenger.Figure))Drop(ref r.Fare);
                if(r.Fare==null)
                {
                    r.Fare=Seated(passenger.Look,r,null,passenger.Figure);r.FareLook=passenger.Look;r.FareFigure=passenger.Figure;
                    // Mirror the boarding pose for the kerb side.
                    var scale=r.Fare.Root.transform.localScale;scale.x=-scale.x;r.Fare.Root.transform.localScale=scale;
                }
                var shift=inside.Shape.Shift;
                double phase=passenger.BoardingBefore+(passenger.Boarding-passenger.BoardingBefore)*alpha;
                WayOf(passenger.Look,passenger.Figure).Pose(phase,0,clock,-shift.y,turns,out var pelvis,default,default,passenger.Leaving?0:1);
                if(phase<=0)
                {
                    figures.Pose(r.Fare.Look,0,0,clock,0,rest,out _,TownPeople.Kind.Idle,false,1);
                    for(int b=(int)TownPeople.Bone.LeftClavicle;b<=(int)TownPeople.Bone.RightHand;b++)turns[b]=rest[b];
                    ArmRoom.Of(r.Fare.Look).Keep(turns,pelvis);
                }
                Place(r.Fare,new Vector3(-shift.x,shift.y,shift.z+CityLife.RearSeat),pelvis,level);
            }
            r.Fresh=false;
        }
        private void MakeRear(Inside i){var c=i.Shape;i.RearShell=Build(c.RearShell,out i.RearShellLooks);i.RearDoor=Build(c.RearDoor,out i.RearDoorLooks);i.RearLining=Wide(c.RearLining);i.RearDoorLining=Wide(c.RearDoorLining);}
        // The door of the rear seat comes off the shell, or is part of it again.
        private void Backs(DrawnCar d,Riding r,Inside inside,bool open)
        {
            r.BackOpen=open;if(r.BackLeaf==null)
            {
                if(!open)return;r.BackLeaf=new GameObject("Rear door").transform;r.BackLeaf.SetParent(r.Root.transform,false);r.BackLeaf.localPosition=inside.Shape.RearHinge;r.Back=Item("Skin",r.BackLeaf,inside.RearDoor,Panes(inside.RearDoorLooks,d));r.Back.transform.localPosition=inside.Shape.RearHinge*-1;
                r.BackLining=Item("Lining",r.BackLeaf,inside.RearDoorLining,new[]{lining});r.BackLining.transform.localPosition=inside.Shape.RearHinge*-1;r.BackLining.shadowCastingMode=ShadowCastingMode.Off;
            }
            if(r.BackLeaf.gameObject.activeSelf!=open)r.BackLeaf.gameObject.SetActive(open);r.Lining.GetComponent<MeshFilter>().sharedMesh=open?inside.RearLining:inside.Lining;
        }
        private void Shut(DrawnCar d){d.Riding.Open=false;if(d.Riding.BackOpen){d.Riding.BackOpen=false;d.Riding.BackLeaf.gameObject.SetActive(false);if(insides.TryGetValue(d.Body,out var i)&&i!=null)d.Riding.Lining.GetComponent<MeshFilter>().sharedMesh=i.Lining;}d.Riding.Door.enabled=false;foreach(var l in d.Riding.Lids)l?.Root.gameObject.SetActive(false);d.Level=-1;}
        private static void Drop(ref DrawnPerson who){if(who==null)return;UnityEngine.Object.Destroy(who.Root);who=null;}
        private DrawnPerson Seated(int look,Riding r,CityLife.Unit crew=null,int figure=-1)
        {
            var who=Show(new CityLife.Person{Look=look,Even=true,Crew=crew,Figure=figure});who.Root.transform.SetParent(r.Root.transform,false);who.Renderer.shadowCastingMode=ShadowCastingMode.Off;who.Root.name="Rider";r.Fresh=true;return who;
        }
        private CarBoarding WayOf(int look,int figure=-1)
        {
            int number=figure>=0?figure%figures.People.Length:Number(look);if(!ways.TryGetValue(number,out var way))ways.Add(number,way=new CarBoarding(figures,figures.People[number],playersCar.Panels[2]));return way;
        }
        private void Place(DrawnPerson who,Vector3 at,Vector3 pelvis,int level)
        {
            if(level!=who.Level){who.Level=level;who.Renderer.sharedMesh=who.Meshes[level];}
            who.Root.transform.localPosition=at;who.Bones[0].localPosition=pelvis;for(int b=0;b<who.Bones.Length;b++){var q=turns[b];who.Bones[b].localRotation=new Quaternion(q.X,q.Y,q.Z,q.W);}
        }
    }
}
#endif
