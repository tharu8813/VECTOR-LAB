#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The bag of the player: everything they own in rows of pictures, and beside them what the one in focus is and does.
    // It is one of the panels, so that whoever has it open stands still, and checks press its buttons like any other.
    public sealed partial class RefinedSkinPreview
    {
        private static readonly TownItem OwnUmbrella=new TownItem("내 우산","My umbrella",0,TownItem.Look.Umbrella),FoundUmbrella=new TownItem("찾은 우산","Found umbrella",0,TownItem.Look.GreenUmbrella);
        // The one in the hand; null while none is wanted. It never opens by itself.
        private TownItem umbrellaUsed;
        private bool UmbrellaOut=>umbrellaUsed!=null&&!UnderRoof&&trayAt!=TrayAt.Hands&&!cartOut&&!TrunkBusy;
        private readonly List<(TownItem Item,int Count)> bagItems=new List<(TownItem Item,int Count)>();
        private bool bagShown;
        private int bagFrame=-1,bagTop;
        private float bagSide,bagRise;
        private Vector3 bagMouse;
        private bool BagOpen=>bagShown&&InShop;

        private void OpenBag()
        {
            if(mending||spatialSession==null||OnFoot&&(boardWay!=0||foot.InAir||foot.State!=FootPlayer.Doing.Upright))return;
            Panel(Say("인벤토리","Inventory"),()=>
            {
                BagGrid.Fill(bag,OwnUmbrella,bagItems);
                foreach(var (item,count) in bagItems){var it=item;Button(it.Name(PlayerKorean)+(count>1?" ×"+count:""),BagAct(it),()=>UseItem(it));}
                Close(Say("닫기","Close"));
            });
            bagShown=true;bagFrame=Time.frameCount;bagTop=0;bagMouse=Input.mousePosition;bagSide=bagRise=1;motion.Set("bag",0,0);FootNoise(FootSound.Kind.Soft,.16f);
        }
        // What one does with it; empty when there is nothing to do with it now.
        private string BagAct(TownItem item)=>item.Umbrella?!OnFoot?"":umbrellaUsed==item?Say("접기","Fold"):Say("펼치기","Open"):item.Shape==TownItem.Look.Medicine?Say("복용하기","Take"):item.Drunk?Say("마시기","Drink"):item.Eaten?Say("먹기","Eat"):Heals(item)?Say("붙이기","Put on"):"";
        private bool Heals(TownItem item)=>item.Korean=="반창고"&&wounds.Now==Wounds.Grade.Light;
        private string BagKind(TownItem item)=>item.Umbrella?Say("우산","Umbrella"):item.Shape==TownItem.Look.Medicine?Say("약","Medicine"):item.Drunk?Say("마실 것","Drink"):item.Eaten?Say("먹을 것","Food"):item.Shape==TownItem.Look.Book?Say("책","Book"):item.Shape==TownItem.Look.Cloth?Say("옷","Clothing"):item.Shape==TownItem.Look.Flowers?Say("꽃","Flowers"):Say("생활용품","Household");
        private string BagTells(TownItem item)
        {
            if(item.Umbrella)return !OnFoot?Say("차에서 내려 걸을 때 쓸 수 있습니다.","For when you are out of the car."):umbrellaUsed==item?Say("쓰고 있습니다. 지붕 아래나 두 손을 쓸 때는 잠시 접어 둡니다.","In use. It is folded under a roof and while both hands are busy."):Say("비를 막아 줍니다. 접을 때까지 들고 다닙니다.","Keeps the rain off. You carry it until you fold it.");
            if(item.Shape==TownItem.Look.Medicine)return Say("다쳤을 때 먹으면 몸이 나아집니다.","Helps when you are hurt.");
            if(item.Eaten)return Say("먹으면 기운이 조금 돌아옵니다. ","Gives back a little strength. ")+item.Bites+(item.Drunk?Say("모금","sips"):Say("입","bites"));
            if(item.Korean=="반창고")return Heals(item)?Say("가벼운 상처에 붙일 수 있습니다.","For the light wound you have."):Say("가볍게 다쳤을 때 붙입니다.","For light wounds.");
            return Say("차 트렁크에 넣어 둘 수 있습니다.","Can be laid into the boot of the car.");
        }
        private void UseItem(TownItem item)
        {
            if(item.Umbrella)
            {
                if(!OnFoot){Toast(UiIcon.Mark,Say("차에서 내린 뒤 펼칠 수 있습니다","Open it once you are out of the car"));return;}
                umbrellaUsed=umbrellaUsed==item?null:item;FootNoise(FootSound.Kind.Soft,.30f);ClosePanel();
                if(umbrellaUsed!=null&&!UmbrellaOut)Toast(UiIcon.Mark,UnderRoof?Say("밖으로 나가면 우산을 펼칩니다","It opens once you are outside"):Say("손이 비면 우산을 펼칩니다","It opens once your hands are free"));return;
            }
            if(!item.Eaten){if(Dress(item))return;Toast(UiIcon.Mark,item.Name(PlayerKorean)+Say(" · 지금은 쓸 곳이 없습니다"," · no use for it now"));return;}
            if(snack!=null||trayAt==TrayAt.Hands){Toast(UiIcon.Mark,Say("손에 든 것부터 드세요","Finish what is in your hands first"));return;}
            bag.Remove(item);DropDrink();snack=new TownOrder();snack.Add(item);snack.Place(new TownWallet(),0);snack.Step(1e9);snack.Serve();biteTime=-1;Hold(null,false);ClosePanel();
        }
        // Outside the towns there are no shops to keep going, only what one carries. True while it is open.
        private bool BagAlone(bool pressed)
        {
            if(OnFoot&&foot.State!=FootPlayer.Doing.Upright){if(BagOpen)ClosePanel();return false;}
            StepBites(Mathf.Min(Time.deltaTime,.1f));if(InShop){Choose(pressed);return true;}
            if(mending||menuCheck||!Input.GetKeyDown(KeyCode.B)||!OnFoot&&SpatialSpeed>=25)return false;OpenBag();return true;
        }

        // ---- Keys, pad and mouse ----

        private void StepBag(bool pressed)
        {
            footWish=default;footRun=false;if(bagFrame==Time.frameCount)return;int count=bagItems.Count;
            bool pad=gamepadEnabled&&gamepadArmed&&!padProfile.ExplicitDevices&&PadFocus;float side=pad?PadAxis(0,0)+DPad(5):0,rise=pad?PadAxis(0,1)-DPad(6):0;
            int across=(KeyPressed(DriveKey.Right)||Input.GetKeyDown(KeyCode.RightArrow)||side>.6f&&bagSide<=.6f?1:0)-(KeyPressed(DriveKey.Left)||Input.GetKeyDown(KeyCode.LeftArrow)||side<-.6f&&bagSide>=-.6f?1:0);
            int down=(KeyPressed(DriveKey.Reverse)||Input.GetKeyDown(KeyCode.DownArrow)||rise>.6f&&bagRise<=.6f?1:0)-(KeyPressed(DriveKey.Forward)||Input.GetKeyDown(KeyCode.UpArrow)||rise<-.6f&&bagRise>=-.6f?1:0);bagSide=side;bagRise=rise;
            int old=choice;if(across!=0||down!=0)choice=BagGrid.Move(choice,count,across,down);
            if(!menuCheck)
            {
                if(Input.GetKeyDown(KeyCode.B)||pad&&PadButtonDown(0,1)){ClosePanel();return;}
                pressed|=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||pad&&PadButtonDown(0,0);
                // The mouse looks by pointing and uses with a click on what it points at, or on the button.
                float w=UiWidth,h=UiHeight;var frame=BagFrame(w,h);var at=new Vector2(Input.mousePosition.x/menuScale,h-Input.mousePosition.y/menuScale);bool moved=(Input.mousePosition-bagMouse).sqrMagnitude>4,click=Input.GetMouseButtonDown(0);bagMouse=Input.mousePosition;
                if(moved||click)for(int i=bagTop*BagGrid.Columns;i<count&&i<(bagTop+BagRows)*BagGrid.Columns;i++)if(BagCell(frame,i).Contains(at)){choice=i;if(click)pressed=true;}
                if(click&&BagButton(frame).Contains(at))pressed=true;else if(click&&!frame.Contains(at)){ClosePanel();return;}
                float wheel=Input.mouseScrollDelta.y;if(wheel!=0)choice=BagGrid.Move(choice,count,0,wheel>0?-1:1);
            }
            if(choice!=old)FootNoise(FootSound.Kind.Click,.10f);if(choice<count)bagTop=BagGrid.Top(bagTop,choice,BagRows);
            if(!pressed)return;if(choice>=count)EndAsk();else onChoice(choice);
        }

        // ---- The display ----

        private const int BagRows=3;
        private const float BagHead=74,BagFoot=48,BagEdge=24,BagWide=268,BagGap=8;
        private static Rect BagFrame(float w,float h){float width=Mathf.Min(920,w-48),high=Mathf.Min(532,h-48);return new Rect((w-width)*.5f,(h-high)*.5f,width,high);}
        private Rect BagCell(Rect f,int i)
        {
            float wide=(f.width-BagEdge*3-BagWide-BagGap*(BagGrid.Columns-1))/BagGrid.Columns,tall=(f.height-BagHead-BagFoot-BagGap*(BagRows-1))/BagRows;
            return new Rect(f.x+BagEdge+i%BagGrid.Columns*(wide+BagGap),f.y+BagHead+(i/BagGrid.Columns-bagTop)*(tall+BagGap),wide,tall);
        }
        private static Rect BagButton(Rect f)=>new Rect(f.xMax-BagEdge-BagWide+16,f.yMax-BagFoot-16-44,BagWide-32,44);
        private void DrawBag(float w,float h)
        {
            float a=motion.To("bag",0,1,14,0),keep=uiAlpha;HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(UiInk.r,UiInk.g,UiInk.b,.55f*a*uiAlpha));uiAlpha*=a;
            var f=BagFrame(w,h);f.y+=(1-a)*10;UiBox(f.x,f.y,f.width,f.height,new Color(.052f,.056f,.063f,.97f),14);
            UiLabel(Scaled(f.x+BagEdge,f.y+14,300,44),choiceTitle,menuHeading,UiText);
            // What one has besides: money, and how one is.
            float x=f.xMax-BagEdge;void Fact(string name,string value,Color color)
            {float wide=Mathf.Max(menuCard.CalcSize(new GUIContent(value)).x,stateLeft.CalcSize(new GUIContent(name)).x)/menuScale;x-=wide;UiLabel(Scaled(x,f.y+12,wide,20),name,stateLeft,UiMuted);UiLabel(Scaled(x,f.y+31,wide,28),value,menuCard,color);x-=28;}
            Fact(Say("현금","Cash"),Won(wallet.Cash),UiText);Fact(Say("계좌","Account"),Won(wallet.Account),UiText);if(OnFoot)Fact(Say("몸 상태","Condition"),WoundName(),wounds.Now==Wounds.Grade.None?UiGood:wounds.Now==Wounds.Grade.Light?UiCaution:UiSerious);
            int count=bagItems.Count,rows=Math.Max(BagRows,(count+BagGrid.Columns-1)/BagGrid.Columns);
            for(int i=bagTop*BagGrid.Columns;i<(bagTop+BagRows)*BagGrid.Columns;i++)
            {
                var c=BagCell(f,i);if(i>=count){UiBox(c.x,c.y,c.width,c.height,new Color(1,1,1,.022f),9);continue;}
                var (item,many)=bagItems[i];bool here=i==choice;float lit=motion.To("bagCell",i,here?1:0,18,0);UiBox(c.x,c.y,c.width,c.height,new Color(1,1,1,Mathf.Lerp(.055f,.13f,lit)),9);
                float size=Mathf.Min(c.width-16,c.height-34)*Mathf.Lerp(1,1.06f,lit);DrawItem(item,c.x+(c.width-size)*.5f,c.y+6+(c.height-34-size)*.5f,size);
                UiLabel(Scaled(c.x+6,c.yMax-26,c.width-12,22),Fit(item.Name(PlayerKorean),stateStyle,c.width-12),stateStyle,here?UiText:UiMuted);
                if(many>1){string text="×"+many;float wide=stateStyle.CalcSize(new GUIContent(text)).x/menuScale+12;UiBox(c.xMax-wide-6,c.y+6,wide,20,new Color(UiInk.r,UiInk.g,UiInk.b,.85f),10);UiLabel(Scaled(c.xMax-wide-6,c.y+6,wide,19),text,stateStyle,UiText);}
                if(umbrellaUsed==item){string text=Say("사용 중","In use");float wide=stateStyle.CalcSize(new GUIContent(text)).x/menuScale+14;UiBox(c.x+6,c.y+6,wide,20,UiMark,10);UiLabel(Scaled(c.x+6,c.y+6,wide,19),text,stateStyle,UiInk);}
                if(here)UiOutline(c.x,c.y,c.width,c.height,UiMark,9,2);
            }
            // How far down one is, once there is more than fits.
            if(rows>BagRows){var first=BagCell(f,bagTop*BagGrid.Columns);float bar=f.height-BagHead-BagFoot,sx=f.x+BagEdge+(first.width+BagGap)*BagGrid.Columns;UiBox(sx,f.y+BagHead,3,bar,new Color(1,1,1,.08f),1.5f);UiBox(sx,f.y+BagHead+bar*bagTop/rows,3,bar*BagRows/rows,UiMuted,1.5f);}
            float dx=f.xMax-BagEdge-BagWide;UiBox(dx,f.y+BagHead,BagWide,f.height-BagHead-BagFoot,new Color(1,1,1,.04f),11);
            if(choice<count)
            {
                var (item,many)=bagItems[choice];float y=f.y+BagHead+12;DrawItem(item,dx+BagWide*.5f-76,y,152);y+=160;
                UiLabel(Scaled(dx+18,y,BagWide-36,30),Fit(item.Name(PlayerKorean),menuCard,BagWide-36),menuCard,UiText);y+=32;UiLabel(Scaled(dx+18,y,BagWide-36,20),BagKind(item)+(many>1?"  ·  "+many+Say("개"," of them"):""),stateLeft,UiMark);y+=26;
                UiLabel(Scaled(dx+18,y,BagWide-36,64),BagTells(item),menuSmall,UiMuted);
                var b=BagButton(f);string act=BagAct(item);bool can=act!="";UiBox(b.x,b.y,b.width,b.height,can?UiMark:new Color(1,1,1,.06f),8);UiLabel(Scaled(b.x,b.y,b.width,b.height-1),can?act:Say("지금은 쓸 곳이 없습니다","No use for it now"),menuValue,can?UiInk:UiMuted);
            }
            string Key(DriveKey k)=>MenuText.KeyLabel(gameSettings.Key(k),PlayerKorean);
            float kx=UiKey(f.x+BagEdge,f.yMax-36,menuPadUsed?PlayerText("FootStick"):Key(DriveKey.Forward)+Key(DriveKey.Left)+Key(DriveKey.Reverse)+Key(DriveKey.Right),Say("고르기","Choose"));
            kx=UiKey(kx,f.yMax-36,FuelKeyName,Say("사용","Use"));if(!menuPadUsed){kx=UiKey(kx,f.yMax-36,Say("마우스","Mouse"),Say("클릭해서 사용","Click to use"));UiKey(kx,f.yMax-36,"B",Say("닫기","Close"));}else UiKey(kx,f.yMax-36,MenuText.PadButton(1,PlayerKorean),Say("닫기","Close"));
            uiAlpha=keep;DrawToast(w*.5f,f.yMax-8);
        }

        // ---- Pictures of the things ----

        private readonly Dictionary<TownItem.Look,Texture2D> itemPictures=new Dictionary<TownItem.Look,Texture2D>();
        private Color[] itemInks,itemDishes;
        private int itemFrame=-1;
        private const int DishSize=256;
        private void DrawItem(TownItem item,float x,float y,float size)
        {
            if(!itemPictures.TryGetValue(item.Shape,out var picture)||picture==null)
            {
                // One in a frame, so that opening the bag does not stop the game.
                if(itemFrame==Time.frameCount)return;itemFrame=Time.frameCount;itemPictures[item.Shape]=picture=ItemTexture(item.Shape);
            }
            var old=GUI.color;GUI.color=new Color(1,1,1,uiAlpha);GUI.DrawTexture(Scaled(x,y,size,size),picture);GUI.color=old;
        }
        private Texture2D ItemTexture(TownItem.Look look)
        {
            if(itemInks==null)
            {
                // The flat colours, and the pictures of what is in the bowls, out of the sheet the rooms use.
                Color[] Part(float u,float v,int size)
                {
                    var sheet=Resources.Load<Texture2D>("Surfaces/Goods");var all=new Color[size*size];if(sheet==null){for(int i=0;i<all.Length;i++)all[i]=Color.gray;return all;}
                    var target=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var was=RenderTexture.active;
                    // While the display is drawn colours are written as they are, which would darken these.
                    bool wrote=GL.sRGBWrite;GL.sRGBWrite=true;Graphics.Blit(sheet,target,new Vector2(1/8f,1/8f),new Vector2(u,v));GL.sRGBWrite=wrote;RenderTexture.active=target;
                    var t=new Texture2D(size,size,TextureFormat.RGBA32,false);t.ReadPixels(new Rect(0,0,size,size),0,0);t.Apply();all=t.GetPixels();RenderTexture.active=was;RenderTexture.ReleaseTemporary(target);Destroy(t);return all;
                }
                itemInks=Part(7/8f,0,64);itemDishes=Part(6/8f,1/8f,DishSize);
            }
            void Paint(float u,float v,out float r,out float g,out float b)
            {
                bool ink=v<1/8f;int n=ink?64:DishSize;float fu=(u-(ink?7:6)/8f)*8,fv=(v-(ink?0:1/8f))*8;int px=Mathf.Clamp((int)(fu*n),0,n-1),py=Mathf.Clamp((int)(fv*n),0,n-1);var c=(ink?itemInks:itemDishes)[py*n+px];r=c.r;g=c.g;b=c.b;
            }
            var mesh=FoodMesh(look);var uv=new List<Vector3>();mesh.GetUVs(0,uv);const int size=160;var data=ItemPicture.Draw(mesh.vertices,mesh.normals,uv,mesh.triangles,size,Paint);
            var picture=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Picture of "+look,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,hideFlags=HideFlags.HideAndDontSave};picture.SetPixelData(data,0);picture.Apply(true,true);return picture;
        }
        private void ReleaseBag(){foreach(var p in itemPictures.Values)if(p!=null)Destroy(p);itemPictures.Clear();itemInks=itemDishes=null;}

        // ---- For checks and pictures ----

        // Part of the menu check, on foot: a jump, the own eyes, the bag and the umbrella out of it.
        private System.Collections.IEnumerator FootMoreCheck(string folder)
        {
            System.Collections.IEnumerator Wait(float seconds){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(completed<end&&Time.unscaledTime<late)yield return null;}
            footScript=(default,false);yield return Wait(.8f);int before=foot.Landings;MenuCheckRequire(foot.Jump(),"Jumps");float top=0;bool shot=false;
            for(float late=Time.unscaledTime+6;Time.unscaledTime<late&&foot.Landings==before;){top=Mathf.Max(top,(float)foot.Lift);if(!shot&&foot.Lift>.40){shot=true;yield return MenuCheckPicture(folder,"09-foot-jump");}yield return null;}
            MenuCheckRequire(foot.Landings==before+1&&top>.38f&&top<.6f,"Up and down again: "+top.ToString("F2")+" m");yield return Wait(.7f);
            // Through all distances to the own eyes, there forwards and sideways, and back.
            for(int i=0;i<4&&!footCamera.First;i++)CycleDrivingCamera();MenuCheckRequire(footCamera.First,"The view key leads to the own eyes");yield return Wait(.8f);var eye=drivingCamera.transform.position-transform.TransformPoint(FootPlace(DrivingCenter));
            MenuCheckRequire(eye.y>1.35f&&eye.y<1.9f&&new Vector2(eye.x,eye.z).magnitude<.5f,"The eyes are in the head: "+eye);yield return MenuCheckPicture(folder,"09-foot-eyes");footCamera.Turn(0,62);yield return Wait(.4f);yield return MenuCheckPicture(folder,"09-foot-eyes-down");footCamera.Turn(0,-62);
            // Away from the car.
            var look=footCamera.Right*-1;var from=foot.Position;footScript=(new TrafficVector(look.x,look.z),false);yield return Wait(1.1f);var gone=foot.Position-from;
            MenuCheckRequire(gone.Length>.7&&gone.X*look.x+gone.Z*look.z>gone.Length*.9&&Math.Abs(Math.IEEERemainder(foot.Heading-ViewHeading,2*Math.PI))<.2,"Sideways with the eyes ahead: "+gone.Length.ToString("F2")+" m");footScript=(default,false);yield return Wait(.6f);
            // The umbrella stays folded until it is taken out of the bag.
            MenuCheckRequire(umbrellaUsed==null&&!footView.UmbrellaShown,"No umbrella by itself");var kept=new List<TownItem>(bag);
            foreach(var i in new[]{TownMenus.Burger[0],TownMenus.Burger[5],TownMenus.Burger[5],TownMenus.Fridge[1],TownMenus.Korean[0],TownMenus.Coffee[3],TownMenus.Shelf(23,ShopRooms.Fit.Books)[0],TownMenus.Shelf(28,ShopRooms.Fit.Books)[0],TownMenus.Shelf(0,ShopRooms.Fit.Flowers)[0],TownMenus.Shelf(21,ShopRooms.Fit.Books)[1],FoundUmbrella})bag.Add(i);
            OpenBag();yield return Wait(.7f);MenuCheckRequire(BagOpen&&bagItems[0].Item==OwnUmbrella&&choices.Count==bagItems.Count+1&&bagItems.Count==11,"The bag shows what is in it: "+bagItems.Count);yield return MenuCheckPicture(folder,"09-bag");
            choice=2;yield return Wait(.3f);yield return MenuCheckPicture(folder,"09-bag-food");choice=0;placeScript=true;yield return Wait(1);MenuCheckRequire(!InShop&&umbrellaUsed==OwnUmbrella&&(UnderRoof||footView.UmbrellaShown),"Opens the umbrella");yield return MenuCheckPicture(folder,"09-umbrella-eyes");
            CycleDrivingCamera();MenuCheckRequire(!footCamera.First,"Out of the head again");yield return Wait(.8f);yield return MenuCheckPicture(folder,"09-umbrella");
            OpenBag();yield return Wait(.4f);yield return MenuCheckPicture(folder,"09-bag-used");choice=0;placeScript=true;yield return Wait(.6f);MenuCheckRequire(umbrellaUsed==null&&!footView.UmbrellaShown,"Folds it again");bag.Clear();bag.AddRange(kept);footScript=null;
        }
    }
}
#endif
