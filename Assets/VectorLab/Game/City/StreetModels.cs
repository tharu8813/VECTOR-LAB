using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace VectorLab.Research
{
    // The shapes of Models.bytes, made by tools/SeoulImport from Poly Haven models (CC0): each with up to three
    // shapes for near by and further away. They stand on zero and face +Z; the tree is one metre high.
    public sealed class StreetModels
    {
        public const string Magic="VLMODEL1",Path="Assets/VectorLab/Game/City/Resources/Seoul/Models.bytes";
        // Materials in Surfaces, by the number a part has in the file.
        public static readonly string[] Looks={"SeoulThings","SeoulTrunk","SeoulLeaves","SeoulGrille"};
        public sealed class Part{public int Look;public Vector3[] Vertices,Normals;public Vector3[] Pictures;public ushort[] Triangles;}
        public readonly Dictionary<string,Part[][]> Shapes=new Dictionary<string,Part[][]>();
        public static StreetModels Parse(byte[] data)
        {
            using var r=new BinaryReader(new MemoryStream(data));if(Encoding.ASCII.GetString(r.ReadBytes(8))!=Magic)throw new InvalidDataException("Not street models");
            var all=new StreetModels();int count=r.ReadInt32();
            for(int i=0;i<count;i++)
            {
                string name=Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32()));var shapes=new Part[r.ReadInt32()][];
                for(int s=0;s<shapes.Length;s++)
                {
                    shapes[s]=new Part[r.ReadInt32()];
                    for(int k=0;k<shapes[s].Length;k++)
                    {
                        var p=shapes[s][k]=new Part{Look=r.ReadInt32()};int n=r.ReadInt32();if(p.Look<0||p.Look>=Looks.Length)throw new InvalidDataException("Look of "+name);
                        Vector3 Point()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        p.Vertices=new Vector3[n];p.Normals=new Vector3[n];p.Pictures=new Vector3[n];for(int j=0;j<n;j++)p.Vertices[j]=Point();for(int j=0;j<n;j++)p.Normals[j]=Point();for(int j=0;j<n;j++)p.Pictures[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),0);
                        p.Triangles=new ushort[r.ReadInt32()];if(p.Triangles.Length%3!=0)throw new InvalidDataException("Faces of "+name);
                        for(int j=0;j<p.Triangles.Length;j++)if((p.Triangles[j]=r.ReadUInt16())>=n)throw new InvalidDataException("Corner of "+name);
                    }
                }
                all.Shapes.Add(name,shapes);
            }
            if(r.BaseStream.Position!=data.Length)throw new InvalidDataException("More than the models");
            return all;
        }
    }
}
