using System;
using UnityEngine;

namespace MiddleEarth {
    enum CaptainStance { Guard, Hold, Pursue }

    public sealed partial class Campaign {
        const double CaptainReach=.32;
        const int RegroupMorale=55;

        bool CommandsGroup(Host army,CommandGroup group)=>Controls(army)&&group!=null&&army.Units.Groups.Contains(group);

        internal bool SetCaptainStance(Host army,CommandGroup group,CaptainStance stance){
            if(!CommandsGroup(army,group))return false;
            group.Stance=stance;
            if(stance!=CaptainStance.Pursue){
                foreach(Battalion unit in army.Units.Battalions)
                    if(unit.Group==group&&unit.CaptainAdvance){
                        unit.Order.SetRoute(Array.Empty<MapPoint>());
                        unit.CaptainAdvance=false;
                    }
            }
            return true;
        }

        internal bool SetFallback(Host army,CommandGroup group,MapPoint? target){
            if(!CommandsGroup(army,group))return false;
            if(target.HasValue){
                MapPoint at=target.Value;
                if(!WorldMap.Contains(at)||!WorldMap.Passable(at,WorldMap.Sample(at))||
                   !army.Units.Battalions.Exists(unit=>unit.Group==group&&FieldPosition(army,unit).Distance(at)<=CaptainReach))
                    return false;
            }
            group.Fallback=target;
            return true;
        }

        static void UpdateFatigue(Battalion unit,double metres,double restingSeconds,int provisions){
            double load=provisions<4?1.33:1;
            double rest=unit.Firing?0:restingSeconds*(provisions<4?.061:.125);
            unit.Fatigue=Math.Max(0,Math.Min(100,unit.Fatigue+metres*.084*load-rest));
        }

        static double CombatReadiness(Battalion unit)=>1-unit.Fatigue*.0042;
        static CaptainStance Stance(Battalion unit)=>unit.Group?.Stance??CaptainStance.Guard;
        static bool Pursuing(Force force)=>Stance(force.Brigade)==CaptainStance.Pursue&&
            !force.Brigade.FacingLocked&&!force.Brigade.Order.Rally&&
            (!force.Brigade.Order.Marching||force.Brigade.CaptainAdvance)&&
            force.Position.Distance(force.Army.Position)<.12;

        void BeginRout(Force force,MapPoint danger){
            Battalion unit=force.Brigade;
            MapPoint at=force.Position;
            unit.Routing=true;
            unit.AttackTarget=null;
            unit.Firing=unit.FacingLocked=unit.CaptainAdvance=unit.Order.Rally=false;
            unit.Order.SetRoute(Array.Empty<MapPoint>());
            if(unit.Group?.Fallback is MapPoint rally&&TryRefuge(unit,at,rally,danger))return;

            double direction=Bearing(danger,at);
            foreach(double turn in new[]{0.0,45,-45,90,-90}){
                double angle=(direction+turn)*Math.PI/180;
                var escape=new MapPoint(at.East+Math.Sin(angle)*55*WorldMap.HeightScale,
                    at.North+Math.Cos(angle)*55*WorldMap.HeightScale);
                if(TryRefuge(unit,at,escape,danger))return;
            }
        }

        bool TryRefuge(Battalion unit,MapPoint from,MapPoint destination,MapPoint danger){
            if(from.Distance(destination)>CaptainReach||
               destination.Distance(danger)<Math.Max(25*WorldMap.HeightScale,from.Distance(danger)))return false;
            if(from.Distance(destination)<WorldMap.HeightScale)return true;
            MapPoint[] path=navigation.Find(from,destination,true);
            if(path.Length==0)return false;

            // Reject a route which initially runs back through the troops that broke this brigade.
            MapPoint a=from;
            double minimum=Math.Min(20*WorldMap.HeightScale,from.Distance(danger))-.6*WorldMap.HeightScale;
            foreach(MapPoint b in path){
                double x=b.East-a.East,z=b.North-a.North;
                double length=x*x+z*z;
                if(length>0){
                    double t=((danger.East-a.East)*x+(danger.North-a.North)*z)/length;
                    if(a.Towards(b,Math.Max(0,Math.Min(1,t))).Distance(danger)<minimum)return false;
                }
                a=b;
            }
            unit.Order.SetRoute(path);
            return true;
        }

