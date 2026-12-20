using System;
using System.Collections.Generic;
using MiddleEarth.Fieldcraft;

namespace MiddleEarth {
    public enum Standing { Own, Allied, Friendly, Neutral, AtWar }
    public enum TreatyAction { Peace, Envoy, Alliance, EndAlliance, DeclareWar }

    public sealed class Host {
        public readonly string Name;
        public readonly Realm Realm;
        internal readonly MarchPath Travel;
        public MapPoint Position { get=>Travel.Position; internal set=>Travel.Position=value; }
        public double MetresMarched=>Travel.MetresMarched;
        public int Strength=>Units.Strength;
        internal readonly Companies Units;
        internal Officer Commander;
        internal int RaidSite=-1;
        public int Provisions { get; internal set; }
        public bool Marching=>Travel.Marching;
        public MapPoint Destination=>Travel.Destination;
        internal MapPoint[] Route=>Travel.Route;
        internal int Waypoint=>Travel.Waypoint;

        internal Host(string name,Realm realm,int site,int strength):this(name,realm,WorldMap.Position(site),strength){}
        internal Host(string name,Realm realm,MapPoint position,int strength){
            Name=name;Realm=realm;Travel=new MarchPath(position);Units=new Companies(realm,strength);Provisions=12;
        }
    }

    public sealed partial class Campaign {
        internal const int MusterCost=14;
        const double StationRange=9, EncounterRange=7;
        public const double SecondsPerDay=86400;
        const double MaxStepSeconds=360;
        readonly Dictionary<(Realm,Realm),Standing> treaties=new Dictionary<(Realm,Realm),Standing>();
        readonly Realm[] ownership=new Realm[WorldMap.Sites.Length];
        readonly TerrainRoutes navigation=new TerrainRoutes();
        readonly List<Host> hosts=new List<Host>();
        readonly List<Force> moved=new List<Force>();
        readonly List<Force> opponents=new List<Force>();
        const double BrigadeEncounter=.017,BrigadeStation=.024;

        readonly struct Force {
            public readonly Host Army;
            public readonly Battalion Brigade;
            public Force(Host army,Battalion brigade=null){Army=army;Brigade=brigade;}
            public MapPoint Position=>Brigade==null?Army.Position:Brigade.Order.Position;
            public int Strength=>Brigade?.Strength??Army.Units.RalliedStrength;
            public double Mounted=>Brigade==null?Army.Units.Share(TroopRole.Mounted,true):
                Army.Units.Kits[Brigade.Kit].Mount!=MountKind.None?1:0;
            public double Power(bool attack,bool open,double enemyMounted){
                if(Brigade==null)return Army.Units.Power(attack,open,enemyMounted,true);
                TroopRole ownRole=Army.Units.Kits[Brigade.Kit].Role;
                return Companies.Power(Brigade.Strength,role=>ownRole==role?1:0,attack,open,enemyMounted);
            }
        }

        readonly List<string> dispatches=new List<string>();
        static readonly string[] OfficerNames={
            "Amdir","Baranor","Calen","Dírion","Edran","Faelivrin","Galdir","Haleth","Iorlas","Lethren",
            "Maerwen","Nerion","Othar","Pelren","Rían","Saelith","Tavor","Ulren","Vareth","Wynric",
            "Arthon","Bregan","Cerys","Dervan","Edwen","Ferin","Gethor","Hareth","Ivran","Lydra",
            "Madrin","Nelis","Oswen","Perran","Rhedan","Sorrel"
        };
        internal readonly List<Officer> Officers=new List<Officer>();
        public IReadOnlyList<Host> Hosts { get { return hosts; } }
        public IReadOnlyList<string> Dispatches { get { return dispatches; } }
        public int Day { get; private set; }
        public double SecondsOfDay { get; private set; }
        public double ElapsedDays { get { return Day+SecondsOfDay/SecondsPerDay; } }
        public Faction Player { get; }
        public int Treasury { get; private set; }
        public bool Won { get; private set; }
        public bool Lost { get; private set; }
        public int OutcomeDay { get; private set; }=-1;

        public Campaign(Realm player){
            Player=Factions.Get(player);
            Treasury=Player.Treasury;
            foreach(string name in OfficerNames)Officers.Add(new Officer(name));
            for(int i=0;i<ownership.Length;i++)ownership[i]=WorldMap.Sites[i].Allegiance;
            AddArmies(Player);
            foreach(Faction faction in Factions.Roster)if(faction.Id!=player)AddArmies(faction);
            Report(Player.Objective);
        }

