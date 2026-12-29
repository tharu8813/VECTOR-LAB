using System;

namespace VectorLab.Research
{
    // The towns there are. Only one of them is laid out at a time, since the wheels, the
    // drawing and the traffic all ask the same kerbs.
    public static partial class SpatialCity
    {
        // Seoul is the city of the game: boulevards of ten lanes between towers, and the old town beside it.
        // Town is that old town alone, kept as a small place for the checks.
        public enum Plan { Town, Seoul }
        // Lanes of the wide roads of Seoul are narrower than those of the town.
        public const double CityLane=3.3,WidePavement=6;
        public static Plan Current{get;private set;}
        public static bool Seoul=>Current==Plan.Seoul;
        // The great centre with the station, the city hall, the square and the palace gate: more people and cars than anywhere else.
        public static bool Downtown(double x,double z)=>Seoul&&x>1640&&x<2120&&z>-240&&z<240;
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
            // Whoever is still laying out a part of the town before finishes that first.
            lock(TownLock.Key())
            {
                if(next==Current)return;
                Choose(next);SpatialCityParking.Relay();SpatialCityVenues.Forget();SpatialCityStation.Relay();SpatialCityPlaces.Forget();SpatialCityScenery.Forget();
            }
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

        // The one big city. In the west and the middle two boulevards of ten lanes cross, roads of six lanes run around the quarters
        // between them, and narrow streets with shops and homes fill these. East of it, along the same boulevard, lies the old town with
        // its lanes, its shopping streets and its offices, and south of that a new quarter. Beyond the old town a third boulevard runs
        // from the great station in the south, past the city hall and the square, to the gate of the palace.
        private const int OldFrom=10,OldTo=22;
        private const double OldEdge=490,OldEnd=1518.75,OldSouth=-155;
        private static Layout SeoulPlan()
        {
            // The outer one of five lanes lies at x=0, where the car starts.
            const double start=-4.5*CityLane;
            // Lines in z: streets of the middle, of the old town, or of both.
            var z=new double[]{-345,-250,-155,-60,25,110,176,205,232,300,395};
            bool Middle(int j)=>j!=4&&j!=6&&j!=8;bool Old(int j)=>j>1&&j!=7;
            var kindX=new[]{Road.Avenue,Road.Lane,Road.Main,Road.Bays,Road.Lane,Road.Boulevard,Road.Lane,Road.Bays,Road.Main,Road.Lane,Road.Avenue,
                Road.Lane,Road.Lane,Road.Street,Road.Lane,Road.Street,Road.Bays,Road.Avenue,Road.Bays,Road.Street,Road.Street,Road.Bays,Road.Street,
                Road.Main,Road.Bays,Road.Boulevard,Road.Bays,Road.Main,Road.Street,Road.Avenue};
            return new Layout
            {
                X=new[]{-505,-410,-315,-215,-115,start,90,185,285,385,490,556.75,617.75,679.75,740.75,798.75,888.75,978.75,1068.75,1158.75,1278.75,1398.75,1518.75,1640,1760,1880,2000,2120,2240,2340},
                Z=z,KindX=kindX,
                KindZ=new[]{Road.Avenue,Road.Lane,Road.Main,Road.Bays,Road.Street,Road.Boulevard,Road.Lane,Road.Bays,Road.Bays,Road.Main,Road.Avenue},
                AvenueX=5,AvenueZ=5,HomesEnd=15,RingLanes=3,MiddleX=(-650+2490)*.5,MiddleZ=25,Wide=true,
                HasZ=(i,k)=>
                {
                    // Room for flats in the south west and a park in the north east of the middle.
                    if(i<OldFrom)return !(i==1&&k<2||i==9&&z[k]>=110&&z[k]<300);
                    // The station, the palace and the university are larger than a block.
                    if(i>OldTo)return !(i==24&&k<2||i==25&&k>4||i==28&&k<2);
                    // The new quarter has wider blocks; the school, the garden and the park of the old town reach over a street.
                    if(k<2)return i!=11&&i!=13&&i!=15;
                    return !(i==11&&k==2||i==14&&k==8||i==21&&(k==5||k==6||k==7));
                },
                HasX=(j,k)=>k>=OldTo?j!=4&&j!=6&&j!=7&&!(j==1&&(k<25||k>26)||(k==24||k==25)&&(j==8||j==9)||j==9&&k==27):k<OldFrom?Middle(j)&&!(j==1&&k<2||j==7&&k>7):j<2?true:Old(j)&&!(j==6&&k>=15),
                Use=(i,j)=>
                {
                    double at=(z[j]+z[j+1])*.5;
                    if(i>=OldTo)
                    {
                        // Seen from the south: two rows, one, the two at the boulevard as one, and three in the north.
                        int step=j<2?j:j==2?2:j<5?3:j<8?4:j==8?5:6;
                        switch(i)
                        {
                            case 22:return new[]{District.School,District.School,District.Centre,District.Towers,District.Centre,District.Homes,District.Estate}[step];
                            case 23:return new[]{District.Landmark,District.Landmark,District.Towers,District.Towers,District.Centre,District.Centre,District.Offices}[step];
                            case 24:return step==2?District.Towers:District.Landmark;
                            case 25:return step==0?District.Offices:step<3?District.Towers:District.Landmark;
                            case 26:return new[]{District.Estate,District.Centre,District.Towers,District.Towers,District.Park,District.Homes,District.Homes}[step];
                            case 27:return new[]{District.School,District.School,District.Centre,District.Centre,District.Garden,District.School,District.School}[step];
                            default:return new[]{District.School,District.School,District.Homes,District.Estate,District.School,District.Estate,District.Homes}[step];
                        }
                    }
                    if(i>=OldFrom)
                    {
                        int o=i-OldFrom;
                        // South of the old town as well everybody has a green place near: a garden between the flats, a park among the offices.
                        if(j==1&&(o==4||o==5))return District.Garden;if(j==1&&o==10)return District.Park;if(j<2)return o<2||o==5||o==4||o>10?District.Estate:o==6||o==7?District.Centre:o<4?District.Homes:District.Offices;
                        if(o<5)return j==2&&o<2?District.School:j==8&&o>2?District.Garden:j==9||j==2?District.Estate:District.Homes;
                        if(o<9)return o==6&&at>110&&at<232?District.Park:o==8&&at>300||o==5&&j==2?District.Estate:District.Centre;
                        return o>9&&at>110&&at<232?District.Park:o==11&&at>232?District.Estate:District.Offices;
                    }
                    // The rows of the middle: south, second, third, along the boulevard on both sides, and two in the north.
                    int row=at<-250?0:at<-155?1:at<-60?2:at<110?3:at<205?4:at<300?5:6;
                    if(i>7&&(row==4||row==5))return District.Park;
                    // And in the south: at the boulevard, beside the school, and a garden among the small houses.
                    if((i==5||i==9)&&row==1)return District.Park;if(i==2&&row==0)return District.Garden;
                    if(i<2&&row<2||i==9&&row<2||i==0&&(row==3||row==4||row==6)||i>7&&row==6)return District.Estate;
                    if(i==8&&row==1)return District.School;if(i==2&&row==5)return District.Garden;
                    if(i==4||i==5||(row==3||row==4)&&i<9)return District.Towers;
                    if(i<2||(i==2||i==3)&&row==0)return District.Homes;
                    return row==6||i>7?District.Offices:District.Centre;
                },
                Walk=(i,j)=>
                {
                    double at=(z[j]+z[j+1])*.5;if(i>=OldTo)return j>1&&j<5&&i>21&&i<27||i==24||i==25||i==23&&j<2?WidePavement:(i==26||i==28)&&j>7||i==28&&j==2||i==22&&j==8?NarrowPavement:PavementWidth;if(i>=OldFrom)return i<15&&j>1?NarrowPavement:PavementWidth;
                    int row=at<-250?0:at<-155?1:at<-60?2:at<110?3:at<205?4:at<300?5:6;
                    return i==4||i==5||(row==3||row==4)&&i>0&&i<8||i==8&&row==3?WidePavement:i<2&&(row==2||row==5)||i==1&&row==6||(i==2||i==3)&&row==0?NarrowPavement:PavementWidth;
                },
                Gates=new[]{(1,5),(1,2),(1,13),(1,17),(1,23),(1,27),(3,5),(3,8),(3,17),(3,21),(3,25),(0,5),(0,2),(2,5)},
                Course=new double[,]{{-650,-440,150},{-230,-440,240},{-130,-480,240},{70,-480,240},{170,-440,240},{730,-440,240},{830,-480,240},{1130,-480,240},{1230,-440,240},{1650,-440,240},{1750,-480,240},{2010,-480,240},{2110,-440,240},{2490,-440,150},
                    {2490,300,180},{2410,490,150},{2030,490,240},{1930,450,240},{1830,450,240},{1730,490,240},{1220,490,240},{1120,450,240},{880,450,240},{780,490,240},{170,490,240},{70,450,240},{-130,450,240},{-230,490,240},{-650,490,150}}
            };
        }
        // Does this block belong to the old town in the east of the city? It is built as that was before both became one.
        public static bool OldTown(Block b)=>!Seoul||b.I0>=OldFrom&&b.I0<OldTo&&b.J0>1;
        public static bool OldTown(double x,double z)=>!Seoul||x>OldEdge+1&&x<OldEnd+1&&z>=OldSouth-1;
        // The first line in x of the old town, and its avenue.
        public static int OldLine=>Seoul?OldFrom:0;
        public static int OldAvenue=>OldLine+7;
        // Around these the places to go to gather.
        public static (double X,double Z)[] Hearts=>Seoul?new[]{(-7.0,25.0),(960.0,70.0),(1760.0,90.0)}:new[]{(plan.MiddleX,plan.MiddleZ)};
    }
}
