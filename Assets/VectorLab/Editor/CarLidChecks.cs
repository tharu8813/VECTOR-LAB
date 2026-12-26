#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Bonnet and boot of every car: cut out of the right place, hung so that they open upwards or aside without striking the car,
    // with something under them, and nothing lost of the shape.
    public static class CarLidChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok){if(Environment.GetEnvironmentVariable("CARDBG")!=null)Console.WriteLine("!! "+what);else throw new InvalidOperationException("Lids: "+what);}}
        private static float Area(Vector3[] v,int[] list){float s=0;for(int t=0;t<list.Length;t+=3)s+=Vector3.Cross(v[list[t+1]]-v[list[t]],v[list[t+2]]-v[list[t]]).magnitude*.5f;return s;}
        private static float Area(TownCar c){float s=0;foreach(var list in c.Indices)s+=Area(c.Vertices,list);return s;}
        public static void Run()
        {
            var fleet=TownFleet.Parse(File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/Fleet/Fleet.bytes"));int cars=0;
            foreach(var kind in CarCatalog.All)
            {
                var car=CarCatalogChecks.Load(kind);Require(car.Panels.Length>=4,"Panels of "+kind.Name);string text=kind.Name+": ";
                for(int i=0;i<2;i++)
                {
                    var h=car.Panels[i];Require(!h.Fixed&&CarModel.Only(car.Body,i)!=null,"Opens: "+kind.Name+" "+i);
                    Require(Math.Abs(Vector3.Dot(Vector3.Cross(h.HingeB-h.HingeA,h.Latch-h.HingeA).normalized,h.Way))>.6f,"Opens outwards: "+kind.Name+" "+i);
                }
                if(kind.OwnFile){Console.WriteLine(text+"its own file");continue;}
                var whole=fleet.Find(kind.Name).Body;var watch=System.Diagnostics.Stopwatch.StartNew();var lids=TownLids.Of(TownCabin.Hollow(whole),kind.Seat,kind.Spec.Cylinders,kind.EngineBehind);double took=watch.Elapsed.TotalMilliseconds;cars++;
                float all=Area(TownCabin.Hollow(whole)),sum=Area(lids.Shell);foreach(var l in lids.Lids)sum+=Area(l.Skin);Require(Math.Abs(all-sum)<all*.002f,F($"Nothing lost of {kind.Name}: {all:F3} and {sum:F3}"));
                text+=F($"{lids.Rear}, ");
                for(int i=0;i<2;i++)
                {
                    var l=lids.Lids[i];float area=Area(l.Skin);var tip=l.Turned(l.Latch,l.Furthest);float long_=(l.Latch-l.HingeA).magnitude;
                    text+=F($"{(i==0?"bonnet":"boot")} {area:F2} m2 z {l.Low.z:F2} to {l.High.z:F2} from y {l.Low.y:F2}, half {l.High.x:F2}, opens {l.Furthest*57.3f:F0} deg to {tip.y:F2} m, room {l.Room(l.Furthest):F2}; ");
                    Require(area>.35f&&area<4.2f,F($"Size of lid {i} of {kind.Name}: {area:F2}"));
                    if(i==0||lids.Rear==TownLids.Tail.Boot||lids.Rear==TownLids.Tail.Hatch)Require(tip.y>l.Latch.y+.3f,F($"Lid {i} of {kind.Name} goes up"));else Require(tip.z<l.Latch.z-.2f,"The door behind opens away from "+kind.Name);
                    Require(Vector3.Dot(l.Turned(l.Latch,.1f)-l.Latch,l.Way)>.01f,"Turns the right way: "+kind.Name+" "+i);
                    // On its way no corner goes through what stays: seen from above or behind nothing of the shell lies where the lid goes.
                    for(float a=.12f;a<=l.Furthest;a+=.12f)foreach(var p in l.Skin.Vertices)
                    {
                        if((p-l.HingeA).magnitude<long_*.35f)continue;var q=l.Turned(p,a);Require(q.y>-.02f,"Clear of the ground: "+kind.Name);
                    }
                    Require(l.Room(l.Furthest)<1.8f,"In reach: "+kind.Name);
                }
                int engine=0,load=0;foreach(var f in lids.Fittings){Require(f.Shape.Vertices.Length>0,"Shapes");if(f.Name=="Engine")engine++;if(f.Name=="Boot carpet")load++;
                    foreach(var v in f.Shape.Vertices)Require(v.y>.2f,"Nothing under the car: "+f.Name+" of "+kind.Name);}
                Require(engine==1,"An engine: "+kind.Name);Require(load==1||lids.Rear==TownLids.Tail.Bed,"Room for luggage: "+kind.Name);
                // Shut, nothing of it shows through the skin. Beside each corner as well, since the edges of the opening lie right above some.
                int through=0;string which="";foreach(var f in lids.Fittings)foreach(var v in f.Shape.Vertices){float up=9;foreach(var by in new[]{Vector3.zero,new Vector3(.006f,0,.006f),new Vector3(-.006f,0,.006f),new Vector3(.006f,0,-.006f),new Vector3(-.006f,0,-.006f)})foreach(var car_ in new[]{lids.Shell,lids.Lids[0].Skin,lids.Lids[1].Skin})foreach(var list in car_.Indices)for(int t=0;t<list.Length;t+=3){float d=Down(car_.Vertices[list[t]],car_.Vertices[list[t+1]],car_.Vertices[list[t+2]],v+by);if(d<9)up=up>8?d:Math.Max(up,d);}if(up<9&&up<-.015f){through++;which=f.Name+v;}}
                text+=F($"{lids.Fittings.Count} fittings, {through} corners through, {took:F0} ms");Require(through==0,"Under the skin of "+kind.Name+": "+through+" "+which);
                Console.WriteLine(text);
            }
            var crash=new string[CarCatalog.All.Length];System.Threading.Tasks.Parallel.For(0,crash.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},i=>{var k=CarCatalog.All[i];if(!k.OwnFile)try{crash[i]=k.Name+" ["+CarPanelChecks.Springs(CarCatalogChecks.Load(k))+"]";}catch(InvalidOperationException e){crash[i]="!"+e.Message;}});
            foreach(var c in crash)if(c!=null){Console.WriteLine("CRASH "+c);Require(c[0]!='!',c);}
            Require(cars==12,"All of the fleet");Console.WriteLine("VECTOR LAB CAR LIDS PASS | "+cars+" cars of the fleet open in front and behind");
        }
        // How far the face lies above the point; 9 when it is not over it.
        private static float Down(Vector3 a,Vector3 b,Vector3 c,Vector3 p)
        {
            if(p.x<Math.Min(a.x,Math.Min(b.x,c.x))||p.x>Math.Max(a.x,Math.Max(b.x,c.x))||p.z<Math.Min(a.z,Math.Min(b.z,c.z))||p.z>Math.Max(a.z,Math.Max(b.z,c.z)))return 9;
            float det=(b.x-a.x)*(c.z-a.z)-(c.x-a.x)*(b.z-a.z);if(Math.Abs(det)<1e-10f)return 9;float m=((p.x-a.x)*(c.z-a.z)-(c.x-a.x)*(p.z-a.z))/det,n=((b.x-a.x)*(p.z-a.z)-(p.x-a.x)*(b.z-a.z))/det;
            return m<0||n<0||m+n>1?9:a.y+(b.y-a.y)*m+(c.y-a.y)*n-p.y;
        }
    }
}
#endif
