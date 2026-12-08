using System;
using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class Campaign {
        const double CombatInterval=8;
        double combatClock;
        readonly List<Force> fieldForces=new List<Force>();
        readonly List<(Force victim,Force source,double damage,bool rear)> fieldHits=new List<(Force,Force,double,bool)>();
        static double Range(TroopRole role)=>role==TroopRole.Archer?95:role==TroopRole.Crossbow?78:role==TroopRole.Skirmisher?55:role==TroopRole.Mounted?15:9;
        static MapPoint FieldPosition(Host host,Battalion unit)=>unit.Order?.Position??host.Position;

        bool CanEngage(Host army,Host enemy)=>hosts.Contains(enemy)&&Hostile(army.Realm,enemy.Realm);
        internal bool CanAttack(Host army,Host enemy)=>Controls(army)&&enemy!=null&&CanEngage(army,enemy);
        internal bool Attack(Host army,IReadOnlyCollection<Battalion> units,Host enemy,Func<Battalion,MapPoint> formation){
            if(!CanAttack(army,enemy)||units.Count==0)return false;
            int available=0;
            foreach(Battalion unit in units){
                if(!army.Units.Battalions.Contains(unit))return false;
                if(unit.Routing)continue;
                if((unit.Order?.Position??formation(unit)).Distance(enemy.Position)>.32)return false;
                available++;
            }
            if(available==0)return false;
            foreach(Battalion unit in units){
                if(unit.Routing)continue;
                unit.Order??=new MarchPath(formation(unit));
                unit.Order.SetRoute(Array.Empty<MapPoint>());
                unit.Order.Rally=false;
                unit.AttackTarget=enemy;
                unit.CaptainAdvance=false;
                unit.Firing=false;
                unit.FacingLocked=false;
            }
            Report(army.Name+" engaged "+enemy.Name+".");
            return true;
        }

        void TickFieldCombat(double seconds){
            combatClock+=seconds;
            if(combatClock+1e-8<CombatInterval)return;
            combatClock=Math.Max(0,combatClock-CombatInterval)%CombatInterval;
            fieldForces.Clear();
            fieldHits.Clear();
            foreach(Host army in hosts)foreach(Battalion unit in army.Units.Battalions)
                if(unit.Order!=null)fieldForces.Add(new Force(army,unit));

            // A brigade that comes within bowshot brings the opposing army into the field.
            int detached=fieldForces.Count;
            for(int i=0;i<detached;i++){
                Force force=fieldForces[i];
                foreach(Host enemy in hosts){
                    if(enemy.Units.RalliedStrength==0||!Hostile(force.Army.Realm,enemy.Realm)||
                       force.Position.Distance(enemy.Position)>120*WorldMap.HeightScale)continue;
                    enemy.Travel.SetRoute(Array.Empty<MapPoint>());
                    foreach(Battalion unit in enemy.Units.Battalions){
                        if(unit.Order!=null)continue;
                        double east=(unit.Number%5-2)*5*WorldMap.HeightScale;
                        double north=(unit.Number/5-1)*6*WorldMap.HeightScale;
                        var slot=new MapPoint(enemy.Position.East+east,enemy.Position.North+north);
                        unit.Order=new MarchPath(WorldMap.Passable(slot,WorldMap.Sample(slot))?slot:enemy.Position);
                        if(!Controls(enemy))unit.AttackTarget=force.Army;
                        fieldForces.Add(new Force(enemy,unit));
                    }
                }
            }

            foreach(Force force in fieldForces){
                Battalion unit=force.Brigade;
                unit.Firing=unit.ShotBlocked=false;
                if(unit.Routing){Regroup(force);continue;}
                TroopRole role=force.Army.Units.Kits[unit.Kit].Role;
                if(unit.AttackTarget!=null&&!CanEngage(force.Army,unit.AttackTarget))unit.AttackTarget=null;
                Force target=default;
                bool pursue=Pursuing(force);
                bool hold=unit.AttackTarget==null&&Stance(unit)==CaptainStance.Hold;
                double best=unit.AttackTarget!=null?.33:pursue?115*WorldMap.HeightScale:Range(role)*WorldMap.HeightScale;
                foreach(Force enemy in fieldForces){
                    if(!Hostile(force.Army.Realm,enemy.Army.Realm)||
                       unit.AttackTarget!=null&&unit.AttackTarget!=enemy.Army)continue;
                    double distance=force.Position.Distance(enemy.Position);
                    if(distance>=best)continue;
                    if((hold||unit.FacingLocked)&&FacingArc(unit.Order.Heading,Bearing(force.Position,enemy.Position))<.12)
                        continue;
                    if(pursue&&unit.AttackTarget==null&&enemy.Position.Distance(force.Army.Position)>.12)continue;
                    if(unit.AttackTarget==null&&!pursue&&Missile(role)&&!ClearShot(force.Position,enemy.Position,Elevation)){
                        unit.ShotBlocked=true;
                        continue;
                    }
                    best=distance;target=enemy;
                }
                if(target.Army==null&&unit.AttackTarget!=null&&Hostile(force.Army.Realm,unit.AttackTarget.Realm)&&
                   hosts.Contains(unit.AttackTarget)&&force.Position.Distance(unit.AttackTarget.Position)<.33)
                    target=new Force(unit.AttackTarget);

                if(target.Army==null){
                    if(unit.CaptainAdvance){
                        unit.Order.SetRoute(Array.Empty<MapPoint>());
                        unit.CaptainAdvance=false;
                    }
                    if(!unit.Order.Marching&&unit.Fatigue<75)unit.Morale=Math.Min(100,unit.Morale+1);
                    continue;
                }
                MapPoint at=target.Position;
                double metres=force.Position.Distance(at)*WorldMap.MetresPerMapUnit;
                bool inRange=target.Brigade!=null&&metres<=Range(role);
                if(inRange&&Missile(role)&&!ClearShot(force.Position,at,Elevation)){
                    unit.ShotBlocked=true;
                    inRange=false;
                }
                if(!inRange){
                    if((unit.AttackTarget!=null||pursue)&&(!unit.Order.Marching||unit.Order.Destination.Distance(at)>20*WorldMap.HeightScale)){
                        var route=navigation.Find(force.Position,at,true);
                        if(route.Length>0){
                            unit.Order.SetRoute(route);
                            unit.FacingLocked=false;
                            unit.CaptainAdvance=unit.AttackTarget==null;
                        }
                    }
                    continue;
                }
                if((unit.AttackTarget!=null||unit.CaptainAdvance)&&unit.Order.Marching)unit.Order.SetRoute(Array.Empty<MapPoint>());
                unit.CaptainAdvance=false;
                unit.ShotBlocked=false;
                unit.Firing=true;
                unit.AttackBeat++;
                unit.Aim=at;
                TroopRole victimRole=target.Army.Units.Kits[target.Brigade.Kit].Role;
                double modifier=IncomingDamage(force,target,role,victimRole);
                double damage=unit.Strength*.105*modifier*(.55+unit.Morale/220.0)*CombatReadiness(unit);
                bool rear=FacingArc(target.Brigade.Order.Heading,Bearing(target.Position,force.Position))<-.5;
                fieldHits.Add((target,force,damage,rear));
            }

            foreach(Force force in fieldForces){
                Battalion unit=force.Brigade;
                if(!unit.Firing)continue;
                unit.Fatigue=Math.Min(100,unit.Fatigue+(Missile(force.Army.Units.Kits[unit.Kit].Role)?.34:.72));
                if(!unit.FacingLocked&&(unit.AttackTarget!=null||Stance(unit)!=CaptainStance.Hold))
                    unit.Order.Heading=Bearing(force.Position,unit.Aim);
            }
            foreach(var hit in fieldHits){
                Battalion victim=hit.victim.Brigade;
                if(victim.Strength==0)continue;
                victim.Wounds+=hit.damage;
                int losses=(int)victim.Wounds;
                victim.Wounds-=losses;
                if(losses==0)continue;
                int moraleLoss=(hit.rear?10:7)+(victim.Fatigue>75?2:0);
                victim.ImpactBeat++;
                Weapon weapon=hit.source.Army.Units.Kits[hit.source.Brigade.Kit].Weapon;
                victim.ImpactDelay=BattleTiming.Impact(weapon,hit.source.Position,hit.victim.Position);
                victim.Morale=Math.Max(0,victim.Morale-losses*moraleLoss);
                Inflict(hit.victim,losses,victim.ImpactDelay);
                if(victim.Strength==0||victim.Morale>=30||victim.Routing)continue;
                BeginRout(hit.victim,hit.source.Position);
                if(Controls(hit.victim.Army))Report(hit.victim.Army.Name+" brigade #"+victim.Number+" broke and fell back.");
            }
        }
    }

    public sealed partial class CampaignView {
        bool TryAttackAt(Vector2 mouse){
            if(zoom>.32f||pickedBattalions.Count==0||!campaign.Controls(selectedHost))return false;
            foreach(Host enemy in campaign.Hosts){
                if(!campaign.CanAttack(selectedHost,enemy))continue;
                bool hit=Project(enemy.Position,1.4f*Metre,out var at)&&(mouse-at).sqrMagnitude<576;
                foreach(Battalion unit in enemy.Units.Battalions){
                    if(hit)break;
                    hit=close.TryFootprint(enemy,unit,out var block,false)&&
                        Project(block.Centre,block.Height*.56f,out at)&&(mouse-at).sqrMagnitude<420;
                }
                if(!hit)continue;
                status=campaign.Attack(selectedHost,pickedBattalions,enemy,BrigadeSlot)?
                    campaign.Dispatches[0]:"Bring the selected brigades closer to attack.";
                RefreshRoute();
                return true;
            }
            return false;
        }

    }
}
