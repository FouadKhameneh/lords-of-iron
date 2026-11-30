using System;
using System.Collections.Generic;

namespace MiddleEarth {
    public sealed class Host {
        public readonly string Name;
        public readonly Realm Realm;
        public MapPoint Position { get; internal set; }
        public int Strength { get; internal set; }
        public int Provisions { get; internal set; }
        public bool Marching { get { return Waypoint<Route.Length; } }
        public MapPoint Destination { get { return Marching?Route[Route.Length-1]:Position; } }
        internal MapPoint[] Route=Array.Empty<MapPoint>();
        internal int Waypoint;
        internal MapPoint PreviousPosition,SegmentEnd;
        internal double SegmentCost;
        internal int SegmentDay;
        internal bool SegmentEndsLeg;

        internal Host(string name,Realm realm,int site,int strength){
            Name=name; Realm=realm; Position=PreviousPosition=WorldMap.Position(site); Strength=strength; Provisions=12;
        }
    }

    public sealed class Campaign {
        const double StationRange=9, EncounterRange=7;
        const int StepsPerDay=240;
        readonly Realm[] ownership=new Realm[WorldMap.Sites.Length];
        readonly TerrainRoutes navigation=new TerrainRoutes();
        readonly List<Host> hosts=new List<Host>();
        readonly List<Host> moved=new List<Host>();
        readonly List<string> dispatches=new List<string>();
        public IReadOnlyList<Host> Hosts { get { return hosts; } }
        public IReadOnlyList<string> Dispatches { get { return dispatches; } }
        long elapsedSteps;
        double pendingSteps;
        public int Day { get { return (int)(elapsedSteps/StepsPerDay); } }
        public double ElapsedDays { get { return (elapsedSteps+pendingSteps)/StepsPerDay; } }
        public Faction Player { get; }
        public int Treasury { get; private set; }
        public bool Won { get; private set; }
        public bool Lost { get; private set; }
        public int OutcomeDay { get; private set; }=-1;

        public Campaign(Realm player){
            Player=Factions.Get(player);
            Treasury=Player.Treasury;
            for(int i=0;i<ownership.Length;i++)ownership[i]=WorldMap.Sites[i].Allegiance;
            AddArmies(Player);
            foreach(Faction faction in Factions.Roster)if(faction.Id!=player)AddArmies(faction);
            Report(Player.Objective);
        }

        void AddArmies(Faction faction){
            hosts.Add(new Host(faction.Army,faction.Id,faction.Home,faction.Strength));
            if(faction.Id==Realm.Gondor)
                hosts.Add(new Host("Osgiliath Guard",faction.Id,WorldMap.Osgiliath,45));
            if(faction.Id==Realm.Mordor)
                hosts.Add(new Host("Black Gate Host",faction.Id,WorldMap.BlackGate,70));
        }

        public bool Controls(Host host){return host!=null&&host.Realm==Player.Id&&hosts.Contains(host);}
        public Realm Owner(int site){return ownership[site];}
        static bool Supports(Host host,Realm owner){return Factions.Allied(host.Realm,owner);}
        public int Station(Host host){return WorldMap.NearestSite(host.Position,StationRange);}
        public bool CanRecruit(Host host){
            if(!Controls(host)||host.Marching||Treasury<6||host.Strength>=150)return false;
            int station=Station(host);
            return station>=0&&Owner(station)==Player.Id;
        }
        public bool Recruit(Host host){
            if(!CanRecruit(host))return false;
            Treasury-=6;
            host.Strength=Math.Min(150,host.Strength+16);
            Report(host.Name+" received reinforcements at "+WorldMap.Sites[Station(host)].Name+".");
            return true;
        }

        public bool March(Host host,MapPoint destination){
            if(!Controls(host)||!Assign(host,destination))return false;
            int site=WorldMap.NearestSite(destination,StationRange);
            Report(host.Name+" ordered to "+(site<0?"the selected ground":WorldMap.Sites[site].Name)+".");
            return true;
        }

        public void Halt(Host host){
            if(!Controls(host)||!host.Marching)return;
            host.Route=Array.Empty<MapPoint>();
            host.Waypoint=0;
            host.SegmentCost=0;
            Report(host.Name+" halted.");
        }

        bool Assign(Host host,MapPoint destination){
            MapPoint[] path=navigation.Find(host.Position,destination);
            if(path.Length==0)return false;
            host.Route=path;
            host.Waypoint=0;
            host.SegmentCost=0;
            return true;
        }

        public MapPoint DisplayPosition(Host host){
            return host.PreviousPosition.Towards(host.Position,pendingSteps);
        }

        public void Elapse(double days){
            if(days<=0||double.IsNaN(days)||double.IsInfinity(days))return;
            pendingSteps+=days*StepsPerDay;
            while(pendingSteps+1e-9>=1){
                pendingSteps=Math.Max(0,pendingSteps-1);
                Step();
            }
        }

        public void Advance(){Elapse(1);}

        void Step(){
            if(elapsedSteps%StepsPerDay==0){
                foreach(Host host in hosts){
                    if(host.Realm!=Player.Id&&!host.Marching)PlanRaid(host,Day+1);
                }
            }
            moved.Clear();
            foreach(Host host in hosts){
                host.PreviousPosition=host.Position;
                if(host.Marching&&Move(host))moved.Add(host);
            }
            foreach(Host host in moved){
                if(hosts.Contains(host))ResolveGround(host);
            }
            elapsedSteps++;
            if(elapsedSteps%StepsPerDay==0)Midnight();
            if(OutcomeDay>=0)return;
            Lost=Owner(Player.Home)!=Player.Id||!hosts.Exists(h=>h.Realm==Player.Id);
            Won=!Lost&&HoldsObjective(Player.Target)&&(Player.SecondTarget<0||HoldsObjective(Player.SecondTarget));
            if(Won||Lost){
                OutcomeDay=Day;
                Report(Won?"Victory. "+Player.Name+" secured its campaign objectives.":
                    "Defeat. "+Player.Name+" lost its starting seat or its last army.");
            }
        }