        void AddArmies(Faction faction){
            AddStartingArmy(new Host(faction.Army,faction.Id,faction.Home,faction.Strength));
            if(faction.Id==Realm.Gondor)
                AddStartingArmy(new Host("Osgiliath Guard",faction.Id,WorldMap.Osgiliath,45));
            if(faction.Id==Realm.Mordor)
                AddStartingArmy(new Host("Black Gate Host",faction.Id,WorldMap.BlackGate,70));
        }

        void AddStartingArmy(Host host){
            if(host.Realm==Player.Id){
                host.Commander=Officers.Find(Available);
                hosts.Add(host);
                foreach(CommandGroup group in host.Units.Groups)group.Captain=Officers.Find(Available);
            }else{
                host.Commander=new Officer("Marshal of "+Factions.Get(host.Realm).Name);
                hosts.Add(host);
            }
        }

        public bool Controls(Host host){return host!=null&&host.Realm==Player.Id&&hosts.Contains(host);}
        public Realm Owner(int site){return ownership[site];}
        internal bool Available(Officer officer){
            if(officer==null||!Officers.Contains(officer))return false;
            foreach(Host host in hosts){
                if(host.Commander==officer)return false;
                foreach(CommandGroup group in host.Units.Groups)if(group.Captain==officer)return false;
            }
            return true;
        }

        internal bool Appoint(Host host,CommandGroup group,Officer officer){
            if(!Controls(host)||!Available(officer)||group!=null&&!host.Units.Groups.Contains(group))return false;
            if(group==null)host.Commander=officer;
            else group.Captain=officer;
            Report(officer.Name+(group==null?" took command of "+host.Name:" was appointed captain of "+group.Name)+".");
            return true;
        }

        internal CommandGroup CreateGroup(Host host,string name){
            name=name?.Trim();
            if(!Controls(host)||string.IsNullOrEmpty(name)||name.Length>32||
                host.Units.Groups.Exists(group=>string.Equals(group.Name,name,StringComparison.OrdinalIgnoreCase)))return null;
            var group=new CommandGroup(name);
            host.Units.Groups.Add(group);
            return group;
        }

        internal bool AssignBattalion(Host host,Battalion battalion,CommandGroup group){
            if(!Controls(host)||!host.Units.Battalions.Contains(battalion)||group!=null&&!host.Units.Groups.Contains(group))return false;
            host.Units.Assign(battalion,group);
            return true;
        }

        internal string BattalionMoveBlock(Host source,Host target,CommandGroup group,IReadOnlyCollection<Battalion> battalions){
            if(!Controls(source)||!Controls(target)||group!=null&&!target.Units.Groups.Contains(group)||
                battalions==null||battalions.Count==0)return "Select battalions to move.";
            if(!(battalions is HashSet<Battalion>)&&new HashSet<Battalion>(battalions).Count!=battalions.Count)
                return "The selection contains a duplicate battalion.";
            int size=0;
            foreach(Battalion battalion in battalions){
                if(!source.Units.Battalions.Contains(battalion))return "The selection has changed.";
                size+=battalion.Strength;
            }
            if(source==target)return null;
            if(source.Marching||target.Marching)return "Halt both armies to transfer battalions.";
            int station=Station(source);
            bool together=source.Position.Distance(target.Position)<=.32||
                station>=0&&station==Station(target)&&Owner(station)==Player.Id;
            if(!together)return "Bring the armies together to transfer battalions.";
            if(size>=source.Strength)return "Leave at least one battalion with the original commander.";
            if(target.Strength+size>150)return "The receiving army would exceed 150 troops.";
            return null;
        }

        internal bool MoveBattalions(Host source,Host target,CommandGroup group,IReadOnlyCollection<Battalion> battalions){
            if(BattalionMoveBlock(source,target,group,battalions)!=null)return false;
            if(source==target){
                foreach(Battalion battalion in battalions)source.Units.Assign(battalion,group);
            }else{
                int previous=target.Strength;
                source.Units.TransferBattalions(battalions,target.Units,group);
                target.Provisions=(target.Provisions*previous+source.Provisions*(target.Strength-previous))/target.Strength;
            }
            Report(battalions.Count==1?"Battalion assigned to "+(group?.Name??"the reserve")+".":
                battalions.Count+" battalions assigned to "+(group?.Name??"the reserve")+".");
            return true;
        }

