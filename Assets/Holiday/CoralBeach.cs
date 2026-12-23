using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    enum BeachPrompt { None, Materials, Offline, Welcome, Loader, Recycling }
    BeachPrompt prompt;
    bool skipMaterials,loaderIntro,coralIntro;
    Transform coralRoot;
    float coralReveal;
    int offerGate=Gate;
    int RollsDue=>PaperGate(NextGate)?Max(0,offers[NextGate,0].count-s.gatePaper):0;
    int RollPrice=>10*CeilToInt(.4f*RollsDue);
    void ShowPrompt(BeachPrompt page){prompt=page;held=false;}
    void DismissPrompt(){
        var page=prompt;
        if(page==BeachPrompt.None)return;
        prompt=BeachPrompt.None;held=false;
        if(page==BeachPrompt.Materials)skipMaterials=true;
        if(page==BeachPrompt.Offline){
            s.cash+=s.offlineCash;s.offlineCash=s.offlineSeconds=0;Ping(cast.coin);Flush();
        }
        if(page==BeachPrompt.Welcome){StartBeachOffer(CoralGate);ShowTravelPoint();}
    }
    void SupplyGate(bool gems){
        if(prompt!=BeachPrompt.Materials||reward!=RewardKind.None||PriceOf(NextGate)==0||RollsDue==0)return;
        if(!gems){
            RequestMovie(RewardKind.Material,"ad_rewarded_zone_resources_unlock",()=>DeliverGate(false));return;
        }
        DeliverGate(true);
    }
    void DeliverGate(bool gems){
        if(prompt!=BeachPrompt.Materials||PriceOf(NextGate)==0||RollsDue==0||s.paid[NextGate]<PriceOf(NextGate))return;
        if(gems){
            if(s.gems<RollPrice)return;
            s.gems-=RollPrice;
        }
        s.gatePaper+=gems?RollsDue:Min(9,RollsDue);
        DismissPrompt();Flush();
    }
    void StartBeachOffer(int slot){
        offerLive=rocket=false;
        if(!Application.isEditor||RewardNow-s.rocketAt<900)return;
        offerGate=slot;s.rocketAt=RewardNow;rocket=offerLive=insideOffer=true;
        offerDelay=1.5f;offerLife=1200;Flush();
    }
    void OpenCoral(bool animate){
        var root=coralRoot=Node(transform,"Mercan Koyu",Vector3.zero);
        ExtendShore("_Coral",Shelf(0,44.4f,18.75f,8.2f));
        var f=new Forms();
        var contacts=new Contacts();
        void Stone(float x,float z,int n){
            f.Block(P(x,.01f,z),P(1.32f+.12f*Cos(n*4),.075f,.69f),"ffe9bf",.32f,Rot(0,7*Sin(n*2)),edge:.035f);
            contacts.Add(P(x,.017f,z-.07f),1.76f,1.04f);
        }
        for(int i=23;i<35;i++)Stone(.06f*Sin(i*3),ZoneStart+.68f+i*1.22f,i);
        for(int side=-1;side<=1;side+=2){
            for(int i=1;i<10;i++)Stone(side*i*1.68f,41.22f+.11f*Sin(i),i);
            CoconutPalm(root,side*17.92f,50.72f,3.68f);
            CoconutPalm(root,side*17.64f,39.31f,3.18f);
            Star(f,P(side*11.3f,.066f,45.88f),side*1.9f);
            Shell(f,P(side*5.18f,.095f,39.65f),.56f,Rot(-83,side*30));
        }
        Finish(f,Node(root,"Mercan • taş yol",Vector3.zero));
        contacts.Build(this,root);
        for(int i=6;i<9;i++)Revenue(root,TipPile(i),Tip(i));
        Revenue(root,CoralWcPile,WcPay(2));
        SetupRecycling();BuildTransfer(root);
        coralIntro=animate;coralReveal=animate?1.12f:0;
        if(animate){offerLive=false;root.localPosition=Vector3.down*3.8f;}
    }
    void RevealCoral(float dt){
        if(coralReveal<=0)return;
        coralReveal=Max(0,coralReveal-dt);
        float t=SmoothStep(0,1,coralReveal/1.12f);
        coralRoot.localPosition=Vector3.down*(3.8f*t);
        for(int i=6;i<9;i++)
            if(buildings[Slot(i)])buildings[Slot(i)].localPosition=V(sites[i],-1.2f*t);
    }
    bool LoaderActive=>s.loaderEnd>RewardNow;
    void HireLoader(bool gems){
        if(!CoralOpen||LoaderActive||prompt!=BeachPrompt.Loader)return;
        if(gems){if(s.gems<30)return;s.gems-=30;}
        else {if(s.loaderNext>RewardNow)return;s.loaderNext=RewardNow+Day;}
        s.loaderEnd=RewardNow+180;
        DismissPrompt();SyncLoader();Flush();
    }
    void SyncLoader(){
        if(LoaderActive){if(!ege)OpenSupplier();return;}
        if(!ege||s.rank[Supplier]>0)return;
        Destroy(ege.gameObject);ege=null;delivery=-1;cargo=0;grasp=0;
        if(s.loaderSeen)loaderIntro=true;
    }
    void DrawBeachPrompt(float x,float y){
        Pill(new(0,0,w,h),new Color(.02f,.10f,.19f,.58f),0);
        if(prompt==BeachPrompt.Recycling){RecyclingCard(x,y);return;}
        FrameBox(Box(x,y,348,308),Ocean,32);
        void Line(float dy,string title,int size=18)=>Caption(Box(x,y+dy,323,37),title,size,HudNavy);
        void Top(int icon,string title){Icon(icon,Box(x,y-145,83,83));Line(-82,title,26);}
        switch(prompt){
            case BeachPrompt.Materials:
                Top(19,names[NextGate]);
                Line(-43,"Ödeme tamam • "+RollsDue+" rulo eksik");
                if(ButtonAt(x,y+5,DepotOpen?"Depoyu göster":"WC’yi aç",DeepSea,258)){
                    DismissPrompt();
                    Navigate(DepotOpen?depot:Pad(4));guideUntil=Time.time+22;
                }
                if(ButtonAt(x-76,y+60,RollPrice+" elmas",s.gems>=RollPrice?Aqua:Ink))SupplyGate(true);
                if(ButtonAt(x+76,y+60,"Video • "+Min(9,RollsDue)+" rulo",DeepSea))SupplyGate(false);
                break;
            case BeachPrompt.Offline:
                Top(1,"Tekrar hoş geldin");
                Line(-32,(s.offlineSeconds/60)+" dakika • Çevrimdışı kazanç",17);
                Line(20,"+"+Digits(s.offlineCash)+" $",32);
                Line(63,"En fazla 2 saat birikir",16);
                break;
            case BeachPrompt.Welcome:
                Top(6,"Mercan Koyu");
                Line(-32,"İki loca ve bir bar seni bekliyor.");
                Line(8,"Plajdaki atıkları topla ve gişenin");
                Line(35,"solundaki makineye götür.");
                Line(71,"İlk ödül 756 $ ve 1 elmas",16);
                break;
            case BeachPrompt.Loader:
                Top(19,"Ege • 3 dakika");
                Line(-37,"İki kat taşıma hızı ve WC geliri",17);
                Line(1,LoaderActive?(s.loaderEnd-RewardNow)+" sn kaldı":"Günde bir ücretsiz kullanım",16);
                if(!LoaderActive){
                    if(ButtonAt(x-76,y+58,"30 elmas",s.gems>=30?Aqua:Ink))HireLoader(true);
                    long wait=s.loaderNext-RewardNow;
                    if(ButtonAt(x+76,y+58,wait>0?CeilToInt(wait/60f)+" dk":"Ücretsiz",wait>0?Ink:DeepSea))HireLoader(false);
                }
                break;
        }
        if(designError>0)Line(-211,notice,16);
        if(ButtonAt(x,y+114,prompt==BeachPrompt.Offline?"Kazancı al":"Devam et",DeepSea,195))DismissPrompt();
    }
}
}
