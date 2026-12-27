using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Nothing of a house stands in the room of a shop, and the town beyond the ring looks like one.
    public static class TownEdgeChecks
    {
        private static void Require(bool ok,string text){if(!ok)throw new InvalidOperationException(text);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        public static void Rooms(){Clear();InSeoul(Clear);}
        public static void Beyond(){Edge();InSeoul(Edge);}
        private static void InSeoul(Action check){SpatialCity.Use(SpatialCity.Plan.Seoul);try{check();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}

        // Walls of houses, as they are drawn, against every room behind a shop window.
        private static void Clear()
        {
            var meshes=SpatialCityScenery.CreateMeshes();var rooms=SpatialCityScenery.Rooms;var near=new Dictionary<(int,int),List<int>>();int shops=0;var bad=new HashSet<int>();
            (int,int) Cell(Vector3 p)=>((int)Math.Floor(p.x/16),(int)Math.Floor(p.z/16));
            for(int i=0;i<rooms.Count;i++)
            {
                if(rooms[i].Hall!=null)continue;shops++;var (cx,cz)=Cell(rooms[i].Middle);
                for(int u=-1;u<=1;u++)for(int v=-1;v<=1;v++){if(!near.TryGetValue((cx+u,cz+v),out var list))near[(cx+u,cz+v)]=list=new List<int>();list.Add(i);}
            }
            foreach(var p in meshes)
            {
                bool wall=p.Part>=SpatialCityScenery.Part.Office&&p.Part<=SpatialCityScenery.Part.Trim||p.Part>=SpatialCityScenery.Part.OfficeTwo&&p.Part<=SpatialCityScenery.Part.ApartmentTwo;if(!wall)continue;
                foreach(var t in new[]{p.Mesh.High,p.Mesh.Low})for(int k=0;t!=null&&k+2<t.Length;k+=3)
                {
                    Vector3 a=p.Mesh.Vertices[t[k]],b=p.Mesh.Vertices[t[k+1]],c=p.Mesh.Vertices[t[k+2]];if(Math.Min(a.y,Math.Min(b.y,c.y))>3||!near.TryGetValue(Cell((a+b+c)*(1f/3)),out var list))continue;
                    foreach(int i in list)
                    {
                        if(bad.Contains(i))continue;var r=rooms[i];var right=r.Turn(Vector3.right);
                        for(int u=0;u<=8;u++)for(int v=0;u+v<=8;v++)
                        {var d=a+(b-a)*(u/8f)+(c-a)*(v/8f)-r.Corner;float x=Vector3.Dot(d,right),z=Vector3.Dot(d,r.Into);if(x>.12f&&x<r.Hi-r.Lo-.12f&&z>.3f&&z<r.Depth-.1f&&d.y>.1f&&d.y<2.9f)bad.Add(i);}
                    }
                }
            }
            Require(shops>1000&&bad.Count==0,F($"Walls stand in {bad.Count} of {shops} shops of {SpatialCity.Current}, the first at {(bad.Count>0?rooms[bad.First()].Middle:Vector3.zero)}"));
            // Also verify no two street shop footprints overlap (especially at building corners).
            (float x0,float x1,float z0,float z1) Box(SpatialCityScenery.ShopSpace r)
            {
                if(r.Side==0)return (r.Inner,r.Inner+r.Depth,r.Lo,r.Hi);
                if(r.Side==1)return (r.Inner-r.Depth,r.Inner,r.Lo,r.Hi);
                if(r.Side==2)return (r.Lo,r.Hi,r.Inner,r.Inner+r.Depth);
                return (r.Lo,r.Hi,r.Inner-r.Depth,r.Inner);
            }
            int overlaps=0;Vector3 firstOverlap=Vector3.zero;
            for(int i=0;i<rooms.Count;i++)
            {
                if(rooms[i].Hall!=null||!near.TryGetValue(Cell(rooms[i].Middle),out var list))continue;
                var a=Box(rooms[i]);
                foreach(int j in list)
                {
                    if(j<=i||rooms[j].Hall!=null)continue;
                    var b=Box(rooms[j]);
                    if(Math.Min(a.x1,b.x1)-Math.Max(a.x0,b.x0)>.05f&&Math.Min(a.z1,b.z1)-Math.Max(a.z0,b.z0)>.05f)
                    {overlaps++;if(overlaps==1)firstOverlap=rooms[i].Middle;}
                }
            }
            Require(overlaps==0,F($"{overlaps} overlapping shop pairs in {SpatialCity.Current}, first at {firstOverlap}"));
            // What is in a shop stays in it: nothing passes the front of the house, 0.3 m before the window, and into the walls it goes only a little.
            var seen=new Dictionary<ShopRooms.Fit,int>();var out_=new List<string>();
            foreach(var r in rooms)
            {
                if(r.Hall!=null)continue;seen.TryGetValue(r.Fit,out int n);if(n>=16)continue;seen[r.Fit]=n+1;var room=r.Fill();float wide=r.Hi-r.Lo,most=0;Vector3 worst=default;
                foreach(var b in new[]{room.Mesh,room.Signs,room.Boards})foreach(var v in b.ToMesh().Vertices)
                {float over=Math.Max(-v.z-.22f,Math.Max(Math.Max(-v.x,v.x-wide),Math.Max(v.z-r.Depth,v.y-r.Tall))-.38f);if(over>most){most=over;worst=v;}}
                if(most>.12f)out_.Add(F($"{r.Fit} at {r.Middle}: {most:F2} m out at {worst}"));
            }
            Require(seen.Count>=20&&out_.Count==0,F($"Things reach out of {out_.Count} shops of {SpatialCity.Current}: {string.Join(" | ",out_.Take(6))}"));
            Debug.Log(F($"VECTOR LAB SHOP ROOMS PASS | {SpatialCity.Current}: {shops} shops, no wall or shop overlap in any of them"));
        }
        private static void Edge()
        {
            var far=SpatialCityScenery.Buildings.Where(h=>!h.Solid&&h.Venue==null).ToList();var whole=far.Where(h=>h.From==0).ToList();
            int low=whole.Count(h=>h.Floors<=5),middle=whole.Count(h=>h.Floors>5&&h.Floors<14),tall=far.Count(h=>h.Floors>=14),fronts=whole.Count(h=>h.Shops!=0),styles=far.Select(h=>h.Style).Distinct().Count();
            foreach(var h in far)foreach(double x in new[]{h.X0,h.X1})foreach(double z in new[]{h.Z0,h.Z1})
                Require(SpatialCity.RingAt(x,z,out _,out _,out _)>50,F($"A house of the far town stands at the ring: {x:F0} {z:F0}"));
            for(int i=0;i<whole.Count;i++)for(int k=i+1;k<whole.Count;k++)
            {var a=whole[i];var b=whole[k];Require(a.X1<=b.X0+.05f||b.X1<=a.X0+.05f||a.Z1<=b.Z0+.05f||b.Z1<=a.Z0+.05f,F($"Two houses of the far town in one place: {a.X0:F0} {a.Z0:F0}"));}
            // No kind of house may fill the view alone.
            float most=far.GroupBy(h=>h.Style).Max(g=>g.Count())/(float)far.Count;
            Require(far.Count>400&&styles==5&&most<.5f&&low>100&&middle>40&&tall>15&&fronts>60,F($"The far town of {SpatialCity.Current}: {far.Count} houses, {low} low, {middle} middle, {tall} tall, {fronts} with shops, {styles} styles, the most common {most:P0}"));
            Debug.Log(F($"VECTOR LAB FAR TOWN PASS | {SpatialCity.Current}: {far.Count} houses, {low} low, {middle} of middle height, {tall} tall, {fronts} with shops, most common front {most*100:F0} %"));
        }
    }
}
