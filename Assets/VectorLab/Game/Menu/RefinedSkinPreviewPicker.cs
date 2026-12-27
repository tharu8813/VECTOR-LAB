#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The pages where a car or a map is chosen: all of them as small pictures at the left, the
    // one in focus large at the right with what there is to say about it. The first click looks, the second takes.
    // The pictures are made by the game itself: -vector-menu-check FOLDER -vector-menu-pictures, see tools/MenuPictures.
    public sealed partial class RefinedSkinPreview
    {
        private readonly Dictionary<string,Texture2D> menuPictures=new Dictionary<string,Texture2D>();
        private int menuPictureFrame=-1;
        private string pickShown="",pickBefore="";
        // Id is that of a row: Car.Sedan, Map.Seoul. One is unpacked per frame; until then there is none.
        private Texture2D MenuPicture(string id)
        {
            if(menuPictures.TryGetValue(id,out var picture))return picture;
            if(!Painting||menuPictureFrame==Time.frameCount)return null;menuPictureFrame=Time.frameCount;
            var file=Resources.Load<TextAsset>("MenuPictures/"+id);
            if(file!=null)
            {
                picture=new Texture2D(2,2,TextureFormat.RGB24,true){name=id,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,hideFlags=HideFlags.HideAndDontSave};
                if(!picture.LoadImage(file.bytes,true)){Destroy(picture);picture=null;}
                Resources.UnloadAsset(file);
            }
            return menuPictures[id]=picture;
        }
        // Fills the area; what does not fit is cut off evenly.
        private void DrawMenuPicture(string id,Rect area,float alpha)
        {
            alpha*=uiAlpha;if(alpha<=.004f)return;var picture=MenuPicture(id);var old=GUI.color;
            if(picture==null)HudFill(area,new Color(.10f,.105f,.115f,alpha));
            else
            {
                float have=picture.width/(float)picture.height,want=area.width/area.height;var cut=have>want?new Rect(.5f-want/have*.5f,0,want/have,1):new Rect(0,.5f-have/want*.5f,1,have/want);
                GUI.color=new Color(1,1,1,alpha);GUI.DrawTextureWithTexCoords(area,picture,cut);
            }
            GUI.color=old;
        }
        private void DrawPicker(float w,float h)
        {
            const float top=112,gap=10,label=25;var rows=menu.Rows;int columns=menu.Columns,lines=(rows.Count+columns-1)/columns;
            float wide=Mathf.Min(520,(w-2*MenuLeft-40)*.46f),cell=(wide-gap*(columns-1))/columns,tall=Mathf.Min(cell*9/16,(h-top-66)/lines-label-gap);
            bool cars=menu.Page==MenuPage.Cars;var current=Event.current;
            if(Painting){Dim(.90f);UiLabel(Scaled(MenuLeft,40,600,44),menu.Text(menu.Page.ToString()),menuHeading,new Color(UiText.r,UiText.g,UiText.b,Entered(0)));Line(MenuLeft,96,w-2*MenuLeft,Entered(0));}
            if(current.type==EventType.ScrollWheel&&current.delta.y!=0){menu.Move(current.delta.y>0?1:-1);current.Use();return;}
            float px=MenuLeft+wide+40,pw=w-MenuLeft-px,button=h-118,ph=Mathf.Min(pw*9/16,button-top-(cars?158:112));string on=rows[menu.Focus].Id;
            if(Painting)
            {
                // The one looked at before stays below until the new one is there.
                if(on!=pickShown){pickBefore=pickShown.StartsWith(cars?"Car.":"Map.",System.StringComparison.Ordinal)?pickShown:"";pickShown=on;motion.Set("pick",0,0);}
                bool ready=MenuPicture(on)!=null||menuPictures.ContainsKey(on);float a=Entered(2),seen=motion.To("pick",0,ready?1:0,11,0);var area=Scaled(px,top,pw,ph);
                if(pickBefore!=""&&seen<1)DrawMenuPicture(pickBefore,area,a);DrawMenuPicture(on,area,a*seen);
                UiLabel(Scaled(px,top+ph+12,pw-100,38),rows[menu.Focus].Label,menuHeading,new Color(UiText.r,UiText.g,UiText.b,a*seen));
                UiLabel(Scaled(px,top+ph+56,pw,button-top-ph-62),menu.Note,menuSmall,new Color(UiMuted.r,UiMuted.g,UiMuted.b,a*seen));
                if(rows[menu.Focus].Fraction>0)UiLabel(Scaled(px+pw-160,top+ph+12,160,38),rows[menu.Focus].Value,menuRight,new Color(UiMark.r,UiMark.g,UiMark.b,a*seen));
            }
            for(int i=0;i<rows.Count;i++)
            {
                float x=MenuLeft+i%columns*(cell+gap),y=top+i/columns*(tall+label+gap);var area=Scaled(x,y,cell,tall+label);bool focus=i==menu.Focus;
                if(Clicked(area)){if(focus)menu.Submit();else menu.Point(i);return;}
                if(!Painting)continue;
                bool over=!menuCheck&&!menuPadUsed&&area.Contains(menuMouse);float a=Entered(Mathf.Min(10,i+1)),lit=motion.To("cell",i,focus?1:over?.55f:0,16,0);
                DrawMenuPicture(rows[i].Id,Scaled(x,y,cell,tall),a*Mathf.Lerp(.62f,1,lit));
                if(focus)UiOutline(x-3,y-3,cell+6,tall+6,new Color(UiMark.r,UiMark.g,UiMark.b,a),3,2);
                bool used=rows[i].Fraction>0;if(used)UiBox(x,y+tall+9,7,7,new Color(UiMark.r,UiMark.g,UiMark.b,a),3.5f);
                UiLabel(Scaled(x+(used?13:0),y+tall+2,cell-(used?13:0),label-3),rows[i].Label,stateLeft,new Color(UiText.r,UiText.g,UiText.b,a*Mathf.Lerp(.70f,1,lit)));
            }
            if(Clicked(Scaled(px,button,pw,50))){menu.Submit();return;}
            if(Painting)
            {
                float a=Entered(4);UiBox(px,button,pw,50,new Color(UiMark.r,UiMark.g,UiMark.b,a),2);
                UiLabel(Scaled(px+20,button,pw-40,49),menu.Text(cars?"PickCar":"PickMap"),menuCard,new Color(UiInk.r,UiInk.g,UiInk.b,a));
            }
            DrawMenuKeys(h,true);
        }
        // Not needed on the road.
        private void ReleaseMenuPictures(){foreach(var p in menuPictures.Values)if(p!=null)Destroy(p);menuPictures.Clear();}
    }
}
#endif
