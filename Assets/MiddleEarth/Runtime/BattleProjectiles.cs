using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class CampaignView {
        struct Volley {
            public MapPoint From,To;
            public Weapon Weapon;
            public float Age,Flight;
            public int Count;
        }
        Campaign volleyCampaign;
        readonly Dictionary<Battalion,int> seenVolleys=new Dictionary<Battalion,int>();
        readonly List<Volley> volleys=new List<Volley>();
        readonly List<(MapPoint at,Weapon weapon,float delay)> battleCues=new List<(MapPoint,Weapon,float)>();
        readonly List<Vector3> projectileTrail=new List<Vector3>(4);

        void UpdateBattleProjectiles(){
            if(campaign==null||campaign!=volleyCampaign||zoom>.23f){
                volleyCampaign=campaign;seenVolleys.Clear();volleys.Clear();battleCues.Clear();
                if(campaign==null||zoom>.23f)return;
            }
            float elapsed=clockPaused?0:Time.unscaledDeltaTime;
            for(int i=volleys.Count-1;i>=0;i--){
                Volley volley=volleys[i];
                volley.Age+=elapsed;
                if(volley.Age>volley.Flight+.32f)volleys.RemoveAt(i);
                else volleys[i]=volley;
            }
            if(seenVolleys.Count>2048)seenVolleys.Clear();
            if(clockPaused)return;
            for(int i=battleCues.Count-1;i>=0;i--){
                var cue=battleCues[i];
                cue.delay-=elapsed;
                if(cue.delay>0){battleCues[i]=cue;continue;}
                PlayBattleCue(cue.weapon,cue.at);
                battleCues.RemoveAt(i);
            }
            foreach(Host army in campaign.Hosts)foreach(Battalion unit in army.Units.Battalions){
                if(unit.Order==null||focus.Distance(unit.Order.Position)>zoom*2+.32)continue;
                Weapon weapon=army.Units.Kits[unit.Kit].Weapon;
                bool known=seenVolleys.TryGetValue(unit,out int previous);
                if(known&&previous==unit.AttackBeat)continue;
                seenVolleys[unit]=unit.AttackBeat;
                if(!known||!unit.Firing)continue;
                bool ranged=UnitPixelArt.RangedWeapon(weapon);
                float release=BattleTiming.Release(weapon);
                battleCues.Add((ranged?unit.Order.Position:unit.Aim,weapon,release));
                if(!ranged)continue;
                double metres=unit.Order.Position.Distance(unit.Aim)*WorldMap.MetresPerMapUnit;
                volleys.Add(new Volley{
                    From=unit.Order.Position,To=unit.Aim,Weapon=weapon,Age=-release,
                    Flight=BattleTiming.Flight(weapon,metres),
                    Count=Mathf.Clamp(unit.Strength/2,1,5)
                });
            }
        }

        void DrawBattleProjectiles(Matrix4x4 toEye,float width){
            foreach(Volley volley in volleys){
                Vector3 from=Relative(volley.From)+Vector3.up*(1.7f*Metre);
                Vector3 to=Relative(volley.To)+Vector3.up*(.95f*Metre);
                Vector3 forward=to-from;
                Vector3 across=Vector3.Cross(Vector3.up,forward).normalized*Metre;
                float arch=volley.Weapon==Weapon.Crossbow?2:volley.Weapon==Weapon.Bow?5:6;
                float bend=Mathf.Min(arch,forward.magnitude/Metre*.085f)*Metre;
                bool stone=volley.Weapon==Weapon.Sling||volley.Weapon==Weapon.Boulder;
                Color ink=stone?new Color(.72f,.73f,.61f,.93f):new Color(.97f,.88f,.66f,.96f);
                for(int i=0;i<volley.Count;i++){
                    float t=(volley.Age-i*.064f)/volley.Flight;
                    if(t<0||t>1)continue;
                    float trail=stone?.025f:Mathf.Min(.18f,1.8f*Metre/Mathf.Max(Metre,forward.magnitude));
                    projectileTrail.Clear();
                    for(int j=0;j<4;j++){
                        float progress=Mathf.Max(0,t-trail*(3-j)/3);
                        Vector3 point=Vector3.Lerp(from,to,progress)+Vector3.up*(4*bend*progress*(1-progress));
                        point+=across*((i-(volley.Count-1)*.5f)*Mathf.Lerp(1.33f,.56f,progress));
                        projectileTrail.Add(point);
                    }
                    DrawRouteRibbon(projectileTrail,ink,toEye,width*(stone?.65f:.49f));
                }
            }
        }
    }
}