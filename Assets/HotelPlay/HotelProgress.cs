using System.Collections.Generic;
using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        [System.Serializable] sealed class Requirement { public string id; public int level; }
        [System.Serializable] sealed class Rule { public string id; public int rank; public bool anyOf; public Requirement[] needs; }
        [System.Serializable] sealed class Graph { public Rule[] rules; }
        readonly Dictionary<(string,int),Rule> limits=new();
        readonly Dictionary<string,int> ranks=new();

        void LoadLimits()
        {
            var graph=JsonUtility.FromJson<Graph>(Resources.Load<TextAsset>("HotelProgress").text);
            foreach(var rule in graph.rules) limits.Add((rule.id,rule.rank),rule);
        }
        void UpdateRanks()
        {
            ranks["Hotel"]=Level-1;
            ranks["Parking"]=data.parking?1:0;
            for(int i=0;i<baths.Length;i++) {
                ranks[$"Zone_{i+1}"]=i<data.zones?1:0;
                ranks[baths[i].id]=baths[i].info.open?1:0;
            }
            foreach(var p in posts) ranks[p.costs.Id]=p.save.rank;
            foreach(var r in rooms) ranks[r.rates.Id]=r.state==Status.Locked?0:r.data.tier+1;
        }

        bool Permitted(string id,int rank)
        {
            if(!limits.TryGetValue((id,rank),out var rule)) return false;
            foreach(var req in rule.needs) {
                bool met=ranks[req.id]>=req.level;
                if(met==rule.anyOf) return met;
            }
            return !rule.anyOf;
        }
        bool Renovate(Room r) => !r.data.pending && r.state!=Status.Locked && r.data.tier<2 &&
            (r.data.paid>0 || Permitted(r.rates.Id,r.data.tier+1));
        bool StorageOpen => baths[0].info.open || data.carriedBefore || data.carrying>0 || data.zones>1;
        bool ParkingAvailable => data.parkingPaid>0 || Permitted("Parking",0);
    }
}