        void Midnight(){
            if(Day%2==0)Treasury+=3+(Owner(Player.Home)==Player.Id?2:0);
            for(int i=hosts.Count-1;i>=0;i--){
                Host host=hosts[i];
                Supply(host);
                if(host.Strength==0)Remove(host,"disbanded from lack of provisions.");
            }
        }

        bool HoldsObjective(int site){return Owner(site)==Player.Id;}

        void PlanRaid(Host host,int day){
            if(Player.Id==Realm.Gondor&&host.Realm==Realm.Mordor){
                int station=Station(host);
                int objective=Owner(WorldMap.Osgiliath)==Realm.Gondor?WorldMap.Osgiliath:WorldMap.MinasTirith;
                if(day>=3||station!=WorldMap.BaradDur)Assign(host,WorldMap.Position(objective));
                return;
            }
            // Nearby rivals occasionally test the player's border. Other forces garrison their own seats.
            Faction rival=Factions.Get(host.Realm);
            if(day%7!=5||Factions.Allied(host.Realm,Player.Id)||host.Realm!=Owner(Player.Target)||
                Station(host)!=rival.Home||host.Position.Distance(WorldMap.Position(Player.Home))>94)return;
            Assign(host,WorldMap.Position(Player.Home));
        }

        void Supply(Host host){
            int station=Station(host);
            Land land=WorldMap.Sample(host.Position);
            int production=0;
            if(!host.Marching){
                if(station>=0&&Supports(host,Owner(station)))production=WorldMap.Sites[station].Stores;
                else if(land.Biome==Biome.Plains||land.Biome==Biome.Woodland)production=2;
            }
            host.Provisions=Math.Max(0,Math.Min(16,host.Provisions+production-2));
            if(host.Provisions==0)host.Strength=Math.Max(0,host.Strength-6);
        }

        bool Move(Host host){
            double pace=(host.Realm==Realm.Rohan||host.Realm==Realm.Westfold||host.Realm==Realm.Khand?83d:70d)/StepsPerDay;
            if(host.Provisions==0)pace*=.7;
            bool travelled=false;
            while(host.Marching&&pace>1e-8){
                if(host.SegmentCost<=1e-8||host.SegmentDay!=Day){
                    MapPoint target=host.Route[host.Waypoint];
                    double distance=host.Position.Distance(target);
                    host.SegmentEndsLeg=distance<=2;
                    host.SegmentEnd=host.SegmentEndsLeg?target:host.Position.Towards(target,2/distance);
                    double weather=WorldMap.Weather(host.Position.East,host.Position.North,Day).Travel;
                    host.SegmentCost=TerrainRoutes.MovementCost(host.Position,host.SegmentEnd)/weather;
                    host.SegmentDay=Day;
                }
                travelled|=host.Position.Distance(host.SegmentEnd)>1e-8;
                if(pace<host.SegmentCost){
                    host.Position=host.Position.Towards(host.SegmentEnd,pace/host.SegmentCost);
                    host.SegmentCost-=pace;
                    break;
                }
                host.Position=host.SegmentEnd;
                pace-=host.SegmentCost;
                host.SegmentCost=0;
                if(host.SegmentEndsLeg)host.Waypoint++;
            }
            return travelled;
        }

        bool ResolveGround(Host host){
            int station=Station(host);
            bool hostileStation=station>=0&&Owner(station)!=Realm.Wild&&!Supports(host,Owner(station));
            var opponents=new List<Host>();
            int defence=hostileStation?WorldMap.Sites[station].Fort*7:0;
            foreach(Host other in hosts){
                if(Factions.Allied(other.Realm,host.Realm))continue;
                if(other.Position.Distance(host.Position)>=EncounterRange&&!(hostileStation&&Station(other)==station))continue;
                opponents.Add(other);
                defence+=other.Strength;
            }
            if(hostileStation||opponents.Count>0){
                string place=station<0?"in the field":"at "+WorldMap.Sites[station].Name;
                if(host.Strength<=defence){
                    int losses=Math.Max(1,host.Strength/Math.Max(2,2*opponents.Count));
                    foreach(Host defender in opponents)defender.Strength=Math.Max(1,defender.Strength-losses);
                    Remove(host,"was defeated "+place+".");
                    return false;
                }
                host.Strength-=defence/2;
                foreach(Host defender in opponents)hosts.Remove(defender);
                Report(host.Name+(hostileStation?" took "+WorldMap.Sites[station].Name:" won a battle "+place)+".");
            }
            if(station>=0&&!Supports(host,Owner(station))){
                ownership[station]=host.Realm;
                TerritoryRevision++;
                host.Provisions=Math.Min(16,host.Provisions+WorldMap.Sites[station].Stores);
            }
            return true;
        }

        public int TerritoryRevision { get; private set; }
        public int DispatchRevision { get; private set; }

        void Remove(Host host,string reason){hosts.Remove(host);Report(host.Name+" "+reason);}
        void Report(string message){
            DispatchRevision++;
            dispatches.Insert(0,message);
            if(dispatches.Count>6)dispatches.RemoveAt(dispatches.Count-1);
        }
    }
}