        internal bool CanFormArmy(Host host,CommandGroup group,Officer commander){
            if(!Controls(host)||host.Marching||group==null||!host.Units.Groups.Contains(group)||!Available(commander))return false;
            int troops=0;
            foreach(Battalion battalion in host.Units.Battalions)if(battalion.Group==group)troops+=battalion.Strength;
            return troops>0&&troops<host.Strength;
        }

        internal Host FormArmy(Host source,CommandGroup group,Officer commander,string name){
            name=name?.Trim();
            if(!CanFormArmy(source,group,commander)||string.IsNullOrEmpty(name)||name.Length>38||
                hosts.Exists(host=>host.Realm==source.Realm&&string.Equals(host.Name,name,StringComparison.OrdinalIgnoreCase)))return null;
            var army=new Host(name,source.Realm,RallyPoint(source.Position),0){Commander=commander,Provisions=source.Provisions};
            source.Units.Transfer(group,army.Units);
            hosts.Add(army);
            Report(commander.Name+" took command of "+army.Name+".");
            return army;
        }

        internal bool CanMuster(int site,Officer commander){
            return site>=0&&site<ownership.Length&&ownership[site]==Player.Id&&Treasury>=MusterCost&&Available(commander);
        }

        internal Host Muster(int site,Officer commander){
            if(!CanMuster(site,commander))return null;
            string title=WorldMap.Sites[site].Name+" Reserve";
            string name=title;
            for(int serial=2;hosts.Exists(host=>host.Realm==Player.Id&&host.Name==name);serial++)
                name=title+" "+serial;
            var army=new Host(name,Player.Id,RallyPoint(WorldMap.Position(site)),28){Commander=commander};
            Treasury-=MusterCost;
            hosts.Add(army);
            Report(commander.Name+" mustered "+name+".");
            return army;
        }

        MapPoint RallyPoint(MapPoint origin){
            for(int i=0;i<16;i++){
                double angle=i*Math.PI*.25,distance=(28+24*(i/8))*WorldMap.HeightScale;
                var point=new MapPoint(origin.East+Math.Cos(angle)*distance,origin.North+Math.Sin(angle)*distance);
                if(WorldMap.Contains(point)&&WorldMap.Passable(point,WorldMap.Sample(point))&&
                    !hosts.Exists(host=>host.Position.Distance(point)<20*WorldMap.HeightScale))return point;
            }
            return origin;
        }

        static (Realm,Realm) Pair(Realm a,Realm b)=>(int)a<(int)b?(a,b):(b,a);

        public Standing Relations(Realm a,Realm b){
            if(a==b)return Standing.Own;
            if(a==Realm.Wild||b==Realm.Wild)return Standing.Neutral;
            if(treaties.TryGetValue(Pair(a,b),out var agreement))return agreement;
            if(Factions.Allied(a,b))return Standing.Allied;
            return Factions.Get(a).Side==Alignment.Independent||Factions.Get(b).Side==Alignment.Independent?
                Standing.Neutral:Standing.AtWar;
        }

        public static int TreatyCost(TreatyAction action)=>action switch{
            TreatyAction.Peace=>6,TreatyAction.Envoy=>3,TreatyAction.Alliance=>5,_=>0
        };

        public bool CanNegotiate(Realm other,TreatyAction action){
            if(other==Realm.Wild||other==Player.Id||Treasury<TreatyCost(action))return false;
            Standing standing=Relations(Player.Id,other);
            return action switch{
                TreatyAction.Peace=>standing==Standing.AtWar,
                TreatyAction.Envoy=>standing==Standing.Neutral,
                TreatyAction.Alliance=>standing==Standing.Friendly,
                TreatyAction.EndAlliance=>standing==Standing.Allied,
                TreatyAction.DeclareWar=>standing!=Standing.AtWar,
                _=>false
            };
        }

