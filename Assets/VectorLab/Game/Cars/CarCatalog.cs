using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // One kind of car: what the player picks in the menu and what drives in the town are the same.
    public sealed class CarKind
    {
        public readonly string Name,Korean,English,AboutKorean,AboutEnglish;
        // As drawn, m; where the hood, the roof and the windscreen are, for what hides behind it.
        public readonly double Length,Width,High,Hood,Back,Front;
        // How far the driver sits from where they sit in the first car: to the right, up, ahead.
        public readonly Vector3 Seat;
        public readonly CarSpec Spec;
        public readonly CarStyle Style;
        // A file of its own under Cars/Resources; the others are in Fleet.bytes.
        public readonly bool OwnFile;
        // The engine lies behind the seats, and the luggage in front.
        public readonly bool EngineBehind;
        // Colour of the player's one, linear.
        public readonly Vector3 Paint;
        // How often it is met among the cars, vans, taxis and saloons of the town.
        private readonly double[] shares;
        public double Share(CityLife.Kind kind)=>shares[(int)kind];
        public CarKind(string name,string korean,string english,string aboutKorean,string aboutEnglish,double length,double width,double high,double hood,double back,double front,Vector3 seat,CarSpec spec,Vector3 paint,double car=0,double van=0,double taxi=0,double saloon=0,bool ownFile=false,bool engineBehind=false)
        {
            Name=name;Style=CarStyle.Of(name);Korean=korean;English=english;AboutKorean=aboutKorean;AboutEnglish=aboutEnglish;Length=length;Width=width;High=high;Hood=hood;Back=back;Front=front;Seat=seat;Spec=spec;Paint=paint;OwnFile=ownFile;EngineBehind=engineBehind;
            shares=new double[Enum.GetValues(typeof(CityLife.Kind)).Length];shares[(int)CityLife.Kind.Sedan]=car;shares[(int)CityLife.Kind.Van]=van;shares[(int)CityLife.Kind.Taxi]=taxi;shares[(int)CityLife.Kind.Saloon]=saloon;
        }
    }
    // Every car of the game. A new one is one more row here, with its shape in Fleet.bytes (tools/FleetImport)
    // or in a file of its own (tools/CarImport): the menu offers it and, with a share, the town drives it.
    public static class CarCatalog
    {
        private static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        private static double[] Six(double first,double last){var r=new double[6];for(int i=0;i<6;i++){double x=i/5.0;r[i]=first*Math.Pow(last/first,1-Math.Pow(1-x,1.35));}return r;}
        private static double[] Five=>new[]{3.55,1.96,1.28,.95,.76};
        private static double[] Seven=>new[]{3.13,2.19,1.63,1.29,1.03,.84,.69};
        private static double[] Eight=>new[]{4.71,3.14,2.11,1.67,1.29,1,.84,.67};
        public static readonly CarKind[] All=
        {
            new CarKind("Sedan","중형 세단","Sedan","무난한 네 문짜리 세단","An ordinary saloon with four doors",4.62,1.79,1.42,.95,-1.45,.72,V(0,0,-.10f),CarSpec.Of("Sedan",1480,.64,4,238,1600,4600,3.55,Six(3.72,.62),1.02,1,.20,33000,3200,35),V(.36f,.02f,.02f),car:22,saloon:38),
            new CarKind("Hatchback","해치백","Hatchback","작고 다루기 쉬운 다섯 문짜리 해치백","A small car with five doors, easy to handle",4.19,1.72,1.43,.98,-1.95,.75,V(0,0,-.10f),CarSpec.Of("Hatchback",1265,.62,4,172,2600,5000,4.05,Six(3.60,.66),1.00,1,.24,31500,3050,37),V(.03f,.10f,.32f),car:20),
            new CarKind("Compact","경차","City car","골목에 어울리는 가장 작은 차","The smallest of all, made for narrow lanes",3.58,1.46,1.45,.92,-1.65,1.05,V(.05f,-.02f,-.05f),CarSpec.Of("Compact",955,.60,3,92,2900,5300,4.35,Five,.90,.94,.34,29500,2900,39),V(.55f,.35f,.03f),car:23),
            new CarKind("Coupe","쿠페","Coupe","낮고 넓은 두 문짜리 쿠페","Low and wide, with two doors",4.49,1.73,1.35,.94,-1.6,.5,V(.02f,-.05f,-.28f),CarSpec.Of("Coupe",1535,.61,6,420,1800,5200,3.30,Eight,1.14,1.09,.13,36500,3700,34,5950,.66),V(.05f,.055f,.065f),car:6),
            new CarKind("Minivan","미니밴","Minivan","온 가족이 타는 높은 차","A tall one for the whole family",4.89,1.79,1.87,1.16,-2.35,1.15,V(-.02f,.31f,.32f),CarSpec.Of("Minivan",2060,.95,6,338,3000,5100,3.75,Six(3.95,.67),.92,.96,.26,30500,2950,36),V(.60f,.60f,.58f),car:20),
            new CarKind("Suv","대형 SUV","Large SUV","높고 무거운 검은색 SUV","High, heavy and black",4.89,1.89,1.84,1.2,-2.35,.8,V(-.04f,.30f,0),CarSpec.Of("Suv",2480,1.06,8,583,2800,4600,3.35,Eight,.95,.99,.19,32000,3050,35,5700,.66),V(1,1,1),saloon:28),
            new CarKind("Offroad","오프로드","Off-roader","각진 네모 상자 모양의 험로용 차","A square box for rough ground",4.18,1.87,1.66,1.17,-1.75,.42,V(-.02f,.17f,-.30f),CarSpec.Of("Offroad",1890,1.18,6,347,2200,4500,4.30,Five,.84,.93,.30,28500,2750,38,5400),V(.10f,.14f,.06f),car:5),
            new CarKind("Pickup","픽업트럭","Pickup","짐칸이 달린 긴 트럭","A long one with a bed for loads",5.49,1.89,1.8,1.25,-.7,1.1,V(-.04f,.30f,.28f),CarSpec.Of("Pickup",2310,1.12,6,550,1500,3300,3.45,Six(4.10,.65),.86,.95,.28,34000,3000,33,4300,.70),V(.34f,.35f,.36f),car:2,van:28),
            new CarKind("Sport","스포츠카","Sports car","바닥에 붙은 두 사람용 스포츠카","A seat for two, close to the ground",4.15,1.86,1.10,.8,-.6,1.2,V(0,-.27f,-.02f),CarSpec.Of("Sport",1395,.63,8,565,3200,6300,3.75,Seven,1.27,1.20,.08,43000,4500,33,6050,.62),V(.50f,.03f,.02f),car:2,engineBehind:true),
            new CarKind("Wagon","왜건","Estate car","세단에 넓은 짐칸을 더한 왜건","A saloon with room for luggage",4.65,1.79,1.46,.96,-2.2,.72,V(0,0,-.10f),CarSpec.Of("Wagon",1665,.68,4,370,1700,3600,3.10,Six(4.00,.61),1.04,1.02,.18,34000,3300,35,4800),V(.08f,.16f,.13f),saloon:8),
            new CarKind("Taxi","택시","Taxi","거리에서 보는 그 택시","The very one seen in the streets",4.93,1.81,1.46,.96,-1.5,.7,V(0,-.03f,-.04f),CarSpec.Of("Taxi",1530,.66,4,194,3200,4700,4.20,Six(3.60,.70),.94,.95,.28,30500,2950,37,5500),V(.69f,.155f,.009f),taxi:100),
            new CarKind("Van","승합 밴","Van","짐을 싣는 크고 높은 밴","Large and tall, for goods",5.34,1.89,1.98,1.27,-2.6,1.45,V(-.05f,.38f,.52f),CarSpec.Of("Van",2290,1.42,4,360,1400,3000,3.90,Six(4.20,.75),.80,.90,.36,35500,3050,36,4100),V(.024f,.095f,.34f),van:72),
            new CarKind("Gourami","고라미","Gourami","대형 고급 세단. 원작 “Gourami - Luxury Saloon”, 제작 Fishboe, CC BY 4.0, 게임에 맞게 고침","A large luxury saloon. Based on “Gourami - Luxury Saloon” by Fishboe, CC BY 4.0, changed for this game",4.85,1.9,1.46,.92,-1.5,.75,V(0,0,0),CarSpec.Gourami,V(.43f,.43f,.43f),saloon:26,ownFile:true)
        };
        // The first one is what a new player gets.
        public const string First="Gourami";
        public static readonly string[] Names=Order();
        private static string[] Order(){var list=new List<string>{First};foreach(var k in All)if(k.Name!=First)list.Add(k.Name);return list.ToArray();}
        public static int Index(string name){for(int i=0;i<All.Length;i++)if(All[i].Name==name)return i;return -1;}
        public static CarStyle Style(string name)=>Find(name)?.Style??CarStyle.First;
        public static CarKind Find(string name){int i=Index(name);return i<0?null:All[i];}
        // Which one somebody drives; the numbers follow from the car, so no dice are spent.
        public static int Pick(CityLife.Kind kind,int number,int colour)
        {
            double sum=0;foreach(var k in All)sum+=k.Share(kind);double at=((number*73+colour*31+17)%100+.5)/100*sum;
            for(int i=0;i<All.Length;i++){at-=All[i].Share(kind);if(at<0)return i;}
            return Index(First);
        }
    }
}
