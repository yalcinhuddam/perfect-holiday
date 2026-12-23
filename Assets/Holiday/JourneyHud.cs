using UnityEngine;
using static UnityEngine.Mathf;
namespace HotelPlay {
public sealed partial class SunnyBeach {
    Rect TripBadge=>Box(coast.center.x,coast.y+123,292,57);
    void ShuttleHud(){
        if(!CoralOpen||pause||Guided||VipInFocus)return;
        int n=s.trip.delivered;
        bool carrying=s.trip.carry;
        string title=n==5?(lastDrop<2.2f?"Yükleme tamam":"Servise bin"):
            carrying?"Servise götür":travelNames[n];
        var box=TripBadge;
        FrameBox(box,Ocean,22);
        Caption(Box(box.x+44,box.center.y,76,42),n+"/5",24,DeepSea);
        Caption(Box(box.x+173,box.y+18,208,30),title,19,HudNavy);
        for(int i=0;i<5;i++)
            Pill(Box(box.x+101+i*36,box.y+41,32,8),i<n?Tint("73cd13"):i==n?SunColor:Tint("d4e0dd"),4);
        if(Tap(box))ShowTravelPoint();
        if(Event.current.type!=EventType.Repaint)return;
        var p=Project(n==5?BoardPoint:LoadPoint,.09f);
        if(OnBeach(p)){
            var pad=Box(p.x,p.y,154,36);
            Pill(pad,DeepSea,17);
            Caption(pad,n==5?"Servise bin":"Bagaj   "+n+" / 5",18,Milk);
        }
        if(n==5||carrying){if(guideUntil<=Time.time&&Waste.held==0)Guide(TravelTarget);return;}
        if(!ReadyForBag&&PriceOf(Ticket)==0){
            var locked=Project(TravelTarget,1.8f);
            if(OnBeach(locked)){
                int goal=e.goals[n+2];
                string label=s.stars<goal?goal+" yıldız":n==4?"Bilet al":(n+4)+". bölgeyi aç";
                Pill(Box(locked.x,locked.y,158,35),DeepSea,16);
                Caption(Box(locked.x,locked.y,150,32),label,18,Milk);
            }
        }else if(ReadyForBag&&Near(player.Position,TravelTarget,2)&&!HandsFree)
            Caption(Box(coast.center.x,coast.y+187,320,43),"Önce ellerini boşalt",20,Milk,2,DeepSea);
        if(n==4&&BeachLevel>=8&&guideUntil<=Time.time&&Waste.held==0)Guide(TravelTarget);
    }
    static readonly Color SunColor=Tint("ffad18");
    void JourneyOverlay(){
        float x=coast.center.x,y=coast.center.y;
        if(departing){
            if(departTime<3.3f)return;
            float t=departTime-3.3f;
            Pill(new Rect(0,0,w,h),DeepSea,0);
            Pill(Box(x,y,w,620),Tint("00c9ce"),0);
            float u=SmoothStep(0,1,(t-.86f)/.82f);
            Vector2 a=new(x-102-165*u,y+101+108*u),b=new(x+231-165*u,y-165+108*u);
            for(int i=1;i<13;i++){
                var dot=Vector2.Lerp(a,b,i/13f);
                Pill(Box(dot.x,dot.y,10,10),i<=u*13?Yellow:Milk,5);
            }
            Icon(10,Box(a.x,a.y,134,134));
            Icon(10,Box(b.x,b.y,180,180));
            var at=Vector2.Lerp(a,b,u);
            Icon(0,Box(at.x,at.y,58,58));
            float flash=Sin(PI*Clamp01((t-1.9f)/.8f));
            for(int k=0;k<16&&flash>.01f;k++)
                Icon(0,Box(b.x+105*Cos(k*2.4f),b.y+105*Sin(k*2.4f),32*flash,32*flash));
            Caption(Box(x,y-260,390,70),"Turkuaz Ada",37,Milk,3,HudNavy);
            Caption(Box(x,y+264,380,46),t<2.94f?"Yolculuk başladı":"Adaya varılıyor",23,Milk,2,DeepSea);
            if(t>2.94f)Pill(new(x-150,y+285,300*Clamp01((t-2.94f)/1.46f),10),Yellow,4);
            return;
        }
        if(!s.trip.welcomed){
            FrameBox(Box(x,y+187,389,158),Ocean,26);
            Caption(Box(x,y+152,374,46),"Turkuaz Ada’ya hoş geldin",24,HudNavy);
            if(ButtonAt(x,y+219,islandAge<3.8f?"Turu geç":"Adayı keşfet",DeepSea,240)){
                if(islandAge<3.8f)islandAge=3.8f;
                else {s.trip.welcomed=true;held=false;Flush();}
            }
        }else{
            Pill(Box(coast.x+126,coast.y+46,224,53),DeepSea,24);
            Caption(Box(coast.x+126,coast.y+46,202,40),"Turkuaz Ada",24,Milk);
            DrawWallet();
            if(!islandMap){
                if(ButtonAt(x,coast.yMax-70,"Harita",DeepSea,170)){islandMap=true;held=false;}
            }else{
                FrameBox(Box(x,y,340,260),Ocean,32);
                Caption(Box(x,y-76,306,50),"Koy haritası",27,HudNavy);
                if(ButtonAt(x,y-4,"Mercan Koyu’na dön",DeepSea,252))ReturnToBeach();
                if(ButtonAt(x,y+66,"Adada kal",Aqua,252))islandMap=false;
            }
        }
    }
}
}
