using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Game;
using VectorLab.Research;
using Debug=UnityEngine.Debug;
using Input=VectorLab.Research.RefinedSpatialDrivingSession.Input;

namespace VectorLab
{
    // Skid marks, smoke, sparks and glass: when they appear, that they end,
    // and that watching the car never changes how it drives.
    public static class DrivingEffectsChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Driving effects: "+message);}
        // Fitted to the wheels like the player does before drawing.
        private static RefinedSedanAsset Sedan()
        {
            var sedan=RefinedSedanAsset.Parse(File.ReadAllText("Assets/VectorLab/Sedan.json"));
            for(int i=0;i<sedan.vertices.Length;i++)sedan.vertices[i]=RefinedDrivingVisualGeometry.AlignBodyVertex(sedan.vertices[i]);
            return sedan;
        }
        private static RefinedSpatialDrivingSession Car(RefinedSpatialRoad road=null,StaticBoxContact[] boxes=null,SpatialObstacleField field=null,bool assists=false)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,breakable:true,
                experimentalAbs:assists,experimentalTcs:assists,obstacles:boxes,obstacleField:field);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;return s;
        }
        // Sets the whole car moving at once, without a long run-up.
        private static void Launch(RefinedSpatialDrivingSession s,Vector3 speed)
        {
            for(int i=0;i<s.Rig.Model.NodeCount;i++)if(!s.Rig.Model.Node(i).Fixed)s.Rig.Solver.ApplyImpulse(i,speed*s.Rig.Model.Node(i).Mass);
            for(int i=0;i<4;i++)s.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,speed*RefinedSpatialSuspension.WheelMass);
        }
        private static StaticBoxContact Wall(float z)=>new StaticBoxContact(new Vector3(-5,-.5f,z),new Vector3(5,2,z+1));
        public static void Headlights()
        {
            void Follow(HeadlightDamage lamps,RefinedSpatialDrivingSession s)
            {var pose=s.Rig.Attitude();lamps.Follow(s.Rig.Solver.Position,(s.Rig.Solver.Position(14)+s.Rig.Solver.Position(15))*.5f,pose.Up,pose.Forward);}
            HeadlightDamage Hit(float speed,params StaticBoxContact[] boxes)
            {
                var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,obstacles:boxes);
                var lamps=new HeadlightDamage(s.Rig.Model);Launch(s,new Vector3(0,0,speed));
                for(int i=0;i<150;i++){s.Step(default);Follow(lamps,s);}
                return lamps;
            }
            // Hard driving on a flat road must never put a lamp out.
            var drive=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true);var driven=new HeadlightDamage(drive.Rig.Model);
            for(int i=0;i<900;i++){drive.Step(new Input(gas:i<500,brake:i>=600,steer:i%300<150?1:-1));Follow(driven,drive);}
            Require(driven.Working==2&&driven.Reach(0)>HeadlightDamage.Ahead-.1f,"Driving keeps both lamps");
            var bump=Hit(2,Wall(3.2f));Require(bump.Working==2,"A bump keeps both lamps");
            var crash=Hit(16,Wall(3.2f));Require(crash.Working==0,"A hard crash breaks both lamps");
            float right=crash.Reach(1);Require(right<HeadlightDamage.Ahead-.03f&&right>.5f,"The lamp moves back with the nose: "+right);
            // At higher speeds the other lamp is torn aside as well.
            var post=Hit(6,new StaticBoxContact(new Vector3(.45f,-.5f,3.2f),new Vector3(.95f,2,4)));
            Require(post.Broken(1)&&!post.Broken(0),"A post breaks the lamp it hits: "+post.Broken(0)+" "+post.Broken(1));
            Debug.Log("VECTOR LAB HEADLIGHT DAMAGE PASS | reach after 16 m/s "+right.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+" m");
        }
        private static int Count(DrivingEffects e,EffectParticles.Kind kind)
        {int n=0;for(int i=0;i<EffectParticles.Capacity;i++)if(e.Particles[i].Alive&&e.Particles[i].Kind==kind)n++;return n;}
        private static bool Clean(DrivingEffects e)
        {
            for(int p=0;p<e.Glass.Count;p++)if(e.Glass[p]!=WindowGlass.State.Whole)return false;
            return e.Marks.Count==0&&e.Particles.Live==0&&e.Now==0&&e.SparkCount==0;
        }

        public static void Marks()
        {
            // The ring alone: fixed size, faded before reuse, gaps where the tyre let go.
            var ring=new SkidMarks();var up=Vector3.up;
            for(int i=0;i<3*SkidMarks.Budget;i++)ring.Add(0,new Vector3(0,0,.7f*i),up,new Vector3(0,0,20),.8f,DrivingSurface.Asphalt,0);
            Require(ring.Count>2*SkidMarks.Budget&&ring.Live==SkidMarks.Budget,"Fixed number of marks "+ring.Count);
            Require(SkidMarks.Fade(SkidMarks.Budget,0)==0&&SkidMarks.Fade(SkidMarks.Budget-1,0)<.01f&&SkidMarks.Fade(0,0)==1&&
                SkidMarks.Fade(0,SkidMarks.Lifetime)==0&&SkidMarks.Fade(0,SkidMarks.Lifetime-SkidMarks.FadeSeconds*.5f)==.5f,"Marks fade out before they go");
            ring.Uploaded();ring.Lift(0);Require(ring[ring.Count-1].StrengthB==0&&ring.Dirty==ring.Count-1,"Mark ends softly");
            long before=ring.Count;ring.Add(0,Vector3.zero,up,Vector3.forward,1,DrivingSurface.Asphalt,1);ring.Add(0,new Vector3(50,0,0),up,Vector3.forward,1,DrivingSurface.Asphalt,1);
            for(long i=before;i<ring.Count;i++)Require((ring[i].B-ring[i].A).magnitude<3,"No mark across a jump");
            ring.Clear();Require(ring.Count==0&&ring.Live==0&&ring.Dirty==0,"Marks clear");
            Require(DrivingEffects.Slide(20,0,20)==0&&DrivingEffects.Slide(20,1,19)==0&&DrivingEffects.Slide(0,0,.4)==0,"No slide while rolling");
            Require(DrivingEffects.Slide(20,0,0)==1&&DrivingEffects.Slide(0,0,15)==1&&DrivingEffects.Slide(10,0,7)>0&&
                DrivingEffects.Slide(10,0,6)>DrivingEffects.Slide(10,0,7),"More slip, darker mark");
            string pad=null,hills=null,ramp=null;
            Parallel.Invoke(()=>pad=Pad(),()=>hills=Hills(),()=>ramp=Ramp());
            Debug.Log("VECTOR LAB EFFECTS MARKS PASS | "+pad+" | "+hills+" | "+ramp);
        }
        private static string Pad()
        {
            var s=Car();var e=new DrivingEffects(s,null);
            while(s.ForwardSpeed<9){s.Step(new Input(.35f,0,0));e.Step();Require(s.Ticks<1500,"Gentle start");}
            Require(e.Marks.Count==0&&e.Particles.Live==0,"Gentle driving leaves nothing, "+e.Marks.Count+" marks");
            float from=s.Center.z;
            for(int i=0;i<600&&s.ForwardSpeed>.3f;i++){s.Step(new Input(brake:true));e.Step();}
            Require(e.Marks.Count>20&&e.Particles.Emitted>10,"Locked wheels leave marks and smoke "+e.Marks.Count+" "+e.Particles.Emitted);
            float dark=0;
            for(long i=0;i<e.Marks.Count;i++)
            {
                var p=e.Marks[i];dark=Math.Max(dark,p.StrengthA);
                Require(p.A.y==0&&p.B.y==0&&p.A.z>from-3&&p.B.z<s.Center.z+3&&Math.Abs(Math.Abs(p.A.x)-.8f)<.4f&&p.Surface==DrivingSurface.Asphalt,"Marks under the wheels "+p.A);
                Require(Math.Abs(p.SideA.magnitude-SkidMarks.HalfWidth)<1e-4,"Mark width");
            }
            Require(dark>.8f,"Full slide is dark "+dark);
            long marks=e.Marks.Count;for(int i=0;i<480;i++){s.Step(new Input(brake:true));e.Step();}
            Require(e.Marks.Count-marks<6,"No marks while parked "+(e.Marks.Count-marks));
            Require(e.Particles.Live==0,"Smoke clears");
            s.Reset();s.Step(default);e.Step();Require(Clean(e),"Reset clears everything");
            return marks+" pieces braking from 9 m/s";
        }
        private static string Hills()
        {
            var road=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Meadow).CreateRoad();
            var s=Car(road);var e=new DrivingEffects(s,Sedan());
            Launch(s,new Vector3(6,0,12));e.Glass.Follow(s.Rig.Solver);bool dust=false;
            for(int i=0;i<300;i++){s.Step(new Input(brake:i>40));e.Step();dust|=Count(e,EffectParticles.Kind.Dust)>0;Require(Count(e,EffectParticles.Kind.Smoke)==0,"No rubber smoke on soil");}
            int dirt=0,grass=0;
            for(long i=0;i<e.Marks.Count;i++)
            {
                var p=e.Marks[i];
                foreach(var at in new[]{p.A,p.B})
                    Require(Math.Abs(at.y-SpatialMeadow.Height(at.x,at.z,out _,out _))<1e-4,"Mark follows the hill at "+at);
                if(p.Surface==DrivingSurface.Dirt)dirt++;else if(p.Surface==DrivingSurface.Grass)grass++;else Require(false,"No asphalt here");
                Require(p.Surface==DrivingEffects.SurfaceAt(road,p.A.x,p.A.z),"Mark starts on its own surface");
            }
            for(int p=0;p<e.Glass.Count;p++)Require(e.Glass[p]==WindowGlass.State.Whole,"No cracks from the hills "+p);
            Require(dust&&dirt>3&&grass>10,"Dirt and grass both take marks "+dirt+" "+grass);
            return dirt+" on dirt, "+grass+" on grass";
        }
        private static string Ramp()
        {
            var terrain=new SpatialTerrain(new[]{new SpatialTerrain.Ramp(0,2.5,6,1.2,10,4,8)});
            var road=new RefinedSpatialRoad(terrain);var s=Car(road);var e=new DrivingEffects(s,null);
            Launch(s,new Vector3(0,0,12));float highest=0;
            for(int i=0;i<230;i++){s.Step(new Input(brake:i>60));e.Step();}
            for(long i=0;i<e.Marks.Count;i++)
            {
                var at=e.Marks[i].A;highest=Math.Max(highest,at.y);
                Require(Math.Abs(at.y-terrain.Height(at.x,at.z,out _,out _))<1e-4,"Mark follows the ramp at "+at);
            }
            Require(highest>.5f,"Marks on the ramp "+highest);
            return FormattableString.Invariant($"ramp up to {highest:F2} m");
        }

        public static void Sparks()
        {
            long slow=0,fast=0,rock=0,tree=0,most=0;int along=0;bool bark=false;
            long Hit(float speed)
            {
                var s=Car(null,new[]{Wall(2.6f)});var e=new DrivingEffects(s,null);Launch(s,new Vector3(0,0,speed));long last=0,peak=0;
                for(int i=0;i<90;i++){s.Step(default);e.Step();peak=Math.Max(peak,e.SparkCount-last);last=e.SparkCount;}
                Require(peak<=DrivingEffects.SparksPerTick,"Sparks per tick "+peak);
                if(speed>10)most=Count(e,EffectParticles.Kind.Spark);
                return last;
            }
            long Meadow(float half,out bool chips)
            {
                var road=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Meadow).CreateRoad();
                var s=Car(road,null,new SpatialObstacleField(new[]{new StaticBoxContact(new Vector3(-half,-1,3),new Vector3(half,3,3+2*half))}));
                var e=new DrivingEffects(s,null);Launch(s,new Vector3(0,0,9));
                for(int i=0;i<60;i++){s.Step(default);e.Step();}
                chips=Count(e,EffectParticles.Kind.Dust)>0;return e.SparkCount;
            }
            int Along()
            {
                // Pushed against a wall while passing it: sparks again and again, not only at the first touch.
                var s=Car(null,new[]{new StaticBoxContact(new Vector3(-3,0,-10),new Vector3(-1.1f,2,60))});var e=new DrivingEffects(s,null);
                Launch(s,new Vector3(-2,0,11));int ticks=0;long last=0;
                for(int i=0;i<160;i++){s.Step(new Input(steer:-.5f));e.Step();if(e.SparkCount>last)ticks++;last=e.SparkCount;}
                return ticks;
            }
            Parallel.Invoke(()=>along=Along(),()=>slow=Hit(4),()=>fast=Hit(14),()=>tree=Meadow(.2f,out bark),()=>rock=Meadow(.6f,out _),()=>
            {
                // Ordinary hard driving, with grip and wheels on the ground.
                var s=Car(assists:true);var e=new DrivingEffects(s,Sedan());
                for(int i=0;i<700;i++){s.Step(i<450?new Input(gas:true,steer:i>250?.5f:0):new Input(brake:true));e.Step();}
                Require(e.SparkCount==0,"No sparks without a hit "+e.SparkCount);
                for(int p=0;p<e.Glass.Count;p++)Require(e.Glass[p]==WindowGlass.State.Whole,"No cracks from driving "+p);
            });
            Require(fast>3*Math.Max(1,slow)&&fast>60,"Harder hit, more sparks: "+slow+" and "+fast);
            Require(along>25,"Scraping keeps sparking, ticks "+along);
            Require(tree==0&&bark&&rock>0,"Rock sparks, a tree does not: "+rock+" "+tree);
            Require(most>0&&most<=EffectParticles.Sparks,"Fixed number of sparks "+most);
            var pool=new EffectParticles();
            for(int k=0;k<5;k++)for(int i=0;i<3000;i++)pool.Emit((EffectParticles.Kind)k,Vector3.zero,Vector3.up,1,.1f,0,1,0);
            Require(pool.Live==EffectParticles.Capacity,"Fixed number of particles "+pool.Live);
            for(int i=0;i<121;i++)pool.Step(1f/120);Require(pool.Live==0,"Particles end");
            Debug.Log($"VECTOR LAB EFFECTS SPARKS PASS | wall at 4 m/s {slow}, at 14 m/s {fast} | meadow rock {rock}, tree {tree} | along a wall {along} of 160 ticks");
        }

        private sealed class Windows
        {
            public WindowGlass.State[] End;public int[] Cracked,Broken;public DrivingEffects Effects;public RefinedSpatialDrivingSession Car;
            public int Many(WindowGlass.State state){int n=0;foreach(var x in End)if(x==state)n++;return n;}
        }
        private static Windows Crash(RefinedSedanAsset sedan,StaticBoxContact box,Vector3 speed,CarModel car=null)
        {
            var s=Car(null,new[]{box});var e=new DrivingEffects(s,sedan,car);var w=new Windows{Effects=e,Car=s};
            // Launching is no knock on the glass.
            s.Step(default);e.Step();Launch(s,speed);e.Glass.Follow(s.Rig.Solver);
            int n=e.Glass.Count;w.Cracked=new int[n];w.Broken=new int[n];w.End=new WindowGlass.State[n];
            for(int i=1;i<=130;i++)
            {
                s.Step(default);e.Step();
                for(int p=0;p<n;p++)
                {
                    Require(e.Glass[p]>=w.End[p],"Glass does not heal");w.End[p]=e.Glass[p];
                    if(w.Cracked[p]==0&&w.End[p]!=WindowGlass.State.Whole)w.Cracked[p]=i;
                    if(w.Broken[p]==0&&w.End[p]==WindowGlass.State.Broken)w.Broken[p]=i;
                }
            }
            return w;
        }
        public static void Glass()
        {
            var sedan=Sedan();Windows gentle=null,middle=null,hard=null,side=null;
            var pole=new StaticBoxContact(new Vector3(1.25f,-.6f,-.5f),new Vector3(1.7f,3,-.05f));
            Parallel.Invoke(()=>gentle=Crash(sedan,Wall(2.6f),new Vector3(0,0,3)),()=>middle=Crash(sedan,Wall(2.6f),new Vector3(0,0,12)),
                ()=>hard=Crash(sedan,Wall(2.6f),new Vector3(0,0,26)),()=>side=Crash(sedan,pole,new Vector3(8,0,0)));
            string Show(Windows w)=>string.Join("",Array.ConvertAll(w.End,x=>x.ToString()[0]));
            string all=$"wall 3 {Show(gentle)}, 12 {Show(middle)}, 26 {Show(hard)}, side pole 8 {Show(side)}";
            Require(gentle.End.Length==8,"Eight windows, not the mirrors");
            const int windshield=7;
            Require(gentle.Many(WindowGlass.State.Whole)==8,"A bump leaves the glass whole: "+all);
            Require(middle.End[windshield]==WindowGlass.State.Cracked&&middle.Many(WindowGlass.State.Broken)<=3,"A middling hit cracks the windshield: "+all);
            Require(hard.End[windshield]==WindowGlass.State.Broken&&hard.Broken[windshield]-hard.Cracked[windshield]>=WindowGlass.CrackTicks-1,"A hard hit cracks it first, then breaks it: "+all);
            Require(Count(hard.Effects,EffectParticles.Kind.Glass)>=30,"Broken glass flies");
            int near=0,far=0;
            for(int p=0;p<8;p++){float x=side.Effects.Glass.Rest(p,0).x+side.Effects.Glass.Rest(p,2).x;if(x>1)near+=(int)side.End[p];if(x< -1)far+=(int)side.End[p];}
            Require(near>far&&near>0,"The struck side suffers more: "+all);
            hard.Car.Reset();hard.Car.Step(default);hard.Effects.Step();
            Require(Clean(hard.Effects),"Glass is whole after a reset");
            for(int i=0;i<60;i++){hard.Car.Step(new Input(gas:true));hard.Effects.Step();}
            for(int p=0;p<8;p++)Require(hard.Effects.Glass[p]==WindowGlass.State.Whole,"Glass stays whole after a reset");
            Debug.Log("VECTOR LAB EFFECTS GLASS PASS | "+all);
        }

        // The same hits with the seven windows of the imported car.
        public static void CarGlass()
        {
            var car=CarModel.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/Cars/Resources/Gourami.bytes"));Windows gentle=null,middle=null,hard=null,side=null;
            var pole=new StaticBoxContact(new Vector3(1.25f,-.6f,-.5f),new Vector3(1.7f,3,-.05f));
            Parallel.Invoke(()=>gentle=Crash(null,Wall(2.6f),new Vector3(0,0,3),car),()=>middle=Crash(null,Wall(2.6f),new Vector3(0,0,20),car),
                ()=>hard=Crash(null,Wall(2.6f),new Vector3(0,0,34),car),()=>side=Crash(null,pole,new Vector3(7,0,0),car));
            string Show(Windows w)=>string.Join("",Array.ConvertAll(w.End,x=>x.ToString()[0]));
            string all=$"wall 3 {Show(gentle)}, 20 {Show(middle)}, 34 {Show(hard)}, side pole 7 {Show(side)}";
            Require(gentle.End.Length==7&&gentle.Many(WindowGlass.State.Whole)==7,"A bump leaves the car's glass whole: "+all);
            Require(middle.End[0]==WindowGlass.State.Cracked,"A middling hit cracks the car's windscreen: "+all);
            // The windscreen is two sheets with a film between and hangs together; the others burst.
            Require(hard.End[0]!=WindowGlass.State.Whole&&hard.Many(WindowGlass.State.Broken)>=3&&Count(hard.Effects,EffectParticles.Kind.Glass)>=30,"A hard hit breaks the windows: "+all);
            Require((int)side.End[5]+(int)side.End[6]>(int)side.End[3]+(int)side.End[4],"The struck side of the car suffers more: "+all);
            Debug.Log("VECTOR LAB CAR GLASS PASS | "+all);
        }

        private static ulong Hash(RefinedSpatialDrivingSession s)
        {
            ulong h=14695981039346656037;
            void Add(float v){h=unchecked((h^(uint)BitConverter.SingleToInt32Bits(v))*1099511628211);}
            void Three(Vector3 v){Add(v.x);Add(v.y);Add(v.z);}
            var solver=s.Rig.Solver;
            for(int i=0;i<solver.NodeCount;i++){Three(solver.LocalPosition(i));Three(solver.Velocity(i));}
            for(int i=0;i<solver.BeamCount;i++)Add(solver.IsBroken(i)?1:solver.RestLength(i));
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;Three(s.Rig.HubPosition(c));Three(s.Rig.HubVelocity(c));
                double spin=s.Rig.AngularSpeed(c);h=unchecked((h^(ulong)BitConverter.DoubleToInt64Bits(spin))*1099511628211);
            }
            Three(solver.Origin);return h;
        }
        // The same drive with and without somebody watching.
        private static string Same(string name,Func<RefinedSpatialDrivingSession> make,Vector3 launch,Func<int,Input> drive,int ticks,RefinedSedanAsset sedan)
        {
            var hashes=new ulong[2][];long allocated=0,seen=0;double worst=0,total=0;
            Parallel.For(0,2,k=>
            {
                var s=make();var e=k==1?new DrivingEffects(s,sedan):null;hashes[k]=new ulong[ticks];Launch(s,launch);
                var watch=new System.Diagnostics.Stopwatch();
                for(int i=0;i<ticks;i++)
                {
                    s.Step(drive(i));
                    if(e!=null)
                    {
                        long start=GC.GetAllocatedBytesForCurrentThread();watch.Restart();
                        e.Step();
                        watch.Stop();if(i>20){allocated+=GC.GetAllocatedBytesForCurrentThread()-start;worst=Math.Max(worst,watch.Elapsed.TotalMilliseconds);total+=watch.Elapsed.TotalMilliseconds;}
                    }
                    hashes[k][i]=Hash(s);
                }
                if(e!=null)seen=e.Marks.Count+e.Particles.Emitted;
            });
            for(int i=0;i<ticks;i++)Require(hashes[0][i]==hashes[1][i],name+" differs at tick "+i);
            Require(seen>50,name+" shows effects "+seen);Require(allocated==0,name+" allocates "+allocated+" bytes");
            return FormattableString.Invariant($"{name} {ticks} ticks, {seen} effects, {total/ticks*1000:F0} us a tick, worst {worst:F2} ms");
        }
        public static void Parity()
        {
            var sedan=Sedan();string a=null,b=null,c=null;
            Parallel.Invoke(
                ()=>a=Same("wall",()=>Car(null,new[]{Wall(5)}),new Vector3(0,0,15),i=>i<150?default:new Input(0,1,0,.3f),420,sedan),
                ()=>b=Same("meadow",()=>Car(new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Meadow).CreateRoad(),null,SpatialMeadowScenery.CreateField()),new Vector3(3,0,14),i=>new Input(gas:i<200,brake:i>=200,steer:.8f),420,sedan),
                ()=>c=Same("runway",()=>Car(new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),null,SpatialRunwayScenery.CreateField()),new Vector3(0,0,30),i=>new Input(gas:i<200,brake:i>=200,steer:i>300?.6f:0),540,sedan));
            Debug.Log("VECTOR LAB EFFECTS PARITY PASS | "+a+" | "+b+" | "+c);
        }

        public static void Recenter()
        {
            var s=Car(new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad());var e=new DrivingEffects(s,Sedan());
            Launch(s,new Vector3(0,0,55));Vector3 first=default;Vector3 puff=default;int moved=0;
            for(int i=0;i<900&&s.ForwardSpeed>2;i++)
            {
                var origin=s.Rig.Solver.Origin;var smoke=e.Particles[0];
                s.Step(new Input(brake:true));e.Step();
                if(e.Marks.Count>0&&first==Vector3.zero)first=e.Marks[0].A;
                if(origin!=s.Rig.Solver.Origin)
                {
                    moved++;var now=e.Particles[0];
                    if(smoke.Alive&&now.Alive&&now.Age>smoke.Age)puff=now.Position-smoke.Position;
                }
            }
            Require(moved>0&&s.Rig.Solver.Origin.z>=128,"The origin moved "+s.Rig.Solver.Origin);
            Require(puff.magnitude<.2f,"Smoke stays where it is "+puff);
            Require(e.Marks.Count<SkidMarks.Budget&&(e.Marks[0].A-first).magnitude==0,"First mark stays where it is");
            // On each side the pieces join up all the way across the moved origin.
            var ends=new float[2];int joined=0;float last=0;
            for(long i=0;i<e.Marks.Count;i++)
            {
                var p=e.Marks[i];Require(p.A.y==0&&(p.B-p.A).magnitude<1.2f,"Piece length "+(p.B-p.A).magnitude);
                int wheel=p.A.x>0?1:0;
                if(ends[wheel]>0&&p.A.z>128&&ends[wheel]<128)joined++;
                ends[wheel]=p.A.z;last=Math.Max(last,p.B.z);
            }
            Require(joined>0&&Math.Abs(last-s.Center.z)<3,"Marks run on past the move to the car: "+last+" "+s.Center.z);
            s.Reset();s.Step(default);e.Step();Require(Clean(e),"Reset at home clears the far marks");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB EFFECTS RECENTER PASS | {moved} moves, marks to {last:F0} m"));
        }
    }
}
