using System.Collections.Generic;
using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        // A cached distance field lets the pointer guide through a door instead of into a wall.
        const int Width=136, Height=156;
        readonly int[] distance = new int[Width*Height];
        readonly Queue<int> fringe = new();
        Vector2 routeGoal=Vector2.positiveInfinity;
        static int Cell(Vector2 point) => Mathf.RoundToInt((point.x+42)*2)+Width*Mathf.RoundToInt((point.y+60)*2);
        static Vector2 Location(int cell) => new((cell%Width)*.5f-42,(cell/Width)*.5f-60);

        void Visit(int index,int cost)
        {
            if(index<0 || index>=distance.Length || distance[index]!=0) return;
            if (!CanStand(Location(index))) { distance[index]=-1;return; }
            distance[index]=cost;
            fringe.Enqueue(index);
        }

        void BuildField(Vector2 target)
        {
            if(routeGoal!=target) {
                System.Array.Clear(distance,0,distance.Length);
                routeGoal=target;
                Visit(Cell(target),1);
                while(fringe.Count>0) {
                    int cell=fringe.Dequeue(), next=distance[cell]+1;
                    Visit(cell-1,next); Visit(cell+1,next);
                    Visit(cell-Width,next); Visit(cell+Width,next);
                }
            }
        }

        bool FindPath(Vector2 from,Vector2 to,List<Vector2> path)
        {
            path.Clear();
            BuildField(to);
            int at=Cell(from);
            if(at<0 || at>=distance.Length || distance[at]<=0) return false;
            while(distance[at]>1) {
                int cost=distance[at]-1;
                if(distance[at+1]==cost) at++;
                else if(distance[at-1]==cost) at--;
                else if(distance[at+Width]==cost) at+=Width;
                else at-=Width;
                path.Add(Location(at));
            }
            path.Add(to);
            return true;
        }

        // Only select currently payable pads. The route field follows doorways.
        void DrawRoute()
        {
            if((Level==8 && data.routeStep>=4 && !data.finished) || !tracking || !CompassReady || CompassIntro || data.pendingLevel || hireTour>0) return;
            Vector2 target=player.Position;
            float best=float.PositiveInfinity;
            foreach(var sign in signs) {
                if(sign.level!=0) continue;
                float distanceToSign=Vector2.Distance(player.Position,sign.at);
                if(distanceToSign<1.2f) continue;
                float score=distanceToSign+(sign.due()>money?100:0);
                if(score>=best) continue;
                target=sign.at;
                best=score;
            }
            if(float.IsPositiveInfinity(best)) return;
            if(best>=100 && till.value>0) target=CashPoint;
            var waypoint=Guide(target);
            if(Near(player.Position,waypoint,.5f)) return;
            var start=ProjectPoint(player.Position,.3f);
            var end=ProjectPoint(waypoint,.3f);
            float angle=Mathf.Atan2(end.y-start.y,end.x-start.x)*Mathf.Rad2Deg;
            Vector2 direction=(end-start).normalized;
            var head=start+direction*(Mathf.Min(56,(end-start).magnitude)+3*Mathf.Sin(Time.time*4));
            Stroke(head-direction*12,angle,25,7,Gold);
            var normal=new Vector2(-direction.y,direction.x);
            Stroke(head-direction*5+normal*5,angle-45,18,6,Gold);
            Stroke(head-direction*5-normal*5,angle+45,18,6,Gold);
        }

        Vector2 Guide(Vector2 target)
        {
            var pos=player.Position;
            if(Near(pos,target,1.6f)) return target;
            BuildField(target);
            int here=Cell(pos);
            for(int i=0;i<8;i++) {
                int closest=here;
                void Consider(int index) {
                    if(distance[index]>0 && (distance[closest]<=0 || distance[index]<distance[closest])) closest=index;
                }
                Consider(here+1);Consider(here-1);Consider(here+Width);Consider(here-Width);
                if(here==closest) break;
                Vector2 test=Location(closest);
                if(!CanStand(Vector2.Lerp(pos,test,.5f)) || !CanStand(Vector2.Lerp(pos,test,.75f))) break;
                here=closest;
            }
            return distance[here]<=1 ? target : Location(here);
        }
    }
}
