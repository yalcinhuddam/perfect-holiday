using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    [Serializable] sealed class PrizeItem { public string id; public float amount; }
    [Serializable] sealed class PrizeRow { public int stage,day; public bool doubleable; public PrizeItem[] items; }
    [Serializable] sealed class RewardBook {
        public int[] claimed=new int[3];
        public int passes,days,tickets,skins,guestPacks;
        public long lastDay,shopReady,adFreeUntil;
        public bool premium,noAds,fundSeen,journalSeen,shopSeen;
        public long day,week;
        public int daily,weekly,feats,chests,clean,rides,upgrades,wc,errands,totalClean,requests;
        public int startStars,startPremium,startVip;
        public float minutes,drive;
        public bool allDaily;
        public long festivalEnd,cloudEnd,spawn,recharge;
        public int energy=10,caught,loot,spins,eventTickets,cloud;
    }
    RewardBook Book=>s.rewards;
    const long Day=86400;
    #if UNITY_EDITOR
    long testNow;
    #endif
    long RewardNow {
        get{
            #if UNITY_EDITOR
            if(testing&&testNow>0)return testNow;
            #endif
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
    int BeachLevel {
        get{
            int level=1;
            while(level<=e.goals.Length&&s.stars>=e.goals[level-1])level++;
            return level;
        }
    }
    bool HasJournal=>s.stars>=109||Book.journalSeen;
    bool ShopReady=>BeachLevel>=5&&RewardNow>=Book.shopReady;
    bool DayReady=>HasJournal&&RewardNow/Day>Book.lastDay;
    int PremiumPlots(){
        int n=0;
        for(int i=0;i<Count;i++)if(s.styles[i]==2)n++;
        return n;
    }
    int CalendarCash(){
        int open=0;
        for(int i=0;i<Count;i++)if(Tier(i)>0)open++;
        if(open>=7)return 1300;
        if(open<=2)return 500;
        if(open==3)return s.stars>=15?1500:800;
        return 1000;
    }
    void RefreshBook(){
        // Hotel 1 starts the first weekly baseline when the journal unlocks.
        if(!HasJournal)return;
        long day=RewardNow/Day;
        if(day>Book.day){
            Book.day=day;
            Book.daily=Book.clean=Book.rides=Book.upgrades=Book.wc=0;
            Book.allDaily=false;
        }
        long week=(day+3)/7;
        if(week>Book.week){
            Book.week=week;
            Book.weekly=Book.chests=Book.errands=0;
            Book.minutes=0;
            Book.startStars=s.stars;
            Book.startVip=s.vip.served;
            Book.startPremium=PremiumPlots();
        }
    }

    // The old HotelRewards.quests list has no live caller in Hotel 1.
    // Level, fund, calendar and journal grants have independent claim markers.
    bool HasPass(int tier)=>tier==0||(Book.passes&(1<<(tier-1)))!=0;
    bool FundReady(int row,int tier)=>BeachLevel>=2&&HasPass(tier)&&e.pass[row].stage<=BeachLevel&&
        e.pass[row].items[tier].id!="-1"&&(Book.claimed[tier]&(1<<row))==0;
    bool FundAvailable(){
        if(BeachLevel<2)return false;
        for(int i=0;i<e.pass.Length;i++)for(int t=0;t<3;t++)if(FundReady(i,t))return true;
        return false;
    }
    void Receive(PrizeItem item,int amount){
        switch(item.id){
            case "Soft":s.cash+=amount;break;
            case "Gem":s.gems+=amount;break;
            case "Token":s.tokens+=amount;break;
            case "Ticket":Book.tickets+=amount;break;
            case "NoAds":Book.adFreeUntil=Math.Max(RewardNow,Book.adFreeUntil)+amount;break;
            case "PlayerSkinRedManager":Book.skins|=1;break;
            case "PlayerSkinBlueManager":Book.skins|=2;break;
            case "PlayerSkinRabbit":Book.skins|=4;break;
        }
    }
    void RewardSaved(string message){
        prizeNote=message;noteUntil=Time.unscaledTime+2.7f;
        Ping(cast.coin);Flush();
    }
    void ClaimFund(int row,int tier){
        if(!FundReady(row,tier))return;
        Book.claimed[tier]|=1<<row;
        var item=e.pass[row].items[tier];
        Receive(item,(int)item.amount);
        RewardSaved("Alındı • "+ItemName(item,false));
    }
    int DailyValue(PrizeItem item)=>item.id=="Soft"?RoundToInt(item.amount*CalendarCash()):(int)item.amount;
    void TakeDay(int expected,bool twice){
        if(!DayReady||expected!=Book.days)return;
        var row=e.calendar[expected%28];
        if(twice&&!row.doubleable)return;
        int tokens=s.tokens;
        Book.lastDay=RewardNow/Day;
        Book.days++;
        foreach(var item in row.items)Receive(item,DailyValue(item)*(twice?2:1));
        // Days 8, 15, 22 and 30 are cumulative, once-only bonuses, not part of x2.
        for(int i=28;i<e.calendar.Length;i++)if(e.calendar[i].day==Book.days)
            foreach(var item in e.calendar[i].items)Receive(item,DailyValue(item));
        RewardSaved(Book.days+". gün ödülü alındı"+(s.tokens>tokens?" • +"+(s.tokens-tokens)+" jeton":""));
    }
    void TakeGift(){
        if(!ShopReady)return;
        Book.shopReady=RewardNow+Day;
        s.tokens+=7;RewardSaved("+7 jeton");
    }
    // Editor purchases match the local reference. No store call or charge.
    void ConfirmTestPack(int pack){
        if(!Application.isEditor)return;
        if(pack>=1&&pack<=3&&BeachLevel>=2){
            if((Book.passes&pack)==pack)return;
            Book.passes|=pack;
        }else if(pack==4&&!Book.noAds){
            Book.noAds=true;s.gems+=1000;s.tokens+=125;
        }else if(pack==5&&!Book.premium){
            Book.noAds=Book.premium=true;s.gems+=2000;s.tokens+=250;
        }else return;
        RewardSaved("Test paketi etkinleştirildi");
    }

    static readonly int[][] Targets={new[]{1,10,1,1,15},new[]{45,100,3,3,5},new[]{5,300,100,75,100,3}};
    static readonly int[] ChestPoints={10,25,45,70,100};
    int TaskValue(int tab,int row){
        var j=Book;
        if(tab==0)return row switch {0=>1,1=>j.clean,2=>j.rides,3=>j.upgrades,_=>j.wc};
        if(tab==1)return row switch {0=>(int)j.minutes,1=>s.stars-j.startStars,2=>PremiumPlots()-j.startPremium,3=>s.vip.served-j.startVip,_=>j.errands};
        // The reference leaves restaurant service at 0. Bar visits aren't restaurant visits.
        return row switch {0=>s.skill+1,1=>(int)j.drive,2=>j.totalClean,3=>j.requests,4=>0,_=>j.days};
    }
    int Taken(int tab)=>tab==0?Book.daily:tab==1?Book.weekly:Book.feats;
    bool TaskReady(int tab,int row)=>HasJournal&&(Taken(tab)&(1<<row))==0&&TaskValue(tab,row)>=Targets[tab][row];
    int WeekPoints(){
        int n=0;
        for(int i=0;i<5;i++)if((Book.weekly&(1<<i))!=0)n+=10+5*i;
        return n;
    }
    bool ChestReady(int i)=>HasJournal&&WeekPoints()>=ChestPoints[i]&&(Book.chests&(1<<i))==0;
    void TakeTask(int tab,int row){
        RefreshBook();
        if(!TaskReady(tab,row))return;
        int gain=tab==0?row+1:tab==1?10+5*row:10;
        if(tab==0)Book.daily|=1<<row;
        else if(tab==1)Book.weekly|=1<<row;
        else Book.feats|=1<<row;
        if(tab!=1)s.tokens+=gain;
        RewardSaved("+"+gain+(tab==1?" haftalık puan":" jeton"));
    }
    void TakeDailySet(){
        RefreshBook();
        if(!HasJournal||Book.daily!=31||Book.allDaily)return;
        Book.allDaily=true;s.gems+=30;RewardSaved("+30 elmas");
    }
    int ChestValue(int i)=>i switch {0=>CalendarCash()/10,1=>5,2=>CalendarCash()/5,3=>7,_=>50};
    string ChestUnit(int i)=>i==1||i==3?"jeton":i==4?"elmas":"$";
    void TakeChest(int i){
        RefreshBook();
        if(!ChestReady(i))return;
        int amount=ChestValue(i);
        Book.chests|=1<<i;
        if(i==1||i==3)s.tokens+=amount;
        else if(i==4)s.gems+=amount;
        else s.cash+=amount;
        RewardSaved("+"+amount+" "+ChestUnit(i));
    }
    bool JournalReady(){
        if(!HasJournal)return false;
        if(DayReady||Book.daily==31&&!Book.allDaily)return true;
        for(int i=0;i<5;i++)if(ChestReady(i))return true;
        for(int i=0;i<3;i++)for(int j=0;j<Targets[i].Length;j++)if(TaskReady(i,j))return true;
        return false;
    }
}
}
