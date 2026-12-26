using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What the car file leaves out of the cabin: vents, switches, the gear lever,
    // cup holders, door handles, and marks for the leather on seats and dashboard.
    // Everything is laid on the surfaces of the car as it was made.
    public static partial class CarCabin
    {
        public const string Pleats="Seat pleats",Leather="Seat",Soft="Dash",Lining="Lining",Black="Cabin black",Gloss="Cabin gloss",Metal="Cabin metal",Mark="Cabin mark",Red="Cabin red",Thread="Cabin thread",Lens="Cabin lens",Glow="Cabin glow";
        // Where the gear lever stands in Drive, and how far it moves from one place to the next.
        public static readonly Vector3 LeverFoot=new Vector3(0,.553f,.26f);
        public const float LeverStep=.022f;

        // Takes seats, dashboard and lining out of a part of the car. The rest keeps its vertices.
        public static CarModel.Part Take(CarModel.Part part,out CarModel.Part rest)
        {
            var stay=new List<CarModel.Group>();var cabin=new List<CarModel.Group>();
            foreach(var g in part.Groups)(g.Name==Leather||g.Name==Soft||g.Name==Lining?cabin:stay).Add(g);
            var all=cabin.Count==0?null:Unwrap(With(part,cabin.ToArray()));rest=stay.Count==0?null:CarModel.Compact(With(part,stay.ToArray()));return all;
        }
        private static CarModel.Part With(CarModel.Part p,CarModel.Group[] groups)=>new CarModel.Part{Vertices=p.Vertices,Normals=p.Normals,U=p.U,V=p.V,Pane=p.Pane,Panel=p.Panel,Groups=groups};
        private static CarModel.Group Like(CarModel.Group g,string name,int[] indices)=>
            new CarModel.Group{Name=name,Texture=g.Texture,R=g.R,G=g.G,B=g.B,Metallic=g.Metallic,Smoothness=g.Smoothness,Role=g.Role,Indices=indices};
        // Picture coordinates in metres from the side each face looks to. The middle of
        // the seats gets a picture of its own, laid out across the car from its centre line.
        public static CarModel.Part Unwrap(CarModel.Part part)
        {
            var place=new Dictionary<(int,int),int>();var from=new List<int>();var u=new List<float>();var v=new List<float>();var groups=new List<CarModel.Group>();
            foreach(var g in part.Groups)
            {
                var plain=new List<int>();var pleats=new List<int>();
                for(int i=0;i<g.Indices.Length;i+=3)
                {
                    Vector3 a=part.Vertices[g.Indices[i]],b=part.Vertices[g.Indices[i+1]],c=part.Vertices[g.Indices[i+2]],n=Vector3.Cross(b-a,c-a),m=(a+b+c)*(1/3f);
                    float x=Math.Abs(n.x),y=Math.Abs(n.y),z=Math.Abs(n.z);int axis=x>=y&&x>=z?0:y>=z?1:2;
                    // The seat itself and its back, not the head rest or the back of the backrest.
                    float outer=Math.Max(Math.Abs(a.x),Math.Max(Math.Abs(b.x),Math.Abs(c.x))),inner=Math.Min(Math.Abs(a.x),Math.Min(Math.Abs(b.x),Math.Abs(c.x)));
                    bool seat=g.Name==Leather&&axis!=0&&m.y<1.0f&&m.y>.45f&&(axis==1?n.y:n.z)>.8f*n.magnitude&&outer>.235f&&inner<.465f;int key=axis+(seat?3:0);
                    for(int k=0;k<3;k++)
                    {
                        int old=g.Indices[i+k];
                        if(!place.TryGetValue((old,key),out int at))
                        {
                            at=from.Count;place.Add((old,key),at);from.Add(old);var p=part.Vertices[old];
                            u.Add(seat?Math.Abs(p.x):axis==0?p.z:p.x);v.Add(axis==1?p.z:p.y);
                        }
                        (seat?pleats:plain).Add(at);
                    }
                }
                if(plain.Count>0)groups.Add(Like(g,g.Name,plain.ToArray()));if(pleats.Count>0)groups.Add(Like(g,Pleats,pleats.ToArray()));
            }
            int count=from.Count;var r=new CarModel.Part{Vertices=new Vector3[count],Normals=new Vector3[count],U=u.ToArray(),V=v.ToArray(),Pane=new byte[count],Panel=new byte[count],Groups=groups.ToArray()};
            for(int i=0;i<count;i++){int k=from[i];r.Vertices[i]=part.Vertices[k];r.Normals[i]=part.Normals[k];r.Pane[i]=part.Pane[k];r.Panel[i]=part.Panel[k];}
            return r;
        }
        // One part of two, either of which may be missing; groups of the same name become one.
        public static CarModel.Part Join(CarModel.Part a,CarModel.Part b)
        {
            if(a==null||b==null)return a??b;
            T[] Both<T>(T[] x,T[] y){var r=new T[x.Length+y.Length];x.CopyTo(r,0);y.CopyTo(r,x.Length);return r;}
            var groups=new List<CarModel.Group>();foreach(var g in a.Groups)groups.Add(Like(g,g.Name,(int[])g.Indices.Clone()));
            foreach(var g in b.Groups)
            {
                var moved=new int[g.Indices.Length];for(int i=0;i<moved.Length;i++)moved[i]=g.Indices[i]+a.Vertices.Length;
                int at=groups.FindIndex(q=>q.Name==g.Name);if(at<0)groups.Add(Like(g,g.Name,moved));else groups[at].Indices=Both(groups[at].Indices,moved);
            }
            return new CarModel.Part{Vertices=Both(a.Vertices,b.Vertices),Normals=Both(a.Normals,b.Normals),U=Both(a.U,b.U),V=Both(a.V,b.V),Pane=Both(a.Pane,b.Pane),Panel=Both(a.Panel,b.Panel),Groups=groups.ToArray()};
        }
        // Distance along a ray to the part, infinite when it misses.
        public static float Hit(CarModel.Part part,Vector3 from,Vector3 way,string only=null)
        {
            float best=float.PositiveInfinity;
            foreach(var g in part.Groups)
            {
                if(only!=null&&g.Name!=only)continue;
                for(int i=0;i<g.Indices.Length;i+=3)
                {
                    Vector3 a=part.Vertices[g.Indices[i]],e=part.Vertices[g.Indices[i+1]]-a,f=part.Vertices[g.Indices[i+2]]-a,p=Vector3.Cross(way,f);float det=Vector3.Dot(e,p);
                    if(Math.Abs(det)<1e-10f)continue;
                    var s=from-a;float u=Vector3.Dot(s,p)/det;if(u<0||u>1)continue;
                    var q=Vector3.Cross(s,e);float v=Vector3.Dot(way,q)/det;if(v<0||u+v>1)continue;
                    float t=Vector3.Dot(f,q)/det;if(t>.001f&&t<best)best=t;
                }
            }
            return best;
        }

        // Builders for each material, joined to one part at the end.
        private sealed class Kit
        {
            private readonly SortedDictionary<string,MapBuilder> all=new SortedDictionary<string,MapBuilder>(StringComparer.Ordinal);
            public MapBuilder this[string name]{get{if(!all.TryGetValue(name,out var b))all.Add(name,b=new MapBuilder());return b;}}
            public CarModel.Part Join(byte panel)
            {
                var vertices=new List<Vector3>();var normals=new List<Vector3>();var u=new List<float>();var v=new List<float>();var groups=new List<CarModel.Group>();
                foreach(var pair in all)
                {
                    var mesh=pair.Value.ToMesh();int first=vertices.Count;vertices.AddRange(mesh.Vertices);normals.AddRange(mesh.Normals);foreach(var p in mesh.Uv){u.Add(p.x);v.Add(p.y);}
                    var indices=new int[mesh.High.Length];for(int i=0;i<indices.Length;i++)indices[i]=mesh.High[i]+first;
                    var (r,g,b,metal,smooth)=pair.Key switch
                    {
                        Gloss=>(.008f,.008f,.009f,0f,.88f),Metal=>(.55f,.56f,.58f,1f,.72f),Mark=>(.34f,.34f,.33f,0f,.3f),Lens=>(.34f,.34f,.33f,0f,.6f),Glow=>(.10f,.095f,.09f,0f,.6f),Red=>(.50f,.02f,.015f,0f,.5f),
                        Thread=>(.40f,.27f,.17f,0f,.2f),Wood=>(.075f,.043f,.024f,0f,.58f),Soft=>(.02f,.02f,.02f,0f,.3f),Leather=>(.16f,.09f,.05f,0f,.4f),Lining=>(.04f,.03f,.03f,0f,.2f),_=>(.014f,.014f,.015f,0f,.42f)
                    };
                    groups.Add(new CarModel.Group{Name=pair.Key,Texture="",R=r,G=g,B=b,Metallic=metal,Smoothness=smooth,Role=CarModel.Role.Plain,Indices=indices});
                }
                int n=vertices.Count;if(n==0)return null;
                var part=new CarModel.Part{Vertices=vertices.ToArray(),Normals=normals.ToArray(),U=u.ToArray(),V=v.ToArray(),Pane=new byte[n],Panel=new byte[n],Groups=groups.ToArray()};
                for(int i=0;i<n;i++){part.Pane[i]=255;part.Panel[i]=panel;}
                return part;
            }
        }
        private static void Block(MapBuilder on,float x0,float x1,float y0,float y1,float z0,float z1)=>on.Box(x0,x1,y0,y1,z0,z1,true);
        private static void Knob(Kit kit,Vector3 at,Vector3 way,float radius,float deep,string body=Black)
        {kit[Metal].Rod(at,at+way*(deep*.55f),radius,radius,20);kit[body].Rod(at,at+way*deep,radius*.86f,radius*.80f,20);}
        // Dashboard, console and roof. The part is the body without its doors and steering wheel.
        public static CarModel.Part Inside(CarModel.Part body,bool plain=false,CarStyle style=null)
        {
            style??=CarStyle.First;
            var kit=new Kit();
            float Face(float x,float y){float t=Hit(body,new Vector3(x,y,.30f),new Vector3(0,0,1),Soft);return t<.6f?.30f+t:.68f;}
            float Top(float x,float z){float t=Hit(body,new Vector3(x,.72f,z),new Vector3(0,-1,0),Soft);return t<.3f?.72f-t:.55f;}
            if(style.Original)Dashboard(kit);else Fittings(kit,style);
            // Start button right of the wheel, light switch left of it.
            {float z=Face(-.155f,.728f);Knob(kit,new Vector3(-.155f,.728f,z),Vector3.back,.0165f,.009f,Gloss);Block(kit[Red],-.159f,-.151f,.734f,.736f,z-.0096f,z);}
            {float z=Face(-.665f,.655f);Knob(kit,new Vector3(-.655f,.655f,z),Vector3.back,.019f,.014f);}
            // Stalks and the housing of the steering column.
            {
                var way=CarModel.SteeringColumn;var up=new Vector3(0,.899f,.438f);var root=CarModel.SteeringMiddle+way*.045f;
                kit[Black].Rod(root,root+way*.20f,.040f,.055f,18);
                foreach(int s in new[]{-1,1}){var a=root+way*.03f+new Vector3(s*.03f,0,0);var b=a+new Vector3(s*.135f,0,0)+up*.022f;kit[Black].Rod(a,b,.0075f,.0075f,10);kit[Gloss].Rod(b,b+new Vector3(s*.032f,0,0)+up*.004f,.0105f,.0095f,12);kit[Mark].Rod(b,b+new Vector3(s*.003f,0,0),.0107f,.0107f,12);}
            }
            Console(kit,Top(0,.26f),Top(0,-.10f),style);
            // Sun visors against the roof, and the lamp between them.
            {
                float Roof(float x,float z){float t=Hit(body,new Vector3(x,1.13f,z),Vector3.up);return t<(plain?.9f:.3f)?1.13f+t:1.27f;}
                foreach(int s in new[]{-1,1})
                {
                    Vector3 P(float x,float z,float d)=>new Vector3(s*x,Math.Min(Roof(s*.2f,z),Roof(s*.5f,z))-d,z);const float x0=.17f,x1=.54f,z0=.30f,z1=.14f,a=.003f,b=.011f;var on=kit[Lining];
                    on.Quad(P(x0,z0,b),P(x1,z0,b),P(x1,z1,b),P(x0,z1,b),Vector3.down);on.Quad(P(x0,z1,a),P(x1,z1,a),P(x1,z1,b),P(x0,z1,b),Vector3.back);on.Quad(P(x0,z0,a),P(x1,z0,a),P(x1,z0,b),P(x0,z0,b),Vector3.forward);
                    on.Quad(P(x0,z0,a),P(x0,z1,a),P(x0,z1,b),P(x0,z0,b),Vector3.left*s);on.Quad(P(x1,z0,a),P(x1,z1,a),P(x1,z1,b),P(x1,z0,b),Vector3.right*s);
                    kit[Black].Rod(P(x0-.02f,z0,.014f),P(x1,z0,.014f),.004f,.004f,8);
                }
                float r=Roof(0,.02f);Block(kit[Lining],-.075f,.075f,r-.018f,r+.01f,-.045f,.085f);foreach(int s in new[]{-1,1}){Block(kit[Lens],s*.040f-.024f,s*.040f+.024f,r-.0205f,r,-.01f,.045f);Block(kit[Black],s*.040f-.008f,s*.040f+.008f,r-.0215f,r,-.033f,-.020f);}
            }
            // Closes the gaps between dashboard, floor and door, where one saw the road.
            if(!plain)foreach(int s in new[]{-1,1})
            {
                var on=kit[Lining];on.Quad(new Vector3(s*.64f,.29f,.80f),new Vector3(s*.64f,.70f,.80f),new Vector3(s*.64f,.70f,1.0f),new Vector3(s*.64f,.29f,1.0f),Vector3.left*s);
                on.Quad(new Vector3(s*.50f,.296f,-.48f),new Vector3(s*.50f,.296f,1.0f),new Vector3(s*.848f,.296f,1.0f),new Vector3(s*.848f,.296f,-.48f),Vector3.up);
                on.Quad(new Vector3(s*.64f,.30f,.80f),new Vector3(s*.64f,.84f,.80f),new Vector3(s*.845f,.84f,.80f),new Vector3(s*.845f,.30f,.80f),Vector3.back);
            }
            return kit.Join(255);
        }
        // Handle, switches, loudspeaker and pocket on the inside of a door. Null where there is no wall.
        public static CarModel.Part Door(CarModel.Part door,int panel,CarStyle style=null)
        {
            style??=CarStyle.First;
            if(panel<2||panel>5)return null;
            var kit=new Kit();int s=panel%2==0?-1:1;bool front=panel<4;float back=front?-.10f:-1.08f,middle=back+.24f;
            float Wall(float y,float z){float t=Hit(door,new Vector3(s*.5f,y,z),new Vector3(s,0,0),Lining);return t<.5f?.5f+t:float.NaN;}
            float wall=Wall(.68f,middle+.1f);if(float.IsNaN(wall))return null;
            // In a narrow car all that lies on the arm rest is nearer.
            float near=wall<.80f?wall-.845f:0;
            void Box(string name,float x0,float x1,float y0,float y1,float z0,float z1)=>Block(kit[name],Math.Min(s*x0,s*x1),Math.Max(s*x0,s*x1),y0,y1,z0,z1);
            // The arm rest is held by the door, and the door is lined in leather above it.
            Box(Soft,.795f+near,wall+.01f,.585f,.622f,back-.01f,back+.52f);
            DoorSkin(kit,s,back-.005f,back+.62f,Wall,style);Tile(kit,Leather,new Vector3(s*(.7625f+near),.6225f,back+.12f),Vector3.right,Vector3.forward,Vector3.up,.0270f,.1250f,-.01f,.0080f,.0050f,5);
            // Handle in its dish.
            float at=back+.47f;Box(Gloss,wall-.0035f,wall+.01f,.630f,.664f,at-.055f,at+.055f);
            kit[Metal].Rod(new Vector3(s*(wall-.016f),.647f,at-.045f),new Vector3(s*(wall-.024f),.647f,at+.045f),.0065f,.0055f,10);kit[Metal].Rod(new Vector3(s*wall,.647f,at-.042f),new Vector3(s*(wall-.016f),.647f,at-.042f),.006f,.006f,8);
            // Window switches on the arm rest: four for the driver, one for everybody else.
            int keys=panel==2?4:1;float top=.6245f;Box(Gloss,.735f+near,.790f+near,top-.01f,top+.0045f,middle+.06f,middle+(keys>1?.175f:.115f));
            for(int k=0;k<keys;k++){float x=near+(keys>1&&k%2==1?.775f:keys>1?.750f:.7625f),z=middle+.088f+k/2*.045f;Box(Black,x-.0095f,x+.0095f,top,top+.0095f,z-.014f,z+.014f);Box(Mark,x-.003f,x+.003f,top,top+.010f,z-.001f,z+.001f);}
            // Loudspeaker and pocket.
            {
                float z=back+.52f,w=Wall(.44f,z);if(!float.IsNaN(w))
                {
                    var c=new Vector3(s*w,.44f,z);var way=new Vector3(-s,0,0);kit[Metal].Rod(c,c+way*.006f,.078f,.076f,28);kit[Black].Rod(c,c+way*.0068f,.072f,.072f,28);
                    for(int ring=1;ring<4;ring++)for(int k=0;k<ring*7;k++){double a=2*Math.PI*k/(ring*7);var p=c+way*.0070f+new Vector3(0,(float)Math.Sin(a),(float)Math.Cos(a))*(ring*.019f);kit[Gloss].Rod(p-way*.002f,p,.004f,.004f,6);}
                }
                w=Wall(.40f,middle);if(!float.IsNaN(w)){Box(Black,w-.050f,w-.042f,.345f,.435f,back+.02f,back+.42f);Box(Black,w-.045f,w+.01f,.345f,.355f,back+.02f,back+.42f);foreach(float e in new[]{back+.02f,back+.412f})Box(Black,w-.045f,w+.01f,.35f,.435f,e,e+.008f);}
            }
            return kit.Join((byte)panel);
        }
        // Boot, stem and knob about the foot of the lever.
        public static CarModel.Part Lever(CarStyle style=null)
        {
            var kit=new Kit();var grip=style?.Lever??CarStyle.Grip.Leather;Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
            if(grip==CarStyle.Grip.Stub)
            {
                // A short switch in a frame.
                Tile(kit,Metal,V(0,.004f,0),Vector3.right,Vector3.forward,Vector3.up,.020f,.030f,-.004f,.006f,.002f,5);Tile(kit,Gloss,V(0,.030f,.004f),Vector3.right,Vector3.forward,Vector3.up,.0135f,.0215f,-.030f,.062f,.006f,4);
                Tile(kit,Leather,V(0,.030f,-.0005f),Vector3.right,Vector3.forward,Vector3.up,.0145f,.0185f,.005f,.054f,.006f,4);return kit.Join(255);
            }
            if(grip!=CarStyle.Grip.Leather)
            {
                kit[Soft].Rod(Vector3.zero,V(0,.040f,.003f),.034f,.011f,16);kit[Metal].Rod(V(0,.030f,.002f),V(0,.088f,.007f),.0060f,.0060f,12);
                if(grip==CarStyle.Grip.Tee){Band(kit,Black,V(-.032f,.100f,.008f),V(.032f,.100f,.008f),Vector3.up,Vector3.back,.0135f,.0150f,3);Band(kit,Metal,V(-.020f,.1135f,.008f),V(.020f,.1135f,.008f),Vector3.up,Vector3.back,.0018f,.0060f,3);return kit.Join(255);}
                var ball=new Vector3[9,20];for(int i=0;i<9;i++)for(int k=0;k<20;k++){double a=Math.PI*(.04+.94*i/8),b=k*Math.PI/10;ball[i,k]=V((float)(.0195*Math.Sin(a)*Math.Cos(b)),(float)(.0975-.0195*Math.Cos(a)),(float)(.008+.0195*Math.Sin(a)*Math.Sin(b)));}
                kit[Black].Loft(ball);kit[Metal].Rod(V(0,.1155f,.008f),V(0,.1175f,.0082f),.0085f,.0080f,16);return kit.Join(255);
            }
            kit[Soft].Rod(Vector3.zero,new Vector3(0,.030f,.002f),.026f,.012f,14);kit[Metal].Rod(new Vector3(0,.022f,.001f),new Vector3(0,.075f,.006f),.0065f,.0065f,12);
            kit[Leather].Rod(new Vector3(0,.068f,.005f),new Vector3(0,.092f,.007f),.013f,.021f,22,false);kit[Leather].Rod(new Vector3(0,.092f,.007f),new Vector3(0,.112f,.009f),.021f,.017f,22);kit[Metal].Rod(new Vector3(0,.110f,.009f),new Vector3(0,.1135f,.0092f),.0135f,.0125f,18);
            return kit.Join(255);
        }
    }
}
