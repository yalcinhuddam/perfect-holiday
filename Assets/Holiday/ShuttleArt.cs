using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    const string SeaGreen="00b9ac",DarkGlass="154469",Rubber="212943";
    static readonly string[] bagTint={"f9564d","20b9d1","ff6099","ffaf26","f85642"};
    Transform shuttle,barrier,luggage;
    readonly Transform[] stationDoors=new Transform[2],vanDoors=new Transform[2],rims=new Transform[2],rack=new Transform[5];
    static readonly Vector3 vanOrigin=new(-1.14f,0,57.4f);
    Transform BagModel(Transform parent,int index){
        var root=Node(parent,travelNames[index],Vector3.zero);
        var f=new Forms();
        string hue=bagTint[index];
        if(index==2){
            f.Ring(Vector3.zero,.405f,.136f,hue);
            f.Rod(P(.33f,0,0),P(.42f,.42f,0),.104f,hue,.08f);
            f.Ball(P(.41f,.4f,0),P(.153f,.14f,.13f),hue);
            f.Rod(P(.5f,.42f,0),P(.68f,.31f,0),.091f,Cream,.042f);
            f.Ball(P(.667f,.31f,0),P(.059f,.056f,.065f),Navy);
            for(int k=-1;k<=1;k+=2){
                f.Ball(P(.45f,.452f,k*.118f),Vector3.one*.027f,Navy);
                f.Ball(P(0,.1f,k*.41f),P(.23f,.086f,.114f),"ff96be");
            }
        }else if(index==4){
            f.Rod(P(0,-.48f,0),P(0,.67f,0),.04f,Oak);
            for(int k=0;k<10;k++){
                var dir=Radial(Tau*k/10);
                f.Rod(P(0,.6f,0)+dir*.046f,P(0,-.31f,0)+dir*.177f,.041f,k%2==0?hue:Cream,.088f);
            }
            f.Disc(0,.04f,0,.164f,.1f,Gold);
            f.Ball(P(0,.66f,0),Vector3.one*.075f,Sun);
        }else{
            bool box=index==1;
            if(index==0){
                f.B(0,-.07f,0,1.08f,.55f,.58f,hue,.21f);
                f.B(0,-.06f,-.29f,.51f,.32f,.066f,"ff9059");
                f.Ring(P(0,.23f,0),.242f,.044f,Wood,Rot(90));
                for(int k=-1;k<=1;k+=2)f.B(k*.32f,-.075f,-.292f,.093f,.55f,.046f,Cream);
                Flower(f,P(0,-.025f,-.34f),.158f);
                Finish(f,root);return root;
            }
            f.B(0,0,0,.86f,.59f,.53f,hue,.12f);
            f.B(0,.29f,0,.9f,.114f,.565f,box?Ice:Honey,.083f);
            f.B(0,-.245f,0,.87f,.09f,.54f,box?DarkGlass:Wood,.081f);
            for(int k=-1;k<=1;k+=2){
                f.B(.23f*k,.012f,-.268f,.07f,.51f,.04f,box?Cream:Oak);
                f.B(.15f*k,.403f,0,.052f,.178f,.08f,Cream);
                f.B(.23f*k,.09f,-.3f,.092f,.106f,.044f,Gold);
            }
            f.B(0,.49f,0,.35f,.067f,.087f,box?Navy:Wood);
            if(!box){
                for(int k=-1;k<=1;k+=2)f.Ball(P(k*.28f,-.302f,0),P(.08f,.075f,.096f),Rubber);
                f.Block(P(0,.12f,-.288f),P(.219f,.171f,.04f),SeaGreen,.02f,Rot(0,0,-15));
            }
        }
        Finish(f,root);
        return root;
    }
    void BuildTransfer(Transform parent){
        var station=Node(parent,"Mercan • transfer",Vector3.zero);
        var f=new Forms();
        for(int i=0;i<17;i++)
            f.B(0,-.102f,51.8f+i*.515f,7.44f,.2f,.51f,i%3==0?"efb866":"e6a450",.038f);
        f.B(17,-.205f,57.45f,29.6f,.3f,3.87f,"cb8944",.06f);
        for(int plank=0;plank<55;plank++)
            f.B(4+plank*.517f,-.048f,57.45f,.508f,.076f,3.81f,plank%3==0?"efb866":"e6a450",.025f);
        for(int side=-1;side<=1;side+=2){
            f.B(17.8f,.06f,57.45f+side*1.88f,28.45f,.16f,.13f,Cream);
            for(int j=0;j<14;j++){
                float x=4.4f+j*2.06f;
                f.Disc(x,-.075f,57.45f+side*1.94f,.17f,1.35f,Wood);
                f.Disc(x,.6f,57.45f+side*1.94f,.18f,.128f,Sun);
            }
        }
        for(int j=0;j<2;j++){
            int k=2*j-1;
            for(int i=0;i<4;i++){
                float z=52.45f+i*2.29f;
                f.Disc(k*3.55f,.36f,z,.151f,1.32f,Wood);
                f.Disc(k*3.55f,1,z,.17f,.127f,Cream);
                f.Disc(k*3.55f,.85f,z,.164f,.083f,SeaGreen);
                if(i<3&&(k<0||i!=1))f.Rod(P(k*3.55f,.75f,z),P(k*3.55f,.75f,z+2.29f),.056f,Cream);
            }
            stationDoors[j]=Node(station,"Giriş",P(k*2.175f,0,52.42f));
            var gate=new Forms();
            gate.B(0,.55f,0,2.75f,.18f,.14f,Oak);
            for(int b=-3;b<=3;b++)gate.B(.384f*b,.49f,0,.28f,.88f,.126f,b%2==0?SeaGreen:"069a9d");
            gate.B(0,.98f,0,2.86f,.105f,.205f,Cream);
            Finish(gate,stationDoors[j]);
        }
        f.B(3.24f,.6f,55.47f,.37f,1.2f,.4f,Sun);
        barrier=Node(station,"Bariyer",P(3.24f,1.12f,55.47f));
        var arm=new Forms();
        for(int j=0;j<10;j++)arm.B(0,0,.18f+j*.36f,.14f,.2f,.36f,j%2==0?Coral:Cream);
        Finish(arm,barrier);
        Finish(f,station);
        shuttle=Node(station,"Mercan Ekspresi",vanOrigin);
        var body=new Forms();
        body.B(0,.79f,0,6.24f,1.01f,2.6f,SeaGreen,.42f);
        body.B(0,1.35f,0,6.2f,.24f,2.57f,Sun,.35f);
        body.B(0,1.99f,0,6.12f,1.27f,2.51f,Cream,.36f);
        body.B(0,2.73f,0,6.45f,.29f,2.79f,"fff9e8",.35f);
        body.B(0,2.92f,0,5.74f,.16f,1.96f,Wood,.23f);
        body.B(0,3.04f,.83f,5.68f,.13f,.087f,Gold);
        body.B(3.06f,1.99f,0,.119f,1.02f,2.02f,DarkGlass,.057f);
        body.B(3.16f,.53f,0,.24f,.24f,2.28f,Cream,.102f);
        for(int i=0;i<5;i++){
            rack[i]=Node(shuttle,"Bagaj "+(i+1),P((i-2)*1.09f,i==2?3.19f:i==4?3.52f:3.31f,0));
            if(i==4)rack[i].localRotation=Rot(0,0,-32);
        }
        for(int k=-1;k<=1;k+=2){
            for(int i=0;i<4;i++){
                float x=-2.28f+i*1.08f;
                body.B(x,2,-1.26f*k,.93f,.94f,.11f,DarkGlass,.055f);
                body.B(x,2.33f,-1.32f*k,.75f,.078f,.025f,"66cde2");
                body.B(x,.98f,-1.302f*k,.98f,.057f,.059f,Cream);
            }
            if(k==1){
                body.B(1.12f,1.47f,-1.315f,1.56f,2.1f,.05f,Navy);
                body.B(1.12f,.69f,-1.35f,1.5f,.11f,.057f,"94715b");
                body.B(1.12f,.48f,-1.38f,1.5f,.11f,.079f,Honey);
            }
            body.B(1.12f,.3f,-1.46f,1.75f,.18f,.45f,Oak);
            body.B(2.5f,2,k*1.195f,.8f,.93f,.215f,DarkGlass,.085f);
            body.B(3.101f,.88f,k*.72f,.175f,.345f,.39f,"ffeb91",.085f,Gloss);
            float ax=k<0?-1.94f:2.34f;
            body.Rod(P(ax,.49f,-1.43f),P(ax,.49f,1.43f),.49f,Rubber,-1,24);
            body.Rod(P(ax,.49f,-1.44f),P(ax,.49f,-1.46f),.316f,Cream,-1,24);
            var wheel=rims[(k+1)/2]=Node(shuttle,"Jant",P(ax,.49f,-1.47f));
            var cap=new Forms();
            cap.Rod(Vector3.zero,P(0,0,-.05f),.17f,Sun);
            for(int i=0;i<6;i++)cap.Ball(P(.232f*Cos(i*Tau/6),.232f*Sin(i*Tau/6),0),Vector3.one*.046f,SeaGreen);
            Finish(cap,wheel);
            var panel=vanDoors[(k+1)/2]=Node(shuttle,"Servis kapısı",P(1.12f+.795f*k,.36f,-1.37f));
            var door=new Forms();
            door.B(-k*.39f,1.1f,0,.78f,2.18f,.117f,SeaGreen);
            door.B(-k*.39f,1.59f,-.063f,.64f,1.01f,.076f,DarkGlass);
            door.B(-k*.39f,1,-.074f,.78f,.18f,.05f,Sun);
            door.B(-k*.642f,.68f,-.095f,.063f,.27f,.084f,Cream);
            Finish(door,panel);
        }
        body.B(-1.15f,.87f,-1.33f,.85f,.75f,.078f,Cream);
        Flower(body,P(-1.15f,.85f,-1.4f),.32f);
        Finish(body,shuttle);
        Shadow(shuttle,P(.12f,.04f,-.06f),7.34f,3.49f);
        ResetLuggage();
    }
}
}
