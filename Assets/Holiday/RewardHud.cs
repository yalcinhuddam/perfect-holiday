using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    enum PrizeTab { Fund, Calendar, Daily, Weekly, Feats, Event, Shop }
    static readonly string[] PrizeTabs={"Fon","Takvim","Günlük","Haftalık","Başarı","Etkinlik","Mağaza"};
    static readonly string[][] TaskTitles={
        new[]{"Oyuna gir","10 alanı kendin temizle","Araç kullan","Eylül’ü geliştir","WC gelirini 15 kez topla"},
        new[]{"45 dakika oyna","100 yıldız kazan","3 premium alan kur","3 VIP ağırla","5 havlu teslim et"},
        new[]{"Karakteri 5. seviyeye getir","300 saniye araç kullan","100 alanı kendin temizle","75 havlu teslim et","Restoranda 100 kişiye servis yap","3 gün giriş ödülü al"}
    };
    PrizeTab prizeTab;
    int fundStart,confirmPack,videoDay;
    float noteUntil;
    string prizeNote;
    void OpenRewards(PrizeTab page){
        RefreshBook();
        prizeTab=page;confirmPack=0;noteUntil=0;
        if(page==PrizeTab.Fund)fundStart=Clamp(BeachLevel-2,0,e.pass.Length-6);
        OpenHud(HudPage.Rewards);
    }
    string ItemName(PrizeItem item,bool calendar){
        int n=calendar?DailyValue(item):(int)item.amount;
        return item.id switch {
            "Token"=>n+" jeton","Soft"=>Digits(n)+" $","Gem"=>n+" elmas","Ticket"=>n+" bilet",
            "NoAds"=>n+" sn reklamsız","PlayerSkinRabbit"=>"Tavşan","PlayerSkinRedManager"=>"Kırmızı","PlayerSkinBlueManager"=>"Mavi",_=>"—"
        };
    }
    string DayText(PrizeRow row){
        string result="";
        foreach(var item in row.items)result+=(result.Length==0?"":"  •  ")+ItemName(item,true);
        return result;
    }
    void PrizeAlarm(float x,float y){
        Pill(Box(x,y,30,30),Milk,15);
        Pill(Box(x,y,24,24),Tint("ed3e27"),12);
        Caption(Box(x,y,18,22),"!",18,Color.white);
    }
    void RewardShortcut(){
        if(BeachLevel<2||Modal||pause)return;
        var bar=new Rect(coast.x+8,coast.y+9,258,79);
        if(FundAvailable())PrizeAlarm(bar.x+74,bar.y+14);
        if(Tap(bar))OpenRewards(PrizeTab.Fund);
        if(JournalReady()||ShopReady||Clouds&&Book.cloud!=3)PrizeAlarm(MenuBox.xMax,MenuBox.y);
    }
    void RewardPanel(){
        RefreshBook();
        float x=coast.center.x,y=coast.center.y;
        Pill(new(0,0,w,h),new Color(.02f,.11f,.2f,.62f),0);
        FrameBox(Box(x,y,470,738),Ocean,36);
        void TextAt(float dy,string msg,int size=19)=>Caption(Box(x,y+dy,410,37),msg,size,HudNavy);
        bool Btn(float dx,float dy,float width,string name,bool enabled=true,bool bright=false,float height=46){
            var b=Box(x+dx,y+dy,width,height);
            Pill(Drop(b,3),HudShadow,13);
            HudGloss(b,enabled?(bright?Ocean:DeepSea):Tint("e6d2b6"),13);
            Caption(Grow(b,-5),name,17,enabled?Color.white:HudNavy);
            return enabled&&Tap(b);
        }
        TextAt(-320,"Ödüller • "+Digits(s.tokens)+" jeton",28);
        TextAt(-281,Digits(s.cash)+" $     •     "+Digits(s.gems)+" elmas     •     Seviye "+BeachLevel,18);
        if(confirmPack!=0){
            TextAt(-126,"Unity test paketi",26);
            TextAt(-61,"Bu işlem gerçek ödeme almaz.");
            TextAt(-19,"Ödül oyun kaydına eklenir.");
            if(Btn(0,72,340,"Test paketini onayla",true,true)){ConfirmTestPack(confirmPack);confirmPack=0;}
            if(Btn(0,140,340,"Vazgeç"))confirmPack=0;
            return;
        }
        for(int i=0;i<PrizeTabs.Length;i++){
            float dx=i<4?(i-1.5f)*106:(i-5)*141;
            if(Btn(dx,i<4?-232:-179,i<4?100:134,PrizeTabs[i],true,(int)prizeTab==i,42)){
                OpenRewards((PrizeTab)i);return;
            }
        }
        if(prizeTab==PrizeTab.Fund){
            if(BeachLevel<2)TextAt(40,"Fon "+e.goals[0]+" yıldızda açılır.");
            else{
                TextAt(-123,"Plaj fonu • Ödüle dokunarak al",20);
                for(int t=0;t<3;t++){
                    float dx=-103+125*t;
                    Caption(Box(x+dx,y-79,118,28),t==0?"Ücretsiz":(t==1?"Plus":"Premium")+(HasPass(t)?"":" • Kilitli"),16,HudNavy);
                    for(int n=0;n<6;n++){
                        int i=fundStart+n;float dy=-36+n*43;
                        var row=e.pass[i];
                        if(t==0)Caption(Box(x-190,y+dy,43,32),row.stage<1?"•":row.stage.ToString(),17,HudNavy);
                        string label=(Book.claimed[t]&(1<<i))!=0?"Alındı":ItemName(row.items[t],false);
                        if(Btn(dx,dy,118,label,FundReady(i,t),row.items[t].id=="Token",37))ClaimFund(i,t);
                    }
                }
                if(Btn(-150,232,112,"Önceki",fundStart>0))fundStart=Max(0,fundStart-6);
                if(Btn(0,232,155,"Paketler",true,true))OpenRewards(PrizeTab.Shop);
                if(Btn(150,232,112,"Sonraki",fundStart+6<e.pass.Length))fundStart=Min(e.pass.Length-6,fundStart+6);
            }
        }else if(prizeTab==PrizeTab.Shop){
            if(BeachLevel<5)TextAt(-116,"Günlük 7 jeton  •  "+e.goals[3]+" yıldızda açılır",17);
            else if(Btn(0,-115,392,ShopReady?"Ücretsiz • 7 jeton":"Yeni hediye • "+ClockText(Book.shopReady),ShopReady,true))TakeGift();
            TextAt(-58,Application.isEditor?"Unity test paketleri":"Satın alma kullanılamıyor",20);
            string[] packs={"Fon Plus","Fon Premium","İki fon paketi","Reklamsız • 125 jeton + 1.000 elmas","Premium • 250 jeton + 2.000 elmas"};
            for(int i=1;i<=5;i++){
                bool owned=i<4?(Book.passes&i)==i:i==4?Book.noAds:Book.premium;
                bool locked=i<4&&BeachLevel<2;
                if(Btn(0,-61+i*59,404,packs[i-1]+(owned?" • Alındı":locked?" • Kilitli":""),Application.isEditor&&!owned&&!locked))confirmPack=i;
            }
        }else if(prizeTab==PrizeTab.Event){
            if(Festival){
                TextAt(-119,"Deniz kabukları • "+ClockText(Book.festivalEnd),21);
                TextAt(-76,$"Enerji {Book.energy}/10   •   {Book.loot} kabuk   •   {Book.eventTickets} bilet");
                if(Btn(-105,-22,202,"Kabuk bul",Book.energy>=2&&RewardNow>=Book.spawn))Navigate(ShellPoint);
                if(Btn(105,-22,202,"Bilete çevir",Book.loot>0))Navigate(ExchangePoint);
                if(Btn(-105,39,202,"1 çekiliş • 5 bilet",Book.eventTickets>=5,true))DrawTickets(1);
                if(Btn(105,39,202,"10 çekiliş • 40 bilet",Book.eventTickets>=40,true))DrawTickets(10);
                TextAt(90,Book.spins+" çekiliş • 30. çekilişte +3 jeton",17);
            }else TextAt(-24,Book.festivalEnd==0?"Kabuk etkinliği 104 yıldızda açılır.":"Kabuk etkinliği sona erdi.");
            if(Clouds){
                TextAt(154,"Bulut hediyeleri • "+ClockText(Book.cloudEnd));
                for(int i=0;i<2;i++){
                    bool ready=(Book.cloud&(1<<i))==0;
                    if(Btn(i==0?-105:105,219,202,ready?(i==0?"+4 jeton":"+6 jeton"):"Alındı",ready,true))CloudGift(i);
                }
            }else TextAt(186,Book.cloudEnd==0?"Bulut hediyeleri 166 yıldızda açılır.":"Bulut etkinliği sona erdi.");
        }else if(!HasJournal)TextAt(30,"Görevler ve takvim 109 yıldızda açılır.");
        else if(prizeTab==PrizeTab.Calendar){
            int today=Book.days%28,start=today/7*7;
            for(int i=start;i<start+7;i++){
                float dy=-118+(i-start)*40;
                var active=i==today;
                if(active)Pill(Box(x,y+dy,412,37),DeepSea,14);
                Caption(Box(x-165,y+dy,79,32),(i+1)+". gün",16,active?Yellow:HudNavy);
                Caption(Box(x+37,y+dy,313,32),DayText(e.calendar[i]),17,active?Milk:HudNavy);
            }
            for(int i=28;i<e.calendar.Length;i++)if(e.calendar[i].day==Book.days+1)TextAt(158,"Ek ödül • "+DayText(e.calendar[i]),16);
            if(!DayReady)TextAt(222,"Sonraki ödül • "+ClockText((Book.lastDay+1)*Day));
            else{
                if(Btn(-105,218,201,"Ödülü al",true,true)){TakeDay(Book.days,false);return;}
                bool movie=e.calendar[today].doubleable&&(ShowRewardedVideo!=null||Application.isEditor);
                if(Btn(105,218,201,movie?ShowRewardedVideo==null?"2 kat • Video testi":"2 kat • Video":"2 kat kapalı",movie)){
                    int expected=videoDay=Book.days;
                    RequestMovie(RewardKind.Calendar,"ad_rewarded_daily_marathon",()=>TakeDay(expected,true));
                }
            }
        }else{
            int tab=(int)prizeTab-(int)PrizeTab.Daily;
            for(int r=0;r<Targets[tab].Length;r++){
                float dy=-107+r*56;
                int need=Targets[tab][r],value=Clamp(TaskValue(tab,r),0,need);
                bool taken=(Taken(tab)&(1<<r))!=0;
                Caption(Box(x-70,y+dy,272,34),TaskTitles[tab][r]+"  "+value+"/"+need,16,HudNavy);
                string prize=tab==0?(r+1)+" jeton":tab==1?(10+r*5)+" puan":"10 jeton";
                if(Btn(143,dy,124,taken?"Alındı":prize,TaskReady(tab,r),true,40))TakeTask(tab,r);
            }
            if(tab==0){
                if(Btn(-104,218,202,Book.allDaily?"Alındı":"Tümü • 30 elmas",Book.daily==31&&!Book.allDaily))TakeDailySet();
                if(Btn(104,218,202,rideLeft>0?"Araç aktif":"Aracı bul",RideReady))Navigate(RidePoint);
            }
            if(tab==1){
                TextAt(158,WeekPoints()+" / 100 puan • Haftalık sandıklar",17);
                for(int i=0;i<5;i++){
                    float dx=(i-2)*84;
                    Caption(Box(x+dx,y+191,80,25),ChestPoints[i]+" puan",14,HudNavy);
                    if(Btn(dx,227,79,(Book.chests&(1<<i))!=0?"Alındı":ChestValue(i)+" "+ChestUnit(i),ChestReady(i),true,39))TakeChest(i);
                }
            }
        }
        if(Time.unscaledTime<noteUntil)TextAt(277,prizeNote,18);
        if(HudButton(y+324,"Kapat",true))OpenHud(HudPage.None);
    }
    string ClockText(long end){
        long seconds=System.Math.Max(0,end-RewardNow);
        return $"{seconds/3600:00}:{seconds/60%60:00}:{seconds%60:00}";
    }
}
}
