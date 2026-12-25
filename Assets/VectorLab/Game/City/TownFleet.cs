using System;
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
        public readonly struct Model
        {
            public readonly string Name;
            public readonly double Length,Width,High,Hood,Back,Front;
            public Model(string name,double length,double width,double high,double hood,double back,double front){Name=name;Length=length;Width=width;High=high;Hood=hood;Back=back;Front=front;}
        }
        public const int Sedan=0,Hatchback=1,Compact=2,Coupe=3,Minivan=4,Suv=5,Offroad=6,Pickup=7,Sport=8,Wagon=9,Taxi=10,Van=11,Saloon=12;
        // The last one is the player's saloon.
        public static readonly Model[] Models={
            new Model("Sedan",4.62,1.79,1.42,.95,-1.45,.72),new Model("Hatchback",4.19,1.72,1.43,.98,-1.95,.75),new Model("Compact",3.58,1.46,1.45,.92,-1.65,1.05),new Model("Coupe",4.49,1.73,1.35,.94,-1.6,.5),
            new Model("Minivan",4.89,1.79,1.87,1.16,-2.35,1.15),new Model("Suv",4.89,1.89,1.84,1.2,-2.35,.8),new Model("Offroad",4.18,1.87,1.66,1.17,-1.75,.42),new Model("Pickup",5.49,1.89,1.8,1.25,-.7,1.1),
            new Model("Sport",4.15,1.86,1.10,.8,-.6,1.2),new Model("Wagon",4.65,1.79,1.46,.96,-2.2,.72),new Model("Taxi",4.93,1.81,1.46,.96,-1.5,.7),new Model("Van",5.34,1.89,1.98,1.27,-2.6,1.45),new Model("Saloon",4.85,1.9,1.46,.92,-1.5,.75)};
        // How far the driver sits from where they sit in the player's car: to the right, up, ahead. The roof, the windows and the windscreen say so.
        private static readonly Vector3[] Seats={
            new Vector3(0,0,-.10f),new Vector3(0,0,-.10f),new Vector3(.05f,-.02f,-.05f),new Vector3(.02f,-.05f,-.28f),new Vector3(-.02f,.31f,.32f),new Vector3(-.04f,.30f,0),new Vector3(-.02f,.17f,-.30f),new Vector3(-.04f,.30f,.28f),
            new Vector3(0,-.12f,-.02f),new Vector3(0,0,-.10f),new Vector3(0,-.03f,-.04f),new Vector3(-.05f,.38f,.52f),new Vector3(0,0,0)};
        public static Vector3 Seat(int model)=>Seats[model];
        // Which one somebody drives; the numbers follow from the car, so no dice are spent.
        public static int Pick(CityLife.Kind kind,int number,int colour)
        {
            int h=(number*73+colour*31+17)%100;
            switch(kind)
            {
                case CityLife.Kind.Taxi:return Taxi;
                case CityLife.Kind.Van:return h<72?Van:Pickup;
                case CityLife.Kind.Saloon:return h<38?Sedan:h<64?Saloon:h<72?Wagon:Suv;
            }
            return h<20?Hatchback:h<43?Compact:h<49?Coupe:h<69?Minivan:h<91?Sedan:h<96?Offroad:h<98?Pickup:Sport;
        }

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