        public bool Negotiate(Realm other,TreatyAction action){
            if(!CanNegotiate(other,action))return false;
            Standing next=action switch{
                TreatyAction.Peace or TreatyAction.EndAlliance=>Standing.Neutral,
                TreatyAction.Envoy=>Standing.Friendly,TreatyAction.Alliance=>Standing.Allied,_=>Standing.AtWar
            };
            treaties[Pair(Player.Id,other)]=next;
            Treasury-=TreatyCost(action);
            foreach(Host army in hosts){
                if(army.RaidSite<0||Hostile(army.Realm,Owner(army.RaidSite)))continue;
                army.Travel.SetRoute(Array.Empty<MapPoint>());
                army.RaidSite=-1;
            }
            foreach(SupplyConvoy convoy in convoys){
                if(convoy.Raider==null||Hostile(convoy.Raider.Realm,convoy.Realm))continue;
                convoy.Raider.Travel.SetRoute(Array.Empty<MapPoint>());
                convoy.Raider=null;
            }
            string realm=Factions.Get(other).Name;
            Report(action switch{
                TreatyAction.Peace=>"Peace signed with "+realm+".",
                TreatyAction.Envoy=>"Your envoy established friendly relations with "+realm+".",
                TreatyAction.Alliance=>"Alliance signed with "+realm+".",
                TreatyAction.EndAlliance=>"Alliance ended with "+realm+".",
                _=>"War declared on "+realm+"."
            });
            return true;
        }

        bool Hostile(Realm a,Realm b)=>Relations(a,b)==Standing.AtWar;
        bool Supports(Host host,Realm owner)=>host.Realm==owner||Relations(host.Realm,owner)==Standing.Allied;
        public int Station(Host host){return WorldMap.NearestSite(host.Position,StationRange);}
        public bool CanRecruit(Host host){return CanRecruit(host,0);}

        public bool CanRecruit(Host host,int unit){
            if(!Controls(host)||host.Marching||unit<0||unit>=host.Units.Kits.Count||
                Treasury<host.Units.Kits[unit].Cost||host.Strength>=150)return false;
            int station=Station(host);
            return station>=0&&Owner(station)==Player.Id;
        }
        public bool Recruit(Host host){return Recruit(host,0);}

        public bool Recruit(Host host,int unit)=>Recruit(host,unit,null);

        internal bool Recruit(Host host,int unit,CommandGroup group){
            if(!CanRecruit(host,unit)||group!=null&&!host.Units.Groups.Contains(group))return false;
            TroopKit kit=host.Units.Kits[unit];
            int amount=Math.Min(150-host.Strength,kit.Batch);
            Treasury-=kit.Cost;
            host.Units.Add(unit,amount,group);
            Report(host.Name+" added "+amount+" "+kit.Name+" at "+WorldMap.Sites[Station(host)].Name+".");
            return true;
        }

        public bool March(Host host,MapPoint destination){
            if(!Controls(host)||!Assign(host,destination))return false;
            int site=WorldMap.NearestSite(destination,StationRange);
            ReleaseConvoyOrders(host);
            Report(host.Name+" ordered to "+(site<0?"the selected ground":WorldMap.Sites[site].Name)+".");
            return true;
        }

        public void Halt(Host host){
            if(!Controls(host)||!host.Marching&&!AssignedConvoyOrder(host))return;
            ReleaseConvoyOrders(host);
            host.Travel.SetRoute(Array.Empty<MapPoint>());
            Report(host.Name+" halted.");
        }

        bool Assign(Host host,MapPoint destination){
            MapPoint[] path=navigation.Find(host.Position,destination);
            if(path.Length==0)return false;
            host.Travel.SetRoute(path);
            foreach(Battalion battalion in host.Units.Battalions)
                if(battalion.Order!=null)battalion.Order.Rally=false;
            return true;
        }

        internal bool MarchBrigades(Host host,IReadOnlyCollection<Battalion> units,MapPoint destination,
                                   Func<Battalion,MapPoint> formation){
            if(!Controls(host)||units.Count==0||!WorldMap.Contains(destination)||
                !WorldMap.Passable(destination,WorldMap.Sample(destination)))return false;
            var origins=new Dictionary<Battalion,MapPoint>();
            double east=0,north=0;
            foreach(Battalion brigade in units){
                if(!host.Units.Battalions.Contains(brigade)||origins.ContainsKey(brigade))return false;
                if(brigade.Routing)continue;
                MapPoint start=brigade.Order?.Position??formation(brigade);
                origins.Add(brigade,start);
                east+=start.East;north+=start.North;
            }
            if(origins.Count==0)return false;
            east/=origins.Count;north/=origins.Count;
            var orders=new List<(Battalion unit,MapPoint start,MapPoint[] path)>();
            foreach(var pair in origins){
                var goal=new MapPoint(destination.East+pair.Value.East-east,destination.North+pair.Value.North-north);
                MapPoint[] path=navigation.Find(pair.Value,goal,true);
                if(path.Length==0){
                    path=navigation.Find(pair.Value,destination,true);
                    if(path.Length==0&&pair.Value.Distance(destination)>=WorldMap.HeightScale)return false;
                }
                orders.Add((pair.Key,pair.Value,path));
            }
            foreach(var item in orders){
                item.unit.Order??=new MarchPath(item.start);
                item.unit.AttackTarget=null;
                item.unit.CaptainAdvance=false;
                item.unit.Firing=false;
                item.unit.FacingLocked=false;
                item.unit.Order.Rally=false;
                item.unit.Order.SetRoute(item.path);
            }
            Report(origins.Count==1?"Brigade move ordered.":origins.Count+" brigades ordered to move independently.");
            return true;
        }

