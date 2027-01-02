#if UNITY_5_3_OR_NEWER
using System;
using System.IO;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Thin Unity HUD & input adapter for DrivingJobController.
    public sealed partial class RefinedSkinPreview
    {
        private readonly DrivingJobController jobs=new DrivingJobController();

        private bool JobActive=>jobs.Active;
        private string CareerPath=>menuCheck?null:Path.Combine(Application.persistentDataPath,"career.txt");

        private void SaveCareer()=>jobs.Save(CareerPath,wallet);
        private string VenueLabel(SpatialCityVenues.Site s)=>SpatialCityNames.Of(s,PlayerKorean);

        private string JobKindLabel(DrivingJobKind kind)
        {
            bool kr=PlayerKorean;
            switch(kind)
            {
                case DrivingJobKind.Express:return kr?"긴급 특송":"Express";
                case DrivingJobKind.Taxi:return kr?"택시 운행":"Taxi";
                default:return kr?"배달 의뢰":"Delivery";
            }
        }

        private Color JobKindColor(DrivingJobKind kind)
        {
            switch(kind)
            {
                case DrivingJobKind.Express:return new Color(.25f,.82f,1f);
                case DrivingJobKind.Taxi:return new Color(1f,.80f,.20f);
                default:return UiMark;
            }
        }

        private void ToggleCityJob()
        {
            if(!CityMap||spatialSession==null){Toast(UiIcon.Mark,PlayerKorean?"서율 도심 맵에서 의뢰를 받을 수 있습니다":"Jobs are available in Downtown Seoyul");return;}
            if(jobs.Active)
            {
                jobs.Cancel();
                SaveCareer();
                guide?.Stop();
                Toast(UiIcon.Warning,PlayerKorean?"진행 중인 의뢰를 취소했습니다":"Job cancelled");
                return;
            }
            var offer=jobs.NextQuickOffer(MapPlace);
            if(offer!=null)StartCityJobOffer(offer);
        }

        private void StartCityJobOffer(DrivingJobOffer offer)
        {
            if(offer==null||!CityMap||spatialSession==null)return;
            var me=MapPlace;
            if(!jobs.StartOffer(offer,me,DrivingForwardSpeed))return;
            if(guide!=null)guide.Start(offer.PickupAt,me,MapHeading,OnFoot);
            FootNoise(FootSound.Kind.Bell,.35f);
            Toast(UiIcon.Mark,JobKindLabel(offer.Kind)+": "+VenueLabel(offer.Pickup)+" → "+VenueLabel(offer.Dropoff)+" ("+Won(jobs.BasePay)+")");
        }

        private void UpdateJobs()
        {
            jobs.EnsureLoaded(CareerPath,wallet);
            if(menuCheck||!running||menu==null||menu.Open||InShop||ShopUiOpen)return;
            if(CityMap&&!DevelopmentKeys&&Input.GetKeyDown(KeyCode.V))ToggleCityJob();
            if(!CityMap||spatialSession==null){if(jobs.Active)jobs.ClearWithoutPenalty();return;}

            float dt=Mathf.Min(Time.deltaTime,.1f);
            var res=jobs.Step(dt,MapPlace,DrivingForwardSpeed,OnFoot,wallet);

            if(res.CleanKmReward>0)
            {
                bankLedger.TagNext(Say("안전 주행 보너스","Clean driving bonus"));
                SaveCareer();
                Toast(UiIcon.Mark,(PlayerKorean?"무사고 1km 안전 주행 보너스  +":"Clean 1 km driving bonus  +")+Won(res.CleanKmReward));
            }
            if(res.HardHitLostBonus)
            {
                Toast(UiIcon.Warning,jobs.Kind==DrivingJobKind.Taxi
                    ?(PlayerKorean?"강한 충격! VIP 승차감 보너스가 사라졌습니다":"Hard impact! VIP comfort bonus lost")
                    :(PlayerKorean?"강한 충격! 무사고 보너스가 사라졌습니다":"Hard impact! Safe-driving bonus lost"));
            }
            if(res.TimedOut)
            {
                SaveCareer();
                guide?.Stop();
                Toast(UiIcon.Warning,PlayerKorean?"시간 초과로 의뢰가 실패했습니다":"Job failed: out of time");
                return;
            }
            if(res.PickedUp)
            {
                if(guide!=null)guide.Start(jobs.DropoffAt,MapPlace,MapHeading,OnFoot);
                FootNoise(FootSound.Kind.Bell,.45f);
                string msg=jobs.Kind==DrivingJobKind.Taxi
                    ?(PlayerKorean?"승객 탑승! 목적지: ":"Passenger aboard! Drop off: ")+VenueLabel(jobs.Dropoff)
                    :(jobs.Kind==DrivingJobKind.Express
                        ?(PlayerKorean?"특송 화물 적재! 목적지: ":"Express cargo loaded! Deliver to: ")+VenueLabel(jobs.Dropoff)
                        :(PlayerKorean?"픽업 완료! 목적지: ":"Picked up! Deliver to: ")+VenueLabel(jobs.Dropoff));
                Toast(UiIcon.Mark,msg);
            }
            if(res.Completed)
            {
                var p=res.Payout;
                var kind=res.CompletedKind;
                string bonuses="";
                if(p.SafeBonus>0)bonuses+=PlayerKorean?(kind==DrivingJobKind.Taxi?" · VIP+35%":" · 무사고+30%"):(kind==DrivingJobKind.Taxi?" · VIP+35%":" · Safe+30%");
                if(p.FastBonus>0)bonuses+=PlayerKorean?(kind==DrivingJobKind.Express?" · 초고속+30%":" · 신속+20%"):(kind==DrivingJobKind.Express?" · Rush+30%":" · Fast+20%");
                if(p.StreakBonus>0)bonuses+=PlayerKorean?$" · {jobs.Career.Streak}연속":$" · x{jobs.Career.Streak}";
                if(p.RankBonus>0)bonuses+=PlayerKorean?$" · 랭크+{Math.Round(jobs.Career.RankBonusRate*100)}%":$" · Rank+{Math.Round(jobs.Career.RankBonusRate*100)}%";

                bankLedger.TagNext(JobKindLabel(kind));
                SaveCareer();
                guide?.Stop();
                FootNoise(FootSound.Kind.Bell,.55f);
                Toast(UiIcon.Mark,(PlayerKorean?"의뢰 완료! +":"Job complete! +")+Won(p.Total)+bonuses);
                if(res.RankedUp)
                    Toast(UiIcon.Mark,(PlayerKorean?"드라이버 승급! Lv.":"Rank up! Lv.")+(jobs.Career.RankIndex+1)+" "+jobs.Career.RankTitle(PlayerKorean));
            }
        }

        private void DrawJobMark(float w,float h)
        {
            if(!jobs.Active||!CityActive||drivingCamera==null)return;
            var targetAt=jobs.CurrentTargetAt;
            var world=new Vector3((float)targetAt.X,DrivingCenter.y+2.2f,(float)targetAt.Z);
            float away=(float)(targetAt-MapPlace).Length;
            if(away<6f)return;

            var p=drivingCamera.WorldToScreenPoint(transform.TransformPoint(world));
            float x=p.x/menuScale,y=h-p.y/menuScale;
            if(p.z<0){x=w-x;y=90;if(Mathf.Abs(x-w*.5f)<w*.42f)x=x<w*.5f?0:w;}
            x=Mathf.Clamp(x,76,w-76);y=Mathf.Clamp(y,76,h-240);

            bool kr=PlayerKorean;
            string tag=jobs.Stage==DrivingJobStage.Pickup?(kr?"픽업":"PICKUP"):(kr?"도착":"DROP-OFF");
            string dist=gameSettings.Mph?Mathf.RoundToInt(away*1.0936f)+" yd":Mathf.RoundToInt(away)+" m";
            string text=tag+" · "+dist;
            Color accent=JobKindColor(jobs.Kind);
            float wide=UiCalcWidth(menuLabel,text)/menuScale+34;
            UiBox(x-wide*.5f,y-14,wide,28,UiPanel,14);
            UiBox(x-wide*.5f+10,y-5,10,10,accent,5);
            UiLabel(Scaled(x-wide*.5f+26,y-14,wide-30,27),text,menuLabel,UiText);
        }

        private void DrawJobHud(float w,float h)
        {
            if(!showDrivingHud||menuCheck||InShop||WheelOpen||!CityMap)return;
            bool kr=PlayerKorean;
            var alignState=stateStyle.alignment;var alignLabel=menuLabel.alignment;

            if(!jobs.Active)
            {
                if(!OnFoot)
                {
                    const float cw=276f,ch=46f;
                    float x=24f,y=24f;
                    UiBox(x,y,cw,ch,UiPanel);
                    UiBox(x,y,3,ch,UiMark,0);
                    stateStyle.alignment=TextAnchor.MiddleLeft;
                    UiLabel(Scaled(x+12,y+5,cw-24,18),$"Lv.{jobs.Career.RankIndex+1} {jobs.Career.RankTitle(kr)}",stateStyle,UiMark);
                    stateStyle.alignment=TextAnchor.MiddleRight;
                    UiLabel(Scaled(x+12,y+5,cw-24,18),Won(wallet.Account),stateStyle,UiText);
                    stateStyle.alignment=TextAnchor.MiddleLeft;
                    UiLabel(Scaled(x+12,y+24,cw-24,18),kr?"[V] 배달·택시·특송 의뢰  ·  [Q] 내 차 앱":"[V] Start driving job  ·  [Q] Car app",stateStyle,UiMuted);
                }
                stateStyle.alignment=alignState;menuLabel.alignment=alignLabel;
                return;
            }

            DrawJobMark(w,h);

            var targetSite=jobs.CurrentTargetSite;
            var targetAt=jobs.CurrentTargetAt;
            double away=(targetAt-MapPlace).Length;

            string stageText=jobs.Stage==DrivingJobStage.Pickup?(kr?"픽업 이동":"Pickup"):(kr?"목적지 이동":"Drop-off");
            string badge=JobKindLabel(jobs.Kind)+" · "+stageText;
            string dest=VenueLabel(targetSite)+"  ("+Far(away)+")";
            int secs=Mathf.CeilToInt(Mathf.Max(0,jobs.TimeLeft));
            string clock=(secs/60)+":"+(secs%60).ToString("00");
            string sub=away<45
                ?(kr?"목적지 근처 · 속도를 줄여 정차하세요":"Near target · slow down to stop")
                :((kr?"보수 ":"Pay ")+Won(jobs.BasePay)+(jobs.Clean?(jobs.Kind==DrivingJobKind.Taxi?(kr?"  ·  VIP +35%":"  ·  VIP +35%"):(kr?"  ·  무사고 +30%":"  ·  Safe +30%")):""));

            const float aw=304f,ah=92f;
            float ax=24f,ay=24f;
            UiBox(ax,ay,aw,ah,UiPanel);
            Color accent=jobs.TimeLeft<8f?UiSerious:jobs.TimeLeft<18f?UiCaution:JobKindColor(jobs.Kind);
            UiBox(ax,ay,3,ah,accent,0);

            stateStyle.alignment=TextAnchor.MiddleLeft;
            UiLabel(Scaled(ax+12,ay+7,aw-82,20),badge,stateStyle,accent);
            stateStyle.alignment=TextAnchor.MiddleRight;
            UiLabel(Scaled(ax+aw-74,ay+7,62,20),clock,stateStyle,accent);
            menuLabel.alignment=TextAnchor.MiddleLeft;
            UiLabel(Scaled(ax+12,ay+29,aw-24,24),dest,menuLabel,UiText);
            stateStyle.alignment=TextAnchor.MiddleLeft;
            UiLabel(Scaled(ax+12,ay+55,aw-24,20),sub,stateStyle,away<45?UiMark:(jobs.Clean?UiText:UiMuted));

            float ratio=jobs.TimeTotal>1e-3f?Mathf.Clamp01(jobs.TimeLeft/jobs.TimeTotal):0f;
            UiBox(ax+12,ay+80,aw-24,4,UiLine,2);
            if(ratio>.01f)UiBox(ax+12,ay+80,(aw-24)*ratio,4,accent,2);

            stateStyle.alignment=alignState;menuLabel.alignment=alignLabel;
        }
    }
}
#endif