        void Regroup(Force force){
            Battalion unit=force.Brigade;
            if(unit.Order.Marching)return;
            foreach(Force enemy in fieldForces)
                if(!enemy.Brigade.Routing&&Hostile(force.Army.Realm,enemy.Army.Realm)&&
                   enemy.Position.Distance(force.Position)<28*WorldMap.HeightScale)return;
            unit.Morale=Math.Min(RegroupMorale,unit.Morale+(unit.Fatigue>60?2:4));
            if(unit.Morale<RegroupMorale)return;
            unit.Routing=false;
            if(Controls(force.Army))Report(force.Army.Name+" brigade #"+unit.Number+" regrouped.");
        }

        internal static bool CheckCaptainOrders(){
            var game=new Campaign(Realm.Gondor){SecondsOfDay=120};
            Host army=game.Hosts[1], enemy=game.hosts.Find(h=>h.Realm==Realm.Mordor);
            var west=WorldMap.BridgeEnd(-1);
            MapPoint at=new MapPoint(west.East-.10,west.North);
            army.Position=at;
            enemy.Position=new MapPoint(at.East+65*WorldMap.HeightScale,at.North);
            Battalion foot=army.Units.Battalions[0];
            CommandGroup group=foot.Group;
            game.HaltBrigades(army,new[]{foot},_=>at);

            bool held=game.SetCaptainStance(army,group,CaptainStance.Hold);
            game.ElapseSeconds(8);
            held&=!foot.Order.Marching;
            bool pursued=game.SetCaptainStance(army,group,CaptainStance.Pursue);
            game.ElapseSeconds(8);
            pursued&=foot.Order.Marching&&foot.CaptainAdvance;
            game.SetCaptainStance(army,group,CaptainStance.Guard);
            bool stood=!foot.Order.Marching&&!foot.CaptainAdvance;

            game.Negotiate(Realm.Mordor,TreatyAction.Peace);
            var marchEnd=new MapPoint(at.East-350*WorldMap.HeightScale,at.North);
            bool marched=game.MarchBrigades(army,new[]{foot},marchEnd,_=>at);
            game.ElapseSeconds(650);
            double afterMarch=foot.Fatigue;
            double tiredPower=CombatReadiness(foot);
            game.HaltBrigades(army,new[]{foot},_=>at);
            game.ElapseSeconds(80);
            double afterRest=foot.Fatigue;
            bool rested=marched&&afterMarch>15&&afterRest<afterMarch&&CombatReadiness(foot)>tiredPower;

            MapPoint current=foot.Order.Position;
            var fallback=new MapPoint(current.East-54*WorldMap.HeightScale,current.North);
            var danger=new MapPoint(current.East+9*WorldMap.HeightScale,current.North);
            bool ordered=game.SetFallback(army,group,fallback)&&game.SetCaptainStance(army,group,CaptainStance.Hold);
            foot.Morale=20;
            game.BeginRout(new Force(army,foot),danger);
            ordered&=foot.Routing&&foot.Order.Marching&&foot.Order.Destination.Distance(fallback)<1e-8&&
                !game.MarchBrigades(army,new[]{foot},at,_=>at);
            game.ElapseSeconds(22);
            using var save=new System.IO.MemoryStream();
            game.Save(save);save.Position=0;
            Campaign restored=Load(save);
            Battalion resumed=restored.Hosts[1].Units.Battalions[0];
            bool reopened=resumed.Group.Stance==CaptainStance.Hold&&
                resumed.Group.Fallback.HasValue&&resumed.Group.Fallback.Value.Distance(fallback)<1e-8&&
                resumed.Routing&&resumed.Order.Marching&&resumed.Fatigue==foot.Fatigue;
            game.ElapseSeconds(420);restored.ElapseSeconds(420);
            bool rallied=!foot.Routing&&!resumed.Routing&&foot.Morale==resumed.Morale&&
                resumed.Order.Position.Distance(fallback)<1e-8&&Math.Abs(resumed.Fatigue-foot.Fatigue)<1e-8;
            Debug.Log($"MIDDLE_EARTH_CAPTAIN_ORDERS: hold {held}; pursue {pursued}; stand down {stood}; march and recover {rested} ({afterMarch:0.#}% to {afterRest:0.#}%); fallback {ordered}; reloaded in retreat {reopened}; regrouped {rallied}");
            return held&&pursued&&stood&&rested&&ordered&&reopened&&rallied;
        }
    }

