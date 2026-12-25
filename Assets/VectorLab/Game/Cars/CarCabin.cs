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
                        Thread=>(.40f,.27f,.17f,0f,.2f),Soft=>(.02f,.02f,.02f,0f,.3f),Leather=>(.16f,.09f,.05f,0f,.4f),Lining=>(.04f,.03f,.03f,0f,.2f),_=>(.014f,.014f,.015f,0f,.42f)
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
        // A vent in the dashboard: frame, dark hole and slats that look at the seats.
        private static void Vent(Kit kit,float x,float y,float z,float wide,float high)
        {
            float w=wide*.5f,h=high*.5f;const float rim=.0035f,o=.010f;
            Block(kit[Gloss],x-w,x+w,y-h,y+h,z-.002f,z+.03f);
            Block(kit[Metal],x-w-rim,x+w+rim,y+h,y+h+rim,z-o,z+.03f);Block(kit[Metal],x-w-rim,x+w+rim,y-h-rim,y-h,z-o,z+.03f);
            Block(kit[Metal],x-w-rim,x-w,y-h,y+h,z-o,z+.03f);Block(kit[Metal],x+w,x+w+rim,y-h,y+h,z-o,z+.03f);
            int slats=Math.Max(3,(int)(high/.011f));
            for(int k=0;k<slats;k++)
            {
                float a=y-h+(k+.5f)*high/slats;var on=kit[Black];
                on.Quad(new Vector3(x-w,a-.0025f,z-o+.001f),new Vector3(x-w,a+.0025f,z-.002f),new Vector3(x+w,a+.0025f,z-.002f),new Vector3(x+w,a-.0025f,z-o+.001f),new Vector3(0,1,-1));
                on.Quad(new Vector3(x-w,a-.0045f,z-o+.001f),new Vector3(x-w,a-.0025f,z-o+.001f),new Vector3(x+w,a-.0025f,z-o+.001f),new Vector3(x+w,a-.0045f,z-o+.001f),Vector3.back);
            }
            // The tab one moves them with.
            Block(kit[Metal],x-.006f,x+.006f,y-.004f,y+.004f,z-o-.004f,z-o+.002f);
        }
        private static void Knob(Kit kit,Vector3 at,Vector3 way,float radius,float deep,string body=Black)
        {kit[Metal].Rod(at,at+way*(deep*.55f),radius,radius,20);kit[body].Rod(at,at+way*deep,radius*.86f,radius*.80f,20);}
        // Dashboard, console and roof. The part is the body without its doors and steering wheel.
        public static CarModel.Part Inside(CarModel.Part body)
        {
            var kit=new Kit();
            float Face(float x,float y){float t=Hit(body,new Vector3(x,y,.30f),new Vector3(0,0,1),Soft);return t<.6f?.30f+t:.68f;}
            float Top(float x,float z){float t=Hit(body,new Vector3(x,.72f,z),new Vector3(0,-1,0),Soft);return t<.3f?.72f-t:.55f;}
            // Vents: a pair below the middle screen and one at either end.
            foreach(float x in new[]{-.045f,.145f})Vent(kit,x,.728f,Face(x,.728f),.150f,.046f);
            foreach(float x in new[]{-.620f,.620f})Vent(kit,x,.728f,Face(x,.728f),.105f,.050f);
            // Hazard switch between them.
            {float z=Face(.05f,.728f);Block(kit[Gloss],.036f,.064f,.712f,.744f,z-.006f,z+.02f);kit[Red].Quad(new Vector3(.041f,.720f,z-.0065f),new Vector3(.050f,.737f,z-.0065f),new Vector3(.050f,.737f,z-.0065f),new Vector3(.059f,.720f,z-.0065f),Vector3.back);}
            // A strip of metal in front of the passenger and stitches along the edge above it.
            for(float x=.250f;x<.535f;x+=.055f)
            {float a=x,b=x+.055f,za=Face(a,.728f),zb=Face(b,.728f);kit[Glow].Quad(new Vector3(a,.7215f,za-.0035f),new Vector3(a,.7245f,za-.0035f),new Vector3(b,.7245f,zb-.0035f),new Vector3(b,.7215f,zb-.0035f),Vector3.back);kit[Metal].Quad(new Vector3(a,.725f,za-.004f),new Vector3(a,.732f,za-.004f),new Vector3(b,.732f,zb-.004f),new Vector3(b,.725f,zb-.004f),Vector3.back);
             kit[Black].Quad(new Vector3(a,.732f,za-.004f),new Vector3(a,.733f,za+.004f),new Vector3(b,.733f,zb+.004f),new Vector3(b,.732f,zb-.004f),Vector3.up);}
            void Stitches(float x0,float x1,float y){for(float x=x0;x<x1;x+=.009f){float z=Face(x,y);kit[Thread].Rod(new Vector3(x,y,z-.0006f),new Vector3(x+.0055f,y+.0006f,z-.0006f),.0009f,.0009f,4,false);}}
            Stitches(.23f,.70f,.795f);Stitches(-.70f,-.57f,.795f);
            // Climate panel: two knobs, a row of keys and a small display.
            {
                float z=Math.Min(Face(-.06f,.63f),Face(.16f,.63f));Block(kit[Gloss],-.085f,.185f,.600f,.668f,z-.007f,z+.02f);
                foreach(float x in new[]{-.052f,.152f}){Knob(kit,new Vector3(x,.634f,z-.007f),Vector3.back,.0215f,.020f);Block(kit[Mark],x-.001f,x+.001f,.642f,.650f,z-.0280f,z-.0268f);}
                for(int k=0;k<5;k++){float x=-.006f+k*.028f;Block(kit[Black],x-.012f,x+.012f,.607f,.622f,z-.011f,z);Block(kit[Mark],x-.004f,x+.004f,.6135f,.6155f,z-.0116f,z);}
                Block(kit[Mark],.012f,.026f,.643f,.645f,z-.0076f,z);Block(kit[Mark],.036f,.064f,.638f,.650f,z-.0076f,z);Block(kit[Mark],.074f,.088f,.643f,.645f,z-.0076f,z);
            }
            // Start button right of the wheel, light switch left of it.
            {float z=Face(-.155f,.728f);Knob(kit,new Vector3(-.155f,.728f,z),Vector3.back,.0165f,.009f,Gloss);Block(kit[Red],-.159f,-.151f,.734f,.736f,z-.0096f,z);}
            {float z=Face(-.665f,.655f);Knob(kit,new Vector3(-.655f,.655f,z),Vector3.back,.019f,.014f);}
            // Glove box: the gap round its lid, and its handle.
            {
                float z(float x,float y)=>Face(x,y)-.0008f;const float l=.27f,r=.63f,lo=.60f,hi=.690f;
                foreach(float y in new[]{lo,hi})for(float x=l;x<r-.01f;x+=.06f)kit[Gloss].Quad(new Vector3(x,y-.0018f,z(x,y)),new Vector3(x,y+.0018f,z(x,y)),new Vector3(x+.06f,y+.0018f,z(x+.06f,y)),new Vector3(x+.06f,y-.0018f,z(x+.06f,y)),Vector3.back);
                foreach(float x in new[]{l,r})for(int k=0;k<3;k++){float a=lo+k*.03f,b=a+.03f;kit[Gloss].Quad(new Vector3(x-.0018f,a,z(x,a)),new Vector3(x-.0018f,b,z(x,b)),new Vector3(x+.0018f,b,z(x,b)),new Vector3(x+.0018f,a,z(x,a)),Vector3.back);}
                float h=z(.45f,.668f);Block(kit[Metal],.415f,.485f,.661f,.675f,h-.006f,h+.01f);
            }
            // Stalks and the housing of the steering column.
            {
                var way=CarModel.SteeringColumn;var up=new Vector3(0,.899f,.438f);var root=CarModel.SteeringMiddle+way*.045f;
                kit[Black].Rod(root,root+way*.20f,.040f,.055f,18);
                foreach(int s in new[]{-1,1}){var a=root+way*.03f+new Vector3(s*.03f,0,0);var b=a+new Vector3(s*.135f,0,0)+up*.022f;kit[Black].Rod(a,b,.0075f,.0075f,10);kit[Gloss].Rod(b,b+new Vector3(s*.032f,0,0)+up*.004f,.0105f,.0095f,12);kit[Mark].Rod(b,b+new Vector3(s*.003f,0,0),.0107f,.0107f,12);}
            }
            // Console: a glossy field with the gate of the lever, cup holders, keys and a tray.
            {
                float y=Top(0,.26f);Block(kit[Metal],-.078f,.078f,y-.01f,y+.0030f,.128f,.592f);Block(kit[Gloss],-.075f,.075f,y-.01f,y+.0042f,.131f,.589f);
                Block(kit[Black],-.013f,.013f,y,y+.0055f,.195f,.325f);
                // P, R, N and D are only marks beside the gate.
                for(int k=0;k<4;k++){float z=.26f+(k-1.5f)*LeverStep;Block(kit[k==1?Red:Mark],.022f,.030f,y,y+.0048f,z-.0035f,z+.0035f);}
                foreach(float z in new[]{.405f,.497f}){var c=new Vector3(0,y+.004f,z);kit[Metal].Rod(c,c+Vector3.up*.006f,.0425f,.0405f,28);kit[Black].Rod(c,c+Vector3.up*.0066f,.0375f,.0375f,28);}
                foreach(int s in new[]{-1,1})for(int k=0;k<3;k++){float z=.20f+k*.045f;Block(kit[Black],s*.056f-.012f,s*.056f+.012f,y,y+.0085f,z-.016f,z+.016f);Block(kit[Mark],s*.056f-.004f,s*.056f+.004f,y,y+.0090f,z-.001f,z+.001f);}
                // Parking brake.
                Block(kit[Black],-.019f,.019f,y,y+.010f,.142f,.166f);Block(kit[Red],-.007f,.007f,y,y+.0105f,.153f,.156f);
                float arm=Top(0,-.10f);foreach(int s in new[]{-1,1})for(float z=-.27f;z<.055f;z+=.009f)kit[Thread].Rod(new Vector3(s*.055f,Math.Max(arm,Top(s*.055f,z))+.0006f,z),new Vector3(s*.055f,Math.Max(arm,Top(s*.055f,z))+.0006f,z+.0055f),.0009f,.0009f,4,false);
            }
            // Sun visors against the roof, and the lamp between them.
            {
                float Roof(float x,float z){float t=Hit(body,new Vector3(x,1.13f,z),Vector3.up);return t<.3f?1.13f+t:1.27f;}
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
            foreach(int s in new[]{-1,1})
            {
                var on=kit[Lining];on.Quad(new Vector3(s*.64f,.29f,.80f),new Vector3(s*.64f,.70f,.80f),new Vector3(s*.64f,.70f,1.0f),new Vector3(s*.64f,.29f,1.0f),Vector3.left*s);
                on.Quad(new Vector3(s*.50f,.296f,-.48f),new Vector3(s*.50f,.296f,1.0f),new Vector3(s*.848f,.296f,1.0f),new Vector3(s*.848f,.296f,-.48f),Vector3.up);
                on.Quad(new Vector3(s*.64f,.30f,.80f),new Vector3(s*.64f,.84f,.80f),new Vector3(s*.845f,.84f,.80f),new Vector3(s*.845f,.30f,.80f),Vector3.back);
            }
            return kit.Join(255);
        }
        // Handle, switches, loudspeaker and pocket on the inside of a door. Null where there is no wall.
        public static CarModel.Part Door(CarModel.Part door,int panel)
        {
            if(panel<2||panel>5)return null;
            var kit=new Kit();int s=panel%2==0?-1:1;bool front=panel<4;float back=front?-.10f:-1.08f,middle=back+.24f;
            float Wall(float y,float z){float t=Hit(door,new Vector3(s*.5f,y,z),new Vector3(s,0,0),Lining);return t<.5f?.5f+t:float.NaN;}
            float wall=Wall(.68f,middle+.1f);if(float.IsNaN(wall))return null;
            void Box(string name,float x0,float x1,float y0,float y1,float z0,float z1)=>Block(kit[name],Math.Min(s*x0,s*x1),Math.Max(s*x0,s*x1),y0,y1,z0,z1);
            // The arm rest is held by the door, and the door is lined in leather above it.
            Box(Soft,.795f,wall+.01f,.585f,.622f,back-.01f,back+.52f);
            Box(Metal,wall-.0045f,wall+.01f,.668f,.6745f,back,back+.62f);Box(Glow,wall-.0035f,wall+.01f,.6655f,.668f,back,back+.62f);Box(Leather,wall-.009f,wall+.01f,.682f,.725f,back,back+.62f);
            for(float z=back+.01f;z<back+.60f;z+=.009f)kit[Thread].Rod(new Vector3(s*(wall-.0096f),.6875f,z),new Vector3(s*(wall-.0096f),.6875f,z+.0055f),.0009f,.0009f,4,false);
            // Handle in its dish.
            float at=back+.47f;Box(Gloss,wall-.0035f,wall+.01f,.630f,.664f,at-.055f,at+.055f);
            kit[Metal].Rod(new Vector3(s*(wall-.016f),.647f,at-.045f),new Vector3(s*(wall-.024f),.647f,at+.045f),.0065f,.0055f,10);kit[Metal].Rod(new Vector3(s*wall,.647f,at-.042f),new Vector3(s*(wall-.016f),.647f,at-.042f),.006f,.006f,8);
            // Window switches on the arm rest: four for the driver, one for everybody else.
            int keys=panel==2?4:1;float top=.6245f;Box(Gloss,.735f,.790f,top-.01f,top+.0045f,middle+.06f,middle+(keys>1?.175f:.115f));
            for(int k=0;k<keys;k++){float x=keys>1&&k%2==1?.775f:keys>1?.750f:.7625f,z=middle+.088f+k/2*.045f;Box(Black,x-.0095f,x+.0095f,top,top+.0095f,z-.014f,z+.014f);Box(Mark,x-.003f,x+.003f,top,top+.010f,z-.001f,z+.001f);}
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
        // Keys on the spokes and the badge on the hub; turns with the wheel, whose middle is the origin.
        public static CarModel.Part Wheel()
        {
            var kit=new Kit();var way=CarModel.SteeringColumn*-1;var up=new Vector3(0,.899f,.438f);
            Vector3 P(float x,float y,float d)=>new Vector3(x,0,0)+up*y+way*d;
            void Key(string name,float x0,float x1,float y0,float y1,float low,float high)
            {
                var on=kit[name];on.Quad(P(x0,y0,high),P(x0,y1,high),P(x1,y1,high),P(x1,y0,high),way);on.Quad(P(x0,y1,low),P(x0,y1,high),P(x1,y1,high),P(x1,y1,low),up);on.Quad(P(x0,y0,low),P(x0,y0,high),P(x1,y0,high),P(x1,y0,low),up*-1);
                on.Quad(P(x0,y0,low),P(x0,y1,low),P(x0,y1,high),P(x0,y0,high),Vector3.left);on.Quad(P(x1,y0,low),P(x1,y1,low),P(x1,y1,high),P(x1,y0,high),Vector3.right);
            }
            foreach(int s in new[]{-1,1})
            {
                Key(Black,Math.Min(s*.060f,s*.112f),Math.Max(s*.060f,s*.112f),-.0165f,.0165f,.004f,.0095f);Key(Gloss,Math.Min(s*.0615f,s*.1105f),Math.Max(s*.0615f,s*.1105f),-.015f,.015f,.004f,.0105f);
                foreach(float y in new[]{-.0075f,.0075f})foreach(float x in new[]{.0735f,.0985f}){Key(Black,s*x-.0105f,s*x+.0105f,y-.0062f,y+.0062f,.004f,.0125f);Key(Mark,s*x-.0026f,s*x+.0026f,y-.0006f,y+.0006f,.01f,.0128f);}
            }
            kit[Metal].Rod(P(0,.004f,.018f),P(0,.004f,.0275f),.0165f,.0155f,24);kit[Gloss].Rod(P(0,.004f,.018f),P(0,.004f,.0280f),.0128f,.0128f,24);kit[Metal].Rod(P(-.008f,.004f,.0282f),P(.008f,.004f,.0282f),.0014f,.0014f,6);
            return kit.Join(255);
        }
        // Boot, stem and knob about the foot of the lever.
        public static CarModel.Part Lever()
        {
            var kit=new Kit();kit[Soft].Rod(Vector3.zero,new Vector3(0,.030f,.002f),.026f,.012f,14);kit[Metal].Rod(new Vector3(0,.022f,.001f),new Vector3(0,.075f,.006f),.0065f,.0065f,12);
            kit[Soft].Rod(new Vector3(0,.068f,.005f),new Vector3(0,.092f,.007f),.013f,.021f,18,false);kit[Soft].Rod(new Vector3(0,.092f,.007f),new Vector3(0,.112f,.009f),.021f,.017f,18);kit[Metal].Rod(new Vector3(0,.110f,.009f),new Vector3(0,.1135f,.0092f),.0135f,.0125f,18);
            return kit.Join(255);
        }
    }
}
