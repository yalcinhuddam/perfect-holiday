using System.Collections;
using System.Reflection;
using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        Room designRoom;
        int preview;
        float designAge,returnAge;
        Vector3 startAim,returnAim;
        Quaternion startAngle,returnAngle;
        float startRadius,returnRadius;
        float DesignPan=>shotDuration;
        float PullBack=>shotDuration;
        float startLens,exitLens;
        Shot designShot;
        Vector3 designAim;
        // Orbit around the room instead of cutting through the walls on a 90 degree turn.
        void Orbit(Vector3 from,Quaternion a,float radius,Vector3 to,Quaternion b,float last,float t) {
            float ease=CameraEase(t);
            var rotation=Quaternion.Slerp(a,b,ease);
            var pivot=Vector3.Lerp(from,to,ease);
            view.transform.SetPositionAndRotation(pivot-rotation*Vector3.forward*Mathf.Lerp(radius,last,ease),rotation);
        }

        // The recovered component's methods are empty. Only read its serialized level table.
        static object RoomField(object item,string name) =>
            item.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(item);

        Transform ApplyStyle(Room room,int tier,int style)
        {
            var source=room.root.parent.GetComponent<RoomUpgrader>();
            var levels=(IList)RoomField(source,"itemsToUnlockByLevel");
            Transform chosen=null;
            for(int i=0;i<levels.Count;i++) {
                var choices=(IList)RoomField(levels[i],"upgradeItems");
                for(int j=0;j<choices.Count;j++) {
                    bool show=i==tier && j==style;
                    foreach(GameObject item in (IList)RoomField(choices[j],"objectsToEnable")) {
                        item.SetActive(show);
                        if(show) {
                            chosen=item.transform;
                            chosen.parent.gameObject.SetActive(true);
                        }
                    }
                    if(!show) continue;
                    foreach(var swap in (IList)RoomField(choices[j],"renderersToChange")) {
                        var surface=(Renderer)RoomField(swap,"renderer");
                        var mats=(IList)RoomField(swap,"newMaterials");
                        var slots=new Material[mats.Count];
                        mats.CopyTo(slots,0);
                        surface.sharedMaterials=slots;
                        if(themed) ThemeSurface(surface,slots);
                    }
                }
            }
            return chosen;
        }

        void BeginDesign(Room room)
        {
            dragging=false;
            starTime=0;
            designRoom=room;
            designAge=returnAge=0;
            startAngle=view.transform.rotation;
            startRadius=currentRadius;
            startLens=view.fieldOfView;
            var cameraNode=room.root.Find("UpgradeCamera");
            var source=cameraNode?cameraNode.GetComponent<Cinemachine.CinemachineVirtualCamera>():null;
            designShot=new Shot(source,hallway.offset,53);
            var anchor=room.root.Find("UpgradeCenterRoot");
            designAim=(anchor?anchor.position:World(room.center))+designShot.look;
            startAim=view.transform.position+view.transform.forward*startRadius;
            room.shade.SetActive(false);
            PreviewStyle(0);
        }
        void PreviewStyle(int index)
        {
            preview=index;
            ApplyStyle(designRoom,designRoom.data.tier+1,index);
        }
        int DesignStars(int index) => apk.stars[Band(designRoom.data.tier+1,index)];
        void ConfirmDesign(int index,bool gems=false)
        {
            var room=designRoom;
            if(room==null || !room.data.pending || index<0 || index>2 || index==2 && !Application.isEditor && !gems) return;
            int stars=DesignStars(index);
            room.data.tier++;
            room.data.style=index;
            if(index==2 && !gems) RecordReward("room_upgrade");
            room.data.pending=false;
            returnAge=PullBack;
            returnAngle=view.transform.rotation;
            exitLens=view.fieldOfView;
            returnRadius=designShot.Arm.magnitude;
            returnAim=view.transform.position+view.transform.forward*returnRadius;
            designRoom=null;
            ConfigureInterior(room);
            ShowDirt(room);
            room.shade.SetActive(room.state==Status.Sleeping);
            CompleteProject(room.upgrade,stars,"Oda yenilendi",Project.Remodel);
        }

        Rect Card(int index)
        {
            return new Rect(W/2+(index-1)*105-48,H-270-(index==2 && Level>=3?30:0),96,180+(index==2 && Level>=3?30:0));
        }
        void DesignInput(bool click,Vector2 p)
        {
            designAge+=Time.unscaledDeltaTime;
            float t=designAge/DesignPan;
            Orbit(startAim,startAngle,startRadius,designAim,designShot.Angle,designShot.Arm.magnitude,t);
            view.fieldOfView=Mathf.Lerp(startLens,Lens(designShot.fov),CameraEase(t));
            if(!click || designAge<DesignPan+.32f)return;
            for(int i=0;i<3;i++) {
                var card=Card(i);
                if(!card.Contains(p)) continue;
                if(i==2 && Level>=3 && p.y>=card.yMax-73 && p.y<card.yMax-45) {
                    if(data.gems>=30) {data.gems-=30;ConfirmDesign(i,true);}
                    else OpenShop();
                    return;
                }
                if(p.y<card.yMax-45) PreviewStyle(i);
                else if(i==2)WatchReward(()=>ConfirmDesign(2));
                else ConfirmDesign(i);
                return;
            }
        }
        void DrawDesign()
        {
            TopBar();
            if(designAge<DesignPan)return;
            float y=H/2-199;
            Box(new Rect(0,y,W,80),new Color(.06f,.1f,.2f,.71f),0);
            Label(new Rect(0,y+9,W,22),"UPGRADE ROOM",Color.white,13);
            Box(new Rect(W/2-69,y+33,138,2),Gold);
            Label(new Rect(0,y+36,W,37),"LEVEL "+(designRoom.data.tier+2),Color.white,24);
            for(int i=0;i<3;i++) {
                bool premium=i==2;
                var r=Card(i);
                float t=Mathf.Clamp01((designAge-DesignPan-.04f*i)/.24f);
                if(t<=0)continue;
                r.y+=(1-t)*(1-t)*180-9*Mathf.Sin(Mathf.PI*t);
                float x=r.center.x,b=r.yMax;
                int tier=designRoom.data.tier;
                bool hasGems=premium && Level>=3;
                if((tier==0 && !hasGems || tier==1 && (hasGems || !premium))
                   && DesignStars(i)==(tier==0?3:5) && apk.rent[Band(tier+1,i)]==(tier==0?30:50)+(premium?10:0)) {
                    var texture=ScreenArt(tier==0?"StyleTwo":"StyleThree");
                    float top=hasGems?420:448;
                    Art(new Rect(r.x-2,r.y-2,r.width+4,r.height+4),texture,
                        25+105*i,top,100,632-top);
                    if(i==preview)Box(new Rect(x-23,r.yMax+3,46,3),Lime,2);
                    continue;
                }
                if(premium && Level>=3)b-=30;
                Color fill=premium?new Color(.52f,.22f,.88f):new Color(.83f,.88f,.96f);
                Box(new Rect(r.x,r.y+4,r.width,r.height),Shadow,11);
                Box(r,i==preview?Lime:premium?Gold:Color.white,11);
                Box(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),fill,9);
                GUI.DrawTexture(new Rect(r.x+3,r.y+3,r.width-6,81),
                    cast.roomPreviews[designRoom.data.tier*3+i],ScaleMode.ScaleToFit);
                var lens=new Vector2(r.xMax-10,r.y+10);
                Dot(lens,24,Color.white);Dot(lens,20,premium?Gold:Sky);
                Dot(lens-Vector2.one*1.5f,11,Color.white);Dot(lens-Vector2.one*1.5f,7,premium?Gold:Sky);
                Stroke(lens+Vector2.one*4,45,6,3,Color.white);
                var badge=premium?new Color(.36f,.11f,.74f):new Color(.58f,.68f,.83f);
                for(int k=0;k<2;k++) {
                    var pt=new Vector2(x+(k==0?-17:17),b-75);
                    Box(new Rect(pt.x-15,b-91,30,34),badge,6);
                    GUI.DrawTexture(Center(pt-Vector2.up*11,21),k==0?cast.star:cast.bank);
                    int mult=apk.rent[Band(designRoom.data.tier+1,i)]/apk.rent[0];
                    string value=k==0?"+"+DesignStars(i):"x"+mult;
                    Label(Center(pt+Vector2.up*9,29),value,Ink,13);
                    Label(Center(pt+Vector2.up*8,29),value,Color.white,13);
                }
                if(premium && Level>=3) {
                    Button(new Rect(x-34,b-41,68,27),"  30",Sky,14);
                    GUI.DrawTexture(Center(new Vector2(x-18,b-27),18),cast.gem);
                    b+=30;
                }
                var buy=new Rect(x-34,b-39,68,31);
                Box(buy,premium?(Application.isEditor?Gold:Color.gray):new Color(.43f,.82f,.09f),9);
                Label(buy,premium?(Application.isEditor?"GET · TEST":"LOCKED"):"GET",Color.white,premium?11:17);
            }
        }
    }
}
