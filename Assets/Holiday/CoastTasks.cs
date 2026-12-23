using UnityEngine;
using static UnityEngine.Mathf;
namespace HotelPlay {
public sealed partial class SunnyBeach {
    readonly struct Mission {
        public readonly string title;
        public readonly int icon,done,total;
        public readonly Vector2 point;
        public Mission(string title,int icon,Vector2 point,int done=0,int total=1){
            this.title=title;this.icon=icon;this.point=point;this.done=done;this.total=total;
        }
    }
    int ServiceIcon(int i){
        if(i==Gate||PaperGate(i)||i==Ticket)return 5;
        if(IsCleaner(i))return 24;
        if(IsWC(i)||i==Supplier)return 19;
        if(i==5)return 3;
        return Bar(Plot(i))?21:23;
    }
    Mission InvestTask(int slot){
        int cost=PriceOf(slot);
        if((IsCleaner(slot)||slot==5||slot==Supplier)&&s.rank[slot]>0)
            return new(UpgradeTitle(slot),ServiceIcon(slot),Pad(slot),s.paid[slot],cost);
        string label=slot==Gate?"Palm Beach’i aç":UpgradeTitle(slot)+(s.rank[slot]>0?" geliştir":IsCleaner(slot)||slot==5||slot==Supplier?" al":" aç");
        return new(label,ServiceIcon(slot),Pad(slot),s.paid[slot],cost);
    }
    Mission CurrentTask(){
        if(CoralOpen){
            if(s.trip.carry)return new("Seyahat",5,TravelTarget);
            if(Waste.held>0)return new("Atıkları dönüştür",19,RecycleDrop);
            if(Waste.cash>0)return new("Geri dönüşüm ödülünü al",1,RecycleCash);
            int z=FirstBagZone();
            if(z>=0&&CanTakeBag)return new("Torbayı al",19,WasteSpot(z));
            if(s.trip.delivered==5||ReadyForBag&&HandsFree)return new("Seyahat",5,TravelTarget);
        }
        if(towelGuest!=null)return new(s.holdingTowel?"Havluyu götür":s.rolls>0?"Ruloları depoya bırak":"Havlu al",4,TowelGoal);
        if(s.served==0)return new("İlk misafiri karşıla",3,desk);
        for(int i=0;i<Count;i++)if(!ege&&inUse[i]&&s.stock[i]==0)
            return s.rolls==0?new("Depodan rulo al",19,depot):new("WC’ye rulo götür",19,PaperDrop(i));
        if(PriceOf(CoralGate)>0&&s.cash+s.paid[CoralGate]>=PriceOf(CoralGate)){
            if(RollsDue>0&&s.rolls==0&&DepotOpen)return new("Rulo al",19,depot);
            return InvestTask(CoralGate);
        }
        if(CoralOpen&&PriceOf(NextGate)>0&&s.cash+s.paid[NextGate]>=PriceOf(NextGate)){
            if(RollsDue>0&&s.rolls==0&&DepotOpen)return new("Rulo al",19,depot);
            return InvestTask(NextGate);
        }
        if(CoralOpen&&Tier(6)==0&&s.cash>0)return InvestTask(CoralStart);
        if(Expanded&&Tier(3)==0&&!East&&s.cash>=PriceOf(PalmStart)-s.paid[PalmStart])return new("Palm Beach’e geç",5,new(0,Seam+1));
        if(invest>=0&&PriceOf(invest)>0)return InvestTask(invest);
        if(s.award&&!Expanded&&PriceOf(Gate)>0&&s.cash>=PriceOf(Gate)-s.paid[Gate])return InvestTask(Gate);
        if(East&&Tier(3)==0&&PriceOf(PalmStart)>0&&s.cash>0)return InvestTask(PalmStart);
        int j=NextJob(player.Position,100);
        if(j>=0){
            int i=j/3,bits=s.dirt[i],left=(bits&1)+((bits>>1)&1)+((bits>>2)&1);
            return new(Bar(i)?"Barı hazırla":"Şezlongu hazırla",Bar(i)?21:4,Job(j),3-left,3);
        }
        if(s.completed==0&&s.desk>0)return new("Gişe gelirini al",1,bank);
        if(s.completed==0&&occupied[0])return new("Misafiri takip et",23,sites[0]);
        int next=-1;
        for(int i=0;i<ids.Length;i++){
            if(RegionOf(i)!=Region)continue;
            int cost=PriceOf(i);
            if(cost<=0)continue;
            if(next<0||s.rank[i]<s.rank[next])next=i;
            if(s.rank[i]==0&&s.cash>=cost-s.paid[i])return InvestTask(i);
        }
        if(next>=0&&s.cash>=PriceOf(next)-s.paid[next])return InvestTask(next);
        for(int i=0;i<Count;i++)if(s.tips[i]>0)return new("Bahşişi al",1,Tip(i));
        if(s.desk>0)return new("Gişe gelirini al",1,bank);
        if(s.coralCash>0)return new("WC gelirini al",1,WcPay(2));
        if(s.wc>0||s.palmCash>0)return new("WC gelirini al",1,WcPay(s.wc>0?0:1));
        if(!clerk&&Available()>=0)return new("Misafir karşıla",3,desk);
        if(next>=0)return InvestTask(next);
        if(East)return new("Sunny Beach’e dön",5,desk);
        return new("Misafirleri karşıla",3,desk);
    }
    void PriceTag(Vector2 p,int remaining){
        Pill(Box(p.x,p.y,99,46),new Color(.42f,.22f,.09f,.13f),15);
        SpriteRegion(Box(p.x-43,p.y-29,40,33),877,714,40,33);
        SpriteRegion(Box(p.x+42,p.y-29,40,33),959,714,40,33);
        SpriteRegion(Box(p.x-43,p.y+30,41,32),877,774,41,32);
        SpriteRegion(Box(p.x+42,p.y+30,42,32),958,774,42,32);
        SpriteRegion(Box(p.x-25,p.y,36,35),897,742,36,35);
        NumberLine(Box(p.x+18,p.y-1,55,32),Digits(remaining),Face.Price);
    }
    bool OnBeach(Vector2 p,float margin=18)=>p.x>coast.x+margin&&p.x<coast.xMax-margin&&p.y>coast.y+108&&!Grow(MenuBox,margin).Contains(p)&&p.y<coast.yMax-(HudStage==2?122:32);
    Vector2 GuideWaypoint(Vector2 playerPos,Vector2 target){
        // Both recycling pads are in the lobby. Enter their alcove from the desk aisle.
        bool recycle=target==RecycleDrop||target==RecycleCash;
        if(CoralOpen&&(Abs(playerPos.x)>18||Abs(target.x)>12&&!recycle))
            return RouteGuide(playerPos,target);
        int region=RegionAt(playerPos);
        if(CoralOpen&&(target.y>=Seam+Span)!=(region==2)&&Abs(playerPos.y-Seam-Span)>1.5f)
            return new(0,Seam+Span+(region==2?-1:1));
        if(Expanded&&(target.y>=Seam)!=(region>0)&&Abs(playerPos.y-Seam)>1.5f)
            return new(0,Seam+(region>0?-1:1));
        if(recycle&&playerPos.y>-.8f)return new(-7.5f,RecycleDrop.y);
        return target;
    }
    void Guide(Vector2 target){
        Vector2 playerPos=player.Position;
        target=GuideWaypoint(playerPos,target);
        Vector2 at=Project(target,.25f);
        Vector2 p=Project(playerPos,.25f);
        Vector2 d=at-p;
        if(d.sqrMagnitude<36*36)return;
        float angle=Atan2(d.y,d.x)*Rad2Deg-90;
        Vector2 arrow=p+Vector2.ClampMagnitude(d,115);
        arrow.x=Clamp(arrow.x,coast.x+35,coast.xMax-35);
        arrow.y=Clamp(arrow.y,coast.y+120,coast.yMax-143);
        var old=GUI.matrix;

        GUIUtility.RotateAroundPivot(angle+90,arrow);
        SpriteRegion(Box(arrow.x,arrow.y,48,27),1401,515,48,27);
        GUI.matrix=old;
    }

