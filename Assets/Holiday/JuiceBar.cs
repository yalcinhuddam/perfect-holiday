using UnityEngine;
namespace HotelPlay {
public sealed partial class SunnyBeach {

    static void Cup(Forms f,Vector3 p,string color){
        f.Rod(p,p+Vector3.up*.39f,.111f,color,.154f,16,Gloss);
        f.Ring(p+Vector3.up*.39f,.144f,.021f,Ice,count:16);
        f.Rod(p+Vector3.up*.378f,p+P(.098f,.588f,0),.019f,Ice);
        f.Ball(p+P(-.094f,.407f,0),P(.103f,.098f,.034f),Sun);
    }
    GameObject barCollection;
    readonly Vector3[] blenderHomes=new Vector3[PlotCount];
    readonly Transform[] blenders=new Transform[PlotCount];
    Transform BarModel(int tier,int style){
        if(!barCollection)barCollection=Resources.Load<GameObject>("SunnyBars");
        return barCollection.transform.Find(DesignId(tier,style));
    }

    void SetBar(Transform root,int i,int tier,int style){
        var model=Instantiate(BarModel(tier,style),root,false);
        model.name=DesignId(tier,style);
        model.gameObject.SetActive(true);
        int j=i*3;
        // Seat transforms stay in left/right order regardless of the cleanup tasks.
        props[j]=model.Find("Stool");
        props[j+1]=model.Find("Seat");
        props[j+2]=model.Find("Glass");
        drink[i]=props[j+2].gameObject;
        Shadow(root,P(.23f,0,-.08f),5.18f,tier==1?3.6f:4.25f);
        Shadow(root,P(.11f,tier==1?0:.16f,-.071f),4.44f,2.13f);
        var contacts=new Contacts();
        contacts.Add(P(-1.077f,1.294f,0),1.08f,.83f);
        contacts.Add(P(1.077f,1.294f,0),1.08f,.83f);
        blenders[i]=model.Find("Blender");
        blenderHomes[i]=blenders[i].localPosition;
        contacts.Add(blenderHomes[i],.689f,.473f);
        contacts.Add(props[j].localPosition+Vector3.up*.01f,.963f,.71f);
        contacts.Add(props[j+1].localPosition+Vector3.up*.01f,.963f,.71f);
        contacts.Build(this,root);

        // The service rig belongs to the site. Previewing a new kiosk must not
        // restart a pour, rebind the shaker or replace an active Animator.
        if(!pour[i]){
            var b=Instantiate(bartender,transform,false);
            foreach(var script in b.GetComponentsInChildren<MonoBehaviour>(true))if(script)script.enabled=false;
            b.transform.SetLocalPositionAndRotation(root.localPosition+P(0,.453f,.86f),Rot(0,180));
            MatchPlayerHeight(b.transform);
            b.SetActive(true);
            pour[i]=b.GetComponentInChildren<Animator>(true);
            pour[i].enabled=true;
            pour[i].applyRootMotion=false;
        }
        if(serviceAt[i]!=null)serviceAt[i].BindGlass(props[j+2]);
        else if(occupied[i])drink[i].SetActive(false);
        DirtVisual(i);
    }
}
}
