#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Every car of the list can be driven by the player and met in the town.
    public static class CarCatalogChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok){if(Environment.GetEnvironmentVariable("CARDBG")!=null)Console.WriteLine("!! "+what);else throw new InvalidOperationException("Cars: "+what);}}
        internal static CarModel Load(CarKind kind)
        {
            const string at="Assets/VectorLab/Game/";var first=CarModel.Parse(File.ReadAllBytes(at+"Cars/Resources/"+CarCatalog.First+".bytes"));if(kind.OwnFile)return kind.Name==first.Name?first:CarModel.Parse(File.ReadAllBytes(at+"Cars/Resources/"+kind.Name+".bytes"));
            var fleet=TownFleet.Parse(File.ReadAllBytes(at+"City/Resources/Fleet/Fleet.bytes"));var entry=fleet.Find(kind.Name);Require(entry!=null,"In the fleet: "+kind.Name);return FleetCar.Make(entry,kind,first);
        }
        public static void Run()
        {
            Require(CarCatalog.Names.Length==CarCatalog.All.Length&&CarCatalog.Names[0]==CarCatalog.First,"The menu offers them all");
            var met=new int[CarCatalog.All.Length];foreach(CityLife.Kind kind in Enum.GetValues(typeof(CityLife.Kind)))for(int i=0;i<4000;i++)met[CarCatalog.Pick(kind,i,i/100)]++;
            var names=new HashSet<string>();
            foreach(var kind in CarCatalog.All)
            {
                Require(names.Add(kind.Name)&&kind.Korean!=""&&kind.English!=""&&kind.Spec!=null&&CarSpec.For(kind.Name)==kind.Spec,"Complete and by one name: "+kind.Name);
                Require(met[CarCatalog.Index(kind.Name)]>0,"Met in the town: "+kind.Name);
                var car=Load(kind);string text=kind.Name+": ";
                foreach(var part in new[]{car.Body,car.Glass,car.Wheel})
                {
                    Require(part.Panel.Length==part.Vertices.Length&&part.Pane.Length==part.Vertices.Length&&part.U.Length==part.Vertices.Length,kind.Name+" is whole");
                    foreach(var g in part.Groups)foreach(int i in g.Indices)Require(i>=0&&i<part.Vertices.Length,kind.Name+" corners");
                }
                int front=-1;for(int i=0;i<car.Windows.Length;i++)if(car.Windows[i].Laminated){Require(front<0,"One windscreen: "+kind.Name);front=i;}Require(front==0,"A windscreen first: "+kind.Name);
                var map=new WindscreenMap(car);Require(map.Found,"Wipers find the glass of "+kind.Name);
                Require(car.Panels.Length>3&&CarModel.Only(car.Body,2)!=null&&CarModel.Only(car.Body,3)!=null&&CarModel.Only(car.Glass,2)!=null&&CarModel.Only(car.Glass,3)!=null,"Front doors with windows: "+kind.Name);
                foreach(int panel in new[]{2,3})Require(SideWindow.Of(car,CarModel.Only(car.Glass,panel),panel)?.Travel>.15f,"The side window goes down: "+kind.Name);
                foreach(bool left in new[]{true,false}){CarFace face=null;foreach(int panel in new[]{2,3})face??=CarFace.Mirror(CarModel.Only(car.Body,panel),left);Require(face!=null,"Mirror "+(left?"left":"right")+" of "+kind.Name);if(face==null)continue;text+=F($"mirror {face.HalfWidth*200:F0}x{face.HalfHeight*200:F0} cm ");}
                var shell=CarModel.Only(car.Body,255);shell=CarModel.TakeSteering(shell,out var wheel);Require(wheel!=null,"A steering wheel: "+kind.Name);Require(CarFace.Display(shell,true)!=null&&CarFace.Display(shell,false)!=null,"Both screens: "+kind.Name);
                // The driver looks over the bonnet: a fan of looks ahead meets glass before anything else.
                var eye=new DriverSeat().Eye;int free=0,all=0;
                for(int x=-6;x<=12;x+=2)for(int y=-5;y<=1;y+=2)
                {
                    var way=new Vector3(x*.05f,y*.02f,1).normalized;all++;float solid=CarCabin.Hit(shell,eye,way),pane=CarCabin.Hit(car.Glass,eye,way);if(solid>pane)free++;
                }
                text+=F($"sees {free} of {all} ahead ");Require(free>=all*.6f,F($"The driver of {kind.Name} sees the road: {free} of {all}"));
                float roof=CarCabin.Hit(shell,eye,Vector3.up);text+=F($"roof {roof*100:F0} cm over the eyes, ");Require(roof>.09f&&roof<.75f,F($"A roof over the driver of {kind.Name}: {roof:F2}"));
                var low=9f;foreach(var v in car.Body.Vertices)low=Math.Min(low,v.y+car.Shift.y);Require(low>.04f,F($"{kind.Name} is clear of the ground: {low:F2}"));
                Console.WriteLine(text+F($"{car.Windows.Length} windows, {car.Body.Vertices.Length} corners, met {met[CarCatalog.Index(kind.Name)]}"));
            }
            Console.WriteLine("VECTOR LAB CAR LIST PASS | "+CarCatalog.All.Length+" cars for the player and the town");
        }
    }
}
#endif