    void PlotMarks(Mission task){
        if(Expanded&&!CoralOpen&&PriceOf(CoralGate)==0){
            var point=Project(Pad(CoralGate),.26f);
            if(OnBeach(point)){
                Pill(Box(point.x,point.y,194,37),DeepSea,17);
                Caption(Box(point.x,point.y,188,33),"Mercan • "+e.goals[1]+" yıldız",18,Milk);
            }
        }
        for(int i=0;i<ids.Length;i++){
            int cost=PriceOf(i);
            if(cost<=0)continue;
            Vector2 p=Project(Pad(i),.06f);
            if(!OnBeach(p,0))continue;
            bool close=Near(player.Position,Pad(i),2.85f);
            bool selected=guideUntil>Time.time&&(route??task.point)==Pad(i);
            // Keep passive upgrades off the furniture. The price reappears on approach.
            if(s.rank[i]>0&&!close&&!selected&&task.point!=Pad(i)&&s.paid[i]==0)continue;
            // Keep the price and corners at the same world point used by Invest.
            float radius=Reach(i,s.rank[i]>0);
            float scale=Abs(Project(Pad(i)+Vector2.right*radius,.06f).x-p.x)/60f;
            var old=GUI.matrix;
            GUIUtility.ScaleAroundPivot(Vector2.one*scale,p);
            PriceTag(p,cost-s.paid[i]);
            if(s.paid[i]>0)Pill(new(p.x-40,p.y+21,80f*s.paid[i]/cost,5),Ocean,3);
            if(PaperGate(i)){
                Pill(Box(p.x,p.y+63,224,35),DeepSea,15);
                Caption(Box(p.x,p.y+63,216,33),names[i]+" • "+s.gatePaper+"/"+offers[i,0].count+" rulo",20,Milk);
            }else if(i==Supplier){
                Pill(Box(p.x,p.y+62,204,32),DeepSea,13);
                int costCandy=CandyDue(i);
                Caption(Box(p.x,p.y+62,198,28),SupplyTitle()+(costCandy>0?" • "+costCandy+" şeker":""),costCandy>0?14:17,Milk);
            }else if(IsCleaner(i)&&s.rank[i]==0&&CandyDue(i)>0){
                Pill(Box(p.x,p.y+62,180,32),DeepSea,14);
                Caption(Box(p.x,p.y+62,174,30),"Eylül • "+CandyDue(i)+" şeker",17,Milk);
            }else if(IsCleaner(i)&&s.rank[i]>0){
                // Show the benefit on approach, before the automatic payment starts.
                var benefit=CleanerBenefit(s.rank[i]);
                int sweets=CandyDue(i);
                string title="Eylül • Kademe "+(s.rank[i]+1)+(sweets>0?" • "+sweets+" şeker":"");
                var panel=Box(p.x,p.y+81,208,76);
                Pill(panel,DeepSea,15);
                Caption(Box(p.x,p.y+57,196,22),title,17,Yellow);
                Caption(Box(p.x,p.y+80,196,22),benefit.walk,17,Milk);
                Caption(Box(p.x,p.y+102,196,22),benefit.cleaning,17,Milk);
            }else if(invest==i||Near(player.Position,Pad(i),radius))
                Caption(Box(p.x,p.y+60,145,28),UpgradeTitle(i),16,HudNavy,2,Milk);
            GUI.matrix=old;
        }
    }
    const int TableIcon=17, BarStoolIcon=20, BlenderIcon=22, BarGlassIcon=25;
    Texture2D barTasks,tableBlenderTasks;
    void StatusIcon(Vector2 p,int icon,float opacity=1){
        if(opacity<=0||!OnBeach(p))return;
        var shadow=HudShadow;
        shadow.a*=opacity*opacity;
        Pill(Box(p.x,p.y+3,46,46),shadow,24);
        if(icon==15)SpriteRegion(Box(p.x,p.y,56,56),610,326,56,56);
        else if(icon==16)SpriteRegion(Box(p.x,p.y,56,56),857,323,56,56);
        else if(icon==TableIcon||icon==BlenderIcon){
            if(!tableBlenderTasks)tableBlenderTasks=Resources.Load<Texture2D>("TableBlenderTasks");
            GUI.DrawTextureWithTexCoords(Box(p.x,p.y,56,56),tableBlenderTasks,new Rect(icon==TableIcon?0:.5f,0,.5f,1));
        }
        else if(icon==BarStoolIcon||icon==BarGlassIcon){
            if(!barTasks)barTasks=Resources.Load<Texture2D>("BarTasks");
            GUI.DrawTextureWithTexCoords(Box(p.x,p.y,56,56),barTasks,new Rect(icon==BarStoolIcon?0:.5f,0,.5f,1));
        }else{
            Pill(Box(p.x,p.y,49,49),Milk,25);
            HudGloss(Box(p.x,p.y,44,44),Tint("197ebf"),22);
            Icon(icon,Box(p.x,p.y,36,36));
        }
    }
    int CleaningIcon(int j){
        int plot=j/3,part=j%3;
        if(!Needs(j)||s.pendingDesign==plot+1)return -1;
        if(Bar(plot))return part==0?BarStoolIcon:part==1?BlenderIcon:BarGlassIcon;
        return 15+part;
    }
    void CleaningMark(int j,Vector2 feet,Vector2 head){
        int icon=CleaningIcon(j);
        if(icon<0)return;
        var ground=Job(j);
        var p=Project(ground,CleanHeight);
        if(!OnBeach(p))return;
        // Preserve the original interaction footprint while reducing visual clutter.
        float radius=Abs(Project(ground+Vector2.right*CleanRadius,CleanHeight).x-p.x);
        float scale=radius/27f;
        p=new Vector2(Round(p.x),Round(p.y));
        var old=GUI.matrix;
        var tint=GUI.color;
        var body=new Vector2(feet.x,Clamp(p.y,head.y,Lerp(feet.y,head.y,.23f)));
        float gap=Vector2.Distance(body,p)/Max(1,radius);
        float alpha=SmoothStep(0,1,InverseLerp(.5f,1.55f,gap));
        if(job==j)alpha=Max(.4f,alpha);
        GUI.color=new Color(tint.r,tint.g,tint.b,tint.a*alpha);
        GUIUtility.ScaleAroundPivot(Vector2.one*(scale*.78f),p);
        StatusIcon(p,icon,alpha);
        GUI.color=tint;
        GUI.matrix=old;
        float progress=job==j?Clamp01(elapsed):Done(j);
        if(progress>0){
            GUIUtility.ScaleAroundPivot(Vector2.one*(scale*.9f),p);
            float y=p.y+31;
            Pill(Box(p.x,y+2,68,15),HudShadow,8);
            Pill(Box(p.x,y,68,15),Milk,8);
            Pill(Box(p.x,y,64,11),HudNavy,6);
            float width=62*progress;
            Pill(new(p.x-31,y-4.5f,width,9),Tint("86ed20"),Min(4.5f,width*.5f));
        }
        GUI.matrix=old;
    }
    void WorkMarks(){
        var feet=Project(player.Position);
        var head=Project(player.Position,2.1f);
        for(int i=0;i<Count;i++){
            if(s.dirt[i]!=0)
                for(int j=i*3;j<i*3+3;j++)CleaningMark(j,feet,head);
            if(s.rank[WC(i/3)]==0)continue;
            Vector2 wc=Project(PaperDrop(i),.06f);
            if(HudStage>0&&Grow(CompassBox,22).Contains(wc))wc.y=CompassBox.y-27;
            if(s.stock[i]==0)StatusIcon(wc,19);
            else if(toCabins[i].left<=0&&OnBeach(wc)&&Near(player.Position,PaperDrop(i),3.4f))NumberLine(Box(wc.x,wc.y,51,25),s.stock[i]+"/"+cast.economy.customersPerToiletPaperPack,Face.Stars);
        }
        if(DepotOpen){
            var rack=Project(depot,.6f);
            if(OnBeach(rack,41))Caption(Box(rack.x,rack.y,78,24),"Rulo "+s.rolls+"/"+CarryLimit,17,HudNavy,2,Milk);
        }
    }
    void MoveHelp(){
        if(held){
            Vector2 b=new(drag.x/ui,h-drag.y/ui);
            Vector2 d=Vector2.ClampMagnitude((Vector2)Input.mousePosition-drag,55*ui)/ui;d.y*=-1;
            Pill(Box(b.x,b.y,102,102),new Color(1,1,1,.36f),51);
            Pill(Box(b.x+d.x,b.y+d.y,41,41),Color.white,21);
        }else if(s.served==0&&!Guided){
            Vector2 b=new(coast.x+84,coast.yMax-323);
            Pill(Box(b.x,b.y,145,81),new Color(.55f,.28f,.08f,.12f),41);
            Vector2 Path(float a)=>b+new Vector2(55*Cos(a),-24*Sin(2*a));
            SpriteRegion(Box(b.x,b.y,123,61),240,701,123,61);
            Vector2 hand=Path(Time.time*2.1f);
            SpriteRegion(Box(hand.x+16,hand.y+20,45,47),88,707,45,47);
        }
    }
    void SceneMarks(Mission m){
        if(Event.current.type!=EventType.Repaint)return;
        if(!Guided){
            PlotMarks(m);
            CrownMarks();
            WorkMarks();
            RecycleMarks();
            TowelMarks();
            BinProgress();
            EventMarks();
            if(offerLive&&RegionOf(offerGate)==Region&&rocketArt){
                var pos=Project(Pad(offerGate),1.2f);
                Art(Box(pos.x,pos.y,55,55),rocketArt,79,179,155,181);
            }
            if(s.served==0||counters[0].timer>0&&!clerk){
                var b=Project(desk+Vector2.down*.89f,.53f)+new Vector2(1,4);
                SpriteRegion(Box(Round(b.x),Round(b.y),168,82),173,604,168,82);
                if(counters[0].timer>0)Pill(new(b.x-54,b.y+32,108*Clamp01(counters[0].timer),7),Ocean,4);
                SpriteRegion(new(Round(b.x)-21,Round(b.y)-66,36,32),235,580,36,32);
            }
            if(clerk)for(int i=0;i<Lanes;i++){
                var lane=counters[i];
                var b=Project(Line(0,i),1.32f);
                if(lane.timer<=0||!OnBeach(b,34))continue;
                float width=Min(61,Abs(Project(Line(0,i)+Vector2.right,1.32f).x-b.x)*1.12f);
                Pill(Box(b.x,b.y,width+6,14),Milk,7);
                Pill(Box(b.x,b.y,width,9),HudNavy,5);
                float fill=width*Clamp01(lane.Progress(DeskSeconds));
                Pill(new(b.x-width/2,b.y-4.5f,fill,9),Ocean,Min(4,fill/2));
            }
            if(guideUntil>Time.time)Guide(route??m.point);
            else if(CoralOpen&&Waste.held>0&&!OnBeach(Project(RecycleDrop,2.4f),25))Guide(RecycleDrop);
            else if(s.trip.carry||s.trip.delivered==5)return;
            else if(towelGuest!=null)Guide(TowelGoal);
            else if(Expanded&&!East&&Tier(3)==0&&m.icon==5)Guide(m.point);
        }
        var marker=Project(player.Position,2.425f);
        SpriteRegion(Box(Round(marker.x)+1,Round(marker.y),32,26),240,472,32,26);
        MoveHelp();
    }
}
}
