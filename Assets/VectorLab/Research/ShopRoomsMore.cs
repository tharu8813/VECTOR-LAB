using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Nine more street shop interiors: vacant spaces for lease, stationery, pet shops,
    // electronics, fitness studios, self-photo booths, music/record shops, sushi bars and hardware stores.
    public sealed partial class ShopRooms
    {
        // ---- Vacant (For Lease / 공실 상가) ----
        private void Vacant()
        {
            ambient=.18f;lamps.Clear();
            // Bare concrete floor, unfinished plaster/brick walls, dark exposed ceiling.
            Shell(3,sign%2==0?4:14,4,9,1.2f,Graphite);
            // Exposed ceiling pipes and unlit fluorescent housings.
            o=new Vector3(0,0,D);along=Vector3.right;out_=Vector3.back;ghost=true;
            for(int i=0;i<2;i++)
            {
                float x=(i+.5f)*W*.5f;
                Box(x-.04f,x+.04f,Tall-.09f,Tall-.02f,.35f,D-.4f,Ink(Silver),Ink(Graphite),1,true);
                Box(x+.28f,x+.32f,Tall-.12f,Tall-.08f,.1f,D-.1f,Ink(Steel));
            }
            ghost=false;
            // Faded rectangular marks on the back wall where old shelves or signs were removed + electrical breaker box & dangling wire.
            Back(.2f,W-.2f);
            Front(length*.18f,length*.78f,1.45f,2.30f,.008f,Ink(2),.9f);
            Front(length*.08f,length*.42f,.40f,1.15f,.008f,Ink(3),.92f);
            Box(.12f,.48f,1.25f,1.72f,0,.10f,Ink(Silver),Ink(Graphite));
            // Single unlit bare bulb dangling from a ceiling cord.
            o=new Vector3(X(W*.55f),0,D*.45f);along=Vector3.right;out_=Vector3.back;ghost=true;
            Round(0,0,2.22f,Tall,.006f,.006f,Ink(Black),Ink(Black),4);Round(0,0,2.12f,2.22f,.035f,.022f,Ink(Cream),Ink(Graphite),8);
            // Scattered flyers & newspapers on the bare concrete floor.
            for(int p=0;p<5;p++){float fx=(p-2)*.42f+R(-.1f,.1f),fz=(p%3-1)*.45f+R(-.1f,.1f);Box(fx,fx+.24f,.004f,.010f,fz,fz+.18f,Ink(p%2==0?Cream:White));}
            ghost=false;
            // Leftover cardboard moving boxes & a lone plastic stool stacked in a corner.
            float bx=W-.95f,bz=D-.95f;
            o=new Vector3(X(bx),0,bz);along=Vector3.right;out_=Vector3.back;
            Box(-.26f,.22f,0,.38f,-.22f,.22f,Ink(MidWood),Ink(LightWood));
            Box(-.22f,.18f,.38f,.70f,-.18f,.18f,Ink(LightWood),Ink(MidWood));
            Box(.28f,.66f,0,.32f,-.16f,.20f,Ink(MidWood),Ink(LightWood));
            // Lone cheap red plastic stool left behind.
            Box(-.72f,-.44f,.42f,.46f,-.16f,.12f,Ink(Red));foreach(float sx in new[]{-.70f,-.48f})foreach(float sz in new[]{-.14f,.08f})Box(sx,sx+.03f,0,.42f,sz,sz+.03f,Ink(Red));
            // Folding aluminium A-frame stepladder near the middle of the empty floor.
            if(Deep)
            {
                o=new Vector3(X(W*.46f),0,D*.52f);along=Vector3.right;out_=Vector3.back;
                foreach(float s in new[]{-.20f,.20f})
                {
                    Box(s-.015f,s+.015f,0,1.28f,-.28f,-.24f,Ink(Silver));
                    Box(s-.015f,s+.015f,0,1.28f,.24f,.28f,Ink(Silver));
                }
                for(int k=0;k<4;k++)Box(-.20f,.20f,.28f+k*.28f,.31f+k*.28f,-.26f,-.14f,Ink(Steel));
                Box(-.21f,.21f,1.26f,1.30f,-.26f,.26f,Ink(Graphite));
                // Paint bucket and broom leaning against the side wall.
                Round(.55f,.12f,0,.32f,.14f,.15f,Ink(White),Ink(Silver),10);
            }
            SideWall(false,.5f,D-.4f);
            Round(.32f,.14f,.12f,1.38f,.015f,.015f,Ink(MidWood),Ink(MidWood),6);
            Box(.20f,.44f,0,.14f,.08f,.20f,Ink(Graphite));
        }

        // ---- Stationery / Fancy / Copy Shop (문구 · 팬시 · 복사) ----
        private void Stationery()
        {
            Shell(1,4,4,8);Tubes(2,.35f,D-.5f);
            // Back pegboard wall with notebooks, colourful stationery packs and pens.
            Back(.1f,W-.1f);
            Front(0,length,.78f,2.38f,.015f,Cell(15));
            Box(0,length,0,.78f,0,.38f,Ink(White),Ink(Silver));Racks(0,length,.40f,23);
            for(int k=0;k<4;k++)
            {
                float y=.92f+k*.36f;Box(.04f,length-.04f,y-.02f,y,.02f,.24f,Ink(White),1,true);
                for(float a=.10f;a+.14f<length-.06f;a+=.17f)
                    Box(a,a+.13f,y,y+.24f,.06f,.20f,Of(k%2==0?23:17,N(16),4),Ink(White));
            }
            // Side wall shelves with art paper & rainbow construction-paper flat rack.
            SideWall(false,.35f,D-.45f);
            float split=Math.Max(.8f,length-.95f);
            Shelves(0,split,1.85f,5,.34f,new[]{(23,.16f,.24f),(17,.14f,.20f),(21,.12f,.14f)});
            if(length-split>.6f)
            {
                Box(split+.08f,length-.04f,0,1.22f,0,.38f,Ink(White),Ink(Silver));
                int[] rainbow={Red,Orange,Gold,Green,25,26,Navy,30,32};
                for(int r=0;r<rainbow.Length;r++)Box(split+.12f,length-.08f,.14f+r*.115f,.18f+r*.115f,.04f,.36f,Ink(rainbow[r]));
            }
            // Centre stationery island with colourful pen-cup carousel on top.
            float x0=Past(.25f),x1=W-.95f;
            if(x1-x0>.6f)
            {
                Stand(x0,x1,Deep?1.55f:1.25f,1.26f,4,new[]{(23,.15f,.22f),(17,.14f,.19f),(21,.10f,.12f)});
                Against(x0,x1,Deep?1.55f:1.25f);
                for(float a=.18f;a+.15f<length;a+=.32f)
                {
                    Round(a,0,1.29f,1.42f,.055f,.06f,Ink(White),Ink(Graphite),8);
                    for(int p=0;p<4;p++)Round(a+(p-1.5f)*.022f,(p%2-.5f)*.025f,1.38f,1.52f,.007f,.007f,Ink(new[]{Red,26,Green,Gold}[p]),Ink(Black),5);
                }
            }
            // Large office photocopier + A4 paper reams in the back corner.
            if(Deep)
            {
                Back(.12f,1.2f);
                Box(.06f,.78f,0,.92f,.42f,1.08f,Ink(White),Ink(Silver));
                Box(.04f,.80f,.92f,1.06f,.40f,1.10f,Ink(Graphite),Ink(White));
                Box(.12f,.52f,1.06f,1.14f,.96f,1.12f,Ink(Black));Front(.14f,.50f,1.08f,1.13f,1.124f,Ink(54),1,1.3f);
                for(int r=0;r<3;r++)Box(.86f,1.14f,r*.14f,r*.14f+.13f,.48f,.84f,Ink(White),Ink(26));
                SideWall(true,1.8f,3.5f);Counter(0,length,.72f,1.16f,10,11);
                Person(.52f,2.5f,FromDoor,TownPeople.Kind.Idle,true);
            }
            else Person(W*.55f,D-.55f,ToStreet,TownPeople.Kind.Idle,true);
            if(x1-x0>.6f)Person((x0+x1)*.5f,Deep?2.35f:1.72f,ToBack,TownPeople.Kind.Look);
        }

        // ---- Pet Shop & Grooming Salon (반려동물 용품 · 애견미용) ----
        private void Pet()
        {
            ambient=.36f;Shell(0,5,5,9);TrackLight(Third*.5f,W-.3f,D*.48f,4,White);
            // Back wall: pet food sacks & grooming partition.
            Back(.1f,W-.1f);WallLouver(0,length*.5f,0,1.2f,LightWood);
            float mid=length*.55f;
            Shelves(0,mid-.08f,1.95f,5,.38f,new[]{(16,.20f,.28f),(17,.16f,.22f),(22,.10f,.20f)},11);
            // Grooming station on the right half (hydraulic table + stainless tub + glass frame).
            if(length-mid>.9f)
            {
                Box(mid,mid+.04f,0,2.25f,0,1.05f,Ink(White));Box(mid,length,2.15f,2.25f,1.0f,1.05f,Ink(White));
                float gx=mid+(length-mid)*.52f;
                Box(gx-.40f,gx+.40f,.80f,.86f,.22f,.82f,Ink(25),Ink(Silver),1,true);
                Round(gx,.52f,0,.80f,.055f,.055f,Ink(Silver),Ink(Silver),8);Round(gx,.52f,0,.04f,.24f,.22f,Ink(Graphite),Ink(Silver),10);
                // Grooming arm pole.
                Box(gx+.34f,gx+.38f,.86f,1.52f,.48f,.52f,Ink(Silver));Box(gx-.06f,gx+.38f,1.48f,1.52f,.48f,.52f,Ink(Silver));
                // Towel & shampoo shelf behind + stainless bathing tub.
                Box(mid+.08f,length-.08f,1.38f,1.42f,.02f,.24f,Cell(11),1,true);
                for(float a=mid+.14f;a+.12f<length-.1f;a+=.16f)Round(a,.12f,1.42f,1.62f,.032f,.024f,Ink(new[]{32,25,White,Gold}[N(4)]),Ink(White),7);
                if(length-mid>1.4f){Box(mid+.10f,mid+.62f,0,.84f,.06f,.52f,Ink(Silver),Ink(Steel));Box(mid+.14f,mid+.58f,.84f,1.02f,.06f,.10f,Ink(Silver));}
                // Cute framed pet portraits on the grooming wall.
                Frame(mid+.15f,Math.Min(length-.15f,mid+.75f),1.75f,2.28f,Of(62,1,2),MidWood);
            }
            // Multi-tier cat tree near the window!
            o=new Vector3(X(W-.58f),0,.78f);along=Vector3.right;out_=Vector3.back;
            Box(-.34f,.34f,0,.05f,-.34f,.34f,Ink(Cream),Ink(MidWood));
            Round(-.16f,-.10f,.05f,.75f,.055f,.055f,Ink(12),Ink(12),8);Round(.16f,.10f,.05f,1.35f,.055f,.055f,Ink(12),Ink(12),8);
            Box(-.30f,.12f,.72f,.77f,-.26f,.18f,Ink(Cream));Box(-.26f,.08f,.77f,1.12f,-.22f,.14f,Ink(MidWood),Ink(Cream));
            Box(-.06f,.34f,1.32f,1.38f,-.18f,.24f,Ink(Cream));
            // Pet beds & treat table in the middle.
            SideWall(false,1.3f,D-.4f);if(length>.6f)Shelves(0,length,1.75f,4,.36f,new[]{(16,.18f,.26f),(22,.09f,.18f)},11);
            if(Deep)
            {
                Against(Past(.3f),W-1.05f,2.1f);if(length>.6f){Box(0,length,0,.68f,0,.64f,Cell(11));for(float a=.08f;a+.44f<length;a+=.48f){Round(a+.22f,.32f,.68f,.84f,.20f,.21f,Ink(N(2)==0?32:25),Ink(Cream),10);}}
                SideWall(true,1.8f,3.4f);Counter(0,length,.72f,1.18f,11,11);Person(.52f,2.45f,FromDoor,TownPeople.Kind.Idle,true);
            }
            else Person(Third*.9f,D-.65f,ToStreet,TownPeople.Kind.Idle,true);
            Plant(Third+.18f,D-.35f,1.1f,N(4),White);Person(Third+1.1f,1.5f,ToBack,TownPeople.Kind.Look);
        }

        // ---- Electronics / Mobile / Computer Repair (휴대폰 · 컴퓨터 · 수리) ----
        private void Electronics()
        {
            Shell(1,4,4,8);TrackLight(Third*.4f,W-.3f,D*.45f,6,White);
            // Back wall: phone/gadget pegboard + glowing brand banner.
            Back(.1f,W-.1f);
            Front(0,length,.85f,2.32f,.018f,Cell(15));
            for(int k=0;k<3;k++){float y=1.0f+k*.42f;Box(.06f,length-.06f,y-.025f,y,.02f,.24f,Ink(White),1,true);for(float a=.12f;a+.12f<length-.06f;a+=.17f)Front(a,a+.13f,y,y+.21f,.12f,Of(53,N(16),4),1,1.1f);}
            Box(.05f,length-.05f,0,.82f,0,.42f,Ink(White),Ink(Silver));Racks(.05f,length-.05f,.44f,53);
            Front(length*.5f-.95f,length*.5f+.95f,2.40f,2.78f,.04f,Ink(26),1,1.15f);
            // Experience demo tables in the middle with rows of glowing phones & tablets.
            float x0=Third+.35f,x1=W-.85f;
            for(int r=0;r<(Deep?2:1);r++)
            {
                Against(x0,x1,1.25f+r*1.32f);if(length<.6f)break;
                Box(0,length,0,.82f,0,.62f,Ink(White),Ink(Silver));Box(-.02f,length+.02f,.82f,.86f,-.02f,.64f,Cell(11),1,true);Racks(0,length,.64f,53);
                for(float a=.16f;a+.18f<length;a+=.34f)
                {
                    if(r==0)
                    {
                        // Open demo laptops with glowing screens!
                        Box(a,a+.24f,.86f,.88f,.12f,.32f,Ink(Silver));
                        Box(a,a+.24f,.88f,1.06f,.12f,.14f,Ink(Graphite));Front(a+.015f,a+.225f,.90f,1.045f,.144f,Cell(47).Cut(.15f,.5f,.85f,.9f),1,1.35f);
                        // Gaming keyboard with RGB strip on the customer side.
                        Box(a,a+.24f,.86f,.885f,.40f,.54f,Ink(Black));Front(a+.01f,a+.23f,.868f,.882f,.543f,Ink(new[]{55,56,54}[N(3)]),1,1.6f);
                    }
                    else
                    {
                        Box(a,a+.11f,.86f,.93f,.14f,.24f,Ink(Graphite));Front(a+.01f,a+.10f,.89f,1.02f,.25f,Of(53,N(16),4),1,1.25f);
                        Box(a,a+.16f,.86f,.93f,.38f,.50f,Ink(Graphite));Front(a+.01f,a+.15f,.89f,1.05f,.51f,Of(53,N(16),4),1,1.25f);
                    }
                }
                if(r==1)foreach(float a in new[]{.35f,length-.35f})Stool(a,.90f,.58f,Navy);
            }
            // Repair / consultation desk along the far side wall with dual monitors & PC tower.
            SideWall(false,.35f,D-.5f);
            if(length>1.2f)
            {
                Counter(0,length,.02f,.62f,10,10,.78f,false);
                Box(.18f,.38f,.82f,1.24f,.12f,.48f,Ink(Black),Ink(Graphite));Front(.20f,.36f,.90f,1.18f,.484f,Ink(54),1,1.3f);
                foreach(float m in new[]{.56f,1.08f}){if(m+.25f>length)break;Box(m-.22f,m+.22f,.96f,1.26f,.16f,.20f,Ink(Black));Front(m-.20f,m+.20f,.98f,1.24f,.204f,Cell(47).Cut(.15f,.5f,.85f,.9f),1,1.25f);Box(m-.03f,m+.03f,.82f,.96f,.16f,.20f,Ink(Graphite));}
                TvScreen(.2f,Math.Min(length-.1f,1.45f),1.52f,2.22f,Of(42,0,2));
            }
            Person((x0+x1)*.5f,Deep?2.0f:1.65f,ToStreet,TownPeople.Kind.Waiting,true);
            Person(W-.95f,1.2f,ToDoor,TownPeople.Kind.Look);
        }

        // ---- Fitness / Pilates / Yoga Studio (필라테스 · 헬스 · 요가) ----
        private void Gym()
        {
            bool fitness=sign%3==1;
            Shell(fitness?2:0,4,4,9);TrackLight(Third*.4f,W-.3f,D*.5f,5,fitness?Black:White);
            // Full-width studio mirror on the far side wall with LED glow strips.
            SideWall(false,.25f,D-.25f);Racks(.2f,length-.2f,.35f,42);
            Box(0,length,.25f,2.30f,0,.04f,Ink(fitness?Black:MidWood));
            Front(.04f,length-.04f,.30f,2.25f,.044f,Ink(35),1,.82f);
            Front(.04f,length-.04f,2.26f,2.30f,.048f,Ink(Warm),1,1.75f);
            Front(.04f,length-.04f,.25f,.29f,.048f,Ink(Warm),1,1.75f);
            if(fitness)
            {
                // Two treadmills facing the window/mirror + 2-tier dumbbell rack along the back wall.
                Back(.15f,W-.2f);
                Box(.1f,Math.Min(length-.1f,2.2f),0,.78f,.04f,.46f,Ink(Graphite));
                for(int r=0;r<2;r++)for(float a=.22f;a+.22f<Math.Min(length-.15f,2.1f);a+=.26f)
                {
                    float y=.36f+r*.34f;Box(a,a+.18f,y,y+.04f,.18f,.24f,Ink(Silver));
                    Round(a,.21f,y-.03f,y+.07f,.06f,.06f,Ink(Black),Ink(Black),8);Round(a+.18f,.21f,y-.03f,y+.07f,.06f,.06f,Ink(Black),Ink(Black),8);
                }
                int tm=W-Third>2.2f?2:1;
                for(int i=0;i<tm;i++)
                {
                    float tx=Third+.75f+i*1.12f,tz=Deep?2.1f:1.45f;
                    o=new Vector3(X(tx),0,tz);along=Vector3.right;out_=Vector3.back;
                    Box(-.36f,.36f,.05f,.16f,-.75f,.75f,Ink(Black),Ink(Graphite));
                    Box(-.36f,-.30f,.16f,1.22f,-.72f,-.62f,Ink(Graphite));Box(.30f,.36f,.16f,1.22f,-.72f,-.62f,Ink(Graphite));
                    Box(-.36f,.36f,1.16f,1.34f,-.74f,-.52f,Ink(Black));Front(-.28f,.28f,1.20f,1.31f,-.515f,Ink(54),1,1.35f);
                }
            }
            else
            {
                // Wooden Pilates reformer beds + yoga mat rack & gym balls!
                int beds=W-Third>2.3f?2:1;
                for(int i=0;i<beds;i++)
                {
                    float bx=Third+.8f+i*1.25f,bz=Deep?2.0f:1.45f;
                    o=new Vector3(X(bx),0,bz);along=Vector3.right;out_=Vector3.back;
                    Box(-.36f,.36f,.26f,.38f,-.88f,.88f,Cell(11));foreach(float s in new[]{-.32f,.28f})foreach(float e in new[]{-.82f,.76f})Box(s,s+.05f,0,.26f,e,e+.06f,Ink(MidWood));
                    Box(-.32f,.32f,.38f,.48f,-.36f,.52f,Ink(Cream),Ink(White));
                    Box(-.34f,.34f,.38f,.78f,-.86f,-.80f,Ink(Silver));Box(-.34f,.34f,.72f,.78f,-.86f,-.72f,Ink(Graphite));
                }
                Back(Deep?1.25f:.2f,W-.2f);
                // Yoga mat storage rack + exercise balls (offset right of the back-left locker bank when Deep).
                Box(.1f,1.15f,0,.55f,.05f,.36f,Cell(11));
                for(int k=0;k<5;k++)Round(.22f+k*.19f,.20f,.10f,.82f,.062f,.062f,Ink(new[]{32,25,20,30,Cream}[k]),Ink(White),8);
                Round(1.55f,.36f,0,.56f,.28f,.28f,Ink(25),Ink(25),12);
                if(length>2.2f)Round(2.15f,.36f,0,.56f,.28f,.28f,Ink(32),Ink(32),12);
            }
            // Reception counter + member locker bank + InBody scanner + water dispenser.
            if(Deep)
            {
                SideWall(true,1.8f,3.3f);Counter(0,length,.68f,1.12f,fitness?12:11,11);WaterDispenser(length+.24f,.24f);Person(.52f,2.45f,FromDoor,TownPeople.Kind.Idle,true);
                // Numbered member locker bank along the back-left wall.
                Back(.12f,1.15f);Box(0,.96f,0,1.76f,.02f,.42f,Ink(fitness?Graphite:Cream),Ink(Silver));
                for(int r=0;r<3;r++)for(int c=0;c<3;c++)Box(.04f+c*.30f,.30f+c*.30f,.08f+r*.54f,.58f+r*.54f,.41f,.435f,Ink(r%2==0?White:LightWood));
            }
            else Person(Third*.8f,D-.55f,ToStreet,TownPeople.Kind.Idle,true);
            Plant(W-.32f,.42f,1.25f,N(4),White);
        }

        // ---- Self-Photo Studio / Four-Cut Booths (셀프 사진관 · 네컷) ----
        private void Photo()
        {
            ambient=.34f;Shell(sign%2==0?1:2,4,sign%2==0?5:12,9);TrackLight(Third*.4f,W-.3f,D*.42f,5,Black);
            // Two or three curtained photo booths along the back wall.
            Back(.12f,W-.12f);Racks(.1f,length-.1f,1.18f,42);
            int booths=Math.Max(2,Math.Min(3,(int)(length/1.25f)));float bw=length/booths;
            int[] tint={32,25,19};
            for(int i=0;i<booths;i++)
            {
                float a0=i*bw+.04f,a1=(i+1)*bw-.04f,mid=(a0+a1)*.5f;
                // Booth outer walls, top header light, and curtain entrance.
                Box(a0,a0+.06f,0,2.28f,0,1.15f,Ink(tint[i%3]),Ink(White));
                Box(a1-.06f,a1,0,2.28f,0,1.15f,Ink(tint[i%3]),Ink(White));
                Box(a0,a1,2.08f,2.28f,0,1.15f,Ink(tint[i%3]));
                Front(a0+.08f,a1-.08f,2.12f,2.24f,1.154f,Ink(Warm),1,1.65f);
                // Curtain half-drawn across booth doorway.
                Front(a0+.06f,mid+.12f,.10f,2.08f,1.12f,Cell(59),1);
                // Inside booth: glowing screen & ring light + small stool.
                Front(mid-.20f,mid+.20f,1.15f,1.58f,.12f,Ink(Cold),1,1.5f);
                Round(mid,.14f,1.64f,1.88f,.11f,.11f,Ink(Warm),Ink(Warm),10,1,1.9f);
                Stool(mid,.72f,.46f,White);
            }
            // Vanity powder counter with lit mirrors and prop baskets along the far side wall.
            SideWall(false,.35f,D-1.25f);
            if(length>.9f)
            {
                Box(0,length,.76f,.80f,0,.44f,Ink(White),1,true);
                int mirrors=Math.Max(1,(int)(length/.95f));
                for(int i=0;i<mirrors;i++)
                {
                    float a=(i+.5f)*length/mirrors;
                    Box(a-.32f,a+.32f,.94f,1.72f,0,.04f,Ink(White));
                    Front(a-.29f,a+.29f,.97f,1.69f,.044f,Ink(35),1,.85f);
                    foreach(float s in new[]{-.28f,.25f})Front(a+s,a+s+.03f,.98f,1.68f,.048f,Ink(Warm),1,1.85f);
                    // Prop basket & hair iron on vanity.
                    Box(a-.24f,a-.04f,.80f,.90f,.12f,.32f,Ink(32));Stool(a,.66f,.46f,32);
                }
                // Gallery wall of sample photo strips above.
                for(float a=.12f;a+.22f<length;a+=.28f)Front(a,a+.20f,1.82f,2.32f,.02f,Of(42,N(4),2),1,1.05f);
            }
            // Self-print payment kiosk + prop headband/glasses shelf near the entrance.
            if(Deep)
            {
                SideWall(true,1.8f,3.1f);Box(.10f,.58f,0,1.62f,.04f,.42f,Ink(White),Ink(32));Front(.16f,.52f,.92f,1.48f,.424f,Cell(47).Cut(.14f,.5f,.86f,.93f),1,1.4f);At(Use.Kiosk,.34f,.86f);
                // Colourful photo-prop shelf (headbands, hats, plush props).
                for(int k=0;k<3;k++){float y=.92f+k*.36f;Box(.68f,1.26f,y-.02f,y,.02f,.24f,Ink(White),1,true);for(int p=0;p<3;p++)Round(.78f+p*.18f,.12f,y,y+.16f,.055f,.06f,Ink(new[]{32,Gold,25,Red,30,Orange}[(k*3+p)%6]),Ink(White),8);}
            }
            StringLights(Third*.4f,W-.3f,.95f,7);
            Person(Third+1.1f,Deep?2.1f:1.6f,ToBack,TownPeople.Kind.Look);
        }

        // ---- Music / Instrument & Vinyl Record Shop (악기 · 레코드샵) ----
        private void Music()
        {
            ambient=.30f;Shell(0,14,6,9);TrackLight(Third*.4f,W-.3f,D*.48f,5,Black);
            // Back wall: hanging acoustic & electric guitars + upright piano!
            Back(.12f,W-.12f);
            float split=Math.Min(length*.62f,length-1.45f);
            if(split>.8f)
            {
                // Wood slat display panel with guitars on wall hangers.
                WallLouver(0,split,.65f,2.35f,DarkWood);Racks(0,split,.44f,23);
                for(float a=.26f;a+.22f<split;a+=.48f)
                {
                    int col=new[]{MidWood,Red,Black,Cream,Navy,Orange}[N(6)];
                    // Guitar body (lower + upper bout), neck and headstock.
                    Round(a,.12f,1.12f,1.42f,.15f,.14f,Ink(col),Ink(col),10);
                    Round(a,.12f,1.38f,1.58f,.11f,.11f,Ink(col),Ink(col),10);
                    Box(a-.026f,a+.026f,1.56f,2.08f,.09f,.13f,Ink(LightWood));
                    Box(a-.04f,a+.04f,2.08f,2.22f,.09f,.13f,Ink(DarkWood));
                }
                // Guitar amplifier stack below the guitars.
                Box(.18f,.84f,0,.64f,.06f,.42f,Ink(Black),Ink(Graphite));Front(.22f,.80f,.06f,.58f,.424f,Ink(45));
                Box(.22f,.80f,.64f,.86f,.10f,.38f,Ink(Black));Front(.24f,.78f,.70f,.80f,.384f,Ink(Gold));
            }
            // Upright piano on the right side of the back wall.
            float px=Math.Max(split+.12f,.12f),pw=Math.Min(1.38f,length-px-.08f);
            if(pw>.9f)
            {
                Box(px,px+pw,0,1.22f,.04f,.44f,Ink(Black),Ink(DarkWood));
                Box(px,px+pw,.68f,.78f,.44f,.64f,Ink(Black));
                // White and black piano keys!
                Box(px+.08f,px+pw-.08f,.74f,.79f,.46f,.62f,Ink(White));
                for(float k=px+.12f;k+.04f<px+pw-.12f;k+=.065f)Box(k,k+.028f,.79f,.815f,.46f,.54f,Ink(Black));
                // Piano bench in front.
                Box(px+pw*.25f,px+pw*.75f,.42f,.48f,.86f,1.18f,Ink(Black));foreach(float e in new[]{px+pw*.28f,px+pw*.70f})Box(e,e+.04f,0,.42f,.88f,1.16f,Ink(Black));
            }
            // Vinyl LP record browser bins in the middle + acoustic drum kit & turntable listening counter!
            float x0=Past(.25f),x1=W-.9f;
            if(x1-x0>.6f)
            {
                Against(x0,x1,Deep?1.55f:1.30f);
                Box(0,length,0,.84f,0,.66f,Cell(6));Racks(0,length,.68f,23);
                for(float a=.06f;a+.34f<length;a+=.38f)
                {
                    // Standing LP sleeves with colourful album covers.
                    for(int s=0;s<3;s++)Box(a,a+.32f,.84f,1.14f,.10f+s*.18f,.13f+s*.18f,Of(23,N(16),4),Ink(White));
                }
            }
            // Compact drum kit (kick drum + snare + brass cymbals) in the far window corner!
            if(W>4.2f)
            {
                o=new Vector3(X(W-.62f),0,.82f);along=Vector3.right;out_=Vector3.back;
                Round(0,0,.02f,.52f,.24f,.24f,Ink(Red),Ink(Cream),12);
                Round(-.26f,.14f,.56f,.72f,.13f,.13f,Ink(Silver),Ink(White),10);Round(-.26f,.14f,0,.56f,.014f,.014f,Ink(Silver),Ink(Silver),6);
                Round(.28f,-.12f,0,1.15f,.012f,.012f,Ink(Silver),Ink(Silver),6);Round(.28f,-.12f,1.13f,1.16f,.19f,.19f,Ink(Gold),Ink(Gold),12);
                Round(-.30f,-.18f,0,1.02f,.012f,.012f,Ink(Silver),Ink(Silver),6);Round(-.30f,-.18f,1.00f,1.03f,.16f,.16f,Ink(Gold),Ink(Gold),12);
            }
            SideWall(false,.35f,D-.4f);Frame(.15f,Math.Min(length-.15f,1.15f),1.35f,2.15f,Of(62,1+N(3),2),DarkWood);
            if(Deep)
            {
                SideWall(true,1.8f,3.4f);Counter(0,length,.72f,1.16f,6,11);
                // Vinyl turntable with black LP record spinning on the counter!
                Box(length-.52f,length-.10f,1.0f,1.08f,.78f,1.10f,Ink(DarkWood),Ink(Black));
                Round(length-.32f,.94f,1.08f,1.095f,.13f,.13f,Ink(Black),Ink(Black),12);Round(length-.32f,.94f,1.095f,1.105f,.04f,.04f,Ink(Red),Ink(Red),8);
                Person(.52f,2.45f,FromDoor,TownPeople.Kind.Idle,true);
            }
            else Person(Third*.9f,D-.7f,ToStreet,TownPeople.Kind.Idle,true);
            for(int i=0;i<2;i++)Pendant(Third+.6f+i*(W-Third-1.2f),D*.52f,2.05f,Gold);
            Person((x0+x1)*.5f,Deep?2.25f:1.75f,ToStreet,TownPeople.Kind.Look);
        }

        // ---- Sushi / Ramen Counter Bar (초밥 · 라멘 · 일식 다찌) ----
        private void Sushi()
        {
            ambient=.30f;Shell(2,6,6,9);
            // Hinoki wood slat back wall + traditional noren fabric curtains over the kitchen pass!
            Back(.1f,W-.1f);WallLouver(0,length,0,Tall,LightWood);
            float kw=Deep?1.35f:D<2.6f?.32f:.65f;
            // Wooden menu plaques hanging along the back wall.
            for(float a=.25f;a+.22f<length-.2f;a+=.28f)Box(a,a+.18f,1.72f,2.42f,.035f,.06f,Ink(12),Ink(DarkWood));
            // Noren curtains hanging above the counter.
            ghost=true;
            for(float a=.15f;a+.42f<length;a+=.48f)Box(a,a+.42f,2.12f,2.62f,kw+.08f,kw+.11f,Ink(sign%2==0?Navy:14));
            ghost=false;
            // Long hinoki sushi counter (dachi) with glass refrigerated display case & stools!
            Counter(0,length,kw,kw+.58f,6,11,.96f,false);
            // Glass neta (sushi) display case on top of the counter.
            float cx0=length*.22f,cx1=Math.Min(length-.22f,cx0+1.5f);
            if(cx1-cx0>.6f)
            {
                Box(cx0,cx1,1.0f,1.05f,kw+.08f,kw+.46f,Ink(DarkWood));
                Box(cx0,cx1,1.05f,1.26f,kw+.10f,kw+.44f,Ink(Cold));
                Front(cx0+.04f,cx1-.04f,1.07f,1.24f,kw+.444f,Cell(54).Cut(0,0,1,.5f),1,1.15f);
            }
            // Soy sauce bottles, chopstick boxes and tea cups along the counter.
            for(float a=.24f;a+.2f<length;a+=.64f)
            {
                Round(a,kw+.46f,1.0f,1.10f,.028f,.022f,Ink(Black),Ink(Red),7);
                Box(a+.08f,a+.24f,1.0f,1.06f,kw+.42f,kw+.50f,Ink(DarkWood));
                Stool(a+.12f,kw+.92f,.64f,LightWood);
            }
            // Paper lantern pendants hanging over the counter!
            for(int i=0;i<3;i++)
            {
                float lx=Third*.7f+i*(W-Third)*.38f,lz=D-kw-.35f;
                o=new Vector3(X(lx),0,lz);along=Vector3.right;out_=Vector3.back;ghost=true;
                Round(0,0,2.28f,Tall,.006f,.006f,Ink(Black),Ink(Black),4);
                Round(0,0,1.92f,2.28f,.14f,.14f,Ink(Warm),Ink(DarkWood),10,1,1.75f);
                ghost=false;
            }
            // Decorative sake barrels (komodaru) stacked in the corner + sake bottle shelf on the side wall.
            SideWall(false,.35f,D-.5f);
            for(int k=0;k<3;k++){float y=1.18f+k*.38f;Box(.15f,Math.Min(length-.15f,1.65f),y-.025f,y,0,.22f,Cell(11),1,true);for(float a=.24f;a+.09f<Math.Min(length-.2f,1.6f);a+=.14f)Round(a,.11f,y,y+.28f,.032f,.014f,Ink(N(2)==0?DeepGreen:Navy),Ink(Cream),7);}
            if(length>1.2f)
            {
                Round(.34f,.24f,0,.44f,.20f,.20f,Ink(Cream),Ink(MidWood),10);Round(.34f,.24f,.14f,.30f,.205f,.205f,Ink(Red),Ink(Cream),10);
                Round(.78f,.24f,0,.44f,.20f,.20f,Ink(Cream),Ink(MidWood),10);Round(.78f,.24f,.14f,.30f,.205f,.205f,Ink(Navy),Ink(Cream),10);
            }
            if(Deep){float x0=Third+.75f,x1=W-.85f;if(x1-x0>.6f){Table((x0+x1)*.5f,.95f,.78f,.66f,11,true,2,DarkWood);Pair((x0+x1)*.5f,.95f,.58f);}}
            Person(W*.52f,D-(Deep?.85f:.32f),ToStreet,TownPeople.Kind.Idle,true);
            Person(Third+1.1f,D-kw-.92f,ToBack,TownPeople.Kind.Sit);
        }

        // ---- Hardware & Tool Store (철물점 · 공구 · 자재) ----
        private void Hardware()
        {
            Shell(3,4,4,8);Tubes(2,.35f,D-.5f);
            // Back wall: heavy tool pegboard + multi-drawer nut/bolt organizer cabinet.
            Back(.1f,W-.1f);
            Front(0,length,.88f,2.42f,.015f,Cell(15));
            // Hanging tool silhouettes & orange/blue tool cases on pegboard.
            for(int k=0;k<3;k++)
            {
                float y=1.08f+k*.42f;Box(.06f,length-.06f,y-.025f,y,.02f,.22f,Ink(Steel),1,true);
                for(float a=.12f;a+.22f<length-.06f;a+=.28f)
                    Box(a,a+.22f,y,y+.20f,.04f,.19f,Ink(new[]{Orange,26,Red,Gold,Graphite}[N(5)]),Ink(Black));
            }
            // Small-parts drawer cabinet below the pegboard.
            Box(.04f,length-.04f,0,.86f,0,.40f,Ink(Navy),Ink(Graphite));Racks(.04f,length-.04f,.42f,15);
            for(int r=0;r<4;r++)for(float a=.08f;a+.22f<length-.08f;a+=.24f)
                Box(a,a+.20f,.08f+r*.19f,.23f+r*.19f,.38f,.42f,Ink(r%2==0?Silver:White));
            // Side wall: stacked paint cans & lumber/pipe vertical rack!
            SideWall(false,.35f,D-.45f);
            float split=length*.55f;Racks(0,split,.38f,15);
            for(int k=0;k<4;k++)
            {
                float y=.18f+k*.44f;Box(0,split,y-.03f,y,0,.36f,Ink(Steel),1,true);
                for(float a=.14f;a+.14f<split;a+=.24f)
                    Round(a,.18f,y,y+.24f,.095f,.095f,Ink(new[]{White,Red,26,Green,Gold,Orange}[N(6)]),Ink(Silver),10);
            }
            // Vertical pipes & timber rods standing in a rack.
            if(length-split>.5f)
            {
                Box(split+.06f,length-.04f,0,.55f,0,.36f,Ink(Graphite));
                for(float a=split+.14f;a+.06f<length-.06f;a+=.11f)
                    Round(a,.18f,.10f,2.15f,.028f,.028f,Ink(N(2)==0?Silver:LightWood),Ink(Steel),7);
            }
            // Centre workbench-style display island with wire spools & toolboxes.
            float x0=Past(.25f),x1=W-.95f;
            if(x1-x0>.6f)
            {
                Against(x0,x1,Deep?1.55f:1.25f);
                Box(0,length,0,.82f,0,.64f,Ink(Graphite),Ink(Steel));Box(-.02f,length+.02f,.82f,.86f,-.02f,.66f,Cell(11),1,true);Racks(0,length,.66f,15);
                for(float a=.14f;a+.28f<length;a+=.36f)
                {
                    if(N(2)==0)Box(a,a+.28f,.86f,1.06f,.12f,.48f,Ink(Red),Ink(Black));
                    else Round(a+.14f,.32f,.86f,1.12f,.12f,.12f,Ink(Orange),Ink(DarkWood),10);
                }
            }
            if(Deep)
            {
                SideWall(true,1.8f,3.4f);Counter(0,length,.72f,1.18f,13,11);
                // Key-cutting machine on the counter & key-blank board on the wall behind!
                Box(length-.44f,length-.12f,1.0f,1.22f,.84f,1.08f,Ink(26),Ink(Silver));Box(length-.36f,length-.20f,1.22f,1.30f,.90f,1.02f,Ink(Graphite));
                Box(.12f,1.10f,1.32f,2.08f,0,.04f,Ink(DarkWood));
                for(int r=0;r<4;r++)for(float a=.18f;a+.06f<1.06f;a+=.09f)Box(a,a+.04f,1.40f+r*.16f,1.49f+r*.16f,.04f,.055f,Ink(r%2==0?Gold:Silver));
                Person(.52f,2.45f,FromDoor,TownPeople.Kind.Idle,true);
            }
            else Person(Third*.9f,D-.6f,ToStreet,TownPeople.Kind.Idle,true);
            if(x1-x0>.6f)Person((x0+x1)*.5f,Deep?2.3f:1.72f,ToBack,TownPeople.Kind.Look);
        }
    }
}
