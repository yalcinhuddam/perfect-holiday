using UnityEngine;
using System;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    const int VaultCap=5000;
    int CampaignCost=>9+3*s.campaign;
    int HourlyIncome {
        get{
            int units=0;
            for(int i=1;i<Count;i++)units+=Tier(i) switch {0=>0,1=>2,2=>4,_=>7};
            for(int z=0;z<Count/3;z++)if(s.rank[WC(z)]>0)units+=4;
            for(int n=0;n<s.campaign;n++)units+=20+5*n;
            return units*36;
        }
    }
    // Keep the high-water mark on clock rollback. Settle before any rate change.
    void AccrueIncome(bool returning=false){
        long now=RewardNow;
        if(s.activeAt>=now)return;
        long seconds=s.activeAt==0?0:Math.Min(7200,now-s.activeAt);
        s.activeAt=now;
        long earned=seconds*HourlyIncome;
        s.passive=Math.Min(VaultCap,s.passive+earned/3600d);
        if(s.passive>VaultCap-1e-7)s.passive=VaultCap;
        if(returning&&seconds>=1800){
            s.offlineCash+=(int)(earned/7200);
            s.offlineSeconds=(int)seconds;
        }
    }
    long checkpointAt;
    void ResumeIncome(){
        AccrueIncome(true);
        checkpointAt=RewardNow+30;
        Flush();
    }
    void IncomeTick(){
        if(s.activeAt<RewardNow)AccrueIncome();
        if(RewardNow>=checkpointAt){checkpointAt=RewardNow+30;Flush();}
        if(!OnTour&&s.offlineCash>0&&!pause&&!Modal&&!Guided)ShowPrompt(BeachPrompt.Offline);
    }
    void BuyCampaign(){
        AccrueIncome();
        if(s.campaign>=10||s.tokens<CampaignCost||reward!=RewardKind.None)return;
        s.tokens-=CampaignCost;s.campaign++;Ping(cast.unlock);Flush();
    }
    void RequestIncome(){
        AccrueIncome();
        if(s.passive>=VaultCap&&reward==RewardKind.None)
            RequestMovie(RewardKind.Income,"ad_rewarded_map_income_collect",()=>TakeIncome(false));
    }
    void TakeIncome(bool gems){
        AccrueIncome();
        if(s.passive<VaultCap||gems&&s.gems<30||reward!=RewardKind.None)return;
        if(gems)s.gems-=30;
        s.passive=0;s.cash+=VaultCap;Ping(cast.coin);Flush();
    }
    void IncomePage(float x,float y){
        void Row(int offset,string text,int size)=>Caption(Box(x,y+offset,368,33),text,size,HudNavy);
        Row(-84,Digits(HourlyIncome)+" $ / saat     •     "+Digits((int)s.passive)+" / 5.000 $",20);
        Pill(Box(x,y-56,318,16),HudNavy,8);
        float width=(float)(314*s.passive/VaultCap);
        if(width>1)Pill(new(x-157,y-62,width,12),Ocean,Mathf.Min(width/2,6));
        Row(-23,"Kampanya "+s.campaign+"/10     •     "+s.tokens+" jeton",19);
        if(s.campaign==10)Row(21,"Tüm kampanyalar etkin",19);
        else{
            string name=s.campaign==0?"Basılı ilan":s.campaign==1?"Sosyal medya":"Kampanya "+(s.campaign+1);
            if(HudButton(y+24,name+"   +"+Digits(36*(20+s.campaign*5))+" $/sa • "+CampaignCost+" jeton",s.tokens>=CampaignCost))BuyCampaign();
        }
        if(s.passive<VaultCap)Row(96,"Kasa 5.000 $ olunca tahsil edebilirsin",18);
        else{
            Row(75,"Kasa doldu    •    "+s.gems+" elmas",18);
            if(ButtonAt(x-82,y+115,"30 elmas",s.gems>=30?Aqua:Ink))TakeIncome(true);
            if(ButtonAt(x+82,y+115,"Video ile al",DeepSea))RequestIncome();
        }
        if(designError>0)Row(150,notice,15);
    }
}
}
