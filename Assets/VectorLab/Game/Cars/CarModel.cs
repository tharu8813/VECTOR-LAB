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
            public Group[] Groups;
        }
        // Corners as seen from outside: lower left, lower right, upper right,
        // upper left. Marks are the same points in metres on the pane.
        public sealed class Window
        {
            public bool Laminated;
            public Vector3[] Corners,Marks;
        }
        public const string Magic="VLCAR1";
        private const int MaxVertices=200000,MaxIndices=1500000;
        public string Name { get; private set; }
        public Part Body { get; private set; }
        public Part Glass { get; private set; }
        // The front left wheel about its axle, outside towards -X.
        public Part Wheel { get; private set; }
        public Part Caliper { get; private set; }
        public Window[] Windows { get; private set; }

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
            part.Vertices=new Vector3[n];part.Normals=new Vector3[n];part.U=new float[n];part.V=new float[n];part.Pane=new byte[n];
            for(int i=0,at=0;i<n;i++,at+=18)
            {
                part.Vertices[i]=new Vector3(Place(raw,at),Place(raw,at+3),Place(raw,at+6));
                part.Normals[i]=new Vector3((sbyte)raw[at+9],(sbyte)raw[at+10],(sbyte)raw[at+11]).normalized;
                part.U[i]=(short)(raw[at+12]|raw[at+13]<<8)/2500f;part.V[i]=(short)(raw[at+14]|raw[at+15]<<8)/2500f;part.Pane[i]=raw[at+16];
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
        // 24 bits, 1/20000 m.
        private static float Place(byte[] raw,int at)=>((raw[at]|raw[at+1]<<8|raw[at+2]<<16)<<8>>8)/20000f;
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