        internal void HaltBrigades(Host host,IReadOnlyCollection<Battalion> units,Func<Battalion,MapPoint> formation){
            if(!Controls(host))return;
            foreach(Battalion unit in units){
                if(!host.Units.Battalions.Contains(unit)||unit.Routing)continue;
                unit.Order??=new MarchPath(formation(unit)){Heading=host.Travel.Heading};
                unit.AttackTarget=null;
                unit.CaptainAdvance=unit.Firing=false;
                unit.Order.Rally=false;
                unit.Order.SetRoute(Array.Empty<MapPoint>());
            }
        }

        internal int RallyBrigades(Host host,IReadOnlyCollection<Battalion> units,Func<Battalion,MapPoint> formation){
            if(!Controls(host)||host.Marching)return 0;
            int sent=0;
            foreach(Battalion unit in units){
                if(!host.Units.Battalions.Contains(unit)||unit.Order==null||unit.Routing)continue;
                MapPoint destination=formation(unit);
                if(unit.Order.Position.Distance(destination)<WorldMap.HeightScale){
                    unit.AttackTarget=null;
                    unit.CaptainAdvance=unit.Firing=false;
                    unit.Order=null;sent++;continue;
                }
                MapPoint[] path=navigation.Find(unit.Order.Position,destination,true);
                if(path.Length==0)continue;
                unit.AttackTarget=null;
                unit.CaptainAdvance=unit.Firing=false;
                unit.Order.SetRoute(path);
                unit.Order.Rally=true;
                unit.FacingLocked=false;
                sent++;
            }
            return sent;
        }

        public void Elapse(double days){ElapseSeconds(days*SecondsPerDay);}

        public void ElapseSeconds(double seconds){
            if(seconds<=0||double.IsNaN(seconds)||double.IsInfinity(seconds))return;
            while(seconds>1e-8){
                if(SecondsOfDay==0){
                    foreach(Host host in hosts){
                        if(host.Realm!=Player.Id&&!host.Marching)PlanRaid(host,Day+1);
                    }
                }
                double untilMidnight=SecondsPerDay-SecondsOfDay;
                double slice=Math.Min(seconds,Math.Min(MaxStepSeconds,untilMidnight));
                if(hosts.Exists(host=>host.Units.RalliedStrength<host.Strength))
                    slice=Math.Min(slice,CombatInterval-combatClock);
                if(convoys.Exists(convoy=>convoy.Active))slice=Math.Min(slice,60);
                MoveArmies(slice/SecondsPerDay);
                MoveConvoys(slice);
                TickFieldCombat(slice);
                seconds-=slice;
                if(untilMidnight-slice<=1e-8){
                    Day++;
                    SecondsOfDay=0;
                    Midnight();
                }else{
                    SecondsOfDay+=slice;
                }
                CheckOutcome();
                CheckRelief();
            }
        }

        public void Advance(){Elapse(1);}

