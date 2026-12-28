using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The station between the street and the trains: the stairs, the passages at their feet, and the hall with machines, gates,
    // offices, toilets and a row of shops.
    public sealed partial class ShopRooms
    {
        // The shops of the hall from left to right, along its back wall.
        public const float StallsFrom=24,StallFront=11.6f;
        public static readonly (float X0,float X1,Fit Fit)[] Stalls={(24,29.4f,Fit.Convenience),(29.4f,33.6f,Fit.Bakery),(33.6f,37.8f,Fit.Cafe),(37.8f,42,Fit.Snacks)};
        // Which shop somebody in the hall is at, those at its tables too; -1 for none.
        public static int StallAt(float x,float z){if(z<StallFront-2.9f)return -1;for(int i=0;i<Stalls.Length;i++)if(x>=Stalls[i].X0&&x<Stalls[i].X1)return i;return -1;}

        // The stairs seen from the front edge of the roof; zero is the pavement and all of it lies below.
        private void MetroWay()
        {
            const float deep=SpatialCityEntrances.Deep,from=SpatialCityEntrances.From,to=SpatialCityEntrances.To,open=SpatialCityEntrances.Open,end=SpatialCityEntrances.End,lid=SpatialCityEntrances.Lid,head=deep-SpatialCityEntrances.High;
            // Daylight falls in from the street, lamps shine at the foot.
            ghost=true;ambient=.42f;lamps.Clear();foreach(float z in new[]{.6f,2.8f,5.0f})lamps.Add(new Vector3(W*.5f,1.6f-z*.35f,z));foreach(float x in new[]{W*.3f,W*.7f}){lamps.Add(new Vector3(x,-lid-.05f,8.2f));lamps.Add(new Vector3(x,-head-.05f,end+1));}lamps.Add(new Vector3(W*.5f,-2.0f,7.0f));
            const int steps=29;const float rise=deep/steps,run=(to-from)/steps;
            for(int i=0;i<steps;i++)
            {
                float z=from+i*run,y=-i*rise-.002f,z1=z+run;Face(new Vector3(0,y,z),new Vector3(0,y,z1),new Vector3(W,y,z1),new Vector3(W,y,z),Vector3.up,Cell(11).Cut(0,0,1,.25f),1.05f);
                Face(new Vector3(0,y+.003f,z1-.045f),new Vector3(0,y+.003f,z1),new Vector3(W,y+.003f,z1),new Vector3(W,y+.003f,z1-.045f),Vector3.up,Ink(i==0||i==steps-1?18:47),1.0f);
                Face(new Vector3(0,y-rise,z1),new Vector3(0,y,z1),new Vector3(W,y,z1),new Vector3(W,y-rise,z1),Vector3.forward,Ink(45),.95f);
            }
            Panel(new Vector3(0,-deep,to),Vector3.right,Vector3.forward,W,end-to,Vector3.up,1,1.2f);Panel(new Vector3(0,-lid,open),Vector3.right,Vector3.forward,W,end-open,Vector3.down,13,1.2f);
            Panel(new Vector3(.005f,-deep,from),Vector3.forward,Vector3.up,end-from,deep,Vector3.right,Stop_.Wall,1.2f);Panel(new Vector3(W-.005f,-deep,end),Vector3.back,Vector3.up,end-from,deep,Vector3.left,Stop_.Wall,1.2f);
            // Over the way into the passage, and the edge of the pavement over the stairs with a board.
            Panel(new Vector3(0,-head,end-.004f),Vector3.right,Vector3.up,W,head-lid,Vector3.back,Stop_.Wall,1.2f);Put(W*.5f,end-.004f,0);Plate(0,-(head+lid)*.5f,.02f,2.8f,FromStreet,1.35f,Graphite,.02f);
            Face(new Vector3(0,-lid,open),new Vector3(0,0,open),new Vector3(W,0,open),new Vector3(W,-lid,open),Vector3.back,Ink(27),1);
            Put(W*.5f,open,0);Plate(0,-lid*.5f,.02f,2.6f,ToTrains,1.35f,Navy,.02f);
            // Rails along both walls.
            foreach(int s in new[]{0,1})
            {
                float x0=s==0?.05f:W-.10f,x1=x0+.05f;var way=s==0?Vector3.right:Vector3.left;float xi=s==0?x1:x0;Vector3 R(float x,float z,float up)=>new Vector3(x,-SpatialCityEntrances.Entrance.Down(z)+up,z);
                for(float z=from;z<to+.79f;z+=.8f){float b=Math.Min(to+.8f,z+.8f);if(z<to&&b>to)b=to;Face(R(x0,z,.92f),R(x0,b,.92f),R(x1,b,.92f),R(x1,z,.92f),Vector3.up,Ink(Steel),1.15f);Face(R(xi,z,.86f),R(xi,z,.92f),R(xi,b,.92f),R(xi,b,.86f),way,Ink(Steel),1);Face(R(x0,z,.86f),R(x0,b,.86f),R(x1,b,.86f),R(x1,z,.86f),Vector3.down,Ink(Steel),.7f);if(b==to)z=to-.8f;}
            }
            foreach(float x in new[]{W*.3f,W*.7f})Face(new Vector3(x-.07f,-lid-.004f,open+.5f),new Vector3(x-.07f,-lid-.004f,end-.4f),new Vector3(x+.07f,-lid-.004f,end-.4f),new Vector3(x+.07f,-lid-.004f,open+.5f),Vector3.down,Ink(Cold),1,1.9f);
            // What hangs on the walls follows the steps down.
            for(int i=0;i<3;i++){float z=3.2f+i*2.0f,y=-SpatialCityEntrances.Entrance.Down(z)+1.75f;Put(.006f,z,2);LightBox(0,y,.72f,sign+i);Put(W-.006f,z,3);LightBox(0,y,.72f,sign+i+2);}
            // The name of the station over the roof, for those on the street.
            Put(W*.5f,-.785f,0);if(!plan)Board(Boards,P(0,2.97f,0),along,out_,2.35f,StopName+sign,1.3f);
            ghost=false;
        }

        // The passages of a station, in the numbers of its hall.
        public ShopRooms(SpatialCityEntrances.Passages w,int stop)
        {
            const float high=SpatialCityEntrances.High,wide=SpatialCityEntrances.Wide;W=MetroLine.Concourse;D=9999;Tall=high;left=true;sign=stop;reach=8.5f;ambient=.36f;state=unchecked((uint)stop*2654435761u+977);
            foreach(var p in w.Pieces){int nx=Math.Max(1,(int)Math.Round((p.X1-p.X0)/3)),nz=Math.Max(1,(int)Math.Round((p.Z1-p.Z0)/3));for(int i=0;i<nx;i++)for(int k=0;k<nz;k++)lamps.Add(new Vector3(p.X0+(i+.5f)*(p.X1-p.X0)/nx,high-.05f,p.Z0+(k+.5f)*(p.Z1-p.Z0)/nz));}
            var tubes=lamps.ToArray();ghost=true;foreach(var p in w.Pieces){Panel(new Vector3(p.X0,0,p.Z0),Vector3.right,Vector3.forward,p.X1-p.X0,p.Z1-p.Z0,Vector3.up,Stop_.Floor,1.2f);Panel(new Vector3(p.X0,high,p.Z0),Vector3.right,Vector3.forward,p.X1-p.X0,p.Z1-p.Z0,Vector3.down,13,1.2f);}
            foreach(var l in tubes){Put(l.x,l.z,0);Box(-.66f,.66f,high-.05f,high,-.12f,.12f,Ink(Silver));Face(P(-.62f,high-.052f,-.09f),P(-.62f,high-.052f,.09f),P(.62f,high-.052f,.09f),P(.62f,high-.052f,-.09f),Vector3.down,Ink(Cold),1,1.9f);}
            int hung=stop;foreach(var e in w.Walls)
            {
                float l=Math.Abs(e.X1-e.X0)+Math.Abs(e.Z1-e.Z0);if(l<.02f)continue;var n=e.Faces==0?Vector3.back:e.Faces==1?Vector3.forward:e.Faces==2?Vector3.right:Vector3.left;Put((e.X0+e.X1)*.5f,(e.Z0+e.Z1)*.5f,e.Faces);var begin=P(-l*.5f,0,.004f);
                Panel(begin,along,Vector3.up,l,high,n,Stop_.Wall,1.2f);Put((e.X0+e.X1)*.5f,(e.Z0+e.Z1)*.5f,e.Faces);Band(-l*.5f,l*.5f);if(l<4)continue;
                int many=(int)(l/5.5f);for(int i=0;i<Math.Max(1,many);i++)
                {
                    float a=(i+.5f)*l/Math.Max(1,many)-l*.5f;Put((e.X0+e.X1)*.5f,(e.Z0+e.Z1)*.5f,e.Faces);var at=P(a,0,0);bool taken=w.Station.Loose&&e.Faces>=2&&Math.Abs(at.z+wide*.5f)<5.8f;if(taken)continue;
                    switch(hung++%4){case 1:Plate(a,1.7f,.03f,3.2f,LineMap);break;case 3:Plate(a,1.75f,.03f,2.8f,StopName+stop);break;default:LightBox(a,1.5f,1.25f,hung);break;}
                }
            }
            // At the foot of every stair the number of the exit, for those who come from the trains.
            foreach(var e in w.Exits)
            {
                var foot=e.At(0,SpatialCityEntrances.End+.32f);w.Local(foot.x,foot.z,out float x,out float z);float a=Vector3.Dot(e.Into,w.Station.Right),b=Vector3.Dot(e.Into,w.Station.Into);Put(x,z,b<-.5f?0:b>.5f?1:a>.5f?2:3);
                foreach(float s in new[]{-.9f,.9f})Box(s-.012f,s+.012f,2.72f,high,-.05f,-.026f,Ink(Steel));Exit_(-.78f,2.5f,0,.47f,e.Number);Plate(.26f,2.5f,0,1.42f,WayUp,1.3f,Graphite,.075f);
                // Whoever comes down reads the other side.
                Put(x-out_.x*.075f,z-out_.z*.075f,b<-.5f?1:b>.5f?0:a>.5f?3:2);Box(-1.12f,1.12f,2.24f,2.76f,-.01f,.004f,Ink(Navy));if(!plan)Board(Boards,P(0,2.5f,.008f),along,out_,2.16f,ToTrains,1.2f);
            }
            // Yellow blocks from the stairs to the hall.
            float from=99,to=-99;foreach(var e in w.Exits){var foot=e.At(0,SpatialCityEntrances.End);w.Local(foot.x,foot.z,out float x,out float z);float mx=x;if(w.Station.Loose){mx=w.Spine(x<W*.5f);if(e.AlongZ)Blocks_(mx-.15f,mx+.15f,Math.Min(z,-wide*.5f-.15f),Math.Max(z,-wide*.5f+.15f));else Blocks_(Math.Min(x,mx),Math.Max(x,mx),z-.15f,z+.15f);}else if(e.Across){mx=e.Corridor;Blocks_(Math.Min(x,mx-.15f),Math.Max(x,mx+.15f),z-.15f,z+.15f);Blocks_(mx-.15f,mx+.15f,z+.15f,-wide*.5f-.15f);}else Blocks_(x-.15f,x+.15f,z,-wide*.5f-.15f);from=Math.Min(from,mx);to=Math.Max(to,mx);}
            Blocks_(Math.Min(from,7.85f)-.15f,Math.Max(to,8.15f)+.15f,-wide*.5f-.15f,-wide*.5f+.15f);Blocks_(7.85f,8.15f,-wide*.5f+.15f,-.001f);
            // Over the corridor under the street, which exit it leads to.
            foreach(var e in w.Exits)if(e.Across){Put(e.Corridor,-wide-.05f,1);foreach(float s in new[]{-.9f,.9f})Box(s-.012f,s+.012f,2.72f,high,-.05f,-.026f,Ink(Steel));Exit_(-.78f,2.5f,0,.47f,e.Number);Plate(.26f,2.5f,0,1.42f,WayUp,1.3f,Graphite,.075f);}
            // Where two ways part, which exits lie on either side.
            if(w.Station.Loose)foreach(bool first in new[]{true,false})
            {
                float spine=w.Spine(first),wall=first?spine-wide*.5f-.15f:spine+wide*.5f+.15f;foreach(bool right in new[]{false,true})
                {
                    Put(wall,-wide*.5f,first?2:3);float at=right?1.9f:-1.9f;int n=0;foreach(var e in w.Exits){w.Local(e.X,e.Z,out float x,out float z);if(x<W*.5f!=first||(z>0==first)!=right)continue;Exit_(at+(right?-1.35f+n*.5f:.85f+n*.5f),1.85f,.02f,.44f,e.Number);n++;}Plate(at+(right?.75f:-.35f),1.85f,.03f,1.76f,right?WayRight:WayLeft,1.3f);
                }
            }
            ghost=false;
        }
        // The number of an exit, black on yellow.
        private void Exit_(float a,float y,float w,float size,int number){bool was=ghost;ghost=true;Box(a-size*.5f,a+size*.5f,y-size*.5f,y+size*.5f,w-.05f,w,Ink(19),1,true);Digit(number,a,y-size*.31f,w+.004f,size*.62f,Black);ghost=was;}

        private void HallMetro()
        {
            const float open0=SpatialCityEntrances.OpenFrom,open1=SpatialCityEntrances.OpenTo,head=SpatialCityEntrances.High;
            ambient=.62f;Hall(Stop_.Floor,Stop_.Wall,Stop_.Wall,Stop_.Ceiling);
            // The front: a wall beside the wide way in from the passage, and over it which exit lies where.
            foreach(var (x0,x1,y0) in new[]{(0f,open0,0f),(open0,open1,head),(open1,W,0f)})Panel(new Vector3(x1,y0,.01f),Vector3.left,Vector3.up,x1-x0,Tall-y0,Vector3.forward,Stop_.Wall,1.2f);
            foreach(var (x,z0,way) in new[]{(open0,-.05f,Vector3.right),(open1,-.05f,Vector3.left)})Face(new Vector3(x,0,z0),new Vector3(x,head,z0),new Vector3(x,head,.012f),new Vector3(x,0,.012f),way,Ink(Silver),1);
            if(!plan)foreach(var e in Numbers())
            {
                // Seen from the gates the first ones lie to the right.
                if(e.Item1.Count==0)continue;
                bool right=e.Item2;Put(right?8.4f:19.0f,.02f,1);ghost=true;Plate(0,3.5f,.03f,1.9f,right?WayRight:WayLeft,1.3f);var list=e.Item1;for(int i=0;i<list.Count;i++)Exit_(right?-1.3f-(list.Count-1-i)*.56f:1.3f+i*.56f,3.5f,.04f,.5f,list[i]);ghost=false;
            }
            const float x_=3.6f;SideWall(true,0,D-.03f);Band(0,length);SideWall(false,0,D-.03f);Band(0,length);Back(0,StallsFrom);Band(0,length);Put(open0*.5f,.012f,1);Band(-open0*.5f,open0*.5f);
            Gates(x_);
            Hung(1.75f,9.3f,0,2.95f,2.6f,ToTrains);Hung(5.6f,4.4f,3,2.95f,1.8f,WayRight,WayLeft);
            // Down in the well of the stairs.
            Put(.02f,StairEnd+2.6f,2);Plate(0,1.75f,.03f,2.6f,LineMap);
            // Machines in the back wall under boards of their own: tickets, and cards to fill.
            Put(10.8f,D-.02f,0);ghost=true;Box(-2.5f,2.5f,2.02f,2.52f,0,.42f,Ink(27),1,true);ghost=false;Label(0,2.27f,.43f,2.4f,35);
            for(int i=0;i<4;i++)Machine(9.0f+i*1.2f,i<3?Green:Orange,i+1,Use.TicketMachine,i);
            Put(14.75f,D-.02f,0);ghost=true;Box(-1.15f,1.15f,2.02f,2.52f,0,.42f,Ink(Orange),1,true);ghost=false;Plate(0,2.27f,.43f,2.1f,TopUpBoard,1.35f,Graphite,.01f);for(int i=0;i<2;i++)Machine(14.15f+i*1.2f,Orange,i+1,Use.TopUp,i);
            Put(6.1f,D-.02f,0);Plate(0,1.72f,.03f,3.4f,LineMap);Put(17.0f,D-.02f,0);Plate(0,1.62f,.03f,1.45f,HowTo);
            Counters();Toilets();Shops_();
            // The picture of the stop over the machines and along the way to the trains.
            Put(12.8f,D-.02f,0);Mural(-11.0f,-.4f,3.0f,3.72f);
            // Cash machines and lockers.
            for(int i=0;i<2;i++)Kiosk(31.2f+i*1.1f,5.33f,1,Use.Atm,i,Navy);Put(31.75f,5.215f,1);Label(0,2.15f,.02f,1.6f,29);
            Put(W-.02f,7.6f,3);Box(-1.5f,1.5f,0,1.92f,0,.5f,Ink(Graphite));if(!plan)Board(Boards,P(0,.98f,.505f),along,out_,2.95f,Lockers,1.05f);At(Use.Locker,0,1.05f);
            for(int i=0;i<5;i++)Pillar(8.2f+i*7.1f,8.0f,i%4);foreach(float x in new[]{11.8f,18.9f,26.0f}){Bank(x,7.6f,0,5,Steel);Bank(x,8.4f,1,5,Steel);}
            foreach(float x in new[]{13.2f,19.6f}){Put(x,D-.02f,0);Model("Camera",0,0,3.35f);}Put(19.0f,D-.02f,0);Model("Extinguisher",0,.22f);Model("Alarm",0,.012f,1.35f,null,1.3f);
            foreach(float x in new[]{17.8f,29.0f}){Put(x,9.4f,1);Round(0,0,0,.82f,.17f,.19f,Ink(26),Ink(Graphite),14);Round(.5f,0,0,.82f,.17f,.19f,Ink(DeepGreen),Ink(Graphite),14);}
            Blocks_(7.85f,8.15f,.05f,4.275f);Blocks_(x_+.85f,8.15f,4.275f,4.575f);Blocks_(2.05f,x_-.85f,4.275f,4.575f);Blocks_(2.05f,2.35f,4.575f,9.05f);Blocks_(.15f,2.05f,8.75f,9.05f);
        }
        // The exits of this station on the right and on the left of somebody who comes from the gates.
        private List<(List<int>,bool)> Numbers()
        {
            var right=new List<int>();var far=new List<int>();foreach(var w in SpatialCityEntrances.Ways)if(MetroLine.Stop(w.Station)==sign)foreach(var e in w.Exits){w.Local(e.X,e.Z,out float x,out _);if(e.Across)x=e.Corridor;(x<(w.Station.Loose?W*.5f:12)?right:far).Add(e.Number);}
            return new List<(List<int>,bool)>{(right,true),(far,false)};
        }
        // The fence with its gates; behind it the stairs go down to the trains.
        private void Gates(float x)
        {
            float[] gates={3.0f,3.95f,4.9f,5.85f};
            void Fence(float z0,float z1){Put(x,(z0+z1)*.5f,2);float a=(z1-z0)*.5f;Solid(-a,a,0,1.2f,-.03f,.03f);ghost=true;Box(-a,a,1.10f,1.16f,-.035f,.035f,Ink(Steel));Box(-a,a,.06f,.10f,-.02f,.02f,Ink(Steel));int n=Math.Max(1,(int)(a*2/.13f));for(int i=0;i<=n;i++){float q=-a+a*2*i/n;float r=i%9==0||i==n?.022f:.008f;Box(q-r,q+r,i%9==0||i==n?0:.1f,1.10f,-r,r,Ink(Steel));}ghost=false;}
            Fence(.05f,2.88f);Fence(5.97f,D-.05f);
            for(int i=0;i<4;i++)
            {
                // Cases of steel with a dark top, a field for the card at either end and light that tells who may pass.
                Put(x,gates[i],2);Solid(-.12f,.12f,0,1.02f,-.8f,.8f);ghost=true;Box(-.12f,.12f,.06f,.94f,-.8f,.8f,Ink(Silver),Ink(White));Box(-.10f,.10f,0,.06f,-.74f,.74f,Ink(Graphite));Box(-.125f,.125f,.94f,1.0f,-.82f,.82f,Ink(Black),Ink(Graphite));Box(-.121f,.121f,.62f,.70f,-.78f,.78f,Ink(27));
                foreach(int e in new[]{0,1})
                {
                    Put(x,gates[i],2+e);bool enter=i<3&&(e==0?i<2:i==2);if(e==1&&i>0)enter=i==3;Front(-.07f,.07f,.72f,.86f,.804f,Ink(enter?Green:Red),1,1.8f);
                    // The field looks up at the hand.
                    var c=P(0,1.004f,.58f);var u=along*.085f;var v=out_*.11f;Face(c-u-v,c-u+v,c+u+v,c+u-v,Vector3.up,Ink(26),1,1.7f);u*=.45f;v*=.45f;c+=Vector3.up*.002f;Face(c-u-v,c-u+v,c+u+v,c+u-v,Vector3.up,Ink(White),1,1.6f);
                }
                ghost=false;
            }
            for(int i=0;i<3;i++){float z=(gates[i]+gates[i+1])*.5f;Points.Add(new Point(i==2?Use.GateOut:Use.GateIn,new Vector3(i==2?x-1.0f:x+1.0f,0,z),i==2?Vector3.right:Vector3.left,i));}
            // A beam over them says which one to take.
            Put(x,4.425f,2);ghost=true;Box(-1.62f,1.62f,2.26f,2.62f,-.09f,.09f,Ink(Graphite),1,true);foreach(float s in new[]{-1.5f,0,1.5f})Box(s-.02f,s+.02f,2.62f,Tall,-.02f,.02f,Ink(Steel));ghost=false;
            for(int i=0;i<3;i++){float z=(gates[i]+gates[i+1])*.5f;Put(x,z,2);Plate(0,2.44f,.10f,.88f,i==2?NoEntry:GateIn_,1.5f,Graphite,.01f);Put(x,z,3);Plate(0,2.44f,.10f,.88f,i==2?GateOut_:NoEntry,1.5f,Graphite,.01f);}
        }
        private void Machine(float x,int ink,int number,Use what,int arg)
        {
            Put(x,D-.02f,0);Box(-.44f,.44f,0,2.02f,0,.44f,Ink(White),Ink(Silver));ghost=true;Box(-.40f,.40f,1.02f,1.72f,.44f,.455f,Ink(Graphite));Front(-.36f,.16f,1.08f,1.66f,.458f,Cell(47).Cut(.14f,.50f,.86f,.93f),1,1.5f);Box(.21f,.37f,1.36f,1.60f,.455f,.475f,Ink(Black));Front(.23f,.35f,1.40f,1.56f,.478f,Ink(26),1,1.7f);Box(.22f,.36f,1.16f,1.20f,.455f,.47f,Ink(Steel));
            Box(-.30f,.30f,.52f,.74f,.44f,.50f,Ink(Graphite));Box(-.26f,.26f,.55f,.71f,.50f,.505f,Ink(Black));Box(-.44f,.44f,1.80f,1.98f,.44f,.452f,Ink(ink));Digit(number,0,1.83f,.456f,.12f);ghost=false;At(what,0,1.12f,arg);
        }
        // Tickets over the counter, and help with everything else.
        private void Counters()
        {
            const float x0=18.5f,x1=StallsFrom,z=12.9f;Wall(x0,x0+.12f,z,D-.03f,7);float m=(x0+x1)*.5f,a=(x1-x0)*.5f-.13f;Put(m,z+.25f,0);Counter(-a,a,-.25f,.25f,10,11,1.0f,false);ghost=true;Box(-a,a,2.36f,Tall-.01f,-.06f,.12f,Ink(27),1,true);
            // Panes in frames, with an opening to speak through.
            foreach(float b in new[]{-a,-a*.33f,a*.33f,a-.05f})Box(b,b+.05f,1.04f,2.36f,.02f,.07f,Ink(Silver));ghost=false;Plate(0,2.98f,.13f,4.4f,OfficeBoard,1.35f,Graphite,.01f);
            foreach(int i in new[]{0,1}){float c=i==0?-1.4f:1.4f;Put(m,z+.25f,0);Till(c,-.02f,1.04f);Person(m+c,z+1.05f,ToStreet,TownPeople.Kind.Idle,true);Put(m,z+.25f,0);At(Use.Desk,c,.85f,i);}
            Put(m,D-.02f,0);Plate(0,1.8f,.03f,3.4f,LineMap);
        }
        private void Toilets()
        {
            const float x0=SpatialCityEntrances.OpenTo,z1=5.2f;float m=(x0+W)*.5f;Wall(x0,x0+.12f,.02f,z1,7);Wall(m-.06f,m+.06f,.02f,z1-.12f,7);
            foreach(var (a,b) in new[]{(x0+.12f,m-1.6f),(m-.4f,m+.4f),(m+1.6f,W-.02f)})Wall(a,b,z1-.12f,z1,7);
            foreach(int s in new[]{-1,1})
            {
                // Over the door, and who goes in there.
                Put(m+s*1.0f,z1-.06f,1);Box(-.6f,.6f,2.25f,Tall-.01f,-.06f,.06f,Ink(White),1,true);Put(m+s*2.0f,z1,1);ghost=true;int c=s<0?Navy:Red;Box(-.24f,.24f,1.45f,2.05f,0,.03f,Ink(c));Round(0,.036f,1.88f,1.98f,.045f,.045f,Ink(White),Ink(White),8,1,1.3f);
                if(s<0){Front(-.07f,.07f,1.68f,1.87f,.034f,Ink(White),1,1.3f);foreach(float q in new[]{-.045f,.045f})Front(q-.025f,q+.025f,1.51f,1.68f,.034f,Ink(White),1,1.3f);}else{for(int i=0;i<6;i++){float w=.045f+i*.014f;Front(-w,w,1.84f-i*.036f,1.876f-i*.036f,.034f,Ink(White),1,1.3f);}foreach(float q in new[]{-.03f,.03f})Front(q-.018f,q+.018f,1.51f,1.66f,.034f,Ink(White),1,1.3f);}ghost=false;
                // Three closets with a gap in front, and basins before a mirror.
                float from=s<0?x0+.12f:m+1.7f;for(int i=0;i<3;i++)
                {
                    float l=from+i*1.4f,mid=l+.7f;if(i>0||s>0)Wall(l-.025f,l+.025f,.02f,1.55f,11,2.0f);if(i==2&&s<0)Wall(l+1.375f,l+1.425f,.02f,1.55f,11,2.0f);Wall(l+(i==0&&s<0?0:.025f),mid-.38f,1.55f,1.60f,11,2.0f);Wall(mid+.38f,l+(i==2&&s>0?1.38f:1.375f)+(i==2&&s<0?.05f:0),1.55f,1.60f,11,2.0f);
                    Put(mid,.42f,1);Box(-.19f,.19f,0,.42f,-.2f,.32f,Ink(White));Box(-.22f,.22f,.42f,.85f,-.36f,-.2f,Ink(White));At(Use.Toilet,0,.62f);
                }
                for(int i=0;i<3;i++)Basin((s<0?x0+.75f:W-.75f)-s*i*.95f,z1-.12f-.25f,0);
            }
            Put(m,z1,1);Label(0,2.62f,.03f,1.9f,49);
        }
        // Four shops, open to the hall.
        private void Shops_()
        {
            int[] colour={DeepGreen,DarkWood,Black,Red},wall={5,5,14,12};for(int i=0;i<Stalls.Length;i++)
            {
                var s=Stalls[i];float m=(s.X0+s.X1)*.5f,a=(s.X1-s.X0)*.5f-.06f;Wall(s.X0-.06f,s.X0+.06f,StallFront,D-.03f,wall[i]);if(i==Stalls.Length-1)Wall(s.X1-.07f,s.X1-.01f,StallFront,D-.03f,wall[i]);
                Put(m,StallFront+.06f,0);Box(-a,a-(i==Stalls.Length-1?.02f:0),2.55f,Tall-.01f,-.06f,.06f,Ink(colour[i]),1,true);Plate(0,3.24f,.08f,2.9f,ShopBoard+i,1.35f,colour[i],.01f);
            }
            // Convenience store.
            Back(StallsFrom+.08f,29.32f);Coolers(0,length,26);Gondola(24.95f,27.0f,13.9f,new[]{16,17},1.5f);Put(28.5f,12.75f,0);Counter(-.75f,.75f,-.28f,.28f,10,11);Person(28.5f,13.5f,ToStreet,TownPeople.Kind.Idle,true);Put(28.5f,12.75f,0);At(Use.Checkout,-.2f,.72f);
            // Bakery: loaves on trays along the back, cakes under glass, and the till.
            void Loaves(float a0,float a1,float y,float w0,float w1){for(float a=a0;a+.4f<a1+.02f;a+=.46f){Box(a,a+.43f,y,y+.02f,w0,w1,Ink(DarkWood));int kind=N(3);for(int q=0;q<3;q++)for(int k=0;k<2;k++)Round(a+.075f+q*.14f,w0+(w1-w0)*(.28f+k*.44f),y+.02f,y+.075f+kind*.012f,.062f,.045f,Ink(kind==0?MidWood:kind==1?LightWood:Gold),Ink(kind==0?LightWood:MidWood),7);}}
            Back(29.5f,33.5f);for(int k=0;k<3;k++){float y=.95f+k*.42f;Box(0,length,y-.03f,y,0,.36f,Cell(11),1,true);Loaves(.05f,length-.05f,y,.03f,.34f);}
            Put(31.5f,12.9f,0);Box(-1.95f,.35f,0,.55f,-.3f,.3f,Cell(6));for(int k=0;k<2;k++)Front(-1.9f,.3f,.6f+k*.36f,.93f+k*.36f,.2f,Cell(39).Cut(0,k*.5f,1,k*.5f+.5f),1,1.15f);Box(-1.95f,.35f,1.32f,1.36f,-.3f,.3f,Ink(Silver));foreach(float q in new[]{-1.95f,.32f})Box(q,q+.03f,.55f,1.32f,-.3f,.3f,Ink(Silver));Solid(-1.95f,.35f,0,1.36f,-.3f,.3f);
            Counter(.4f,1.95f,-.3f,.3f,6,11,1.0f);Person(32.7f,13.65f,ToStreet,TownPeople.Kind.Idle,true);
            // Coffee, and rice cakes with noodles; both take orders at a kiosk too.
            Serve(33.8f,37.65f,13.3f,6,11,40);Kiosk(34.2f,11.25f,0,Use.Kiosk,0,Black);Serve(38.0f,41.8f,13.3f,12,10,41);Kiosk(38.4f,11.25f,0,Use.Kiosk,1,White);
            Table(35.9f,10.0f,.78f,.68f,11,false);Table(40.1f,10.0f,.9f,.7f,11,true);Tray(W-.36f,10.2f,3);
        }
    }
}
