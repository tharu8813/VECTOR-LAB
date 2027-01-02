using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What people have built out there, and the trees.
    public static partial class SpatialCityScenery
    {
        private static void OuterPlaces(){outerTrees.Clear();outerRows.Clear();LayVillages();AirportThings();CoastThings();ReservoirThings();MotorsportThings();OuterTunnelThings();NewTownThings();OuterTrees();OuterFoil();}
        private static void OuterDraw(OuterBuild on)
        {
            DrawVillages(on);DrawAirport(on);DrawCoast(on);DrawRiverBridge(on);DrawReservoir(on);DrawMotorsport(on);DrawOuterTunnels(on);DrawNewTown(on);
            // The bare bank round the reservoir.
            {
                const int cuts=96;Vector3 B(int k,double r){double a=k*2*Math.PI/cuts,x=OuterLand.PondX+r*Math.Cos(a),z=OuterLand.PondZ+r*Math.Sin(a);return new Vector3((float)x,(float)OuterLand.Rise(x,z)+.05f,(float)z);}
                for(int k=0;k<cuts;k++)for(double r=OuterLand.PondR-4;r<OuterLand.PondR+7;r+=2.75){var p=B(k,r);on.On(Part.Soil,See.Wide,p.x,p.z).Quad(p,B(k+1,r),B(k+1,r+2.75),B(k,r+2.75),Vector3.up);}
            }
            foreach(var l in outerLamps)
            {
                var b=on.On(Part.Metal,See.Near,l.Foot.x,l.Foot.z);var head=l.Foot+Vector3.up*l.Tall+l.Way*l.Reach;b.Rod(l.Foot-Vector3.up*.4f,l.Foot+Vector3.up*(l.Tall-.2f),.1f,.06f,6,false);b.Rod(l.Foot+Vector3.up*(l.Tall-.3f),head+Vector3.up*.06f,.05f,.04f,5,false);
                b.Box(head.x-.3f,head.x+.3f,head.y,head.y+.09f,head.z-.3f,head.z+.3f,true);on.On(Part.Lamp,See.Near,l.Foot.x,l.Foot.z).Box(head.x-.26f,head.x+.26f,head.y-.02f,head.y,head.z-.26f,head.z+.26f,true);
            }
            foreach(var t in outerTrees)
            {
                // Only the few great trees of the villages stand here, with every twig.
                var tree=TreeShape.Of(t.Kind,t.Shape,0);on.On(Part.Leaves,See.Middle,t.Foot.x,t.Foot.z).Append(tree.Leaves,t.Foot,t.Turn,t.Wide,t.High);on.On(Part.Bark,See.Middle,t.Foot.x,t.Foot.z).Append(tree.Wood,t.Foot,t.Turn,t.Wide,t.High);
            }
            foreach(var r in outerRows){var m=(r.A+r.B)*.5f;on.On(Part.TreeLine,See.Wide,m.x,m.z).Card(r.A,r.B,r.High,r.High,r.U,r.U+.25f);}
        }

        // ---- east countryside reservoir: boardwalk, sluice gate, fishing piers, pavilion and rowboats ----

        private static void ReservoirThings()
        {
            if(!OuterLand.Here)return;
            var d=new Dice(7331);
            double px=OuterLand.PondX,pz=OuterLand.PondZ,pr=OuterLand.PondR;
            // Sluice gate house at 225 deg.
            {
                double a=225*Math.PI/180,x=px+(pr+3)*Math.Cos(a),z=pz+(pr+3)*Math.Sin(a),y=OuterLand.Rise(x,z);
                if(OuterLand.Edge(x,z,out _,out _)>6)outerSolids.Add(new StaticBoxContact(new Vector3((float)x-4.2f,(float)y-1,(float)z-4.2f),new Vector3((float)x+4.2f,(float)y+5,(float)z+4.2f)));
            }
            // Lakeside pavilion pillars & shade trees at 140 deg.
            {
                double a=140*Math.PI/180,x=px+(pr+11)*Math.Cos(a),z=pz+(pr+11)*Math.Sin(a),y=OuterLand.Rise(x,z);
                if(OuterLand.Edge(x,z,out _,out _)>7)
                {
                    foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})outerSolids.Add(new StaticBoxContact(new Vector3((float)x+i*2.1f-.2f,(float)y-1,(float)z+j*2.1f-.2f),new Vector3((float)x+i*2.1f+.2f,(float)y+3.2f,(float)z+j*2.1f+.2f)));
                }
            }
            // Cherry & zelkova trees ringing the outer embankment of the reservoir.
            for(int k=0;k<24;k++)
            {
                double a=k*2*Math.PI/24+.1,x=px+(pr+13.5)*Math.Cos(a),z=pz+(pr+13.5)*Math.Sin(a);
                if(OuterLand.Edge(x,z,out _,out _)<5||HomeNear(x,z,10))continue;
                OuterTree(x,z,d.Range(5.8f,8.8f),k%2==0?TreeShape.Kind.Cherry:TreeShape.Kind.Zelkova,d);
            }
        }
        private static void DrawReservoir(OuterBuild on)
        {
            if(!OuterLand.Here)return;
            float px=(float)OuterLand.PondX,pz=(float)OuterLand.PondZ,pr=(float)OuterLand.PondR,water=(float)OuterLand.PondLevel;
            // Lakeside wooden boardwalk, railing, lamps and benches around the embankment.
            const int segs=72;
            Vector3 Ring(int k,float r,float lift=0){double a=k*2*Math.PI/segs;float x=px+r*(float)Math.Cos(a),z=pz+r*(float)Math.Sin(a);return new Vector3(x,(float)OuterLand.Rise(x,z)+lift,z);}
            for(int k=0;k<segs;k++)
            {
                var p0=Ring(k,pr+4.8f,.18f);var p1=Ring(k+1,pr+4.8f,.18f);var mid=(p0+p1)*.5f;
                if(OuterLand.Edge(mid.x,mid.z,out _,out _)<4.5)continue;
                var i0=Ring(k,pr+3.1f,.18f);var i1=Ring(k+1,pr+3.1f,.18f);
                var o0=Ring(k,pr+6.5f,.18f);var o1=Ring(k+1,pr+6.5f,.18f);
                on.On(Part.Wood,See.Middle,mid.x,mid.z).Quad(i0,i1,o1,o0,Vector3.up);
                // Water-side wooden handrail & posts.
                on.On(Part.Wood,See.Near,mid.x,mid.z).Rod(i0+Vector3.up*.92f,i1+Vector3.up*.92f,.045f,.045f,5,false);
                on.On(Part.Wood,See.Near,i0.x,i0.z).Rod(i0-Vector3.up*.4f,i0+Vector3.up*.96f,.06f,.06f,5);
                if(k%6==0)
                {
                    on.On(Part.Metal,See.Middle,o0.x,o0.z).Rod(o0-Vector3.up*.3f,o0+Vector3.up*4.4f,.07f,.05f,6);
                    on.On(Part.Lamp,See.Middle,o0.x,o0.z).Box(o0.x-.22f,o0.x+.22f,o0.y+4.3f,o0.y+4.5f,o0.z-.22f,o0.z+.22f,true);
                }
                if(k%9==3)
                {
                    var bdir=(o1-o0).normalized;var bmid=(o0+o1)*.5f-Vector3.Cross(Vector3.up,bdir)*.6f;
                    on.On(Part.Wood,See.Near,bmid.x,bmid.z).Box(bmid.x-.9f,bmid.x+.9f,bmid.y+.36f,bmid.y+.46f,bmid.z-.45f,bmid.z+.45f,true);
                    foreach(float lx in new[]{bmid.x-.68f,bmid.x+.68f})on.On(Part.Metal,See.Near,lx,bmid.z).Box(lx-.06f,lx+.06f,bmid.y-.08f,bmid.y+.36f,bmid.z-.35f,bmid.z+.35f,true);
                }
            }
            // Four wooden fishing piers extending out over the water with parasols.
            var pierAngles=new[]{30.0,115.0,175.0,310.0};
            for(int pi=0;pi<pierAngles.Length;pi++)
            {
                double a=pierAngles[pi]*Math.PI/180;float cx=(float)Math.Cos(a),sz=(float)Math.Sin(a);
                var from=new Vector3(px+(pr+3.5f)*cx,water+.75f,pz+(pr+3.5f)*sz);
                var to=new Vector3(px+(pr-13f)*cx,water+.75f,pz+(pr-13f)*sz);
                if(OuterLand.Edge(from.x,from.z,out _,out _)<4.5)continue;
                var dir=(to-from).normalized;var side=new Vector3(-dir.z,0,dir.x);
                var deck=on.On(Part.Wood,See.Middle,to.x,to.z);
                deck.Quad(from-side*1.5f,to-side*1.5f,to+side*1.5f,from+side*1.5f,Vector3.up);
                deck.Quad(to-side*3.0f,to+dir*4.2f-side*3.0f,to+dir*4.2f+side*3.0f,to+side*3.0f,Vector3.up);
                for(float t=0;t<=1.01f;t+=.25f)foreach(int s in new[]{-1,1})
                {
                    var post=from+(to-from)*t+side*(s*1.35f);
                    on.On(Part.Bark,See.Near,post.x,post.z).Rod(new Vector3(post.x,water-2.2f,post.z),post+Vector3.up*.2f,.14f,.12f,6);
                }
                // Angler's shade parasol on the pier head.
                var umb=to+dir*2.1f+side*.9f;
                on.On(Part.Metal,See.Near,umb.x,umb.z).Rod(umb,umb+Vector3.up*2.15f,.035f,.035f,6);
                on.On(pi%2==0?Part.Blue:Part.RoofGreen,See.Near,umb.x,umb.z).Rod(umb+Vector3.up*1.85f,umb+Vector3.up*2.32f,1.25f,.08f,10);
            }
            // Sluice gate & dam control structure at 225 deg.
            {
                double a=225*Math.PI/180;float sx=px+(pr+3)*(float)Math.Cos(a),sz=pz+(pr+3)*(float)Math.Sin(a),sy=(float)OuterLand.Rise(sx,sz);
                if(OuterLand.Edge(sx,sz,out _,out _)>6)
                {
                    on.On(Part.Ashlar,See.Middle,sx,sz).Box(sx-4.0f,sx+4.0f,water-2,sy+1.4f,sz-4.0f,sz+4.0f,true);
                    foreach(float ox in new[]{-2.2f,2.2f})on.On(Part.Metal,See.Middle,sx+ox,sz).Rod(new Vector3(sx+ox,sy+1.4f,sz),new Vector3(sx+ox,sy+4.8f,sz),.14f,.14f,6);
                    on.On(Part.Metal,See.Middle,sx,sz).Box(sx-2.6f,sx+2.6f,sy+4.5f,sy+5.0f,sz-.45f,sz+.45f,true);
                    on.On(Part.Blue,See.Middle,sx,sz).Box(sx-1.1f,sx+1.1f,sy+1.4f,sy+3.1f,sz-1.1f,sz+1.1f,true);
                }
            }
            // Lakeside traditional jeongja pavilion at 140 deg.
            {
                double a=140*Math.PI/180;float vx=px+(pr+11)*(float)Math.Cos(a),vz=pz+(pr+11)*(float)Math.Sin(a),vy=(float)OuterLand.Rise(vx,vz);
                if(OuterLand.Edge(vx,vz,out _,out _)>7)
                {
                    on.On(Part.Ashlar,See.Middle,vx,vz).Box(vx-2.8f,vx+2.8f,vy-.8f,vy+.25f,vz-2.8f,vz+2.8f,true);
                    on.On(Part.Wood,See.Middle,vx,vz).Box(vx-2.4f,vx+2.4f,vy+.55f,vy+.68f,vz-2.4f,vz+2.4f,true);
                    foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})on.On(Part.Lacquer,See.Middle,vx,vz).Rod(new Vector3(vx+i*2.1f,vy+.2f,vz+j*2.1f),new Vector3(vx+i*2.1f,vy+2.95f,vz+j*2.1f),.13f,.12f,8);
                    on.On(Part.Dancheong,See.Middle,vx,vz).Box(vx-3.1f,vx+3.1f,vy+2.85f,vy+3.05f,vz-3.1f,vz+3.1f,true);
                    Hip(on.On(Part.Giwa,See.Middle,vx,vz),vx-3.4f,vx+3.4f,vz-3.4f,vz+3.4f,vy+3.05f,1.65f);
                }
            }
            // Two small wooden rowboats floating gently on the reservoir.
            foreach(var (bx,bz,turn) in new[]{(px+46,pz+28,.4f),(px-52,pz-18,2.1f)})
            {
                var b=new MapBuilder();b.Box(-.85f,.85f,-.18f,.42f,-2.1f,1.9f,true);b.Box(-.55f,.55f,-.12f,.48f,1.9f,2.6f,true);
                on.On(Part.Wood,See.Middle,bx,bz).Append(b,new Vector3(bx,water+.05f,bz),turn,1,1);
            }
        }

        // ---- racing circuit paddock approach & proving ground control/garage facilities ----

        private static void MotorsportThings()
        {
            if(!OuterLand.Here)return;
            void Solid(float a0,float a1,float y0,float y1,float b0,float b1)=>outerSolids.Add(new StaticBoxContact(new Vector3(a0,y0,b0),new Vector3(a1,y1,b1)));
            float cdx=(float)(OuterLand.CircuitX-4650),cdz=(float)(OuterLand.CircuitZ-1080);
            float pdx=(float)(OuterLand.ProvingX-4550),pdz=(float)(OuterLand.ProvingZ+960);
            // Circuit paddock welcome arch outer pillars (well outside road half-width).
            foreach(int s in new[]{-1,1}){float x=4790+cdx+s*11.5f,z=512+cdz,y=(float)OuterLand.Rise(x,z);Solid(x-.9f,x+.9f,y-1,y+9,z-.9f,z+.9f);}
            void PutModel(string name,Vector3 at,Vector3 way,float scale=1){if(!OldStreets&&SpatialCity.Curb(at.x,at.z,out _,out _)<-.2)models.Add(new Model(name,at,way,scale));}
            // Three team hospitality pavilions beside the circuit paddock entrance.
            foreach(float z0 in new[]{530f,552,574})
            {
                float x=4750+cdx,z=z0+cdz,y=(float)OuterLand.Rise(x,z);
                Solid(x-6.5f,x+6.5f,y-1,y+4.5f,z-6.5f,z+6.5f);
                PutModel("Planter",new Vector3(x+7.4f,y,z-3.5f),Vector3.right);
                PutModel("Chair",new Vector3(x+7.6f,y,z+2.2f),Vector3.right,.95f);
            }
            // Proving ground control centre (east of Gate pad) and crash test garage (west).
            {
                float ex=4624+pdx,ez=-372+pdz,ey=(float)OuterLand.Rise(ex,ez);
                Solid(ex-15,ex+15,ey-1,ey+13,ez-20,ez+20);
                PutModel("Planter",new Vector3(ex-17,ey,ez+12),Vector3.left);
                PutModel("Planter",new Vector3(ex-17,ey,ez-12),Vector3.left);
                float wx=4478+pdx,wz=-372+pdz,wy=(float)OuterLand.Rise(wx,wz);
                Solid(wx-14,wx+16,wy-1,wy+8,wz-22,wz+22);
                PutModel("Crate",new Vector3(wx+17.5f,wy,wz+10),Vector3.right);
                PutModel("Box",new Vector3(wx+17.5f,wy,wz+8),Vector3.right,.95f);
            }
            // Proving ground gate arch outer columns.
            foreach(int s in new[]{-1,1}){float x=4550+pdx+s*11.5f,z=-316+pdz,y=(float)OuterLand.Rise(x,z);Solid(x-.85f,x+.85f,y-1,y+8,z-.9f,z+.9f);}
        }
        private static void DrawMotorsport(OuterBuild on)
        {
            if(!OuterLand.Here)return;
            float cdx=(float)(OuterLand.CircuitX-4650),cdz=(float)(OuterLand.CircuitZ-1080);
            float pdx=(float)(OuterLand.ProvingX-4550),pdz=(float)(OuterLand.ProvingZ+960);
            // ---- Circuit paddock approach: racing arch, team hospitality tents and flag row ----
            {
                float ax=4790+cdx,az=512+cdz,ay=(float)OuterLand.Rise(ax,az);
                foreach(int s in new[]{-1,1})on.On(Part.White,See.Wide,ax+s*11.5f,az).Box(ax+s*11.5f-.8f,ax+s*11.5f+.8f,ay-1,ay+8.6f,az-.8f,az+.8f);
                on.On(Part.Red,See.Wide,ax,az).Box(ax-12.5f,ax+12.5f,ay+7.2f,ay+9.1f,az-1.2f,az+1.2f,true);
                on.On(Part.White,See.Wide,ax,az).Box(ax-11.5f,ax+11.5f,ay+7.55f,ay+8.75f,az-1.26f,az+1.26f);
                on.On(Part.Lamp,See.Middle,ax,az).Box(ax-10,ax+10,ay+7.12f,ay+7.20f,az-.3f,az+.3f,true);
                // Three team hospitality marquees.
                var teamCols=new[]{Part.Red,Part.Blue,Part.Orange};
                float[] tz={530f+cdz,552+cdz,574+cdz};
                for(int i=0;i<3;i++)
                {
                    float x=4750+cdx,z=tz[i],y=(float)OuterLand.Rise(x,z);
                    on.On(Part.White,See.Middle,x,z).Box(x-6,x+6,y-.8f,y+3.4f,z-6,z+6);
                    on.On(Part.LitGlass,See.Middle,x,z).Box(x+5.96f,x+6.06f,y+.4f,y+2.9f,z-4.8f,z+4.8f);
                    on.On(teamCols[i],See.Middle,x,z).Box(x-6.4f,x+6.4f,y+3.4f,y+4.1f,z-6.4f,z+6.4f,true);
                    Hip(on.On(Part.White,See.Middle,x,z),x-6.6f,x+6.6f,z-6.6f,z+6.6f,y+4.1f,2.1f);
                }
                // Six racing flag masts lining the east side of the paddock entrance.
                var flags=new[]{Part.Red,Part.White,Part.Blue,Part.LineYellow,Part.Red,Part.Blue};
                for(int k=0;k<6;k++)
                {
                    float fx=4810+cdx,fz=516+cdz+k*12,fy=(float)OuterLand.Rise(fx,fz);
                    on.On(Part.Metal,See.Middle,fx,fz).Rod(new Vector3(fx,fy-.5f,fz),new Vector3(fx,fy+8.5f,fz),.07f,.045f,6);
                    on.On(flags[k],See.Middle,fx,fz).Quad(new Vector3(fx,fy+8.3f,fz),new Vector3(fx,fy+6.8f,fz),new Vector3(fx+2.2f,fy+6.8f,fz),new Vector3(fx+2.2f,fy+8.3f,fz),Vector3.forward);
                    on.On(flags[k],See.Middle,fx,fz).Quad(new Vector3(fx,fy+8.3f,fz-.01f),new Vector3(fx+2.2f,fy+8.3f,fz-.01f),new Vector3(fx+2.2f,fy+6.8f,fz-.01f),new Vector3(fx,fy+6.8f,fz-.01f),Vector3.back);
                }
            }
            // ---- Proving ground: entrance gate arch, test control centre, crash test garage and floodlights ----
            {
                float gx=4550+pdx,gz=-316+pdz,gy=(float)OuterLand.Rise(gx,gz);
                foreach(int s in new[]{-1,1})on.On(Part.Cladding,See.Wide,gx+s*11.5f,gz).Box(gx+s*11.5f-.75f,gx+s*11.5f+.75f,gy-1,gy+7.8f,gz-.75f,gz+.75f);
                on.On(Part.Orange,See.Wide,gx,gz).Box(gx-12.4f,gx+12.4f,gy+6.6f,gy+8.2f,gz-1.0f,gz+1.0f,true);
                on.On(Part.Dark,See.Wide,gx,gz).Box(gx-11.2f,gx+11.2f,gy+6.9f,gy+7.9f,gz-1.06f,gz+1.06f);
                // East test control centre (3-storey glass & cladding building with roof antenna).
                float ex=4624+pdx,ez=-372+pdz,ey=(float)OuterLand.Rise(ex,ez);
                on.On(Part.Cladding,See.Wide,ex,ez).Box(ex-14,ex+14,ey-1,ey+11.5f,ez-19,ez+19);
                on.On(Part.LitGlass,See.Wide,ex,ez).Box(ex-14.12f,ex-14.02f,ey+1.6f,ey+10.0f,ez-16,ez+16);
                for(float y=4.6f;y<10;y+=3.2f)on.On(Part.White,See.Middle,ex,ez).Box(ex-14.2f,ex+14.2f,ey+y,ey+y+.35f,ez-19.2f,ez+19.2f,true);
                on.On(Part.Orange,See.Wide,ex,ez).Box(ex-14.3f,ex+14.3f,ey+11.2f,ey+12.1f,ez-19.3f,ez+19.3f,true);
                on.On(Part.Metal,See.Wide,ex,ez).Rod(new Vector3(ex,ey+12,ez),new Vector3(ex,ey+20,ez),.16f,.05f,6);
                // West crash test workshop / 3-bay garage.
                float wx=4479+pdx,wz=-372+pdz,wy=(float)OuterLand.Rise(wx,wz);
                on.On(Part.WallStucco,See.Wide,wx,wz).Box(wx-14,wx+14,wy-1,wy+6.8f,wz-21,wz+21);
                on.On(Part.Cladding,See.Wide,wx,wz).Box(wx-14.6f,wx+14.6f,wy+6.8f,wy+7.6f,wz-21.6f,wz+21.6f,true);
                on.On(Part.Orange,See.Wide,wx,wz).Box(wx-14.7f,wx+14.7f,wy+6.1f,wy+6.7f,wz-21.7f,wz+21.7f,true);
                foreach(float bayZ in new[]{-384f+pdz,-372+pdz,-360+pdz})
                {
                    on.On(Part.Dark,See.Middle,wx+14,bayZ).Box(wx+13.95f,wx+14.12f,wy,wy+4.4f,bayZ-4.2f,bayZ+4.2f);
                    on.On(Part.LineYellow,See.Near,wx+14,bayZ).Box(wx+14.05f,wx+14.16f,wy+4.4f,wy+4.75f,bayZ-4.4f,bayZ+4.4f);
                }
                // Floodlight masts at the four corners of the proving ground gate pad.
                foreach(float fx in new[]{4502f+pdx,4598+pdx})foreach(float fz in new[]{-416f+pdz,-324+pdz})
                {
                    float fy=(float)OuterLand.Rise(fx,fz);
                    on.On(Part.Metal,See.Wide,fx,fz).Rod(new Vector3(fx,fy-.5f,fz),new Vector3(fx,fy+16,fz),.24f,.14f,6);
                    on.On(Part.Lamp,See.Wide,fx,fz).Box(fx-1.1f,fx+1.1f,fy+15.7f,fy+16.1f,fz-.35f,fz+.35f,true);
                }
            }
        }

        // ---- trees ----

        private static readonly List<Planted> outerTrees=new List<Planted>();
        private static int outerCount;
        private static readonly List<(Vector3 A,Vector3 B,float High,float U)> outerRows=new List<(Vector3,Vector3,float,float)>();
        private static void OuterTree(double x,double z,float high,TreeShape.Kind kind,Dice d,bool solid=true)
        {
            var foot=new Vector3((float)x,(float)OuterLand.Rise(x,z)-.05f,(float)z);// The usual ones stand with those of the city; the great one of a village is drawn by itself.
            if(high<=TallestTree*1.02f){streetKind=kind;trees.Add(new Tree(foot,high/TreeGrowth));streetKind=null;outerCount++;}else outerTrees.Add(new Planted(foot,d.Next()*6.28f,high*d.Range(.86f,1.1f),high,kind,d.Index(TreeShape.Shapes)));float r=.1f+.012f*high;if(solid)outerSolids.Add(new StaticBoxContact(foot-new Vector3(r,.8f,r),foot+new Vector3(r,3,r)));
        }
        private static bool Wood(double x,double z){if(OuterLand.OnCircuit(x,z)||OuterLand.OnProving(x,z)||HomeNear(x,z,14)||NewTownNear(x,z,10))return false;double d=Math.Sqrt((x-OuterLand.PondX)*(x-OuterLand.PondX)+(z-OuterLand.PondZ)*(z-OuterLand.PondZ));return d>OuterLand.PondR+9;}
        private static void OuterTrees()
        {
            outerCount=0;var d=new Dice(4411);HillGrid(out float ox,out float oz,out _,out _);
            // Along the roads of the country, on alternate sides, and in small woods where nobody has a field.
            foreach(var w in OuterLand.Ways)
            {
                if(w.Kind==OuterLand.Kind.Highway)continue;bool isle=w.Points[0].X<0;double step=w.Kind==OuterLand.Kind.Country?22:isle?17:31;
                for(double s=34;s<w.Length-34;s+=step*(.8+.4*d.Next()))foreach(int side in new[]{-1,1})
                {
                    if(d.Next()<(isle?.12f:.35f))continue;OuterLand.At(w,s,side*(w.Half+4.2+1.6*d.Next()),out double x,out double z,out _,out _,out _);if(x>0&&x<3090||OuterLand.Edge(x,z,out _,out _)<3.3||!Wood(x,z)||HomeNear(x,z,11))continue;
                    OuterTree(x,z,d.Range(5.5f,8.5f),isle?TreeShape.Kind.Zelkova:w.Kind==OuterLand.Kind.Country?TreeShape.Kind.Cherry:TreeShape.Kind.Zelkova,d);
                }
            }
            for(int k=0;k<6200&&outerCount<1800;k++)
            {
                double x=1600+d.Next()*3600,z=-2500+d.Next()*4200,wild=Math.Sin(x/173+1)*Math.Sin(z/151+2)+.5*Math.Sin((x-z)/97);if(wild>-.62||!OuterLand.Beyond(x,z)||OuterLand.Edge(x,z,out _,out _)<7||!Wood(x,z)||OuterLand.RiverDistance(x,z)<OuterLand.RiverHalfWidth+8)continue;int i=(int)Math.Floor((x-ox)/LandCell),j=(int)Math.Floor((z-oz)/LandCell);
                if(FieldAt(i,j,ox+(i+.5)*LandCell,oz+(j+.5)*LandCell)>0)continue;OuterTree(x,z,d.Range(6,10.5f),d.Next()<.6f?TreeShape.Kind.Zelkova:TreeShape.Kind.Plane,d);
            }
            // The edges of the woods on the hills around, as rows seen from afar.
            for(int k=0;k<640;k++)
            {
                double x=1800+d.Next()*3700,z=-2900+d.Next()*5200,a=d.Next()*Math.PI;bool far=k>=480;if(far){x=-760-d.Next()*560;z=d.Next()<.5f?-2600+d.Next()*2000:420+d.Next()*1800;}float u=d.Next(),high=d.Range(10,16);int steps=5+d.Index(9);Vector3 last=default;bool joined=false;
                for(int q=0;q<steps;q++){double y=OuterLand.Ground(x,z);bool keep=OuterLand.Beyond(x,z)&&y>14&&!OuterLand.OnCircuit(x,z)&&!OuterLand.OnProving(x,z)&&OuterLand.Edge(x,z,out _,out _)>20;var foot=new Vector3((float)x,(float)y-1.2f,(float)z);if(keep&&joined)outerRows.Add((last,foot,high,u+q*.25f));joined=keep;last=foot;a+=(d.Next()-.5)*.4;x+=Math.Cos(a)*15;z+=Math.Sin(a)*15;}
            }
        }
    }
}