        void MoveArmies(double days){
            moved.Clear();
            foreach(Host host in hosts){
                double armyRest=days*SecondsPerDay,armyDistance=0;
                if(host.Marching){
                    double before=host.Travel.MetresMarched;
                    if(Move(host.Travel,host.Units.Share(TroopRole.Mounted,true),host.Provisions,days,out armyRest)&&
                        host.Units.RalliedStrength>0)moved.Add(new Force(host));
                    armyDistance=host.Travel.MetresMarched-before;
                }
                bool escortMarch=convoys.Exists(c=>c.Active&&c.Joined&&c.Escort==host&&c.Travel.Marching);
                foreach(Battalion brigade in host.Units.Battalions){
                    MarchPath order=brigade.Order;
                    if(order==null){
                        if(!escortMarch)UpdateFatigue(brigade,armyDistance,armyRest,host.Provisions);
                        continue;
                    }
                    double rest=days*SecondsPerDay,distance=0;
                    if(order.Marching){
                        double before=order.MetresMarched;
                        double mounted=host.Units.Kits[brigade.Kit].Mount==MountKind.None?0:1;
                        if(Move(order,mounted,host.Provisions,days,out rest))moved.Add(new Force(host,brigade));
                        distance=order.MetresMarched-before;
                    }
                    UpdateFatigue(brigade,distance,rest,host.Provisions);
                }
            }
            foreach(Force force in moved){
                if(!hosts.Contains(force.Army)||force.Strength<=0)continue;
                if(force.Brigade!=null&&!force.Army.Units.Battalions.Contains(force.Brigade))continue;
                if(ResolveGround(force)&&force.Brigade?.Order is MarchPath order&&order.Rally&&!order.Marching)
                    force.Brigade.Order=null;
            }
        }

        void CheckOutcome(){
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
            AIShipSupplies();
        }

        bool HoldsObjective(int site){return Owner(site)==Player.Id;}

        void PlanRaid(Host host,int day){
            if(AssignedConvoyOrder(host))return;
            host.RaidSite=-1;
            if(host.Realm==Realm.Mordor&&host.Name==ReliefRival&&Relief==ReliefResult.Active){
                PlanReliefRaid(host);
                return;
            }
            if(!Hostile(host.Realm,Player.Id))return;
            if(Player.Id==Realm.Gondor&&host.Realm==Realm.Mordor){
                int station=Station(host);
                int objective=Owner(WorldMap.Osgiliath)==Realm.Gondor?WorldMap.Osgiliath:WorldMap.MinasTirith;
                if((day>=3||station!=WorldMap.BaradDur)&&Hostile(host.Realm,Owner(objective))&&Assign(host,WorldMap.Position(objective)))host.RaidSite=objective;
                return;
            }
            // Nearby rivals occasionally test the player's border. Other forces garrison their own seats.
            Faction rival=Factions.Get(host.Realm);
            if(day%7!=5||host.Realm!=Owner(Player.Target)||
                Station(host)!=rival.Home||host.Position.Distance(WorldMap.Position(Player.Home))>94)return;
            if(Hostile(host.Realm,Owner(Player.Home))&&Assign(host,WorldMap.Position(Player.Home)))host.RaidSite=Player.Home;
        }

        void Supply(Host host){
            int station=Station(host);
            Land land=WorldMap.Sample(host.Position);
            int production=0;
            if(station>=0&&Supports(host,Owner(station)))
                production=host.Marching?Math.Min(3,WorldMap.Sites[station].Stores):WorldMap.Sites[station].Stores;
            else if(!host.Marching&&!ProtectingConvoy(host)&&(land.Biome==Biome.Plains||land.Biome==Biome.Woodland))production=2;
            int consumption=Day%2==0||production==0&&(host.Marching||ProtectingConvoy(host))?1:0;
            host.Provisions=Math.Max(0,Math.Min(16,host.Provisions+production-consumption));
            if(host.Provisions==0&&consumption>0)host.Units.Lose(6);
        }

        bool Move(MarchPath order,double mounted,int provisions,double days,out double restingSeconds,double speed=1){
            double pace=(14.4+11.2*mounted*mounted)*days*speed;
            if(provisions<4)pace*=.7+.075*provisions;
            double budget=pace,travelled=0;
            while(order.Marching&&pace>1e-8){
                if(order.SegmentCost<=1e-8||order.SegmentDay!=Day){
                    MapPoint target=order.Route[order.Waypoint];
                    double distance=order.Position.Distance(target);
                    order.SegmentEndsLeg=distance<=2;
                    order.SegmentEnd=order.SegmentEndsLeg?target:order.Position.Towards(target,2/distance);
                    double weather=WorldMap.Weather(order.Position.East,order.Position.North,Day).Travel;
                    order.SegmentCost=TerrainRoutes.MovementCost(order.Position,order.SegmentEnd)/weather;
                    order.SegmentDay=Day;
                    if(distance>1e-9)order.Heading=Math.Atan2(target.East-order.Position.East,target.North-order.Position.North)*180/Math.PI;
                }
                if(pace<order.SegmentCost){
                    double progress=pace/order.SegmentCost;
                    travelled+=order.Position.Distance(order.SegmentEnd)*progress;
                    order.Position=order.Position.Towards(order.SegmentEnd,progress);
                    order.SegmentCost-=pace;
                    pace=0;
                    break;
                }
                travelled+=order.Position.Distance(order.SegmentEnd);
                order.Position=order.SegmentEnd;
                pace-=order.SegmentCost;
                order.SegmentCost=0;
                if(order.SegmentEndsLeg)order.Waypoint++;
            }
            order.MetresMarched+=travelled*WorldMap.MetresPerMapUnit;
            restingSeconds=days*SecondsPerDay*(pace/budget);
            return travelled>0;
        }

