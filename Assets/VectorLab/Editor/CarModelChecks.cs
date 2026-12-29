using System;
using System.Collections.Generic;
using Debug=UnityEngine.Debug;
using Stopwatch=System.Diagnostics.Stopwatch;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The imported car: file, fit to the wheels, windows, and the skin that
    // follows the soft body through driving, a crash and torn parts.
    public static class CarModelChecks
    {
        public const string File="Assets/VectorLab/Game/Cars/Resources/Gourami.bytes";
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Car model: "+message);}
        public static void RunFile(){CarCatalogChecks.Run();OwnFile();}
        private static void OwnFile()
        {
            var data=System.IO.File.ReadAllBytes(File);var car=CarModel.Parse(data);
            Require(car.Name=="Gourami"&&car.Windows.Length==7,"Name or windows");
            int triangles=0;foreach(var part in new[]{car.Body,car.Glass,car.Wheel,car.Caliper})
            {
                int wrong=0,all=0;
                foreach(var g in part.Groups)for(int i=0;i<g.Indices.Length;i+=3)
                {
                    int a=g.Indices[i],b=g.Indices[i+1],c=g.Indices[i+2];all++;
                    if(Vector3.Dot(Vector3.Cross(part.Vertices[b]-part.Vertices[a],part.Vertices[c]-part.Vertices[a]),part.Normals[a]+part.Normals[b]+part.Normals[c])<0)wrong++;
                }
                Require(wrong<=all/200,"Triangles face against their normals: "+wrong+" of "+all);triangles+=all;
            }
            // Stands on the ground between the bumpers of the frame, same on both sides.
            Vector3 lo=Vector3.one*9,hi=-lo;foreach(var v in car.Body.Vertices){for(int k=0;k<3;k++){lo[k]=Math.Min(lo[k],v[k]);hi[k]=Math.Max(hi[k],v[k]);}}
            Require(lo.y>.05f&&lo.y<.30f&&hi.y>1.25f&&hi.y<1.5f&&Mathf.Abs(lo.x+hi.x)<.02f&&hi.x<1.05f,"Size "+lo+" "+hi);
            Require(hi.z>2.28f&&hi.z<2.42f&&lo.z<-2.2f&&lo.z>-2.52f,"Length "+lo.z+" "+hi.z);
            float radius=0;foreach(var v in car.Wheel.Vertices)radius=Math.Max(radius,new Vector3(0,v.y,v.z).magnitude);
            Require(Math.Abs(radius-RefinedUnsprungSuspension.Radius)<.012f,"Wheel radius "+radius);
            Require(car.Windows[0].Laminated&&car.Windows[0].Corners[0].z>.2f,"Windscreen first");
            for(int i=0;i<7;i++)
            {
                var w=car.Windows[i];var c=w.Corners;var middle=(c[0]+c[1]+c[2]+c[3])*.25f;
                // Counterclockwise from outside in this left handed space.
                Require(Vector3.Dot(Vector3.Cross(c[3]-c[0],c[1]-c[0]),middle-new Vector3(0,.8f,-.35f))>0,"Corners of window "+i);
                Require(w.Marks[1].x-w.Marks[0].x>.15f&&w.Marks[3].y-w.Marks[0].y>.1f,"Marks of window "+i);
            }
            var edge=CarModel.EdgeDistance(car.Glass);float deep=0;int rim=0;
            for(int i=0;i<edge.Length;i++)if(car.Glass.Pane[i]!=255){deep=Math.Max(deep,edge[i]);if(edge[i]<1e-5f)rim++;}
            Require(rim>100&&deep>.25f&&deep<.8f,"Window edges "+rim+" "+deep);
            // Damaged files are refused, never read past the end.
            void Refused(byte[] bad,string what){try{CarModel.Parse(bad);}catch(ArgumentException){return;}throw new InvalidOperationException("Car model: accepted "+what);}
            Refused(new byte[0],"nothing");Refused(new byte[]{1,2,3,4,5,6,7,8},"noise");
            foreach(int cut in new[]{10,200,5000,data.Length/2,data.Length-1}){var part=new byte[cut];Array.Copy(data,part,cut);Refused(part,"a file cut at "+cut);}
            var longer=new byte[data.Length+1];Array.Copy(data,longer,data.Length);Refused(longer,"extra data");
            Debug.Log(FormattableString.Invariant($"CAR FILE PASS | {triangles} triangles, body {car.Body.Vertices.Length} vertices, {lo.z:F2}..{hi.z:F2} m, wheel {radius:F3} m, windows {car.Windows.Length}"));
        }
        public static void RunSkin()
        {
            var car=CarModel.Parse(System.IO.File.ReadAllBytes(File));var body=car.Body;
            var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,obstacles:new[]{new StaticBoxContact(new Vector3(-5,0,14),new Vector3(5,2,15))});
            var model=session.Rig.Model;var solver=session.Rig.Solver;
            var clock=Stopwatch.StartNew();var skin=new CarBodySkin(model,body.Vertices,body.Normals);double build=clock.Elapsed.TotalMilliseconds;
            var graph=new RefinedComponentGraph(model,solver);
            for(int v=0;v<skin.VertexCount;v++){float sum=0;for(int k=0;k<8;k++)sum+=skin.Weights[v*8+k];Require(Math.Abs(sum-1)<1e-4f,"Weights");}
            // At rest nothing is bent.
            skin.Follow(i=>model.Node(i).Position,null);
            float worst=0,turned=1;
            for(int v=0;v<skin.VertexCount;v++){worst=Math.Max(worst,(skin.Vertices[v]-body.Vertices[v]).magnitude);turned=Math.Min(turned,Vector3.Dot(skin.Normals[v],body.Normals[v]));}
            Require(worst<1e-4f&&turned>.9999f&&!skin.Follow(i=>model.Node(i).Position,null),"Rest shape "+worst+" "+turned);
            // Moved and turned as a whole: the object moves, the shape does not.
            float a=2.2f,c=(float)Math.Cos(a),s=(float)Math.Sin(a);
            Vector3 Whole(Vector3 p)=>new Vector3(p.x*c+p.z*s+40,p.y*.8f-(p.z*c-p.x*s)*.6f+3,p.y*.6f+(p.z*c-p.x*s)*.8f-70);
            long bends=skin.Bends;skin.Follow(i=>Whole(model.Node(i).Position),null);worst=0;
            for(int v=0;v<skin.VertexCount;v+=7)worst=Math.Max(worst,(skin.World(skin.Vertices[v])-Whole(body.Vertices[v])).magnitude);
            Require(worst<1e-3f&&skin.Bends<=bends+1,"Moving as a whole "+worst);
            // Bent evenly: positions follow and normals match the bent surface.
            Vector3 Bent(Vector3 p)=>new Vector3(p.x+.12f*p.z*p.z,p.y,p.z);
            skin.Follow(i=>Bent(model.Node(i).Position),null);
            double error=0;int faces=0,against=0;
            foreach(var g in body.Groups)
            {
                if(g.Role!=CarModel.Role.Paint)continue;
                for(int i=0;i<g.Indices.Length;i+=3)
                {
                    int p=g.Indices[i],q=g.Indices[i+1],r=g.Indices[i+2];
                    var before=Vector3.Cross(body.Vertices[q]-body.Vertices[p],body.Vertices[r]-body.Vertices[p]);
                    // Flat pieces only, where the face and its normals agree at rest (within 1.8 degrees).
                    if(before.sqrMagnitude<1e-8f||Vector3.Dot(before.normalized,body.Normals[p])<.9995f)continue;
                    var after=Vector3.Cross(skin.Vertices[q]-skin.Vertices[p],skin.Vertices[r]-skin.Vertices[p]).normalized;
                    float match=Vector3.Dot(after,skin.Normals[p]);error+=Math.Acos(Math.Min(1,match));faces++;if(match<.94f)against++;
                }
            }
            Require(faces>5000&&error/faces<.06&&against<faces/50,"Bent normals "+error/faces+" "+against+" of "+faces);
            // Drive without a hit: hardly ever a new shape.
            skin=new CarBodySkin(model,body.Vertices,body.Normals);skin.Follow(solver.Position,graph);bends=skin.Bends;
            int ticks=0;for(;ticks<120;ticks++){session.Step(new RefinedSpatialDrivingSession.Input(1f,0f,0f));skin.Follow(solver.Position,graph);}
            long driving=skin.Bends-bends;
            // Into the wall.
            for(int i=0;i<model.NodeCount;i++)solver.ApplyImpulse(i,new Vector3(0,0,22-solver.Velocity(i).z)*model.Node(i).Mass);
            double slowest=0;int hit=0;long broke=solver.TopologyRevision;
            for(;hit<480;hit++)
            {
                session.Step(new RefinedSpatialDrivingSession.Input(0f,0f,0f));graph.Refresh();clock.Restart();bool drawn=skin.Follow(solver.Position,graph);
                if(drawn)slowest=Math.Max(slowest,clock.Elapsed.TotalMilliseconds);
            }
            float crush=0,most=0;
            for(int v=0;v<skin.VertexCount;v++)
            {
                var p=skin.Vertices[v];Require(p.sqrMagnitude<400&&Math.Abs(skin.Normals[v].magnitude-1)<1e-3f,"Crashed vertex");
                if(skin.Owner[skin.Ids[v*8]]!=graph.MainComponent&&skin.Split)continue;
                float moved=(p-body.Vertices[v]).magnitude;most=Math.Max(most,moved);if(body.Vertices[v].z>2.2f)crush=Math.Max(crush,body.Vertices[v].z-p.z);
            }
            Require(crush>.05f&&most<1.6f,"Crushed front "+crush+", moved "+most);
            // No long spikes: edges of the skin in one part stay near their length.
            int spikes=0,edges=0;var copy=new int[body.Groups[0].Indices.Length];int kept=skin.CopyTriangles(body.Groups[0].Indices,copy);
            for(int i=0;i<kept;i++)
            {
                int p=copy[i],q=copy[i%3==2?i-2:i+1];float was=(body.Vertices[p]-body.Vertices[q]).magnitude,now=(skin.Vertices[p]-skin.Vertices[q]).magnitude;
                edges++;if(now>.05f&&now>was*3)spikes++;
            }
            Require(spikes<=edges/300,"Spikes "+spikes+" of "+edges);
            // Sheet metal: at rest it lies as it was made, pushed together it folds, its seams stay shut and it is not drawn out like rubber.
            var metal=new bool[skin.VertexCount];foreach(var g in body.Groups)if(g.Role==CarModel.Role.Paint)foreach(int i in g.Indices)metal[i]=true;
            var sheet=new CarBodySkin(model,body.Vertices,body.Normals);sheet.MakeSheet(v=>metal[v]);sheet.Follow(i=>model.Node(i).Position,null);worst=0;
            for(int v=0;v<sheet.VertexCount;v++)worst=Math.Max(worst,(sheet.Vertices[v]-body.Vertices[v]).magnitude);Require(worst<1e-4f,"Sheet at rest "+worst);
            // Put down with its front to the back at once, a car is as whole as before.
            foreach(double turn in new[]{Math.PI,Math.PI-1e-4,2.4,-1.7})
            {
                float co=(float)Math.Cos(turn),si=(float)Math.Sin(turn);var round=new CarBodySkin(model,body.Vertices,body.Normals);round.Follow(i=>{var p=model.Node(i).Position;return new Vector3(p.x*co+p.z*si+40,p.y,p.z*co-p.x*si-70);},null);worst=0;
                for(int v=0;v<round.VertexCount;v++)worst=Math.Max(worst,(round.Vertices[v]-body.Vertices[v]).magnitude);Require(worst<2e-3f,"Turned by "+turn+" at once: "+worst);
            }
            sheet.Follow(solver.Position,graph);int creased=0,open=0,pairs=0;var spots=new System.Collections.Generic.Dictionary<(int,int,int),int>();
            for(int v=0;v<sheet.VertexCount;v++)
            {
                if(sheet.Creased[v]>.2f)creased++;Require(sheet.Vertices[v].sqrMagnitude<400&&Math.Abs(sheet.Normals[v].magnitude-1)<1e-3f,"Folded vertex");if(!metal[v])continue;
                var at=((int)Math.Round(body.Vertices[v].x*20000),(int)Math.Round(body.Vertices[v].y*20000),(int)Math.Round(body.Vertices[v].z*20000));
                if(!spots.TryGetValue(at,out int other)){spots[at]=v;continue;}pairs++;if((sheet.Vertices[v]-sheet.Vertices[other]).magnitude>.004f+.02f*(sheet.Vertices[v]-body.Vertices[v]).magnitude)open++;
            }
            Require(creased>500&&open<=pairs/200,"Folds "+creased+", open seams "+open+" of "+pairs);
            // Several skins of one car share the work and make anew only what moved: the same as each of them made whole, to the last bit.
            {
                var again=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,obstacles:new[]{new StaticBoxContact(new Vector3(-5,0,14),new Vector3(1,2,15))});var rig=again.Rig;var joined=new RefinedComponentGraph(rig.Model,rig.Solver);
                var some=new System.Collections.Generic.List<CarModel.Part>{body};for(int panel=0;panel<car.Panels.Length;panel++){var part=CarModel.Only(car.Body,panel);if(part!=null)some.Add(part);}
                var shared=new CarBodySkin[some.Count];var whole=new CarBodySkin[some.Count];
                for(int i=0;i<some.Count;i++)
                {
                    shared[i]=new CarBodySkin(rig.Model,some[i].Vertices,some[i].Normals,first:i>0?shared[0]:null);whole[i]=new CarBodySkin(rig.Model,some[i].Vertices,some[i].Normals){Whole=true};
                    if(i==1)continue;shared[i].MakeSheet(v=>true);whole[i].MakeSheet(v=>true);
                }
                // One without sheet metal does not know how it was pulled, but it is not drawn from that either.
                for(int i=0;i<60;i++)again.Step(new RefinedSpatialDrivingSession.Input(1f,0f,0f));
                for(int i=0;i<rig.Model.NodeCount;i++)rig.Solver.ApplyImpulse(i,new Vector3(0,0,21-rig.Solver.Velocity(i).z)*rig.Model.Node(i).Mass);
                long parted=0,entire=0;double quick=0,slow=0;
                for(int t=0;t<360;t++)
                {
                    again.Step(new RefinedSpatialDrivingSession.Input(0f,0f,1f));joined.Refresh();if(t%3!=0)continue;
                    clock.Restart();for(int i=0;i<some.Count;i++)if(shared[i].Follow(rig.Solver.Position,joined))parted++;quick+=clock.Elapsed.TotalMilliseconds;
                    clock.Restart();for(int i=0;i<some.Count;i++)if(whole[i].Follow(rig.Solver.Position,joined))entire++;slow+=clock.Elapsed.TotalMilliseconds;
                    if(t%15!=0&&t<345)continue;
                    for(int i=0;i<some.Count;i++)for(int v=0;v<whole[i].VertexCount;v++)
                        Require((shared[i].Vertices[v]-whole[i].Vertices[v]).sqrMagnitude==0&&(shared[i].Normals[v]-whole[i].Normals[v]).sqrMagnitude==0&&shared[i].Creased[v]==whole[i].Creased[v]&&(shared[i].World(shared[i].Vertices[v])-whole[i].World(whole[i].Vertices[v])).sqrMagnitude==0,"Shared skin "+i+" at tick "+t+", vertex "+v);
                }
                Require(entire>100&&parted<entire,"Only what moved: "+parted+" of "+entire);
                Debug.Log(FormattableString.Invariant($"CAR SKIN SHARED PASS | {some.Count} skins, {parted} of {entire} made anew, {quick:F0} ms instead of {slow:F0} on one thread, {joined.DetachedNodeCount} nodes off"));
            }
            // The nose torn off turns and flies as one piece.
            var torn=new RefinedComponentGraph(model,new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true).Rig.Solver);
            int cuts=torn.ReleasePanel(RefinedSkinBinding.Panel.Bumper);torn.Refresh();
            var away=new bool[model.NodeCount];for(int i=0;i<away.Length;i++)away[i]=torn.ComponentOf(i)!=torn.MainComponent;
            string pieces="";
            if(torn.ComponentCount>1)
            {
                skin=new CarBodySkin(model,body.Vertices,body.Normals);
                Vector3 Fly(int i){var p=model.Node(i).Position;return away[i]?new Vector3(p.x+1,-(p.z-2.28f)+2,p.y+5):p;}
                skin.Follow(Fly,torn);Require(skin.Split,"Torn apart");int flown=0;worst=0;
                for(int v=0;v<skin.VertexCount;v++)
                {
                    if(!away[skin.Ids[v*8]])continue;flown++;var p=body.Vertices[v];
                    worst=Math.Max(worst,(skin.World(skin.Vertices[v])-new Vector3(p.x+1,-(p.z-2.28f)+2,p.y+5)).magnitude);
                }
                int left=skin.CopyTriangles(body.Groups[0].Indices,copy);
                Require(flown>200&&worst<2e-3f&&left<body.Groups[0].Indices.Length&&left>body.Groups[0].Indices.Length/2,"Torn piece "+flown+" "+worst+" "+left);
                pieces=FormattableString.Invariant($", {flown} vertices torn off whole within {worst*1000:F2} mm");
            }
            else throw new InvalidOperationException("Car model: the nose did not come off after "+cuts+" cuts");
            Debug.Log(FormattableString.Invariant($"CAR SKIN PASS | bound in {build:F0} ms, {driving} new shapes in {ticks} driving ticks, front crushed {crush:F2} m, spikes {spikes} of {edges}, bent normals {error/faces*57.3:F2} deg off, slowest shape {slowest:F1} ms on one thread{pieces}"));
        }
    }
}