    public sealed partial class CampaignView {
        bool placingFallback;

        CommandGroup SelectedCaptain(){
            if(!campaign.Controls(selectedHost)||pickedBattalions.Count==0)return null;
            CommandGroup group=null;
            foreach(Battalion unit in pickedBattalions){
                if(unit.Group==null||group!=null&&group!=unit.Group)return null;
                group=unit.Group;
            }
            return group;
        }

        bool ShowCaptainOrders=>!help&&!atlasOpen&&!showCompanies&&!diplomacyOpen&&!logisticsOpen&&zoom<1&&SelectedCaptain()!=null;
        Rect CaptainOrdersRect()=>Screen.height<550?
            new Rect(Screen.width-16-detailRect.width,92,detailRect.width,131):
            new Rect(detailRect.x,detailRect.yMax+6,detailRect.width,131);

        void DrawCaptainOrders(){
            if(!ShowCaptainOrders)return;
            CommandGroup group=SelectedCaptain();
            Rect box=CaptainOrdersRect();
            Panel(box);
            float x=box.x+10,y=box.y+6,w=box.width-20;
            GUI.Label(new Rect(x,y,w,23),group.Name+" orders",section);
            float button=(w-8)/3;
            for(int i=0;i<3;i++){
                var stance=(CaptainStance)i;
                if(Button(new Rect(x+i*(button+4),y+25,button,25),stance.ToString(),group.Stance==stance))
                    campaign.SetCaptainStance(selectedHost,group,stance);
            }
            string instruction=group.Stance==CaptainStance.Hold?"Keep facing and defend this ground.":
                group.Stance==CaptainStance.Pursue?"Advance on nearby enemies.":
                "Turn to threats within weapon range.";
            GUI.Label(new Rect(x,y+53,w,19),instruction,small);
            if(Button(new Rect(x,y+75,w-57,26),group.Fallback.HasValue?"Move fallback":"Set fallback",placingFallback)){
                bool open=!placingFallback;
                CancelFieldGesture();
                placingFallback=open;
            }
            bool enabled=GUI.enabled;
            GUI.enabled=enabled&&group.Fallback.HasValue;
            if(Button(new Rect(x+w-52,y+75,52,26),"Clear")){
                campaign.SetFallback(selectedHost,group,null);
                placingFallback=false;
            }
            GUI.enabled=enabled;
            GUI.Label(new Rect(x,y+107,w,18),placingFallback?"Click reachable ground near this group.":
                group.Fallback.HasValue?"Routed troops regroup at the flag.":"Routed troops retreat from the enemy.",small);
        }

        void DrawFallbackFlag(){
            if(!ShowCaptainOrders||SelectedCaptain().Fallback is not MapPoint point||
               !Project(point,2.4f*Metre,out var at)||OverHud(at))return;
            var tag=new Rect(at.x-36,at.y-27,72,19);
            if(OverHud(tag.center))return;
            Tinted(new Rect(at.x-1,tag.yMax,2,8),OrderBlue);
            Tinted(tag,Ink);
            GUI.Label(new Rect(tag.x+7,tag.y,tag.width-7,18),"FALLBACK",small);
        }
    }
}