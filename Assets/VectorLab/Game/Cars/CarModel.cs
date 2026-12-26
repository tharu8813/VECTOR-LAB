using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace VectorLab.Research
{
    // A car made by tools/CarImport: how it looks, already fitted to the wheels
    // of the soft body frame. +X right, +Y up from the ground, +Z forward.
    public sealed class CarModel
    {
        public enum Role : byte { Plain, Paint, TailLamp, HeadLamp, Indicator, Glass, Cover, Trim }
        public sealed class Group
        {
            public string Name,Texture;
            public float R,G,B,Metallic,Smoothness;
            public Role Role;
            public int[] Indices;
        }
        public sealed class Part
        {
            public Vector3[] Vertices,Normals;
            public float[] U,V;
            // Window number of a glass vertex, 255 elsewhere.
            public byte[] Pane;
            // Door, bonnet or boot lid a vertex belongs to, 255 for the body.
            public byte[] Panel;
            public Group[] Groups;
        }
        // Corners as seen from outside: lower left, lower right, upper right,
        // upper left. Marks are the same points in metres on the pane.
        public sealed class Window
        {
            public bool Laminated;
            public Vector3[] Corners,Marks;
        }
        // A door, the bonnet or the boot lid, shut: the ends of its hinge, its
        // latch, the way it opens and how far, rad.
        public sealed class Hinged
        {
            public Vector3 HingeA,HingeB,Latch,Way;
            public float Furthest,Mass;
            // Does not open: one with the body.
            public bool Fixed;
        }
        public const string Magic="VLCAR2";
        private const int MaxVertices=200000,MaxIndices=1500000;
        public string Name { get; private set; }
        public Part Body { get; private set; }
        public Part Glass { get; private set; }
        // The front left wheel about its axle, outside towards -X.
        public Part Wheel { get; private set; }
        public Part Caliper { get; private set; }
        public Window[] Windows { get; private set; }
        // Bonnet, boot lid, then front left, front right, rear left, rear right door.
        public Hinged[] Panels { get; private set; }

        // The shape lies in the frame of its driver. Shift: from there to the frame on the ground. Fit: from its outline to that of the soft body.
        public Vector3 Shift { get; private set; }
        public Vector3 Fit { get; private set; }=new Vector3(1,1,1);
        // Made out of a car of the fleet: only what shows from the road was modelled.
        public bool Plain { get; private set; }
        // Middle of each wheel over the ground, for those that stand elsewhere than the wheels of the soft body.
        public Vector3[] Hubs { get; private set; }
        public Vector3 Flap { get; private set; }=new Vector3(-.9f,.80f,-1.86f);
        public float Tail { get; private set; }=-2.47f;
        public static CarModel Build(string name,Part body,Part glass,Part wheel,Window[] windows,Hinged[] panels,Vector3 shift,Vector3 fit,Vector3[] hubs,Vector3 flap,float tail)=>
            new CarModel{Name=name,Body=body,Glass=glass,Wheel=wheel,Windows=windows,Panels=panels,Shift=shift,Fit=fit,Hubs=hubs,Flap=flap,Tail=tail,Plain=true};

        public static CarModel Parse(byte[] data)
        {
            if(data==null)throw new ArgumentNullException(nameof(data));
            try
            {
                using(var reader=new BinaryReader(new MemoryStream(data,false),Encoding.UTF8))
                {
                    if(Encoding.ASCII.GetString(reader.ReadBytes(Magic.Length))!=Magic)throw new ArgumentException("Not a car file");
                    var car=new CarModel{Name=Text(reader)};
                    car.Body=ReadPart(reader);car.Glass=ReadPart(reader);car.Wheel=ReadPart(reader);car.Caliper=ReadPart(reader);
                    int count=reader.ReadInt32();if(count<0||count>8)throw new ArgumentException("Window count");
                    car.Windows=new Window[count];
                    for(int i=0;i<count;i++)
                    {
                        var window=new Window{Laminated=reader.ReadByte()!=0,Corners=new Vector3[4],Marks=new Vector3[4]};
                        for(int k=0;k<4;k++)window.Corners[k]=new Vector3(Number(reader),Number(reader),Number(reader));
                        for(int k=0;k<4;k++)window.Marks[k]=new Vector3(Number(reader),Number(reader),0);
                        car.Windows[i]=window;
                    }
                    foreach(byte pane in car.Glass.Pane)if(pane!=255&&pane>=count)throw new ArgumentException("Window number");
                    count=reader.ReadInt32();if(count<0||count>16)throw new ArgumentException("Panel count");
                    car.Panels=new Hinged[count];
                    Vector3 Point()=>new Vector3(Number(reader),Number(reader),Number(reader));
                    for(int i=0;i<count;i++)
                    {
                        var p=car.Panels[i]=new Hinged{HingeA=Point(),HingeB=Point(),Latch=Point(),Way=Point(),Furthest=Number(reader),Mass=Number(reader)*10};
                        if((p.HingeB-p.HingeA).magnitude<.1f||Math.Abs(p.Way.magnitude-1)>.01f||p.Furthest<=0||p.Mass<=0)throw new ArgumentException("Panel hinge");
                    }
                    foreach(var part in new[]{car.Body,car.Glass})foreach(byte panel in part.Panel)if(panel!=255&&panel>=count)throw new ArgumentException("Panel number");
                    if(reader.BaseStream.Position!=data.Length)throw new ArgumentException("Extra data");
                    return car;
                }
            }
            catch(EndOfStreamException e){throw new ArgumentException("Car file cut short",e);}
        }
        private static string Text(BinaryReader reader)
        {int length=reader.ReadByte();var bytes=reader.ReadBytes(length);if(bytes.Length!=length)throw new EndOfStreamException();return Encoding.UTF8.GetString(bytes);}
        private static float Number(BinaryReader reader)
        {float x=reader.ReadSingle();if(float.IsNaN(x)||float.IsInfinity(x)||Math.Abs(x)>10)throw new ArgumentException("Number out of range");return x;}
        private static Part ReadPart(BinaryReader reader)
        {
            int groups=reader.ReadInt32();if(groups<1||groups>64)throw new ArgumentException("Group count");
            var part=new Part{Groups=new Group[groups]};var counts=new int[groups];
            for(int i=0;i<groups;i++)
            {
                var group=new Group{Name=Text(reader),R=Number(reader),G=Number(reader),B=Number(reader),Metallic=Number(reader),Smoothness=Number(reader)};
                byte role=reader.ReadByte();if(role>(byte)Role.Trim)throw new ArgumentException("Group role");
                group.Role=(Role)role;group.Texture=Text(reader);
                counts[i]=reader.ReadInt32();if(counts[i]<3||counts[i]%3!=0||counts[i]>MaxIndices)throw new ArgumentException("Index count");
                part.Groups[i]=group;
            }
            int n=reader.ReadInt32();if(n<3||n>MaxVertices)throw new ArgumentException("Vertex count");
            var raw=reader.ReadBytes(n*18);if(raw.Length!=n*18)throw new EndOfStreamException();
            part.Vertices=new Vector3[n];part.Normals=new Vector3[n];part.U=new float[n];part.V=new float[n];part.Pane=new byte[n];part.Panel=new byte[n];
            for(int i=0,at=0;i<n;i++,at+=18)
            {
                part.Vertices[i]=new Vector3(Place(raw,at),Place(raw,at+3),Place(raw,at+6));
                part.Normals[i]=new Vector3((sbyte)raw[at+9],(sbyte)raw[at+10],(sbyte)raw[at+11]).normalized;
                part.U[i]=(short)(raw[at+12]|raw[at+13]<<8)/2500f;part.V[i]=(short)(raw[at+14]|raw[at+15]<<8)/2500f;part.Pane[i]=raw[at+16];part.Panel[i]=raw[at+17];
            }
            for(int g=0;g<groups;g++)
            {
                raw=reader.ReadBytes(counts[g]*4);if(raw.Length!=counts[g]*4)throw new EndOfStreamException();
                var indices=new int[counts[g]];Buffer.BlockCopy(raw,0,indices,0,raw.Length);
                foreach(int i in indices)if(i<0||i>=n)throw new ArgumentException("Triangle index");
                part.Groups[g].Indices=indices;
            }
            return part;
        }
        // The triangles of one panel, 255 for the body without them. Null when there are none.
        public static Part Only(Part part,int panel)
        {
            var at=new int[part.Vertices.Length];int n=0;
            for(int i=0;i<at.Length;i++)at[i]=part.Panel[i]==panel?n++:-1;
            var groups=new System.Collections.Generic.List<Group>();
            foreach(var g in part.Groups)
            {
                var kept=new System.Collections.Generic.List<int>();foreach(int i in g.Indices)if(at[i]>=0)kept.Add(at[i]);
                if(kept.Count>0)groups.Add(new Group{Name=g.Name,Texture=g.Texture,R=g.R,G=g.G,B=g.B,Metallic=g.Metallic,Smoothness=g.Smoothness,Role=g.Role,Indices=kept.ToArray()});
            }
            if(groups.Count==0)return null;
            var r=new Part{Vertices=new Vector3[n],Normals=new Vector3[n],U=new float[n],V=new float[n],Pane=new byte[n],Panel=new byte[n],Groups=groups.ToArray()};
            for(int i=0;i<at.Length;i++)
            {int k=at[i];if(k<0)continue;r.Vertices[k]=part.Vertices[i];r.Normals[k]=part.Normals[i];r.U[k]=part.U[i];r.V[k]=part.V[i];r.Pane[k]=part.Pane[i];r.Panel[k]=(byte)panel;}
            return r;
        }
        // 24 bits, 1/20000 m.
        private static float Place(byte[] raw,int at)=>((raw[at]|raw[at+1]<<8|raw[at+2]<<16)<<8>>8)/20000f;
        // The steering wheel of the driver on the left, as the importer builds it
        // into the cabin: its middle, the way of its column, and how far it may reach.
        public static readonly Vector3 SteeringMiddle=new Vector3(-.37f,.80f,.50f),SteeringColumn=new Vector3(0,-.438f,.899f);
        private const float SteeringReach=.21f,SteeringDeep=.05f;
        // Parts the wheel from the rest: every connected piece that lies in its disc. Null when there is none.
        public static Part TakeSteering(Part part,out Part wheel)
        {
            var parent=new int[part.Vertices.Length];var place=new System.Collections.Generic.Dictionary<Vector3,int>();
            for(int i=0;i<parent.Length;i++)if(place.TryGetValue(part.Vertices[i],out int k))parent[i]=k;else{parent[i]=i;place.Add(part.Vertices[i],i);}
            int Root(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
            foreach(var g in part.Groups)if(g.Name=="Dash")for(int i=0;i<g.Indices.Length;i+=3)
            {parent[Root(g.Indices[i+1])]=Root(g.Indices[i]);parent[Root(g.Indices[i+2])]=Root(g.Indices[i]);}
            var outside=new System.Collections.Generic.HashSet<int>();
            foreach(var g in part.Groups)if(g.Name=="Dash")foreach(int i in g.Indices)
            {
                var d=part.Vertices[i]-SteeringMiddle;float deep=Vector3.Dot(d,SteeringColumn);
                if(Math.Abs(deep)>SteeringDeep||(d-SteeringColumn*deep).magnitude>SteeringReach)outside.Add(Root(i));
            }
            var rest=new System.Collections.Generic.List<Group>();wheel=null;
            Group With(Group g,int[] indices)=>new Group{Name=g.Name,Texture=g.Texture,R=g.R,G=g.G,B=g.B,Metallic=g.Metallic,Smoothness=g.Smoothness,Role=g.Role,Indices=indices};
            Part Like(Group[] groups)=>new Part{Vertices=part.Vertices,Normals=part.Normals,U=part.U,V=part.V,Pane=part.Pane,Panel=part.Panel,Groups=groups};
            foreach(var g in part.Groups)
            {
                if(g.Name!="Dash"){rest.Add(g);continue;}
                var stay=new System.Collections.Generic.List<int>();var turn=new System.Collections.Generic.List<int>();
                for(int i=0;i<g.Indices.Length;i+=3)for(int k=0;k<3;k++)(outside.Contains(Root(g.Indices[i]))?stay:turn).Add(g.Indices[i+k]);
                if(stay.Count>0)rest.Add(With(g,stay.ToArray()));
                if(turn.Count>0)wheel=Compact(Like(new[]{With(g,turn.ToArray())}));
            }
            return Like(rest.ToArray());
        }
        // Without the vertices that no triangle uses.
        internal static Part Compact(Part part)
        {
            var at=new int[part.Vertices.Length];for(int i=0;i<at.Length;i++)at[i]=-1;int n=0;
            foreach(var g in part.Groups)foreach(int i in g.Indices)if(at[i]<0)at[i]=n++;
            var r=new Part{Vertices=new Vector3[n],Normals=new Vector3[n],U=new float[n],V=new float[n],Pane=new byte[n],Panel=new byte[n],Groups=part.Groups};
            for(int i=0;i<at.Length;i++)if(at[i]>=0){int k=at[i];r.Vertices[k]=part.Vertices[i];r.Normals[k]=part.Normals[i];r.U[k]=part.U[i];r.V[k]=part.V[i];r.Pane[k]=part.Pane[i];r.Panel[k]=part.Panel[i];}
            foreach(var g in r.Groups)for(int i=0;i<g.Indices.Length;i++)g.Indices[i]=at[g.Indices[i]];
            return r;
        }
        // The same part with its lamps split into left and right, the turn signals into front and rear as well.
        public static Part Sides(Part part)
        {
            var groups=new System.Collections.Generic.List<Group>();
            foreach(var g in part.Groups)
            {
                bool turning=g.Role==Role.Indicator;if(!turning&&g.Role!=Role.TailLamp&&g.Role!=Role.HeadLamp){groups.Add(g);continue;}
                for(int part4=0;part4<(turning?4:2);part4++)
                {
                    int side=part4&1;var kept=new System.Collections.Generic.List<int>();
                    for(int i=0;i<g.Indices.Length;i+=3)if(part.Vertices[g.Indices[i]].x<0==(side==0)&&(!turning||part.Vertices[g.Indices[i]].z>0==part4<2))for(int k=0;k<3;k++)kept.Add(g.Indices[i+k]);
                    if(kept.Count>0)groups.Add(new Group{Name=g.Name+(!turning?"":part4<2?" front":" rear")+(side==0?" L":" R"),Texture=g.Texture,R=g.R,G=g.G,B=g.B,Metallic=g.Metallic,Smoothness=g.Smoothness,Role=g.Role,Indices=kept.ToArray()});
                }
            }
            return new Part{Vertices=part.Vertices,Normals=part.Normals,U=part.U,V=part.V,Pane=part.Pane,Panel=part.Panel,Groups=groups.ToArray()};
        }
        // How far each window vertex is from the edge of its window.
        public static float[] EdgeDistance(Part glass)
        {
            var place=new System.Collections.Generic.Dictionary<Vector3,int>();var id=new int[glass.Vertices.Length];
            for(int i=0;i<id.Length;i++){if(!place.TryGetValue(glass.Vertices[i],out int k)){k=place.Count;place.Add(glass.Vertices[i],k);}id[i]=k;}
            var used=new System.Collections.Generic.Dictionary<(int,int),(int Count,int A,int B)>();
            foreach(var group in glass.Groups)
                for(int i=0;i<group.Indices.Length;i++)
                {
                    int a=group.Indices[i],b=group.Indices[i%3==2?i-2:i+1],x=Math.Min(id[a],id[b]),y=Math.Max(id[a],id[b]);
                    used.TryGetValue((x,y),out var e);used[(x,y)]=(e.Count+1,a,b);
                }
            var result=new float[id.Length];for(int i=0;i<result.Length;i++)result[i]=10;
            foreach(var e in used.Values)
            {
                if(e.Count!=1||glass.Pane[e.A]==255)continue;
                Vector3 a=glass.Vertices[e.A],d=glass.Vertices[e.B]-a;float length=Math.Max(1e-12f,d.sqrMagnitude);
                for(int i=0;i<result.Length;i++)
                {
                    if(glass.Pane[i]!=glass.Pane[e.A])continue;
                    var p=glass.Vertices[i]-a;float t=Mathf.Clamp01(Vector3.Dot(p,d)/length);
                    result[i]=Math.Min(result[i],(p-d*t).magnitude);
                }
            }
            return result;
        }
    }
}
