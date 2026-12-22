using UnityEngine;
using static UnityEngine.Mathf;
namespace HotelPlay {
public sealed partial class SunnyBeach {

    static Vector3 Radial(float a)=>P(Sin(a),0,Cos(a));
    static void Flower(Forms f,Vector3 p,float size){
        var tilt=Rot(-42);
        for(int k=0;k<5;k++){
            var rot=tilt*Rot(0,k*72);
            f.Ball(p+rot*P(0,0,size*.52f),P(.39f,.2f,.58f)*size,k%2==0?"ff403b":"ff5a3c",rot*Rot(-19),8,5);
        }
        f.Rod(p,p+tilt*Vector3.up*.65f*size,.058f*size,Sun);
        f.Ball(p+tilt*Vector3.up*.68f*size,Vector3.one*.14f*size,"ffee74",sides:8,rings:5);
    }
    static void Frond(Forms f,Vector3 basePoint,float angle,float length,float lift,float fall,float width,string tint){
        var dir=Radial(angle);
        var across=Radial(angle-PI/2);
        Color green=Forms.Dye(tint);
        // Curved midrib and paired cut-outs. Darker at the crown and under the folds.
        for(int k=0;k<=16;k++){
            float u=k/16f;
            float slope=lift-2*u*fall;
            Vector3 center=basePoint+length*(u*dir+Vector3.up*(lift*u-fall*u*u));
            float span=width*Pow(Max(.001f,Sin(u*PI)),.62f);
            for(int j=-2;j<=2;j++){
                float v=j*.5f;
                float notch=Abs(j)==2&&(k==7||k==11||k==14)?.75f:1;
                var p=center+across*(span*v*notch)-Vector3.up*span*(.47f*v*v+.055f*Abs(v));
                var normal=(Vector3.up-slope*dir).normalized+across*(v*1.64f);
                f.Point(p,normal,Color.Lerp(Forms.Dye("326c25"),green,Clamp01(u*2.6f)),
                    (j==0?1.08f:1-.117f*Abs(v))*(.89f+.15f*u));
            }
            if(k>0)f.Join(f.Count-10,5,false);
        }
    }
    void CoconutPalm(Transform r,float x,float z,float h){
        var tr=Node(r,"Coconut palm",P(x,0,z));
        var f=new Forms();
        // Keep foreground fronds clear of the stock shelf and cabin lights.
        float lean=Sign(x)*(z < -8f ? 1.23f : .72f);
        float seed=Sin(x*8+z*9);
        Vector3 Trunk(float u)=>P(lean*Sin(u*1.96f),h*.79f*u,.26f*u);
        for(int k=0;k<8;k++){
            float u=k/8f;
            var a=Trunk(u);var b=Trunk(u+.125f);
            f.Rod(a-Vector3.up*.055f,b,.31f-u*.15f,k%2==0?"d98946":"e69250",.274f-u*.14f,12,Grain);
            f.Rod(b-Vector3.up*.055f,b,.27f-u*.14f,"ae5c2d",.26f-u*.14f);
        }
        var top=Trunk(1);
        for(int k=0;k<9;k++){
            float t=seed*.28f+Tau*k/9;
            bool high=k%3==1;
            float front=Max(0,-Cos(t));
            float length=h*(high?.328f:.459f)*(1-front*front*.455f);
            Frond(f,top,t,length,high?1.63f:1.09f,high?1.31f:1.376f-front*.296f,
                  h*(high?.102f:.118f),high?"a9dd33":k%3==0?"61ae23":"90c933");
        }
        for(int k=0;k<5;k++)
            f.Ball(top+Radial(k*Tau/5)*.366f-P(0,.41f+k%2*.159f,.157f),P(.25f,.269f,.25f),k%2==0?"d4be2c":"ebce49",Rot(k*27),12,7,Gloss);
        for(int i=0;i<3;i++){
            var p=P(i==1?.55f:-.53f,.15f,(i-1)*.38f);
            f.Ball(p,P(.36f,.25f,.39f),i==1?"c5977e":"ae9183",Rot(13,i*46,14),7,4);
        }
        for(int i=0;i<12;i++){
            float t=seed+i*Tau/12;
            var rot=Rot(0,t*Rad2Deg)*Rot(-32-i%3*12);
            f.Ball(P(0,.046f,0)+rot*P(0,0,.518f),P(.212f,.117f,.542f),i%2==0?"56932b":"92bf32",rot,8,5);
        }
        Flower(f,P(-Sign(x)*.31f,.717f,-.69f),.359f);
        Finish(f,tr);
        Shadow(tr,P(.28f,0,-.07f),3.3f,2.3f);
        Shadow(tr,P(.98f,0,-.49f),3.15f,1.94f);
    }
    static void Star(Forms f,Vector3 p,float t){
        f.Ball(p,P(.125f,.076f,.125f),"ff753e");
        for(int k=0;k<5;k++){
            var dir=Radial(k*Tau/5+t);
            f.Rod(p+dir*.06f,p+dir*.34f,.09f,"ff793d",.024f,8);
            f.Ball(p+dir*.15f+Vector3.up*.058f,P(.025f,.018f,.025f),"ffbb78",sides:6,rings:4);
        }
    }
    void Landscape(Transform root,bool east){
        var f=new Forms();
        // Continue the existing path up to the cashier, keeping the counter bay clear.
        int firstStone=east?0:CeilToInt((CounterZ+2.2f+2.3f)/1.19f);
        for(int i=firstStone;i<7;i++){
            f.Block(P(.06f*Sin(i*3),.01f,-2.3f+i*1.19f),P(1.32f+.12f*Cos(i*4),.075f,.69f),
                    "ffe9bf",.32f,Rot(0,7*Sin(i*2)),edge:.035f);
        }
        // Keep the channel between the two beaches clear.
        CoconutPalm(root,east?6.4f:-6.4f,-8.53f,2.92f);
        for(int s=-1;s<=1;s+=2){
            CoconutPalm(root,s*5.55f,8.84f,4.28f);
            Star(f,P(s*3.1f,.066f,-8.01f+s*.53f),s*1.7f);
            Star(f,P(s*5.95f,.066f,2.87f),s*.45f);
            if(s<0)Star(f,P(-2.63f,.066f,5.41f),s*.35f);
            Shell(f,P(s*2.55f,.095f,-9.28f),.56f,Rot(-83,s*32));
        }
        Finish(f,Node(root,"Path and shells",Vector3.zero));
        var contacts=new Contacts();
        for(int i=firstStone;i<7;i++)contacts.Add(P(.088f,.017f,-2.37f+i*1.19f),1.861f,1.094f);
        contacts.Build(this,root);
        var rings=new Forms();
        for(int side=-1;side<=1;side+=2){
            if(east)rings.Ring(P(side*3.8f,-.29f,-10.98f),.54f,.155f,Coral,Rot(4,12),Ice);
            if(side>0)continue;
            rings.Ring(P(east?9.8f:-9.8f,-.29f,3.7f),.5f,.165f,Coral,Rot(5,31),Cream);
        }
        Finish(rings,Node(tide,"Rescue rings",P(east?Span:0,0,0)));
    }
    static void Bollard(Forms f,float x,float z){
        f.Disc(x,.28f,z,.133f,.87f,"bb7035",12,Grain);
        f.Disc(x,.708f,z,.143f,.1f,Cream,16);
        for(int j=0;j<2;j++)f.Ring(P(x,.36f+j*.078f,z),.139f,.043f,"ffdb91",Rot(0,0,5),count:12);
    }
    void PlotStakes(Transform r){
        var f=new Forms();
        for(int s=-1;s<=1;s+=2){
            f.B(s*1.76f,.038f,0,.045f,.046f,2.8f,Oak);
            f.B(0,.038f,s*1.4f,3.5f,.046f,.045f,Oak);
            for(int k=-1;k<=1;k+=2){
                f.Disc(s*1.76f,.135f,k*1.4f,.109f,.27f,Wood,12);
                f.Disc(s*1.76f,.275f,k*1.4f,.11f,.05f,Honey,12);
            }
        }
        Finish(f,r);
    }
}
}
