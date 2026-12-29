using System;

namespace VectorLab.Research
{
    // Ground of a map: a smooth height field plus grip per area, in world
    // coordinates and double precision so it stays exact far from the start.
    // A height field has no overhangs; walls and poles stay solid boxes.
    public sealed class SpatialTerrain
    {
        // Straight ramp along +Z: up, level top, down, with rounded corners
        // and sloped sides. Slopes stay below 1 so a tire can touch every face.
        public sealed class Ramp
        {
            public readonly double CenterX,HalfWidth,StartZ,Height,UpLength,TopLength,DownLength;
            public const double Skirt=1.6;
            private readonly double upRound,downRound;
            public double EndZ=>StartZ+UpLength+TopLength+DownLength;
            public double MinX=>CenterX-HalfWidth-Skirt;
            public double MaxX=>CenterX+HalfWidth+Skirt;
            public double MinZ=>StartZ-upRound*.5;
            public double MaxZ=>EndZ+downRound*.5;
            public Ramp(double centerX,double halfWidth,double startZ,double height,double upLength,double topLength,double downLength)
            {
                if(!(halfWidth>=.3&&halfWidth<=50&&height>0&&height<=3&&topLength>=.5&&height/upLength<=.8&&height/downLength<=.8&&
                    height*1.5/Skirt<=1.6&&Math.Abs(centerX)<=10000&&Math.Abs(startZ)<=10000&&upLength<=1000&&topLength<=1000&&downLength<=1000))
                    throw new ArgumentException("Invalid ramp");
                CenterX=centerX;HalfWidth=halfWidth;StartZ=startZ;Height=height;UpLength=upLength;TopLength=topLength;DownLength=downLength;
                // Rounded corners must not overlap.
                upRound=Math.Min(2,Math.Min(upLength,topLength));downRound=Math.Min(2,Math.Min(downLength,topLength));
            }
            // Integral of a slope that grows from 0 to 1 across the rounding.
            private static double Rise(double u,double round,out double slope)
            {
                double half=round*.5;
                if(u<=-half){slope=0;return 0;}
                if(u>=half){slope=1;return u;}
                slope=(u+half)/round;return (u+half)*(u+half)/(2*round);
            }
            internal double At(double x,double z,out double dx,out double dz)
            {
                dx=dz=0;
                if(x<=MinX||x>=MaxX||z<=MinZ||z>=MaxZ)return 0;
                double up=Height/UpLength,down=Height/DownLength,topZ=StartZ+UpLength,fallZ=topZ+TopLength;
                double y=up*(Rise(z-StartZ,upRound,out double a)-Rise(z-topZ,upRound,out double b))-
                    down*(Rise(z-fallZ,downRound,out double c)-Rise(z-EndZ,downRound,out double d));
                double slope=up*(a-b)-down*(c-d);
                double side=Math.Abs(x-CenterX)-HalfWidth;
                if(side<=0){dz=slope;return y;}
                double t=1-side/Skirt,weight=t*t*(3-2*t);
                dx=-Math.Sign(x-CenterX)*y*6*t*(1-t)/Skirt;dz=slope*weight;
                return y*weight;
            }
        }
        public readonly struct Area
        {
            public readonly double MinX,MaxX,MinZ,MaxZ;
            public Area(double minX,double maxX,double minZ,double maxZ){MinX=minX;MaxX=maxX;MinZ=minZ;MaxZ=maxZ;}
            public bool Contains(double x,double z)=>x>=MinX&&x<=MaxX&&z>=MinZ&&z<=MaxZ;
        }
        public const float GrassGrip=.5f;
        private readonly Ramp[] ramps;
        private readonly Area[] paved;
        private readonly float offGrip;
        public int RampCount=>ramps.Length;
        public Ramp RampAt(int i)=>ramps[i];
        // Without paved areas everything has full grip.
        public SpatialTerrain(Ramp[] ramps=null,Area[] paved=null,float offPavementGrip=GrassGrip)
        {
            if(!(offPavementGrip>=0&&offPavementGrip<=2))throw new ArgumentException("Invalid terrain grip");
            this.ramps=ramps==null?Array.Empty<Ramp>():(Ramp[])ramps.Clone();
            this.paved=paved==null?Array.Empty<Area>():(Area[])paved.Clone();offGrip=offPavementGrip;
            for(int i=0;i<this.ramps.Length;i++)
            {
                if(this.ramps[i]==null)throw new ArgumentException("Null ramp");
                for(int j=0;j<i;j++)
                    if(this.ramps[i].MinX<this.ramps[j].MaxX&&this.ramps[j].MinX<this.ramps[i].MaxX&&
                        this.ramps[i].MinZ<this.ramps[j].MaxZ&&this.ramps[j].MinZ<this.ramps[i].MaxZ)
                        throw new ArgumentException("Overlapping ramps");
            }
        }
        public bool Hills { get; }
        // Flat streets with raised pavements.
        public bool City { get; }
        // Hills with the racing circuit on them.
        public bool Racing { get; }
        private SpatialTerrain(bool hills,bool city,bool racing=false):this(){Hills=hills;City=city;Racing=racing;}
        public static SpatialTerrain CreateMeadow()=>new SpatialTerrain(true,false);
        public static SpatialTerrain CreateCity()=>new SpatialTerrain(false,true);
        public static SpatialTerrain CreateCircuit()=>new SpatialTerrain(false,false,true);
        // Height, slope and a curvature bound that hold within reach of a
        // point. False near a ramp, whose corners are too sharp to bound.
        public bool TryLocalPlane(double x,double z,double reach,out double y,out double dx,out double dz,out double curvature)
        {
            y=dx=dz=curvature=0;
            foreach(var ramp in ramps)
                if(x+reach>ramp.MinX&&x-reach<ramp.MaxX&&z+reach>ramp.MinZ&&z-reach<ramp.MaxZ)return false;
            if(Hills){y=SpatialMeadow.Height(x,z,out dx,out dz);curvature=SpatialMeadow.MaxCurvature;}
            if(Racing){curvature=Circuit.MaxCurvature;return Circuit.TryPlane(x,z,reach,out y,out dx,out dz);}
            if(City)return SpatialCity.TryLevel(x,z,reach,out y);
            return true;
        }
        // The ground under something at height y; only the town has more than one.
        public double Height(double x,double y,double z,out double dx,out double dz)=>City?SpatialCity.Height(x,y,z,out dx,out dz):Height(x,z,out dx,out dz);
        public double Height(double x,double z,out double dx,out double dz)
        {
            if(Hills)return SpatialMeadow.Height(x,z,out dx,out dz);
            if(City)return SpatialCity.Height(x,z,out dx,out dz);
            if(Racing)return Circuit.Height(x,z,out dx,out dz);
            foreach(var ramp in ramps)
            {
                double y=ramp.At(x,z,out dx,out dz);
                if(y!=0||dx!=0||dz!=0)return y;
            }
            dx=dz=0;return 0;
        }
        // Rain takes a good quarter of the grip away, on the road as well as beside it.
        public const float WetShare=.70f;
        // Standing water takes more of it, up to this depth. An approximation for wet ground: nothing here
        // depends on the speed, and there is no measured aquaplaning behind it.
        public const float StandingShare=.62f,StandingFull=5;
        // Water on the ground, 0 dry to 1 soaked: a film everywhere, the hollows and the gutters.
        // The first thin film already costs the most.
        private float film,hollows,gutters;
        // The same water everywhere, or how wet the ground is on the whole.
        public float Wetness{get=>Math.Max(film,.3f*hollows);set{film=Unit(value);hollows=gutters=0;}}
        public bool Wet{get=>film>0||hollows>0||gutters>0;set=>Wetness=value?1:0;}
        public void Soak(float film,float hollows,float gutters){this.film=Unit(film);this.hollows=Unit(hollows);this.gutters=Unit(gutters);}
        private static float Unit(float x)=>x>0?Math.Min(1,x):0;
        public static float GripShare(float wetness)=>wetness<=0?1:wetness>=1?WetShare:1-(1-WetShare)*wetness*(2-wetness);
        // Standing water at a place, mm, without the film: the same water that the picture of the road shows.
        public float Standing(double x,double z)
        {
            float deep=0;
            if(hollows>0&&!City)deep=GroundWater.HollowDepth*GroundWater.Filled(Hills?GroundWater.Dirt(x,z):DryGrip(x,z)>=1?GroundWater.Asphalt(x,z):0,hollows);
            if(City&&(hollows>0||gutters>0))
            {
                double kerb=SpatialCity.Curb(x,z,out _,out _);if(kerb<=0)return 0;
                deep=GroundWater.HollowDepth*GroundWater.Filled(GroundWater.Asphalt(x,z),hollows);
                if(kerb<GroundWater.GutterWidth)deep=GroundWater.GutterDepth*GroundWater.Filled(GroundWater.Gutter(kerb),gutters);
            }
            return deep;
        }
        // All water at a place, mm.
        public float Water(double x,double z)=>GroundWater.FilmDepth*film+(hollows>0||gutters>0?Standing(x,z):0);
        // Of dry grip: the film first, then what stands on top of it.
        public static float GripShare(float film,float standing)
        {float all=GripShare(film),t=Unit(standing/StandingFull);return t<=0?all:all+(StandingShare-all)*t*(2-t);}
        public float Grip(double x,double z)
        {
            float dry=DryGrip(x,z);if(hollows<=0&&gutters<=0)return film>0?dry*GripShare(film):dry;
            return dry*GripShare(film,Standing(x,z));
        }
        public float DryGrip(double x,double z)
        {
            if(Hills)return SpatialMeadow.Grip(x,z);
            if(Racing)return Circuit.Grip(x,z);
            if(City&&OuterLand.Beyond(x,z))return OuterLand.Grip(x,z);
            if(paved.Length==0)return 1;
            foreach(var area in paved)if(area.Contains(x,z))return 1;
            return offGrip;
        }
    }
}