        void EnlistDefender(Force attacker,Force candidate,int station,bool hostileStation){
            if(candidate.Strength<=0)return;
            if(attacker.Brigade!=null||candidate.Brigade!=null)return;
            if(ProtectingConvoy(attacker.Army)||ProtectingConvoy(candidate.Army)||
               RaidingConvoy(attacker.Army)||RaidingConvoy(candidate.Army))return;
            bool field=attacker.Brigade!=null||candidate.Brigade!=null;
            double range=field?BrigadeEncounter:EncounterRange;
            bool garrison=hostileStation&&WorldMap.NearestSite(candidate.Position,field?BrigadeStation:StationRange)==station;
            if(garrison||candidate.Position.Distance(attacker.Position)<range)opponents.Add(candidate);
        }

        bool ResolveGround(Force force){
            Host host=force.Army;
            if(RaidingConvoy(host))return true;
            MapPoint position=force.Position;
            int station=WorldMap.NearestSite(position,force.Brigade==null?StationRange:BrigadeStation);
            if(force.Brigade!=null)return true;
            bool hostileStation=station>=0&&Hostile(host.Realm,Owner(station));
            opponents.Clear();
            int fort=hostileStation?WorldMap.Sites[station].Fort*7:0;
            foreach(Host other in hosts){
                if(!Hostile(other.Realm,host.Realm))continue;
                EnlistDefender(force,new Force(other),station,hostileStation);
                foreach(Battalion brigade in other.Units.Battalions)
                    if(brigade.Order!=null)EnlistDefender(force,new Force(other,brigade),station,hostileStation);
            }
            if(hostileStation||opponents.Count>0){
                string place=station<0?"in the field":"at "+WorldMap.Sites[station].Name;
                Biome biome=WorldMap.Sample(position).Biome;
                bool open=!hostileStation&&(biome==Biome.Plains||biome==Biome.Hills);
                double enemyMounted=0,defencePower=fort;
                int defence=0;
                foreach(Force defender in opponents){
                    defence+=defender.Strength;
                    enemyMounted+=defender.Strength*defender.Mounted;
                    defencePower+=defender.Power(false,open,force.Mounted);
                }
                enemyMounted/=Math.Max(1,defence);
                string name=force.Brigade==null?host.Name:host.Name+" brigade #"+force.Brigade.Number;
                if(force.Power(true,open,enemyMounted)<=defencePower){
                    int losses=Math.Max(1,force.Strength/Math.Max(2,2*opponents.Count));
                    foreach(Force defender in opponents)Inflict(defender,Math.Min(losses,defender.Strength-1));
                    Inflict(force,force.Strength);
                    Report(name+" was defeated "+place+".");
                    return false;
                }
                Inflict(force,Math.Min(force.Strength-1,(defence+fort)/2));
                foreach(Force defender in opponents)Inflict(defender,defender.Strength);
                Report(name+(hostileStation?" took "+WorldMap.Sites[station].Name:" won a battle "+place)+".");
            }
            if(station>=0&&(Owner(station)==Realm.Wild||hostileStation)){
                ownership[station]=host.Realm;
                TerritoryRevision++;
                host.Provisions=Math.Min(16,host.Provisions+WorldMap.Sites[station].Stores);
            }
            return true;
        }

        void Inflict(Force force,int casualties,float presentationDelay=0){
            if(casualties<=0)return;
            TakeCasualties(force,casualties,presentationDelay);
            if(force.Army.Strength==0)hosts.Remove(force.Army);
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
