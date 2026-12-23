using UnityEngine;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    GameObject loungerCollection;
    readonly GameObject[] freshDrink=new GameObject[PlotCount];
    readonly CurtainPair[] curtains=new CurtainPair[PlotCount];

    static string DesignId(int tier,int style){
        if(tier<=1)return "Level1";
        return (style==2?"Premium":style==1?"Lagoon":"Level")+tier;
    }
    Transform LoungerModel(int tier,int style){
        if(!loungerCollection)loungerCollection=Resources.Load<GameObject>("SunnyLoungers");
        return loungerCollection.transform.Find(DesignId(tier,style));
    }
    void SetLounger(Transform root,int i,int tier,int style){
        int j=i*3;
        string id=DesignId(tier,style);
        var model=Instantiate(LoungerModel(tier,style),root,false);
        model.name=id;
        model.gameObject.SetActive(true);
        props[j]=model.Find("Bed");
        props[j+1]=model.Find("Shade");
        var fruit=model.Find("Drink");
        freshDrink[i]=fruit?fruit.gameObject:null;
        curtains[i]=tier==3?new CurtainPair(model):null;
        var table=model.Find("Table").localPosition;
        var tray=props[j+2]=Node(root,"Sehpa",table);
        var mess=new Forms();
        mess.Disc(0,.028f,0,.301f,.057f,Ice);
        Cup(mess,P(-.046f,.064f,0),Coral);
        Finish(mess,tray);
        // The clip faces -Z. Rotate around its hips, centering on the imported pillow.
        var pillow=model.Find("Pillow");
        pillows[i]=pillow;
        pillowHomes[i]=pillow.localPosition;
        float along=tier==2 ? -.254f : -.32f;
        var hips=P(.077f,1.215f,1.522f);
        var seat=P(pillow.localPosition.x,1.008f,along);
        var pitch=Quaternion.Euler(-4f,0,0);
        rest[i]=Node(root,"Rest point",seat-pitch*hips);
        rest[i].localRotation=pitch*Rot(0,180);
        if(occupied[i]){
            var sleeping=trips.Find(t=>t.plot==i&&t.stage==4);
            if(sleeping!=null)LayDown(i,sleeping.guest);
        }
        if(tier>1)Shadow(root,P(.24f,0,-.12f),5.55f,4.49f);
        float y=tier==1?0:.165f;
        Shadow(root,P(.16f,y,-.085f),tier>1?3.24f:2.39f,3.56f);
        Shadow(root,P(table.x,y,table.z),1.22f,1.07f);
        var contacts=new Contacts();
        for(int s=-1;s<=1;s+=2){
            contacts.Add(P(.55f*s,y+.012f,-1.08f),.56f,.478f);
            contacts.Add(P(.55f*s,y+.012f,1.08f),.56f,.478f);
        }
        contacts.Add(P(.3f,y+.013f,-.217f),2.56f,3.4f);
        contacts.Add(P(.167f,y+.012f,.733f),3.033f,1.938f);
        contacts.Build(this,root);
        DirtVisual(i);
    }

    readonly Transform[] pillows=new Transform[PlotCount];
    readonly Vector3[] pillowHomes=new Vector3[PlotCount];

    void LayDown(int plot,HotelActor guest){
        guest.Sleep(rest[plot]);
        var pillow=pillows[plot];
        // Small adjustments for cushion thickness, bolster profile and hair volume.
        var shift=pillow.parent.name switch {
            "Level2"=>P(0,-.036f,.129f),
            "Lagoon2"=>P(0,-.047f,.135f),
            "Premium2"=>P(0,-.061f,.154f),
            "Level3"=>P(0,-.063f,.109f),
            "Lagoon3"=>P(0,-.010f,.007f),
            "Premium3"=>P(0,-.050f,.048f),
            _=>P(0,-.014f,.014f)
        };
        shift+=guest.name switch {
            "Daisy" when pillow.parent.name=="Level3"=>P(0,-.111f,.062f),
            "Daisy" when pillow.parent.name=="Lagoon3"=>P(0,-.097f,.10f),
            "Wave" when pillow.parent.name=="Lagoon3"=>P(0,-.035f,.035f),
            "Wave" when pillow.parent.name=="Level3"=>Vector3.zero,
            "Daisy"=>P(0,-.063f,.069f),
            "Wave"=>P(0,-.011f,.009f),
            _=>Vector3.zero
        };
        pillow.localPosition=pillowHomes[plot]+shift;
    }

    // The roof stays attached. Only the two Blender shape keys and cords
    // respond to the existing umbrella job, for both the player and staff.
    sealed class CurtainPair {
        readonly SkinnedMeshRenderer left,right;
        readonly Transform leftTie,rightTie;
        float previous=-1;
        public CurtainPair(Transform model){
            left=model.Find("DrapeL").GetComponent<SkinnedMeshRenderer>();
            right=model.Find("DrapeR").GetComponent<SkinnedMeshRenderer>();
            leftTie=model.Find("TieL");rightTie=model.Find("TieR");
        }
        public Vector3 NearestTie(Vector3 from){
            var l=leftTie.position;
            var r=rightTie.position;
            return (l-from).sqrMagnitude<(r-from).sqrMagnitude?l:r;
        }
        public void SetLoose(float amount){
            if(previous==amount)return;
            previous=amount;
            Gather(left,leftTie,-1,Mathf.SmoothStep(0,1,amount*1.35f));
            Gather(right,rightTie,1,Mathf.SmoothStep(0,1,(amount-.25f)*1.34f));
        }
        static void Gather(SkinnedMeshRenderer cloth,Transform cord,int side,float weight){
            cloth.SetBlendShapeWeight(0,weight*100);
            float t=Mathf.SmoothStep(0,1,weight*2);
            cord.localPosition=Vector3.Lerp(P(side*1.34f,1.078f,.105f),P(side*1.473f,.582f,.185f),t);
            cord.localScale=Vector3.one*(1-t*.34f);
        }
    }
}
}
