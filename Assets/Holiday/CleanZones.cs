using UnityEngine;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // The 40 degree game camera foreshortens the depth axis. Use the same
    // ground footprint for the icon and the player's feet.
    const float CleanRadius=.54f, CleanDepth=.84f, CleanHeight=.086f;

    int CleaningZone(Vector2 feet){
        int closest=-1;
        float reach=CurrentSkills.CleanReach,best=reach*reach;
        for(int j=0;j<Count*3;j++){
            if(!Needs(j))continue;
            var d=feet-Job(j);
            d.x/=CleanRadius;d.y/=CleanDepth;
            if(d.sqrMagnitude<=best){best=d.sqrMagnitude;closest=j;}
        }
        return closest;
    }
}
}
