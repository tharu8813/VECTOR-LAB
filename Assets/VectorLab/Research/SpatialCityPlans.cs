using System;

namespace VectorLab.Research
{
    // The towns there are. Only one of them is laid out at a time, since the wheels, the
    // drawing and the traffic all ask the same kerbs.
    public static partial class SpatialCity
    {
        // Town is the small town with its old centre; Seoul has boulevards of ten lanes between towers.
        public enum Plan { Town, Seoul }
        // Lanes of the wide roads of Seoul are narrower than those of the town.
        public const double CityLane=3.3,WidePavement=6;
        public static Plan Current{get;private set;}
        public static bool Seoul=>Current==Plan.Seoul;
        // The middle of the town, to tell on which side of it something lies.
        public static double MiddleX=>plan.MiddleX;
        public static double MiddleZ=>plan.MiddleZ;
        private static int ringLanes;
        private static Layout plan;

        private sealed class Layout
        {
            public double[] X,Z;
            public Road[] KindX,KindZ;
            public int AvenueX,AvenueZ,HomesEnd,RingLanes=2;
            public double MiddleX,MiddleZ;
            // Is there a street on the line i in x between the lines k and k+1 in z, or on the line j in z?
            public Func<int,int,bool> HasZ,HasX;
            public Func<int,int,District> Use;
            public Func<int,int,double> Walk;
            // Side and line of every street that goes on to the ring.
            public (int Side,int Line)[] Gates;
            // Corners of the ring road and the radius of the bend that replaces each.
            public double[,] Course;
            // Signals wherever two streets of two lanes each way and more meet.
            public bool Wide;
        }

        static SpatialCity(){Choose(Plan.Town);}
        // Everything that was asked from the town before is out of date afterwards.
        public static void Use(Plan next)
        {
            if(next==Current)return;
            Choose(next);SpatialCityParking.Relay();SpatialCityVenues.Forget();SpatialCityStation.Relay();SpatialCityPlaces.Forget();SpatialCityScenery.Forget();
        }
        private static void Choose(Plan next)
        {
            Current=next;plan=next==Plan.Seoul?SeoulPlan():TownPlan();ringLanes=plan.RingLanes;
            RoadX=plan.X;RoadZ=plan.Z;kindX=plan.KindX;kindZ=plan.KindZ;AvenueX=plan.AvenueX;AvenueZ=plan.AvenueZ;HomesEnd=plan.HomesEnd;LayOut();
        }

        private static Layout TownPlan()
        {
            const int homes=5,centre=9;
            var kindZ=new[]{Road.Street,Road.Lane,Road.Bays,Road.Lane,Road.Avenue,Road.Lane,Road.Bays,Road.Lane,Road.Street};
            return new Layout
            {
                X=new[]{-489.25,-427.25,-366.25,-304.25,-243.25,-185.25,-95.25,-5.25,84.75,174.75,294.75,414.75,534.75},
                Z=new double[]{-190,-130,-70,-5,60,120,180,240,300},
                KindX=new[]{Road.Street,Road.Lane,Road.Lane,Road.Street,Road.Lane,Road.Street,Road.Bays,Road.Avenue,Road.Bays,Road.Street,Road.Street,Road.Bays,Road.Street},
                KindZ=kindZ,AvenueX=7,AvenueZ=4,HomesEnd=homes,MiddleX=23,MiddleZ=55,
                HasZ=(i,k)=>!(i==1&&k==2||i==4&&k==5||i==11&&(k==4||k==5)),
                HasX=(j,k)=>(kindZ[j]!=Road.Lane||k<homes)&&!(j==7&&k==0),
                Use=(i,j)=>
                {
                    if(i<homes)return j==2&&i<2?District.School:j==5&&i>2?District.Garden:i==0&&j>5?District.Estate:District.Homes;
                    if(i<centre)return i==6&&(j==4||j==5)?District.Park:i==8&&j>5||i==5&&j<2?District.Estate:District.Centre;
                    return i>9&&(j==4||j==5)?District.Park:i==11&&j>5?District.Estate:District.Offices;
                },
                Walk=(i,j)=>i<homes?NarrowPavement:PavementWidth,
                Gates=new[]{(1,7),(1,3),(3,7),(3,10),(0,4),(2,4)},
                Course=new double[,]{{-615,-272,130},{-200,-272,220},{-100,-325,220},{95,-325,220},{205,-270,220},{660,-270,130},{660,250,170},{560,400,150},{185,400,220},{80,360,220},{-95,360,220},{-200,415,220},{-615,415,130}}
            };
        }

        // Two boulevards of ten lanes cross in the middle, roads of six lanes run around the quarters
        // between them, and narrow streets with shops and homes fill these.
        private static Layout SeoulPlan()
        {
            // The outer one of five lanes lies at x=0, where the car starts.
            const double start=-4.5*CityLane;
            return new Layout
            {
                X=new[]{-505,-410,-315,-215,-115,start,90,185,285,385,490},
                Z=new double[]{-345,-250,-155,-60,110,205,300,395},
                KindX=new[]{Road.Avenue,Road.Lane,Road.Main,Road.Bays,Road.Lane,Road.Boulevard,Road.Lane,Road.Bays,Road.Main,Road.Lane,Road.Avenue},
                KindZ=new[]{Road.Avenue,Road.Lane,Road.Main,Road.Lane,Road.Boulevard,Road.Bays,Road.Main,Road.Avenue},
                AvenueX=5,AvenueZ=4,HomesEnd=0,RingLanes=3,MiddleX=-7,MiddleZ=25,Wide=true,
                // Room for flats in the south west and a park in the north east.
                HasZ=(i,k)=>!(i==1&&k<2||i==9&&(k==4||k==5)),
                HasX=(j,k)=>!(j==1&&k<2||j==5&&k>7),
                Use=(i,j)=>
                {
                    if(i>7&&(j==4||j==5))return District.Park;
                    if(i<2&&j<2||i==9&&j<2||i==0&&(j==3||j==4||j==6)||i>7&&j==6)return District.Estate;
                    if(i==8&&j==1)return District.School;if(i==2&&j==5)return District.Garden;
                    if(i==4||i==5||(j==3||j==4)&&i<9)return District.Towers;
                    if(i<2||(i==2||i==3)&&j==0)return District.Homes;
                    return j==6||i>7?District.Offices:District.Centre;
                },
                Walk=(i,j)=>i==4||i==5||(j==3||j==4)&&i>0&&i<8||i==8&&j==3?WidePavement:i<2&&(j==2||j==5)||i==1&&j==6||(i==2||i==3)&&j==0?NarrowPavement:PavementWidth,
                Gates=new[]{(1,5),(1,2),(3,5),(3,8),(0,4),(2,4)},
                Course=new double[,]{{-650,-440,150},{-230,-440,240},{-130,-480,240},{70,-480,240},{170,-440,240},{640,-440,150},{640,300,180},{560,490,150},{170,490,240},{70,450,240},{-130,450,240},{-230,490,240},{-650,490,150}}
            };
        }
    }
}
