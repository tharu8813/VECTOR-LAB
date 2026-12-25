using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Makes Game/City/Resources/People/People.bytes out of the Rocketbox library.
    //   VECTOR_ROCKETBOX=<folder>[;<folder>] ... -executeMethod VectorLab.PeopleImport.Create
    // Pictures come from tools/PeopleImport.
    public static class PeopleImport
    {
        private const string Work="Assets/_RocketboxImport/",Out="Assets/VectorLab/Game/City/Resources/People/People.bytes";
        private static readonly string[] Names={"Pelvis","Spine","Spine1","Spine2","Neck","Head","L Clavicle","L UpperArm","L Forearm","L Hand","R Clavicle","R UpperArm","R Forearm","R Hand",
            "L Thigh","L Calf","L Foot","L Toe0","R Thigh","R Calf","R Foot","R Toe0"};
        // In the order of TownPeople.Kind.
        private static readonly string[] Clips={"idle_neutral_01","walk_neutral_01","walk_fast_01","walk_slow_01","run_slow_01","run_neutral_01","run_fast_01",
            "idle_waiting_01","idle_look_around_01","cell_phone_textmessage","cell_phone_talk_01","gestic_talk_neutral_01","gestic_listen_neutral_01","umbrella_idle_01","sit_chair_idle_neutral_01"};
        // In the order of TownPeople.Once.
        private static readonly string[] Passing={"walk_start","walk_stop","run_start","run_stop","turn_left_90","turn_right_90","turn_left_180"};
        public static void Create()
        {
            string from=Environment.GetEnvironmentVariable("VECTOR_ROCKETBOX");
            if(string.IsNullOrEmpty(from)||!from.Split(';').All(Directory.Exists))throw new InvalidOperationException("Set VECTOR_ROCKETBOX to the library's folder");
            if(Directory.Exists(Work))throw new InvalidOperationException(Work+" is in the way");
            Directory.CreateDirectory(Work);
            try
            {
                foreach(string folder in from.Split(';'))foreach(string file in Directory.GetFiles(folder,"*.fbx",SearchOption.AllDirectories))
                {
                    // Of the moves only those that are kept.
                    string name=Path.GetFileNameWithoutExtension(file).Replace(".max","");if(!name.Contains("ale_")&&!Clips.Concat(Passing).Any(c=>name=="f_"+c||name=="m_"+c))continue;
                    File.Copy(file,Work+name+".fbx");
                }
                AssetDatabase.Refresh();
                foreach(string file in Directory.GetFiles(Work,"*.fbx"))
                {
                    var importer=(ModelImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));importer.animationType=ModelImporterAnimationType.Legacy;importer.isReadable=true;importer.optimizeGameObjects=false;
                    importer.importNormals=ModelImporterNormals.Import;importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.weldVertices=true;importer.maxBonesPerVertex=4;importer.skinWeights=ModelImporterSkinWeights.Custom;importer.animationCompression=ModelImporterAnimationCompression.Off;importer.SaveAndReimport();
                }
                var stream=new MemoryStream();var w=new BinaryWriter(stream,Encoding.UTF8);w.Write(Encoding.ASCII.GetBytes(TownPeople.Magic));
                var files=Directory.GetFiles(Work,"*.fbx").Select(Path.GetFileNameWithoutExtension).Where(n=>n.Contains("ale_")).OrderBy(n=>n,StringComparer.Ordinal).ToArray();
                w.Write(files.Length);foreach(string name in files)Person(w,name);
                w.Write(2*Clips.Length);foreach(string s in new[]{"f_","m_"})foreach(string clip in Clips)Move(w,s+clip);
                w.Write(2*Passing.Length);foreach(string s in new[]{"f_","m_"})foreach(string clip in Passing)Passage(w,s+clip);
                var data=stream.ToArray();TownPeople.Parse(data);File.WriteAllBytes(Out,data);AssetDatabase.ImportAsset(Out);
                Debug.Log("PEOPLE IMPORT PASS | "+files.Length+" people, "+data.Length/1024+" KB");
            }
            finally{AssetDatabase.DeleteAsset(Work.TrimEnd('/'));}
        }
        private static GameObject Load(string name)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Work+name+".fbx");if(asset==null)throw new InvalidOperationException("Not imported: "+name);
            return UnityEngine.Object.Instantiate(asset);
        }
        private static Dictionary<string,Transform> BonesOf(GameObject go)
        {
            var map=new Dictionary<string,Transform>();foreach(var t in go.GetComponentsInChildren<Transform>())map[t.name.Replace("Bip02","Bip01")]=t;
            return map;
        }
        private static Transform[] Kept(Dictionary<string,Transform> map)=>Names.Select(n=>map["Bip01 "+n]).ToArray();
        // Turns the figure so that its right hand side is +X.
        private static Quaternion Facing(Transform[] b)
        {var right=(b[11].position-b[7].position)+(b[18].position-b[14].position);right.y=0;return Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(right.normalized,Vector3.up)));}
        private static void Write(BinaryWriter w,Vector3 v){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
        private static void Write(BinaryWriter w,Quaternion q){w.Write(q.x);w.Write(q.y);w.Write(q.z);w.Write(q.w);}
        private static AnimationClip Clip(string name)=>AssetDatabase.LoadAllAssetsAtPath(Work+name+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));

        private struct Corner{public Vector3 P,N;public Vector2 T;public (int Bone,float Share)[] W;}
        private static void Person(BinaryWriter w,string name)
        {
            var go=Load(name);var map=BonesOf(go);var kept=Kept(map);bool woman=name.Contains("Female");
            // Relaxed fingers out of the standing move.
            var rig=Load((woman?"f_":"m_")+Clips[0]);Clip((woman?"f_":"m_")+Clips[0]).SampleAnimation(rig,.5f);
            foreach(var pair in BonesOf(rig))if(pair.Key.Contains("Finger")&&map.TryGetValue(pair.Key,out var finger))finger.localRotation=pair.Value.localRotation;
            UnityEngine.Object.DestroyImmediate(rig);
            var turn=Facing(kept);var skin=go.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s=>s.sharedMesh.vertexCount).First();
            var baked=new Mesh();skin.BakeMesh(baked,true);var place=skin.transform.localToWorldMatrix;var vertices=baked.vertices;var normals=baked.normals;var uv=skin.sharedMesh.uv;var weights=skin.sharedMesh.boneWeights;
            var home=new int[skin.bones.Length];
            for(int i=0;i<home.Length;i++){var t=skin.bones[i];while(t!=null&&Array.IndexOf(kept,t)<0)t=t.parent;home[i]=t==null?0:Array.IndexOf(kept,t);}
            var corners=new Corner[vertices.Length];float low=float.MaxValue;var middle=turn*kept[0].position;
            for(int i=0;i<corners.Length;i++)
            {
                var p=turn*place.MultiplyPoint3x4(vertices[i]);low=Mathf.Min(low,p.y);var b=weights[i];
                var share=new Dictionary<int,float>();void Add(int bone,float s){if(s<=0)return;share.TryGetValue(home[bone],out float was);share[home[bone]]=was+s;}
                Add(b.boneIndex0,b.weight0);Add(b.boneIndex1,b.weight1);Add(b.boneIndex2,b.weight2);Add(b.boneIndex3,b.weight3);
                corners[i]=new Corner{P=p,N=(turn*place.MultiplyVector(normals[i])).normalized,T=uv[i],W=share.OrderByDescending(s=>s.Value).Select(s=>(s.Key,s.Value)).ToArray()};
            }
            var shift=new Vector3(-middle.x,-low,-middle.z);for(int i=0;i<corners.Length;i++)corners[i].P+=shift;
            w.Write(name);w.Write(woman);
            for(int i=0;i<kept.Length;i++){Write(w,turn*kept[i].position+shift);Write(w,turn*kept[i].rotation);}
            // Which of the three pictures a group of triangles uses.
            var groups=new List<int>[TownPeople.Parts];for(int k=0;k<groups.Length;k++)groups[k]=new List<int>();
            for(int s=0;s<skin.sharedMesh.subMeshCount;s++)
            {string m=skin.sharedMaterials[s].name.ToLowerInvariant();groups[m.Contains("opacity")?2:m.Contains("head")?1:0].AddRange(skin.sharedMesh.GetTriangles(s));}
            string log=name+" "+string.Join("/",skin.sharedMaterials.Select(m=>m.name))+" "+(corners.Max(c=>c.P.y)).ToString("F2")+" m";
            foreach(float cell in new[]{0,.030f,.075f})log+=" "+Shape(w,corners,groups,cell);
            Debug.Log("PERSON "+log);UnityEngine.Object.DestroyImmediate(baked);UnityEngine.Object.DestroyImmediate(go);
        }
        private static string Shape(BinaryWriter w,Corner[] corners,List<int>[] groups,float cell)
        {
            var made=new List<Corner>();var count=new List<int>();var lists=new List<int>[groups.Length];
            for(int g=0;g<groups.Length;g++)
            {
                var known=new Dictionary<(int,int,int,int,int,int),int>();var at=new Dictionary<int,int>();lists[g]=new List<int>();
                int Joined(int i)
                {
                    if(at.TryGetValue(i,out int j))return j;var c=corners[i];
                    if(cell<=0){j=made.Count;made.Add(c);count.Add(1);return at[i]=j;}
                    // Faces keep more detail, and nothing is joined across the seams of the picture.
                    float size=g==0?cell:cell*.6f;var n=c.N;int side=Mathf.Abs(n.x)>Mathf.Abs(n.z)?n.x>0?0:1:n.z>0?2:3;
                    var key=(Mathf.FloorToInt(c.P.x/size),Mathf.FloorToInt(c.P.y/size),Mathf.FloorToInt(c.P.z/size),side,Mathf.FloorToInt(c.T.x*6),Mathf.FloorToInt(c.T.y*6));
                    if(!known.TryGetValue(key,out j)){j=made.Count;known[key]=j;made.Add(new Corner{W=c.W});count.Add(0);}
                    var m=made[j];m.P+=c.P;m.N+=c.N;m.T+=c.T;made[j]=m;count[j]++;return at[i]=j;
                }
                var seen=new HashSet<(int,int,int)>();
                for(int t=0;t<groups[g].Count;t+=3)
                {
                    int a=Joined(groups[g][t]),b=Joined(groups[g][t+1]),c=Joined(groups[g][t+2]);if(a==b||b==c||c==a)continue;
                    while(a>b||a>c)(a,b,c)=(b,c,a);
                    if(seen.Add((a,b,c)))lists[g].AddRange(new[]{a,b,c});
                }
            }
            w.Write(made.Count);
            for(int i=0;i<made.Count;i++)
            {
                var c=made[i];float k=1f/count[i];Write(w,c.P*k);var n=c.N.sqrMagnitude>1e-8f?c.N.normalized:Vector3.up;foreach(float x in new[]{n.x,n.y,n.z})w.Write((sbyte)Mathf.RoundToInt(x*127));
                w.Write(c.T.x*k);w.Write(c.T.y*k);
            }
            var bones=new byte[made.Count*4];var shares=new byte[bones.Length];
            for(int i=0;i<made.Count;i++)
            {
                var s=made[i].W;float sum=s.Take(4).Sum(x=>x.Share);int left=255;
                for(int k=0;k<4&&k<s.Length;k++){int q=Math.Min(left,Mathf.RoundToInt(s[k].Share/sum*255));bones[i*4+k]=(byte)s[k].Bone;shares[i*4+k]=(byte)q;left-=q;}
                shares[i*4]+=(byte)left;
            }
            w.Write(bones);w.Write(shares);int total=0;
            foreach(var list in lists){w.Write(list.Count);total+=list.Count/3;foreach(int i in list)w.Write((ushort)i);}
            return made.Count+"v"+total+"t";
        }
        // Pelvis over the toes of the figure that made the moves, standing.
        private static readonly Dictionary<string,float> standing=new Dictionary<string,float>();
        private static float Standing(string who)
        {
            if(standing.TryGetValue(who,out float leg))return leg;var go=Load(who+Clips[0]);var bones=Kept(BonesOf(go));var clip=Clip(who+Clips[0]);
            for(float t=0;t<clip.length;t+=.1f){clip.SampleAnimation(go,t);leg=Mathf.Max(leg,bones[0].position.y-Mathf.Min(bones[17].position.y,bones[21].position.y));}
            UnityEngine.Object.DestroyImmediate(go);return standing[who]=leg;
        }
        // A move with a beginning and an end: the way it goes and the turn it makes are kept apart from the body.
        private static void Passage(BinaryWriter w,string name)
        {
            const int rate=30;var go=Load(name);var clip=Clip(name);var bones=Kept(BonesOf(go));bool turns=name.Contains("turn");float leg=Standing(name.Substring(0,2));
            int all=Mathf.RoundToInt(clip.length*rate)+1;clip.SampleAnimation(go,0);var turn=Facing(bones);
            Vector3 Hip(int f){clip.SampleAnimation(go,f/(float)rate);return turn*bones[0].position;}
            if(!turns){var way=Hip(all-1)-Hip(0);way.y=0;turn=Quaternion.Inverse(Quaternion.LookRotation(way))*turn;}
            var hips=new Vector3[all];var left=new float[all];float ground=float.MaxValue,was=0;
            for(int f=0;f<all;f++)
            {
                hips[f]=Hip(f);ground=Mathf.Min(ground,Mathf.Min(bones[17].position.y,bones[21].position.y));
                var right=turn*((bones[11].position-bones[7].position)*.5f+(bones[18].position-bones[14].position)*1.5f);float yaw=Mathf.Atan2(right.z,right.x)*Mathf.Rad2Deg;
                was=left[f]=f==0?yaw:was+Mathf.DeltaAngle(was,yaw);
            }
            float Even(Func<int,float> of,int f){float sum=0;int n=0;int r=Mathf.Min(5,Mathf.Min(f,all-1-f));for(int k=-r;k<=r;k++){sum+=of(f+k);n++;}return sum/n;}
            Vector3 a=hips[0],b=hips[all-1];w.Write(name);w.Write(all);w.Write((all-1)/(float)rate);
            for(int f=0;f<all;f++)
            {
                float s=f/(all-1f),along=turns?0:Even(k=>hips[k].z-a.z,f),yaw=turns?Even(k=>left[k],f):0;clip.SampleAnimation(go,f/(float)rate);
                var off=turns?hips[f]-Vector3.Lerp(a,b,s):new Vector3(hips[f].x-Mathf.Lerp(a.x,b.x,s),0,hips[f].z-a.z-along);var back=Quaternion.Euler(0,yaw,0);off=back*off;
                w.Write(along/leg);w.Write(yaw);w.Write(off.x/leg);w.Write((hips[f].y-ground)/leg-1);w.Write(off.z/leg);foreach(var q in bones)Write(w,back*turn*q.rotation);
            }
            Debug.Log($"MOVE {name} {clip.length:F2} s once, {(b-a).z:F2} m, turned {left[0]:F0} to {left[all-1]:F0} deg, leg {leg:F3}, toes from {ground:F3}");
            UnityEngine.Object.DestroyImmediate(go);
        }
        private static void Move(BinaryWriter w,string name)
        {
            var go=Load(name);var clip=Clip(name);var bones=Kept(BonesOf(go));bool walks=name.Contains("walk")||name.Contains("run");
            // The length of the legs tells heights of this rig apart from anybody else's.
            clip.SampleAnimation(go,0);var turn=Facing(bones);float leg=Standing(name.Substring(0,2));
            const int rate=60;int all=Mathf.RoundToInt(clip.length*rate)+1;var turns=new Quaternion[all][];var hips=new Vector3[all];var feet=new float[all];
            void Sample(int f)
            {
                clip.SampleAnimation(go,f/(float)rate);turns[f]=bones.Select(b=>turn*b.rotation).ToArray();hips[f]=turn*bones[0].position;
                feet[f]=(turn*(bones[16].position-bones[20].position)).z;
            }
            for(int f=0;f<all;f++)Sample(f);
            if(walks)
            {
                // Straight ahead is the way it travels.
                var way=hips[all-1]-hips[0];way.y=0;turn=Quaternion.Inverse(Quaternion.LookRotation(way))*turn;for(int f=0;f<all;f++)Sample(f);
            }
            int first=0,length=all-1;float metres=0;
            if(walks)
            {
                // Each walk of the library is exactly one cycle.
                float apart=0;for(int b=0;b<bones.Length;b++)apart+=Quaternion.Angle(turns[0][b],turns[length][b])/bones.Length;
                metres=(hips[first+length]-hips[first]).z;Debug.Log($"MOVE {name} loop error {apart:F1} deg");
            }
            int frames=walks?32:Mathf.Max(8,Mathf.RoundToInt(clip.length*10));float standing=0;
            // Pictures of one loop, its end led back into its start.
            var pose=new (Vector3 Hip,Quaternion[] Turns,float Feet)[frames];
            (Vector3,Quaternion[],float) At(float f)
            {
                int a=Mathf.Clamp((int)f,0,all-2);float t=f-a;return(Vector3.Lerp(hips[a],hips[a+1],t),turns[a].Select((q,b)=>Quaternion.Slerp(q,turns[a+1][b],t)).ToArray(),Mathf.Lerp(feet[a],feet[a+1],t));
            }
            for(int i=0;i<frames;i++)
            {
                float s=i/(float)frames;var p=At(first+s*length);var hip=p.Item1;var q=p.Item2;
                if(walks)hip-=(hips[first+length]-hips[first])*s;
                float fade=walks?0:Mathf.Clamp01((s-.9f)*10);
                if(fade>0)
                {
                    var target=At(first);hip=Vector3.Lerp(hip,target.Item1,fade);for(int b=0;b<q.Length;b++)q[b]=Quaternion.Slerp(q[b],target.Item2[b],fade);
                }
                pose[i]=(hip,q,p.Item3);standing+=hip.y/frames;
            }
            int lead=0;if(walks)for(int i=0;i<frames;i++)if(pose[i].Feet>pose[lead].Feet)lead=i;
            var mean=Vector3.zero;foreach(var p in pose)mean+=p.Hip/frames;
            // Height of the pelvis over the ground in the rest pose of a person: leg plus the sole under the toes.
            float ground=float.MaxValue;for(int f=0;f<all;f++){clip.SampleAnimation(go,f/(float)rate);ground=Mathf.Min(ground,Mathf.Min(bones[17].position.y,bones[21].position.y));if(f>120)break;}
            w.Write(name);w.Write(frames);w.Write(walks?length/(float)rate:clip.length);w.Write(metres);
            for(int i=0;i<frames;i++)
            {
                var p=pose[(i+lead)%frames];float high=(p.Hip.y-ground)/leg-1;
                w.Write((p.Hip.x-mean.x)/leg);w.Write(high);w.Write((p.Hip.z-mean.z)/leg);foreach(var q in p.Turns)Write(w,q);
            }
            Debug.Log($"MOVE {name} {clip.length:F2} s, loop {first}+{length}, {metres:F2} m, {(metres>0?metres/length*rate:0):F2} m/s, leg {leg:F3}, hips {pose.Min(p=>p.Hip.y):F3}..{pose.Max(p=>p.Hip.y):F3}, toes from {ground:F3}");
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
