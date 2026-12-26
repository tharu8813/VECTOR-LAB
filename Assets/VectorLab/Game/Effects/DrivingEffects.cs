using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab.Game
{
    public enum DrivingSurface { Asphalt, Dirt, Grass }

    // Watches a driving session after each tick and decides which marks,
    // particles and cracks appear. It only reads: the car drives the same
    // with and without it. All storage is fixed, nothing is allocated later.
    public sealed class DrivingEffects
    {
        private const float Dt=RefinedSpatialDrivingSession.Dt;
        // Share of slip where a tyre starts to slide, and where a mark is full.
        // The tyre model holds up to about .1 on asphalt.
        public const float SlideStart=.14f,SlideFull=.5f,SlowestSlide=.6f;
        public const float SlowestSpark=2.5f,WeakestSpark=5,SparksPerJoule=.01f;
        public const int SparksPerContact=24,SparksPerTick=64;
        public SkidMarks Marks { get; }=new SkidMarks();
        public EffectParticles Particles { get; }=new EffectParticles();
        public WindowGlass Glass { get; }
        // Fills every budget all the time, to measure the most this can cost.
        public bool Stress { get; set; }
        public float Now { get; private set; }
        public long SparkCount { get; private set; }
        private readonly RefinedSpatialDrivingSession session;
        private readonly Vector3[] impulses,speeds;
        private readonly float[] levels=new float[4],due=new float[4];
        private readonly int[] nearby=new int[1];
        private int ticks,sparksLeft;
        private float sparkDue;
        public float SlideLevel(int wheel)=>levels[wheel];
        private readonly bool[] touching=new bool[4];
        private readonly DrivingSurface[] under=new DrivingSurface[4];
        // Wheels on the ground, and what is under them; the last known when in the air.
        public int Touching { get{int n=0;foreach(bool t in touching)if(t)n++;return n;} }
        public DrivingSurface Under { get; private set; }
        public DrivingEffects(RefinedSpatialDrivingSession session,RefinedSedanAsset sedan,CarModel car=null)
        {
            this.session=session??throw new ArgumentNullException(nameof(session));
            Glass=car!=null?new WindowGlass(car,session.Rig.Model):new WindowGlass(sedan,session.Rig.Model);
            impulses=new Vector3[session.Rig.Solver.NodeCount];speeds=new Vector3[impulses.Length];
            Clear();
        }
        public void Clear()
        {
            Marks.Clear();Particles.Clear();Array.Clear(levels,0,4);Array.Clear(touching,0,4);Under=DrivingSurface.Asphalt;Array.Clear(due,0,4);
            sparkDue=fumeDue=flameDue=breathDue=0;SparkCount=0;Now=0;Glass.Clear(session.Rig.Solver);Follow();
        }
        private void Follow()
        {
            var solver=session.Rig.Solver;ticks=session.Ticks;Glass.Follow(solver);
            for(int i=0;i<impulses.Length;i++){impulses[i]=Contact(solver,i);speeds[i]=solver.Velocity(i);}
        }
        // Impacts and the steady push of a wall the car leans on.
        private static Vector3 Contact(NodeBeamSolver solver,int i)=>solver.NodeStaticImpulse(i)+solver.NodeConstraintImpulse(i);
        // Call after every tick of the session.
        public void Step()
        {
            if(session.Ticks!=ticks+1)
            {
                if(session.Ticks==ticks)return;
                // The session was reset, or ran on without this.
                if(session.Ticks<ticks)Clear();else Follow();
                return;
            }
            ticks=session.Ticks;Now+=Dt;
            Particles.Step(Dt);
            for(int i=0;i<4;i++)Wheel(i);
            Body();Engine();Exhaust();
            int fell=Glass.Step(session.Rig.Solver);
            for(int p=0;fell!=0;p++,fell>>=1)if((fell&1)!=0)Shatter(p);
            if(Stress)Fill();
        }
        public static DrivingSurface SurfaceAt(RefinedSpatialRoad road,double x,double z)
        {
            var terrain=road?.Terrain;if(terrain==null)return DrivingSurface.Asphalt;
            float grip=terrain.DryGrip(x,z);
            if(terrain.Hills)return grip>SpatialMeadow.GrassGrip?DrivingSurface.Dirt:DrivingSurface.Grass;
            if(terrain.Racing&&grip<Circuit.GrassGrip)return DrivingSurface.Dirt;
            return grip>=1?DrivingSurface.Asphalt:DrivingSurface.Grass;
        }
        public static Vector3 Ground(RefinedSpatialRoad road,Vector3 from,out Vector3 normal)=>Ground(road,from.x,from.z,out normal,from.y);
        // Of several storeys the one under that height; the lowest when none is given.
        public static Vector3 Ground(RefinedSpatialRoad road,float x,float z,out Vector3 normal,float under=0)
        {
            normal=Vector3.up;
            if(road==null)return new Vector3(x,0,z);
            if(road.Terrain==null){var sample=road.At(new Vector3(x,0,z));normal=sample.Normal;return sample.Point;}
            double y=road.Terrain.Height(x,under,z,out double dx,out double dz);
            if(dx!=0||dz!=0)normal=new Vector3((float)-dx,1,(float)-dz).normalized;
            return new Vector3(x,(float)y,z);
        }
        // Zero while the tyre grips, one when it slides fully.
        public static float Slide(double forward,double lateral,double rim)
        {
            double slip=Math.Sqrt((rim-forward)*(rim-forward)+lateral*lateral);
            double share=slip/Math.Max(RefinedTireFriction.SpeedFloor,Math.Max(Math.Abs(forward),Math.Abs(rim)));
            return Mathf.Clamp01((float)((share-SlideStart)/(SlideFull-SlideStart)))*Mathf.Clamp01((float)(slip-SlowestSlide)/1.4f);
        }
        private void Wheel(int i)
        {
            var c=(RefinedSuspensionSupport.Corner)i;var rig=session.Rig;var slice=rig.LastTireSlice(c);
            var hub=rig.HubPosition(c);
            var ground=Ground(session.Road,hub,out var normal);
            float reach=rig.EffectiveTireRadius(c)+.03f;
            if(rig.IsWheelDetached(c)||!slice.Sampled||!slice.Attached||slice.Load<200||Vector3.Dot(hub-ground,normal)>reach)
            {levels[i]=0;touching[i]=false;Marks.Lift(i);return;}
            if(normal.y<.99999f)
                ground=Ground(session.Road,hub-normal*reach,out normal);
            double rim=slice.Radius*slice.DrivenSpin;
            // Short average: ABS lets go and grabs several times a second.
            levels[i]+=(Slide(slice.Forward,slice.Lateral,rim)-levels[i])*.25f;
            float level=levels[i];var surface=SurfaceAt(session.Road,ground.x,ground.z);
            touching[i]=true;under[i]=surface;
            // The loudest ground wins as soon as two wheels are on it.
            if(i==3){int dirt=0,grass=0;for(int k=0;k<4;k++)if(touching[k]){if(under[k]==DrivingSurface.Dirt)dirt++;else if(under[k]==DrivingSurface.Grass)grass++;}
                Under=dirt>1&&dirt>=grass?DrivingSurface.Dirt:grass>1?DrivingSurface.Grass:DrivingSurface.Asphalt;}
            float water=Water;var speed=rig.HubVelocity(c);var travel=speed-normal*Vector3.Dot(speed,normal);
            if(level>.05f&&travel.sqrMagnitude>.04f)Marks.Add(i,ground,normal,travel,level*(1-.7f*water),surface,Now);else Marks.Lift(i);
            float slip=(float)Math.Sqrt((rim-slice.Forward)*(rim-slice.Forward)+slice.Lateral*slice.Lateral);
            if(water>SprayFrom){Spray(i,c,ground,normal,travel,level,(water-SprayFrom)/(1-SprayFrom));return;}
            float rate=surface==DrivingSurface.Asphalt?(level>.1f?34*level*Mathf.Clamp01(slip/7):0):
                surface==DrivingSurface.Dirt?10*Mathf.Clamp01((travel.magnitude-4)/12)+26*level*Mathf.Clamp01(slip/4):
                16*level*Mathf.Clamp01(slip/4);
            // Damp ground neither smokes nor dusts.
            due[i]+=rate*(1-water/SprayFrom)*Dt;if(due[i]<1)return;
            due[i]-=1;
            bool smoke=surface==DrivingSurface.Asphalt;
            // Thrown along with the tread, then left behind by the car.
            var axis=rig.WheelHeading(c);
            var throwing=axis*(float)(-.12*(rim-slice.Forward))+speed*(smoke?.22f:.15f)+Vector3.up*(smoke?.7f:.5f)+Particles.Scatter()*.45f;
            Particles.Emit(smoke?EffectParticles.Kind.Smoke:EffectParticles.Kind.Dust,ground+normal*.1f+Particles.Scatter()*.06f,throwing,
                (smoke?1.5f:1.1f)+.9f*Particles.Next(),.16f,smoke?.95f:.85f,
                smoke?.12f+.34f*level:surface==DrivingSurface.Dirt?.16f+.3f*level:.1f+.16f*level,ground.y);
        }
        public RefinedSpatialRoad Road=>session.Road;
        // Water on the ground, 0 to 1; from here on the tyres throw it up.
        public float Water=>session.Road?.Terrain?.Wetness??0;
        private const float SprayFrom=.25f;
        // Water torn off the road: mist that hangs behind the wheels, more of it with speed.
        private void Spray(int i,RefinedSuspensionSupport.Corner c,Vector3 ground,Vector3 normal,Vector3 travel,float level,float water)
        {
            float pace=Mathf.Clamp01((travel.magnitude-3)/22);
            due[i]+=(26*pace+14*level)*water*Dt;if(due[i]<1)return;due[i]-=1;
            var axis=session.Rig.WheelHeading(c);
            Particles.Emit(EffectParticles.Kind.Spray,ground+normal*.12f-axis*.2f+Particles.Scatter()*.08f,travel*(.35f+.2f*Particles.Next())+Vector3.up*(.7f+1.3f*pace)+Particles.Scatter()*(.3f+.5f*pace),
                .45f+.55f*Particles.Next(),.14f,1.1f+.9f*pace,(.05f+.17f*pace+.08f*level)*(.4f+.6f*water),ground.y);
        }
        private void Body()
        {
            var solver=session.Rig.Solver;var model=session.Rig.Model;var road=session.Road;
            // On maps the ground carries the body outside the solver, without a
            // record per part. Work it out again for the few parts that touch.
            bool terrain=road!=null&&road.UseBodyTerrainContact&&session.LastTick.BodyTerrainHits>0;
            sparksLeft=SparksPerTick;
            for(int i=0;i<impulses.Length;i++)
            {
                var total=Contact(solver,i);var push=total-impulses[i];impulses[i]=total;
                var before=speeds[i];var now=solver.Velocity(i);speeds[i]=now;
                if(push.sqrMagnitude>0)Scrape(solver.Position(i),model.Node(i).Radius,before,push);
                if(!terrain)continue;
                var at=solver.Position(i);float radius=model.Node(i).Radius;
                if(at.y-radius>Ground(road,at,out _).y+.1f)continue;
                push=SpatialBodyTerrainContact.Evaluate(at,now,model.Node(i).Mass,radius,road.ContactAt(at),Dt/4,road.BodyTerrainFriction).Impulse*4;
                if(push.sqrMagnitude>0)Scrape(at,radius,now,push);
            }
        }
        private void Scrape(Vector3 at,float radius,Vector3 speed,Vector3 push)
        {
            float pace=speed.magnitude,work=push.magnitude*pace;
            if(pace<SlowestSpark||work<WeakestSpark)return;
            var n=push.normalized;at-=n*radius;
            var ground=Ground(session.Road,at,out _);
            bool onGround=at.y<ground.y+.06f&&n.y>.5f;
            bool soft=onGround?SurfaceAt(session.Road,at.x,at.z)!=DrivingSurface.Asphalt:Wood(at);
            sparkDue+=Math.Min(SparksPerContact,work*SparksPerJoule);
            int count=Math.Min((int)sparkDue,sparksLeft);sparkDue-=(int)sparkDue;if(count<=0)return;
            sparksLeft-=count;
            var slide=speed-n*Vector3.Dot(speed,n);
            if(soft)
            {
                // Soil and bark fly instead.
                for(int k=0;k<count;k+=4)
                    Particles.Emit(EffectParticles.Kind.Dust,at,slide*.3f+n*.8f+Particles.Scatter()*(.5f+.05f*pace),.9f+.8f*Particles.Next(),.2f,.9f,.35f,ground.y);
                return;
            }
            SparkCount+=count;
            for(int k=0;k<count;k++)
                Particles.Emit(EffectParticles.Kind.Spark,at+Particles.Scatter()*.05f,
                    slide*(.25f+.6f*Particles.Next())+n*(1+2.5f*Particles.Next())+Particles.Scatter()*(1.2f+.22f*pace)+Vector3.up*(1.6f*Particles.Next()),
                    .2f+.65f*Particles.Next(),.0022f+.0024f*Particles.Next(),0,.6f+.4f*Particles.Next(),ground.y+.01f);
        }
        public Vector3 Middle=>session.Center;
        public Vector3 Velocity=>session.Rig.Momentum()/session.Rig.TotalMass;
        public float Fire=>session.Harm==null?0:session.Harm.Fire;
        // Middle of the engine.
        public Vector3 Hearth { get; private set; }
        private float fumeDue,flameDue;
        private void Engine()
        {
            var harm=session.Harm;if(harm==null||harm.Level<EngineHarm.SteamFrom)return;
            var solver=session.Rig.Solver;var at=Vector3.zero;var speed=Vector3.zero;const int first=IntegratedPowertrainChassis.EngineStart;
            for(int i=first;i<first+8;i++){at+=solver.Position(i)*.125f;speed+=solver.Velocity(i)*.125f;}
            Hearth=at;var a=session.Rig.Attitude();var right=Vector3.Cross(a.Up,a.Forward).normalized;float fire=harm.Fire;
            // Out along the edges of the bonnet and through the grille.
            Vector3 Out(float wide)=>at+a.Up*(.28f+.12f*Particles.Next())+a.Forward*(.55f*(Particles.Next()-.25f))+right*(wide*(2*Particles.Next()-1));
            // In the wind of a moving car it tears off sooner.
            float pace=speed.magnitude,thin=1/(1+pace*.06f);
            fumeDue+=(7*harm.Steam+9*harm.Smoke+10*fire)*(1+pace*.05f)*Dt;
            while(fumeDue>=1)
            {
                fumeDue--;bool dark=Particles.Next()*(harm.Steam+harm.Smoke*1.4f+fire*3)>harm.Steam*.8f;
                float shade=dark?Mathf.Clamp01(.45f+.3f*harm.Smoke+.25f*fire+.1f*Particles.Next()):.08f*Particles.Next();
                Particles.Emit(EffectParticles.Kind.Fume,Out(.42f)+a.Up*(.5f*fire),speed*.55f+Vector3.up*(dark?.9f+1.3f*fire:1.1f)+Particles.Scatter()*.22f,
                    (dark?3.6f+2.6f*fire:1.9f)*(.8f+.4f*Particles.Next())*(.5f+.5f*thin),.12f+.12f*fire,(dark?.42f:.34f)+.2f*fire,(dark?.30f+.3f*harm.Smoke:.10f+.2f*harm.Steam)*(.6f+.4f*thin),0,shade);
            }
            if(fire<=0)return;
            flameDue+=(16+80*fire)*Dt;
            while(flameDue>=1)
            {
                flameDue--;var from=Out(.18f+.38f*fire)-a.Up*.08f;
                Particles.Emit(EffectParticles.Kind.Flame,from,speed*.8f+Vector3.up*(.3f+.9f*fire)+Particles.Scatter()*.25f,.28f+.42f*Particles.Next()*(.5f+.5f*fire),.07f+.13f*fire*(.5f+Particles.Next()),.10f,.45f+.3f*Particles.Next(),0);
                if(Particles.Next()<.05f*fire)Particles.Emit(EffectParticles.Kind.Spark,from,speed*.7f+Vector3.up*(2+2*Particles.Next())+Particles.Scatter()*.8f,.5f+.7f*Particles.Next(),.002f,0,.7f,at.y-1);
            }
        }
        // Of the air outside, degrees: breath of the exhaust shows when it is cold.
        public static float AirOutside=20;
        private float breathDue;
        private void Exhaust()
        {
            float cold=Mathf.Clamp01((13-AirOutside)/16);if(cold<=0||!session.Powertrain.EngineOn||session.Harm!=null&&session.Harm.Level>=EngineHarm.SteamFrom)return;
            var a=session.Rig.Attitude();var velocity=session.Rig.Momentum()/session.Rig.TotalMass;float pace=velocity.magnitude;breathDue+=(9+10*Mathf.Clamp01(pace/8))*cold*Mathf.Clamp01(1.4f-pace/16)*Dt;if(breathDue<1)return;breathDue-=1;
            var right=Vector3.Cross(a.Up,a.Forward).normalized;float side=Particles.Next()<.5f?-1:1;var at=session.Center-a.Forward*2.35f+right*(.58f*side)-a.Up*.32f;at.y=Math.Max(at.y,Ground(session.Road,at,out _).y+.18f);
            Particles.Emit(EffectParticles.Kind.Fume,at,velocity*.75f-a.Forward*(1.1f+.9f*Particles.Next())+Particles.Scatter()*.14f,(.7f+.7f*Particles.Next())*(.6f+.4f*cold),.05f,.42f,.17f*cold,0,0);
        }
        // Tree trunks are the thin solids of the meadow.
        private bool Wood(Vector3 at)
        {
            var field=session.ObstacleField;
            if(field==null||session.Road?.Terrain?.Hills!=true||field.Select(at.x,at.z,.3f,nearby)==0)return false;
            var box=field.Box(nearby[0]);return box.Max.x-box.Min.x<.7f;
        }
        private void Shatter(int pane)
        {
            var solver=session.Rig.Solver;var speed=Glass.Speed(pane);
            var center=Glass.Point(pane,.5f,.5f,solver);var middle=session.Center;
            var outward=center-middle;outward.y=0;outward=outward.normalized;
            float floor=Ground(session.Road,center,out _).y+.012f;
            for(int k=0;k<46;k++)
                Particles.Emit(EffectParticles.Kind.Glass,Glass.Point(pane,.05f+.9f*Particles.Next(),.05f+.9f*Particles.Next(),solver),
                    speed*(.7f+.3f*Particles.Next())+outward*(.4f+1.4f*Particles.Next())+Particles.Scatter()*.8f,
                    4+3*Particles.Next(),.005f+.011f*Particles.Next(),0,.5f+.5f*Particles.Next(),floor);
        }
        private void Fill()
        {
            var c=session.Center;
            for(int k=0;k<4;k++)
            {
                var at=c+new Vector3(3*(Particles.Next()-.5f),0,3*(Particles.Next()-.5f));
                Particles.Emit(EffectParticles.Kind.Smoke,at,Vector3.up,3.3f,.2f,.9f,.3f,0);
                Particles.Emit(EffectParticles.Kind.Spark,at,Particles.Scatter()*4,1,.01f,0,1,0);
                Particles.Emit(EffectParticles.Kind.Glass,at,Particles.Scatter(),1,.02f,0,1,0);
                Marks.Lift(k);
                var ground=Ground(session.Road,at,out var normal);
                Marks.Add(k,ground,normal,Vector3.forward,.5f,DrivingSurface.Asphalt,Now);
            }
        }
    }
}
