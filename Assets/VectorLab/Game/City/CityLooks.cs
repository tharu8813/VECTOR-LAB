using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What tells the people of the town apart beside their faces: other clothes, hats, glasses, headphones, bags on
    // the back. Who has what follows from their number, so somebody looks the same whenever they are met.
    public static class CityLooks
    {
        public enum Hat { None, Cap, Beanie, Bucket, Brim }
        public struct Set{public Hat Hat;public int Colour,Clothes;public bool Glasses,Headphones,Pack,Parasol;}
        public const int Clothes=3,Colours=8;
        // A number from 0 to 1 for each question about somebody.
        public static double Roll(int look,int question)
        {unchecked{uint h=(uint)look*2654435761u^(uint)question*0x9e3779b9u;h^=h>>15;h*=0x85ebca6b;h^=h>>13;h*=0xc2b2ae35;h^=h>>16;return h/4294967296.0;}}
        // Those whose figure is dressed for the office; and the one whose hair no hat goes over.
        public static bool Suit(int look)=>look*7%16<4;
        private static bool Curls(int look)=>look*7%16==11||look*7%16==10;
        public static Set Of(int look,bool woman,bool suit,bool runner=false,bool rides=false)
        {
            var s=new Set{Clothes=(int)(Roll(look,1)*Clothes),Colour=(int)(Roll(look,2)*Colours)};double hat=Roll(look,3);
            if(runner)s.Hat=hat<.45?Hat.Cap:Hat.None;else if(rides)s.Hat=hat<.4?Hat.Cap:hat<.5?Hat.Beanie:Hat.None;
            else if(suit)s.Hat=hat<.05?Hat.Brim:Hat.None;else s.Hat=hat<.13?Hat.Cap:hat<.18?Hat.Beanie:hat<.23?Hat.Bucket:hat<(woman?.30:.25)?Hat.Brim:Hat.None;
            if(Curls(look))s.Hat=Hat.None;
            s.Glasses=Roll(look,4)<(runner?.3:.11);s.Headphones=s.Hat==Hat.None&&Roll(look,5)<(runner?.6:suit?.03:.08);s.Pack=!runner&&Roll(look,6)<(suit?.07:rides?.5:.17);
            s.Parasol=woman&&!runner&&!rides&&s.Hat==Hat.None&&Roll(look,7)<.12;return s;
        }

        // ---- The head they have to fit ----

        // All shapes are made in the frame of the bone they hang on.
        public sealed class Fit
        {
            private const int Around=28;
            private readonly List<Vector3> head=new List<Vector3>(),body=new List<Vector3>();
            private readonly float top,middle;
            public readonly Vector3 Nose;
            private readonly Vector3 neck,chest;
            private readonly float shoulder;
            public Fit(TownPeople.Person p)
            {
                var s=p.Shapes[0];neck=p.Joints[(int)TownPeople.Bone.Head];chest=p.Joints[(int)TownPeople.Bone.Spine2];shoulder=p.Joints[(int)TownPeople.Bone.LeftUpperArm].y;
                float Share(int i,TownPeople.Bone from,TownPeople.Bone to){float sum=0;for(int k=0;k<4;k++)if(s.Bones[i*4+k]>=(int)from&&s.Bones[i*4+k]<=(int)to)sum+=s.Shares[i*4+k]/255f;return sum;}
                for(int i=0;i<s.Vertices.Length;i++){if(Share(i,TownPeople.Bone.Head,TownPeople.Bone.Head)>.5f)head.Add(s.Vertices[i]);else if(Share(i,TownPeople.Bone.Pelvis,TownPeople.Bone.LeftClavicle)+Share(i,TownPeople.Bone.RightClavicle,TownPeople.Bone.RightClavicle)>.4f)body.Add(s.Vertices[i]);}
                top=-9;foreach(var v in head)top=Math.Max(top,v.y);
                // The tip of the nose is the foremost place in the middle of the face.
                Nose=new Vector3(0,0,-9);foreach(int i in s.Triangles[1]){var v=s.Vertices[i];if(Math.Abs(v.x)<.02f&&v.y>top-.24f&&v.y<top-.06f&&v.z>Nose.z)Nose=v;}
                float z0=9,z1=-9;foreach(var v in head)if(v.y>top-.10f&&v.y<top-.05f){z0=Math.Min(z0,v.z);z1=Math.Max(z1,v.z);}middle=(z0+z1)*.5f;
            }
            // How far the hair stands out over the ears: no knitted hat goes over a great deal of it.
            public float Hair{get{float sum=0;foreach(float r in Ring(k=>Nose.y+.06f,.02f))sum+=r;return sum/Around;}}
            public Vector3 Mouth=>Nose+new Vector3(0,-.035f,.01f);
            // How far the hair and the skull reach in that direction from the middle at that height; angle 0 is the front.
            private float[] Ring(Func<int,float> height,float half)
            {
                var r=new float[Around];
                for(int k=0;k<Around;k++)
                {
                    double a=2*Math.PI*k/Around;float y=height(k),far=0;foreach(var v in head)
                    {if(Math.Abs(v.y-y)>half)continue;float x=v.x,z=v.z-middle;double off=Math.IEEERemainder(Math.Atan2(x,z)-a,2*Math.PI);if(Math.Abs(off)<.2)far=Math.Max(far,(float)Math.Sqrt(x*x+z*z));}
                    r[k]=Math.Min(far,.135f);
                }
                for(int turn=0;turn<3;turn++)for(int k=0;k<Around;k++)if(r[k]<=0)r[k]=Math.Max(r[(k+1)%Around],r[(k+Around-1)%Around]);
                // No single lock of hair makes a bump.
                var even=new float[Around];for(int k=0;k<Around;k++)even[k]=Math.Max(r[k]*.55f+.45f*(r[(k+1)%Around]+r[(k+Around-1)%Around])*.5f,r[k]-.004f);return even;
            }
            private Vector3 At(int k,float r,float y){double a=2*Math.PI*k/Around;return new Vector3((float)Math.Sin(a)*r,y,(float)Math.Cos(a)*r+middle)-neck;}
            public MapBuilder Hat(Hat kind)
            {
                var b=new MapBuilder();bool soft=kind==CityLooks.Hat.Beanie,stiff=kind==CityLooks.Hat.Bucket||kind==CityLooks.Hat.Brim;float room=soft?.011f:stiff?.010f:.008f,above=soft?.014f:stiff?.008f:.011f;
                // Higher over the brow than at the nape.
                float brow=Math.Min(top-.045f,Nose.y+(stiff?.080f:.074f)),nape=brow-(soft?.034f:stiff?.022f:.030f);float Rim(int k)=>nape+(brow-nape)*(float)(.5+.5*Math.Cos(2*Math.PI*k/Around));
                var levels=stiff?new[]{0,.25f,.5f,.74f,.90f,.985f,1f}:new[]{0,.12f,.3f,.5f,.68f,.82f,.92f,.98f,1f};int rows=levels.Length;var p=new Vector3[rows,Around];float[] first=null,last=null;float high=top+above;
                for(int i=0;i<rows;i++)
                {
                    float t=levels[i];float Y(int k)=>Rim(k)+(high-Rim(k))*t;float[] r;
                    if(stiff){first??=Ring(k=>Rim(k)+.012f,.02f);r=new float[Around];float k0=i>=rows-1?.02f:i==rows-2?.56f:i==rows-3?.76f:1-(kind==CityLooks.Hat.Bucket?.17f:.13f)*t;for(int k=0;k<Around;k++)r[k]=(first[k]+room)*k0;}
                    else if(i==rows-1){r=new float[Around];for(int k=0;k<Around;k++)r[k]=.004f;}
                    else
                    {
                        r=Ring(k=>Math.Min(Y(k)-above*t,top-.004f),.016f);double dome=Math.Sqrt(Math.Max(0,1-Math.Pow(Math.Max(0,t-.25)/.75,2)));first??=(float[])r.Clone();
                        for(int k=0;k<Around;k++){r[k]=Math.Max(r[k],first[k]*(float)dome*.98f)+room;r[k]=Math.Min(r[k],last!=null&&i>1?last[k]:first[k]+room+.002f);}
                        if(soft&&i<2)for(int k=0;k<Around;k++)r[k]+=.0025f;
                    }
                    last=r;for(int k=0;k<Around;k++)p[i,k]=At(k,r[k],Y(k));
                }
                b.Loft(p);if(soft)return b;
                // The brim, from above and from below.
                int from=0,count=Around;if(kind==CityLooks.Hat.Cap){count=13;from=-6;}var upper=new Vector3[count+(kind==CityLooks.Hat.Cap?0:1),3];var lower=new Vector3[upper.GetLength(0),3];
                for(int i=0;i<upper.GetLength(0);i++)
                {
                    int k=((from+i)%Around+Around)%Around;float r=(first[k]+room)*(stiff?1:.985f),y=Rim(k)+.004f,wide,fall;
                    if(kind==CityLooks.Hat.Cap){double a=(i-6)/6.0;wide=.074f*(float)Math.Sqrt(Math.Max(.0004,1-a*a*a*a));fall=.012f+.024f*(float)(a*a);}else if(kind==CityLooks.Hat.Bucket){wide=.040f;fall=.034f;}else{wide=.060f;fall=.010f+.012f*(float)Math.Cos(4*Math.PI*k/Around);}
                    for(int j=0;j<3;j++){float s=j*.5f;var q=At(k,r+wide*s,y-fall*s*(.6f+.4f*s));upper[i,j]=q;lower[i,j]=q-Vector3.up*.0035f;}
                }
                b.Sheet(upper,Vector3.up);b.Sheet(lower,Vector3.down);return b;
            }
            private float Side(float y){float x=0;foreach(var v in head)if(Math.Abs(v.y-y)<.015f&&Math.Abs(v.z-middle)<.05f)x=Math.Max(x,Math.Abs(v.x));return Math.Min(x,.10f);}
            // Dark glasses: two panes, the bridge and the sides to the ears.
            public MapBuilder Glasses()
            {
                var b=new MapBuilder();float y=Nose.y+.036f,z=Nose.z-.022f,wide=Side(y)+.004f;
                foreach(float s in new[]{-1f,1f})
                {
                    var pane=new Vector3[7,7];for(int i=0;i<7;i++)for(int k=0;k<7;k++)
                    {
                        // Round at the corners, bent about the face.
                        double u=(i-3)/3.0,w=(k-3)/3.0,x=u*Math.Sqrt(1-w*w*.38),v=w*Math.Sqrt(1-u*u*.38);float px=.0335f+(float)x*.027f;pane[i,k]=new Vector3(s*px,y+(float)v*.0215f-.003f,z-px*px*4.2f)-neck;
                    }
                    b.Sheet(pane,Vector3.forward);var hinge=new Vector3(s*.060f,y+.008f,z-.0150f)-neck;b.Rod(hinge,new Vector3(s*wide,y+.008f,z-.035f)-neck,.002f,.002f,5);b.Rod(new Vector3(s*wide,y+.008f,z-.035f)-neck,new Vector3(s*wide,y,middle-.005f)-neck,.002f,.002f,5);
                }
                b.Rod(new Vector3(-.008f,y+.004f,z)-neck,new Vector3(.008f,y+.004f,z)-neck,.002f,.002f,5);return b;
            }
            public MapBuilder Headphones()
            {
                var b=new MapBuilder();float y=Nose.y+.018f,z=middle-.004f,wide=Side(y)+.006f,high=top+.007f;
                foreach(float s in new[]{-1f,1f}){var a=new Vector3(s*(wide-.006f),y,z)-neck;b.Rod(a,a+Vector3.right*s*.020f,.036f,.036f,16);b.Rod(a+Vector3.right*s*.020f,a+Vector3.right*s*.027f,.036f,.026f,16);}
                var band=new Vector3[17,6];for(int i=0;i<17;i++)
                {
                    double t=Math.PI*i/16;double cx=Math.Cos(t),sy=Math.Sin(t);var at=new Vector3((float)(Math.Sign(cx)*Math.Pow(Math.Abs(cx),.8))*(wide+.010f),y+(float)Math.Pow(sy,.8)*(high-y),z)-neck;var out_=new Vector3((float)cx,(float)sy,0);
                    for(int k=0;k<6;k++){double a=2*Math.PI*k/6;band[i,k]=at+out_*((float)Math.Cos(a)*.005f)+Vector3.forward*((float)Math.Sin(a)*.012f);}
                }
                b.Loft(band);return b;
            }

            // ---- A bag on the back ----

            private float Edge(float x,float y,bool front)
            {
                float z=front?-9:9;foreach(var v in body)if(Math.Abs(v.x-x)<.03f&&Math.Abs(v.y-y)<.03f)z=front?Math.Max(z,v.z):Math.Min(z,v.z);return Math.Abs(z)>8?chest.z+(front?.10f:-.10f):z;
            }
            public MapBuilder Pack(out MapBuilder straps)
            {
                float back=9;for(float y=shoulder-.36f;y<shoulder;y+=.04f)foreach(float x in new[]{-.08f,0,.08f})back=Math.Min(back,Edge(x,y,false));
                const int round=20;var levels=new[]{(-.43f,.02f),(-.425f,.80f),(-.38f,1f),(-.26f,1.05f),(-.12f,.98f),(-.03f,.86f),(.015f,.62f),(.03f,.02f)};var p=new Vector3[levels.Length,round];
                for(int i=0;i<levels.Length;i++)for(int k=0;k<round;k++)
                {
                    double a=2*Math.PI*k/round,c=Math.Cos(a),s=Math.Sin(a);double Corner(double v)=>Math.Sign(v)*Math.Pow(Math.Abs(v),.55);
                    p[i,k]=new Vector3((float)Corner(c)*.145f*(.3f+.7f*levels[i].Item2),shoulder+levels[i].Item1,back-.004f-.075f*levels[i].Item2+(float)Corner(s)*.075f*levels[i].Item2)-chest;
                }
                var b=new MapBuilder();b.Loft(p);
                // A pocket outside.
                b.Box(-.10f-chest.x,.10f-chest.x,shoulder-.39f-chest.y,shoulder-.22f-chest.y,back-.180f-chest.z,back-.150f-chest.z,true);
                straps=new MapBuilder();foreach(float side in new[]{-1f,1f})
                {
                    float x=side*.088f,over=-9,mid=0;foreach(var v in body)if(Math.Abs(v.x-x)<.025f&&v.y>over){over=v.y;mid=v.z;}
                    var way=new List<Vector3>{new Vector3(x*.8f,shoulder-.05f,back-.004f),new Vector3(x*.95f,over-.012f,Math.Min(mid-.035f,back+.05f)),new Vector3(x,over+.007f,mid)};
                    for(int i=0;i<6;i++){float y=over-.035f-i*.05f;way.Add(new Vector3(x+side*.004f*i,y,Edge(x+side*.004f*i,y,true)+.007f));}
                    var low=way[way.Count-1];way.Add(new Vector3(side*.150f,low.y-.02f,(low.z+back)*.5f));way.Add(new Vector3(side*.125f,low.y-.03f,back-.01f));
                    var strip=new Vector3[way.Count,2];for(int i=0;i<way.Count;i++){strip[i,0]=way[i]+Vector3.right*.02f-chest;strip[i,1]=way[i]-Vector3.right*.02f-chest;}straps.Sheet(strip,new Vector3(0,.2f,1));
                }
                return b;
            }
        }
    }

    // A bicycle for the town, its front at +z and the wheels on the ground, and somebody on it.
    public static class CityBike
    {
        public const float Wheel=.335f,Rear=-.47f,Front=.60f,Crank=.165f;
        public static readonly Vector3 Pedals=new Vector3(0,.29f,0),Bar=new Vector3(.255f,1.04f,.37f);
        private static void Tube(MapBuilder b,Vector3 from,Vector3 to,float r)=>b.Rod(from,to,r,r,8);
        private static Vector3 V(float y,float z,float x=0)=>new Vector3(x,y,z);
        private static Vector3 Mix(Vector3 a,Vector3 b,float t)=>a+(b-a)*t;
        public static MapBuilder Frame()
        {
            var b=new MapBuilder();var seat=V(.74f,-.165f);var head=V(.86f,.385f);var low=V(.68f,.435f);Tube(b,Pedals,seat,.015f);Tube(b,V(.69f,-.15f),head,.015f);Tube(b,Pedals,low,.018f);Tube(b,low,head,.019f);
            foreach(float s in new[]{-.055f,.055f}){Tube(b,V(.29f,0,s*.5f),V(Wheel,Rear,s),.008f);Tube(b,V(.70f,-.155f,s*.35f),V(Wheel,Rear,s),.007f);Tube(b,V(.68f,.435f,s),V(Wheel,Front,s),.010f);}
            b.Rod(V(.68f,.435f,-.055f),V(.68f,.435f,.055f),.012f,.012f,8);
            // Guards over the wheels.
            foreach(var (z,from,to) in new[]{(Rear,20.0,165.0),(Front,35.0,150.0)}){var g=new Vector3[13,2];for(int i=0;i<13;i++){double a=(from+(to-from)*i/12)*Math.PI/180;for(int k=0;k<2;k++)g[i,k]=new Vector3(k*.05f-.025f,Wheel+(float)Math.Sin(a)*.365f,z+(float)Math.Cos(a)*.365f);}b.Sheet(g,Vector3.up);var u=(Vector3[,])g.Clone();for(int i=0;i<13;i++)for(int k=0;k<2;k++)u[i,k]+=new Vector3(0,-.002f,0);b.Sheet(u,Vector3.down);}
            return b;
        }
        public static MapBuilder Dark()
        {
            var b=new MapBuilder();foreach(float s in new[]{-1f,1f})b.Rod(new Vector3(s*.19f,Bar.y,Bar.z+.025f),new Vector3(s*.305f,Bar.y-.004f,Bar.z-.03f),.016f,.016f,8);return b;
        }
        public static MapBuilder Metal()
        {
            var b=new MapBuilder();Tube(b,V(.85f,.383f),V(1.00f,.35f),.013f);Tube(b,V(1.00f,.35f),V(1.02f,.42f),.013f);
            foreach(float s in new[]{-1f,1f}){Tube(b,V(1.02f,.42f),V(1.035f,.42f,s*.10f),.011f);Tube(b,V(1.035f,.42f,s*.10f),new Vector3(s*.19f,Bar.y,Bar.z+.025f),.011f);}
            // A basket would hide the front lamp; a rack behind the saddle.
            foreach(float s in new[]{-.06f,.06f}){Tube(b,V(.73f,-.24f,s),V(.73f,-.62f,s),.005f);Tube(b,V(.73f,-.52f,s),V(Wheel,Rear,s),.005f);}for(int i=0;i<4;i++)Tube(b,V(.73f,-.28f-i*.11f,-.06f),V(.73f,-.28f-i*.11f,.06f),.004f);
            b.Rod(V(.80f,.445f),V(.80f,.50f),.022f,.030f,12);return b;
        }
        // On its post, from the top of the frame.
        public static MapBuilder Saddle()
        {
            var b=new MapBuilder();var p=new Vector3[8,10];for(int i=0;i<8;i++){float t=i/7f,z=-.135f+.27f*t,wide=i==0||i==7?.004f:t<.45f?.078f-.02f*t:.069f-.075f*(t-.45f),high=i==0||i==7?.004f:.024f;for(int k=0;k<10;k++){double a=2*Math.PI*k/10;p[i,k]=new Vector3((float)Math.Cos(a)*wide,(float)Math.Sin(a)*high-.02f,z-.02f);}}b.Loft(p);return b;
        }
        public static MapBuilder Post(){var b=new MapBuilder();b.Rod(new Vector3(0,-.32f,.06f),new Vector3(0,-.03f,-.005f),.012f,.012f,8);return b;}
        public static MapBuilder Tyre()
        {
            var b=new MapBuilder();const int n=28,m=8;var p=new Vector3[n+1,m];for(int i=0;i<=n;i++)for(int k=0;k<m;k++){double a=2*Math.PI*i/n,c=2*Math.PI*k/m;double r=Wheel-.018+.018*Math.Cos(c);p[i,k]=new Vector3((float)(.017*Math.Sin(c)),(float)(Math.Sin(a)*r),(float)(Math.Cos(a)*r));}
            // Two halves, as the middle of a whole ring is not inside its skin.
            for(int part=0;part<4;part++){var q=new Vector3[n/4+1,m];for(int i=0;i<=n/4;i++)for(int k=0;k<m;k++)q[i,k]=p[part*n/4+i,k];b.Loft(q);}return b;
        }
        public static MapBuilder Rim()
        {
            var b=new MapBuilder();const int n=24;for(int i=0;i<n;i++){double a=2*Math.PI*i/n,c=2*Math.PI*(i+1)/n;const float r=Wheel-.037f;b.Rod(new Vector3(0,(float)Math.Sin(a)*r,(float)Math.Cos(a)*r),new Vector3(0,(float)Math.Sin(c)*r,(float)Math.Cos(c)*r),.008f,.008f,6,false);}
            for(int i=0;i<18;i++){double a=2*Math.PI*i/18,h=a+(i%2==0?.35:-.35);float s=i%4<2?.025f:-.025f;b.Rod(new Vector3(s,(float)Math.Sin(h)*.02f,(float)Math.Cos(h)*.02f),new Vector3(0,(float)Math.Sin(a)*(Wheel-.04f),(float)Math.Cos(a)*(Wheel-.04f)),.0014f,.0014f,3,false);}
            b.Rod(new Vector3(-.05f,0,0),new Vector3(.05f,0,0),.016f,.016f,8);return b;
        }
        // Cranks and the wheel of the chain; at 0 the right one points forwards.
        public static MapBuilder Cranks()
        {
            var b=new MapBuilder();foreach(float s in new[]{-1f,1f}){b.Rod(new Vector3(s*.05f,0,0),new Vector3(s*.075f,0,s*Crank),.010f,.008f,6);b.Box(s>0?.08f:-.17f,s>0?.17f:-.08f,-.010f,.010f,s*Crank-.03f,s*Crank+.03f,true);}
            b.Rod(new Vector3(.035f,0,0),new Vector3(.042f,0,0),.085f,.085f,20);b.Rod(new Vector3(-.06f,0,0),new Vector3(.06f,0,0),.017f,.017f,8);return b;
        }
        private static readonly TownPeople.Turn[] upright=new TownPeople.Turn[TownPeople.Bones];
        // Somebody rides: turn is that of the cranks, stands is 1 with both feet on the ground. Saddle is where it belongs for these legs.
        public static void Ride(TownPeople all,FootPose pose,double seconds,double turn,float stands,double gaze,TownPeople.Turn[] local,out Vector3 pelvis,out float saddle)
        {
            var who=pose.Who;Vector3 J(TownPeople.Bone b)=>who.Joints[(int)b];all.Pose(who,0,0,seconds,0,local,out _,TownPeople.Kind.Idle,false,1);
            float leg=(J(TownPeople.Bone.LeftThigh)-J(TownPeople.Bone.LeftCalf)).magnitude+(J(TownPeople.Bone.LeftCalf)-J(TownPeople.Bone.LeftFoot)).magnitude,ankle=J(TownPeople.Bone.LeftFoot).y,hip=J(TownPeople.Bone.Pelvis).y-J(TownPeople.Bone.LeftThigh).y;
            float reach=leg*.955f,down=Pedals.y-Crank+ankle+.02f;saddle=down+(float)Math.Sqrt(reach*reach-.19f*.19f)-.075f;
            pelvis=Mix(new Vector3(0,saddle+.075f+hip,-.215f),new Vector3(0,J(TownPeople.Bone.Pelvis).y-.035f,-.03f),stands);
            // A moving hip on the saddle would look drunk; only the back works.
            // They lean forwards as far as their arms need for the grips.
            float arm=(J(TownPeople.Bone.RightUpperArm)-J(TownPeople.Bone.RightForearm)).magnitude+(J(TownPeople.Bone.RightForearm)-J(TownPeople.Bone.RightHand)).magnitude;
            Vector3 Grip(float s)=>new Vector3(s*(Bar.x-.005f),Bar.y+.035f,Bar.z-.075f);for(double lean=16;lean<60;lean+=3){Array.Copy(local,upright,upright.Length);FootPose.Carry(local,lean,0,0);if(lean>56||(pose.Joint(local,pelvis,TownPeople.Bone.RightUpperArm)-Grip(1)).magnitude<arm*.93f)break;Array.Copy(upright,local,upright.Length);}
            Vector3 Foot(float s)
            {
                double a=turn+(s>0?0:Math.PI);var on=Pedals+new Vector3(s*.115f,-(float)Math.Sin(a)*Crank+ankle+.012f,(float)Math.Cos(a)*Crank-.095f);
                return Mix(on,new Vector3(s*.17f,ankle,-.05f+s*.03f),stands);
            }
            double Toe(float s)=>(1-stands)*(8+10*Math.Sin(turn+(s>0?0:Math.PI)));pose.Legs(local,pelvis,Foot(-1),Foot(1),Toe(-1),Toe(1));
            foreach(float s in new[]{-1f,1f})pose.Hand(local,pelvis,Grip(s),1,s<0);TownPeople.Glance(local,gaze);
        }
    }
}
