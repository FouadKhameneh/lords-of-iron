using System;
using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class Campaign {
        internal void FaceBrigades(Host host,IReadOnlyCollection<Battalion> units,MapPoint target,Func<Battalion,MapPoint> ground){
            if(!Controls(host))return;
            foreach(Battalion unit in units){
                if(!host.Units.Battalions.Contains(unit)||unit.Routing)continue;
                MapPoint at=unit.Order?.Position??ground(unit);
                if(at.Distance(target)<WorldMap.HeightScale)continue;
                unit.Order??=new MarchPath(at);
                unit.Order.SetRoute(Array.Empty<MapPoint>());
                unit.Order.Rally=false;
                unit.AttackTarget=null;
                unit.CaptainAdvance=unit.Firing=false;
                unit.Order.Heading=Bearing(at,target);
                unit.FacingLocked=true;
            }
        }

        internal void SetFrontage(Host host,IReadOnlyCollection<Battalion> units,bool wide,Func<Battalion,MapPoint> ground){
            if(!Controls(host))return;
            foreach(Battalion unit in units){
                if(!host.Units.Battalions.Contains(unit)||unit.Routing)continue;
                unit.Order??=new MarchPath(ground(unit)){Heading=host.Travel.Heading};
                unit.Wide=wide;
            }
        }

        static double Bearing(MapPoint from,MapPoint to)=>Math.Atan2(to.East-from.East,to.North-from.North)*180/Math.PI;
        static double FacingArc(double heading,double bearing)=>Math.Cos((heading-bearing)*Math.PI/180);
        static bool Missile(TroopRole role)=>role==TroopRole.Archer||role==TroopRole.Skirmisher||role==TroopRole.Crossbow;
        static double Elevation(MapPoint point)=>GroundRelief.Shared.Height(point)*WorldMap.MetresPerMapUnit+
            (WorldMap.OnBoatBridge(point)?.74:0);

        static bool ClearShot(MapPoint a,MapPoint b,Func<MapPoint,double> height){
            double distance=a.Distance(b)*WorldMap.MetresPerMapUnit;
            int steps=Math.Max(2,(int)Math.Ceiling(distance/6));
            double origin=height(a)+1.65,target=height(b)+1.1;
            for(int i=1;i<steps;i++){
                double t=(double)i/steps;
                double flight=origin+(target-origin)*t+4.0*t*(1-t)*Math.Min(3,distance*.032);
                if(height(a.Towards(b,t))>flight-.12)return false;
            }
            return true;
        }

        static double TerrainCover(MapPoint point){
            if(WorldMap.OnBoatBridge(point))return 1;
            switch(WorldMap.Sample(point).Biome){
                case Biome.Woodland:return .59;
                case Biome.Marsh:return .88;
                default:return 1;
            }
        }
        static double IncomingDamage(Force source,Force target,TroopRole weapon,TroopRole armour){
            Battalion attacker=source.Brigade,defender=target.Brigade;
            bool missile=Missile(weapon);
            double front=FacingArc(defender.Order.Heading,Bearing(target.Position,source.Position));
            double modifier=weapon==TroopRole.Mounted&&armour!=TroopRole.Pike?1.42:1;
            if(weapon==TroopRole.Pike&&armour==TroopRole.Mounted&&
               FacingArc(attacker.Order.Heading,Bearing(source.Position,target.Position))>=.35&&!attacker.Order.Marching)
                modifier*=1.8;
            if(front<-.5)modifier*=1.40;
            if(missile){
                modifier*=TerrainCover(target.Position);
                if(armour==TroopRole.Guard&&front>=.35)modifier*=.62;
                if(attacker.Wide)modifier*=1.20;
                if(defender.Wide)modifier*=.83;
            }else if(!defender.Wide&&!defender.Order.Marching&&front>=.35)modifier*=.80;
            else if(defender.Wide)modifier*=1.12;
            return modifier;
        }

        internal static bool CheckBattleFormations(){
            var game=new Campaign(Realm.Gondor);
            Host guard=game.Hosts[0];
            Battalion first=guard.Units.Battalions[0];
            MapPoint at=guard.Position,north=new MapPoint(at.East,at.North+.01);
            game.FaceBrigades(guard,new[]{first},north,_=>at);
            game.SetFrontage(guard,new[]{first},true,_=>at);
            var ridge=new MapPoint(at.East,at.North+.005);
            bool line=ClearShot(at,north,_=>0)&&!ClearShot(at,north,p=>p.Distance(ridge)<.0015?9:0);
            bool angled=FacingArc(0,0)>.99&&FacingArc(0,180)<-.99;
            bool formation=first.Wide&&first.FacingLocked&&Math.Abs(first.Order.Heading)<.01&&!first.Order.Marching;
            Debug.Log($"MIDDLE_EARTH_BATTLE_FORMATIONS: terrain occlusion {line}; front and rear {angled}; facing and frontage {formation}");
            return line&&angled&&formation;
        }
    }

    public sealed partial class CampaignView {
        bool placingFacing;
        bool AllWide=>pickedBattalions.Count>0&&System.Linq.Enumerable.All(pickedBattalions,unit=>unit.Wide);

        void DrawFacingOrder(Vector2 cursor){
            foreach(Battalion unit in pickedBattalions){
                MapPoint at=unit.Order?.Position??BrigadeSlot(unit);
                if(!Project(at,.85f*Metre,out var start))continue;
                Vector2 direction=(cursor-start).normalized;
                if(direction==Vector2.zero)continue;
                DrawHudEdge(start,start+direction*32,OrderBlue);
                Vector2 side=new Vector2(-direction.y,direction.x)*(unit.Wide?15:9);
                DrawHudEdge(start+side,start-side,OrderBlue);
            }
        }
    }
}