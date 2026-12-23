namespace HotelPlay {
public sealed partial class SunnyBeach {

    static string LoungeTask(int plot,int tier,int task){
        if(Bar(plot))return chores[plot>=9?7:plot,task];
        if(task==0)return tier==1?"Havlu":"Minder";
        if(task==1)return tier==3?"Perde":"Şemsiye";
        return "Sehpa";
    }
}
}
