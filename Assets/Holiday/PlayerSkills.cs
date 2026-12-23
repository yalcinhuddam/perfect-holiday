using UnityEngine;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    [System.Serializable] sealed class SkillStep { public string stat; public int price,gain; }

    // Index 0 is the starting character. Bronze is free, then AndroidHotel.steps
    // continues the same track. Only the index is saved, never the derived perks.
    struct Skills {
        public int capacity,income,speed,tips,magnet,cleanSpeed,cleanRadius;
        public int TipsPercent=>tips switch {0=>0,1=>23,2=>50,_=>100};
        public int CleanPercent=>cleanSpeed switch {0=>0,1=>10,2=>25,_=>50};
        public int MagnetPercent=>magnet switch {1=>78,3=>250,_=>magnet*75};
        public float CleanReach=>1+cleanRadius*1.5f;
        public Skills With(SkillStep step){
            var next=this;
            switch(step.stat){
                case "ItemsInHands": next.capacity++;break;
                case "Income": next.income+=step.gain;break;
                case "Speed": next.speed+=step.gain;break;
                case "TipsIncome": next.tips++;break;
                case "Magnet": next.magnet++;break;
                case "CleaningSpeed": next.cleanSpeed++;break;
                case "CleaningRadius": next.cleanRadius++;break;
            }
            return next;
        }
    }
    Skills[] track;
    Skills CurrentSkills=>track[s.skill];
    int CarryLimit=>CurrentSkills.capacity;
    bool SkillsOpen=>s.stars>=e.goals[1]&&s.pendingLevel==0;
    bool CanImprove=>SkillsOpen&&s.skill+1<track.Length&&s.tokens>=SkillPrice(s.skill+1);
    int SkillPrice(int index)=>index==1?0:e.steps[index-2].price;
    bool NearMoney(Vector2 p,Vector2 spot,float radius)=>Near(p,spot,radius*(1+CurrentSkills.MagnetPercent*.01f));

    void InitSkills(){
        track=new Skills[e.steps.Length+2];
        track[0].capacity=3;
        track[1].capacity=4;
        for(int i=2;i<track.Length;i++)track[i]=track[i-1].With(e.steps[i-2]);
        s.skill=Mathf.Clamp(s.skill,0,track.Length-1);
        s.rolls=Mathf.Clamp(s.rolls,0,CarryLimit);
    }
    bool LearnSkills(){
        if(!SkillsOpen||s.skill!=0||s.sawSkills||Modal||Guided||VipInFocus||pause)return false;
        OpenHud(HudPage.Learn);
        return true;
    }
    bool Improve(){
        if(hudPage!=HudPage.Skills||!CanImprove)return false;
        s.tokens-=SkillPrice(s.skill+1);
        s.skill++;
        if(s.skill==1)OpenHud(HudPage.Bronze);
        Ping(cast.unlock);
        Flush();
        return true;
    }

    string SkillText(int index){
        var stats=track[index];
        if(index==1)return "Bronz • Taşıma kapasitesi 4";
        return e.steps[index-2].stat switch {
            "ItemsInHands"=>"Taşıma kapasitesi "+stats.capacity,
            "Income"=>"Gişe geliri +%"+stats.income,
            "Speed"=>"Yürüme hızı +%"+stats.speed,
            "Magnet"=>"Para toplama alanı +%"+stats.MagnetPercent,
            "TipsIncome"=>"Bahşiş +%"+stats.TipsPercent,
            "CleaningSpeed"=>"Temizlik hızı +%"+stats.CleanPercent,
            "CleaningRadius"=>"Temizlik menzili ×"+stats.CleanReach.ToString("0.#").Replace('.',','),
            _=>e.steps[index-2].stat
        };
    }
    void SkillCard(float x,float y){
        void Line(float dy,string value,int size)=>Caption(Box(x,y+dy,354,36),value,size,HudNavy);
        Icon(11,Box(x,y-204,94,94));
        if(hudPage==HudPage.Learn||hudPage==HudPage.Bronze){
            bool learn=hudPage==HudPage.Learn;
            Line(-127,learn?"Karakter geliştirme":"Bronz seviye",29);
            Icon(19,Box(x,y-54,88,88));
            Line(12,learn?"İlk geliştirme ücretsiz":"Artık 4 rulo taşıyabilirsin",23);
            Line(53,learn?"Taşıma kapasiteni 3’ten 4’e çıkar.":"Sonraki geliştirmeler için jeton topla.",18);
            if(HudButton(y+115,learn?"Geliştirmeleri gör":"Devam et"))
                OpenHud(learn?HudPage.Skills:HudPage.None);
            return;
        }
        Line(-142,"Karakter • Seviye "+(s.skill+1),26);
        Line(-111,"Taşıma "+CarryLimit+" rulo     •     "+Digits(s.tokens)+" jeton",20);
        int next=s.skill+1,slot=next;
        while(slot<track.Length&&track[slot].capacity==CarryLimit)slot++;
        Line(-84,slot==track.Length?"Taşıma kapasitesi en yüksek seviyede":
            (slot+1)+". seviyede "+track[slot].capacity+" rulo taşıyabilirsin",16);
        for(int i=next;i<track.Length&&i<next+3;i++){
            float cy=y-42+(i-next)*47;
            var row=Box(x,cy,356,42);
            HudGloss(row,i==next?DeepSea:HudShell,14);
            var ink=i==next?Milk:HudNavy;
            Caption(Box(x-150,cy,44,34),(i+1).ToString(),19,ink);
            Caption(Box(x-27,cy,196,34),SkillText(i),17,ink);
            Caption(Box(x+124,cy,92,34),i==1?"Ücretsiz":Digits(SkillPrice(i))+" jeton",16,i==next?Yellow:ink);
        }
        if(next==track.Length)Line(-14,"En yüksek seviyedesin",22);
        if(CanImprove){
            if(HudButton(y+115,next==1?"Ücretsiz geliştir":"Geliştir • "+Digits(SkillPrice(next))+" jeton"))Improve();
        }else if(next<track.Length)Line(115,Digits(SkillPrice(next)-s.tokens)+" jeton daha gerekiyor",20);
    }
}
}
