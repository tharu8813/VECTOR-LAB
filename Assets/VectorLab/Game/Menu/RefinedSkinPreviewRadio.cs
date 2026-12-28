#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The radio on the dashboard: its buttons, what it shows and the player's own list of stations.
    public sealed partial class RefinedSkinPreview
    {
        private readonly CarRadio radio=new CarRadio();
        private bool radioReady;
        private RadioStream.Condition radioBefore;
        private float RadioVolume=>(gameSettings!=null?gameSettings.RadioVolume:.6f)*voiceDuck;
        private bool RadioKorean=>menu==null||menu.Korean;
        private string RadioName=>radio.Station.Name(RadioKorean)+(radio.Station.Frequency!=""?"  "+radio.Station.Frequency:"");
        private void PrepareRadio()
        {
            if(radioReady)return;radioReady=true;if(gameSettings==null)return;
            try
            {
                // radio.txt beside the settings: one station per line, name | address.
                string path=System.IO.Path.Combine(Application.persistentDataPath,"radio.txt");
                if(System.IO.File.Exists(path)&&new System.IO.FileInfo(path).Length<100000)radio.Stations.AddRange(CarRadio.Parse(System.IO.File.ReadAllText(path)));
            }
            catch(Exception e){Debug.LogWarning("VECTOR LAB RADIO | "+e.Message);}
            radio.Pick(gameSettings.LastStation);
        }
        private void SwitchRadio()
        {
            PrepareRadio();radio.Press();
            Toast(radio.On?UiIcon.Sound:UiIcon.Silent,radio.On?RadioName+(controls.Supply==CarControls.Power.Off?"  ·  "+PlayerText("NoPower"):""):PlayerText("RadioVolume")+"  "+PlayerText("Radio.Off"));
        }
        private void TurnRadio(int way)
        {
            PrepareRadio();if(!radio.On){SwitchRadio();return;}
            radio.Turn(way);if(gameSettings!=null){gameSettings.LastStation=radio.Station.Address;MarkMenuDirty();}Toast(UiIcon.Sound,RadioName);
        }
        private void WorkRadio()
        {
            radio.Step(Time.unscaledDeltaTime,(controls.Supply!=CarControls.Power.Off&&!controls.Cranking&&spatialSession!=null)||phoneRadio);
            WorkTv();var now=radio.Now;if(now==radioBefore)return;radioBefore=now;
            if(now==RadioStream.Condition.Failed)Toast(UiIcon.Silent,RadioName+"  ·  "+PlayerText("Radio.Failed"));
            Debug.Log("VECTOR LAB RADIO | "+radio.Station.English+" "+now+(radio.Trouble!=null?" | "+radio.Trouble:""));
        }
        private void DrawRadio(float width)
        {
            UiPicture(UiIcon.Sound,20,12,22,UiMark);UiLabel(Scaled(50,10,width-200,26),radio.Station.Name(RadioKorean),menuLabel,UiMark);
            var now=radio.Now;UiLabel(Scaled(width-170,10,150,26),radio.Station.Frequency!=""&&now==RadioStream.Condition.Playing?radio.Station.Frequency+" MHz":PlayerText("Radio."+now),menuRight,now==RadioStream.Condition.Failed?UiCaution:UiText);
        }
    }
}
#endif
