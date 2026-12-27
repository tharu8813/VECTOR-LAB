using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The bag of the player: how its things are laid out, how one walks through them, and the pictures of them.
    public static class BagChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Bag: "+message);}
        public static void Run()
        {
            var own=new TownItem("우산","Umbrella",0,TownItem.Look.Umbrella);var second=new TownItem("다른 우산","Other",0,TownItem.Look.GreenUmbrella);TownItem burger=TownMenus.Burger[0],cola=TownMenus.Burger[5],book=TownMenus.Shelf(23,ShopRooms.Fit.Snacks)[0];
            Require(own.Umbrella&&second.Umbrella&&!own.Eaten&&!burger.Umbrella&&!book.Umbrella,"Umbrellas are known");
            var list=new List<(TownItem Item,int Count)>();BagGrid.Fill(new List<TownItem>(),own,list);Require(list.Count==1&&list[0].Item==own,"Never empty: the own umbrella is there");
            BagGrid.Fill(new List<TownItem>{book,cola,burger,cola,second,book,cola},own,list);Require(list.Count==5&&list[0]==(own,1)&&list[1]==(second,1)&&list[2]==(burger,1)&&list[3]==(cola,3)&&list[4]==(book,2),"Heaps in order");
            Require(BagGrid.Move(0,12,1,0)==1&&BagGrid.Move(0,12,-1,0)==0&&BagGrid.Move(4,12,1,0)==5&&BagGrid.Move(11,12,1,0)==11,"Sideways");
            Require(BagGrid.Move(1,12,0,1)==6&&BagGrid.Move(8,12,0,1)==11&&BagGrid.Move(10,12,0,1)==10&&BagGrid.Move(3,12,0,-1)==3&&BagGrid.Move(9,12,0,-1)==4,"Up and down");
            Require(BagGrid.Top(0,14,3)==0&&BagGrid.Top(0,15,3)==1&&BagGrid.Top(2,4,3)==0&&BagGrid.Top(1,9,3)==1,"Scrolls with the one in focus");
            // A cube of one colour fills the middle, leaves the corners clear, and its top is the lightest side.
            var b=new MapBuilder();b.Box(-.5f,.5f,0,1,-.5f,.5f,true);var m=b.ToMesh();var tris=new List<int>(m.High);const int size=64;var data=ItemPicture.Draw(m.Vertices,m.Normals,m.Vertices,tris,size,(float u,float v,out float r,out float g,out float e)=>{r=.8f;g=.4f;e=.2f;});
            int At(int x,int y)=>(y*size+x)*4;Require(data.Length==size*size*4&&data[At(32,32)+3]==255&&data[At(1,1)+3]==0&&data[At(62,62)+3]==0,"In the middle, clear at the edges");
            Require(data[At(32,32)]>data[At(32,32)+1]&&data[At(32,32)+1]>data[At(32,32)+2]&&data[At(32,32+20)]>data[At(32+8,32-8)],"Its colour, and light from above");
            Debug.Log("VECTOR LAB BAG PASS");
        }
    }
}
