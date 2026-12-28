using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace VectorLab.Research
{
    // The vehicles and things of the town that come from model packs (tools/FleetImport, licences in Fleet-license.txt).
    public sealed class TownFleet
    {
        public const string Magic="VLFLEET1";
        // How a vehicle counts for the traffic: sizes, height of the bonnet, and where the cabin begins and ends.
        public const int Sedan=0,Hatchback=1,Compact=2,Coupe=3,Minivan=4,Suv=5,Offroad=6,Pickup=7,Sport=8,Wagon=9,Taxi=10,Van=11,Saloon=12;
        // Numbers in CarCatalog.All; the first twelve are in Fleet.bytes, in this order.
        // Behind them the city bus, which nobody can choose in the menu.
        public static readonly CarKind[] Models=WithBus();
        public static readonly int Bus=CarCatalog.All.Length;
        private static CarKind[] WithBus()
        {
            var all=new List<CarKind>(CarCatalog.All);all.Add(new CarKind("Bus","시내버스","City bus","","",BusModel.Length,BusModel.Half*2,BusModel.High,BusModel.High,-5.1,5.1,Vector3.zero,CarSpec.Of("Bus",11200,5.2,6,900,1200,2100,6.2,new[]{3.36,1.91,1.42,1,.72,.62},.75,.86,.4),Vector3.one));return all.ToArray();
        }
        public static Vector3 Seat(int model)=>Models[model].Seat;
        public static int Pick(CityLife.Kind kind,int number,int colour)=>CarCatalog.Pick(kind,number,colour);

        public sealed class Entry
        {
            public string Name;
            // Whether the wheels have a picture of their own.
            public bool OwnWheel;
            public TownCar Body,Wheel;
        }
        public Entry[] Entries;
        public Entry Find(string name){foreach(var e in Entries)if(e.Name==name)return e;return null;}
        public static TownFleet Parse(byte[] data)
        {
            using var r=new BinaryReader(new MemoryStream(data));
            if(Encoding.ASCII.GetString(r.ReadBytes(8))!=Magic)throw new InvalidDataException("Not a fleet");
            Vector3 Point()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            TownCar Shape()
            {
                int n=r.ReadInt32();var car=new TownCar{Vertices=new Vector3[n],Normals=new Vector3[n],U=new float[n],V=new float[n]};
                for(int i=0;i<n;i++)car.Vertices[i]=Point();for(int i=0;i<n;i++)car.Normals[i]=Point();for(int i=0;i<n;i++){car.U[i]=r.ReadSingle();car.V[i]=r.ReadSingle();}
                for(int k=0;k<TownCar.Looks;k++)car.Indices[k]=Array.Empty<int>();
                int groups=r.ReadInt32();for(int g=0;g<groups;g++)
                {
                    int look=r.ReadInt32(),count=r.ReadInt32();if(look<0||look>=TownCar.Looks||count%3!=0)throw new InvalidDataException("Fleet group");
                    var old=car.Indices[look];var list=new int[old.Length+count];old.CopyTo(list,0);for(int i=0;i<count;i++){int at=r.ReadInt32();if(at<0||at>=n)throw new InvalidDataException("Fleet corner");list[old.Length+i]=at;}car.Indices[look]=list;
                }
                return car;
            }
            var fleet=new TownFleet{Entries=new Entry[r.ReadInt32()]};
            for(int i=0;i<fleet.Entries.Length;i++)
            {
                var e=fleet.Entries[i]=new Entry{Name=Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32())),OwnWheel=r.ReadInt32()!=0};
                float radius=r.ReadSingle();var hubs=new[]{Point(),Point(),Point(),Point()};e.Body=Shape();e.Wheel=Shape();e.Body.Hubs=hubs;e.Body.Radius=radius;
            }
            return fleet;
        }
    }
}
