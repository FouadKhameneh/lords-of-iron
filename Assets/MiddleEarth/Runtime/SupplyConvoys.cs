using System;
using System.Collections.Generic;

namespace MiddleEarth {
    enum ConvoyResult { Active, Delivered, Captured, Lost }

    sealed class SupplyConvoy {
        public readonly int Number,Depot;
        public readonly Realm Realm;
        public readonly MarchPath Travel;
        public readonly string RecipientName;
        public Host Receiver,Escort,Raider,Repelled;
        public bool Joined;
        public int Received;
        public ConvoyResult Result;

        public SupplyConvoy(int number,int depot,Realm realm,Host receiver,string recipientName,MapPoint start){
            Number=number;Depot=depot;Realm=realm;Receiver=receiver;RecipientName=recipientName;Travel=new MarchPath(start);
        }

        public bool Active=>Result==ConvoyResult.Active;
        public bool WaitingForEscort=>Escort!=null&&!Joined;
        public string Name=>"Convoy "+Number;
        public double RemainingMetres {
            get {
                MapPoint at=Travel.Position;
                double length=0;
                for(int i=Travel.Waypoint;i<Travel.Route.Length;i++){
                    length+=at.Distance(Travel.Route[i]);
                    at=Travel.Route[i];
                }
                return length*WorldMap.MetresPerMapUnit;
            }
        }
    }

    public sealed partial class Campaign {
        internal const int ConvoyCost=4,CratesPerConvoy=10;
        internal const double ConvoyMapUnitsPerDay=9.6,ConvoyTransferRange=.075;
        const double EscortJoinRange=1.5*WorldMap.HeightScale,RaidRange=.092;
        readonly List<SupplyConvoy> convoys=new List<SupplyConvoy>();
        readonly double[] depotAvailable=new double[WorldMap.Sites.Length];
        int convoyNumber;
        internal IReadOnlyList<SupplyConvoy> Convoys=>convoys;

        internal bool SupplyDepot(int site)=>site>=0&&site<ownership.Length&&ownership[site]==Player.Id&&WorldMap.Sites[site].Stores>0;
        internal string DispatchBlock(int depot,Host receiver){
            if(!Controls(receiver))return "Select one of your armies.";
            if(!SupplyDepot(depot))return "Choose a settlement you own with stores.";
            if(Treasury<ConvoyCost)return "Four silver is required.";
            if(depotAvailable[depot]>ElapsedDays)return "This depot is loading its next convoy.";
            if(receiver.Position.Distance(WorldMap.Position(depot))<ConvoyTransferRange)return "The army is already at this depot.";
            if(convoys.Exists(c=>c.Active&&c.Receiver==receiver))return "This army already has a convoy on the road.";
            return null;
        }

        internal SupplyConvoy DispatchSupply(int depot,Host receiver){
            if(DispatchBlock(depot,receiver)!=null)return null;
            SupplyConvoy shipment=CreateShipment(depot,receiver);
            if(shipment==null)return null;
            Treasury-=ConvoyCost;
            Report(shipment.Name+" left "+WorldMap.Sites[depot].Name+" for "+receiver.Name+".");
            return shipment;
        }

        SupplyConvoy CreateShipment(int depot,Host receiver){
            if(depotAvailable[depot]>ElapsedDays||convoys.Exists(c=>c.Active&&c.Receiver==receiver))return null;
            MapPoint source=WorldMap.Position(depot);
            if(source.Distance(receiver.Position)<ConvoyTransferRange)return null;
            MapPoint[] path=navigation.Find(source,receiver.Position);
            if(path.Length==0)return null;
            var convoy=new SupplyConvoy(++convoyNumber,depot,receiver.Realm,receiver,receiver.Name,source);
            convoy.Travel.SetRoute(path);
            convoys.Add(convoy);
            depotAvailable[depot]=ElapsedDays+1;
            return convoy;
        }

        internal void SeedOpeningSupplies(){
            if(Player.Id!=Realm.Gondor&&Player.Id!=Realm.Mordor)return;
            foreach(Host army in hosts){
                if(army.Name!="Osgiliath Guard"&&army.Name!="Black Gate Host")continue;
                int home=Factions.Get(army.Realm).Home;
                if(Owner(home)==army.Realm)CreateShipment(home,army);
            }
            if(Player.Id==Realm.Gondor)BeginRelief(convoys.Find(c=>c.Realm==Player.Id&&c.RecipientName=="Osgiliath Guard"));
        }

        void AIShipSupplies(){
            foreach(SupplyConvoy convoy in convoys){
                if(!convoy.Active||convoy.Realm==Player.Id||convoy.Travel.Marching||convoy.Receiver==null||
                   !hosts.Contains(convoy.Receiver))continue;
                MapPoint[] reroute=navigation.Find(convoy.Travel.Position,convoy.Receiver.Destination);
                if(reroute.Length>0)convoy.Travel.SetRoute(reroute);
            }

            // Resupply a rival operating away from its own depot. Bound dispatches on the continental map.
            int dispatched=0;
            foreach(Host army in hosts){
                if(dispatched>=2)break;
                if(!Hostile(Player.Id,army.Realm)||army.Provisions>7)continue;
                int depot=Factions.Get(army.Realm).Home;
                if(Owner(depot)!=army.Realm||WorldMap.Sites[depot].Stores<=0||
                   army.Position.Distance(WorldMap.Position(depot))>125)continue;
                if(CreateShipment(depot,army)!=null)dispatched++;
            }
        }

        internal bool CanEscort(Host army,SupplyConvoy convoy)=>Controls(army)&&convoy!=null&&convoy.Active&&
            Supports(army,convoy.Realm)&&convoy.Escort==null&&army.Units.RalliedStrength>0&&army!=convoy.Receiver;

        internal bool SendEscort(Host army,SupplyConvoy convoy){
            if(!CanEscort(army,convoy))return false;
            if(army.Position.Distance(convoy.Travel.Position)<=EscortJoinRange)army.Travel.SetRoute(Array.Empty<MapPoint>());
            else if(!Assign(army,convoy.Travel.Position))return false;
            ReleaseConvoyOrders(army);
            convoy.Escort=army;
            army.RaidSite=-1;
            Report(army.Name+" ordered to escort "+convoy.Name+".");
            return true;
        }

        internal bool CanIntercept(Host army,SupplyConvoy convoy)=>Controls(army)&&convoy!=null&&convoy.Active&&
            Hostile(army.Realm,convoy.Realm)&&convoy.Raider==null&&army.Units.RalliedStrength>0;

        internal bool Intercept(Host army,SupplyConvoy convoy)=>
            CanIntercept(army,convoy)&&OrderInterception(army,convoy,convoy.Travel.Position);

        bool OrderInterception(Host army,SupplyConvoy convoy,MapPoint destination){
            if(army.Position.Distance(convoy.Travel.Position)<=RaidRange)army.Travel.SetRoute(Array.Empty<MapPoint>());
            else if(!Assign(army,destination))return false;
            ReleaseConvoyOrders(army);
            convoy.Raider=army;
            army.RaidSite=-1;
            if(Controls(army))Report(army.Name+" ordered to intercept "+convoy.Name+".");
            return true;
        }

        internal void ReleaseEscort(SupplyConvoy convoy){
            if(convoy?.Escort==null||!Controls(convoy.Escort))return;
            convoy.Escort.Travel.SetRoute(Array.Empty<MapPoint>());
            convoy.Escort=null;
            convoy.Joined=false;
            Report(convoy.Name+" released its escort.");
        }

        internal bool Redirect(SupplyConvoy convoy){
            if(convoy==null||!convoy.Active||convoy.Realm!=Player.Id||!Controls(convoy.Receiver))return false;
            MapPoint[] route=navigation.Find(convoy.Travel.Position,convoy.Receiver.Position);
            if(route.Length==0&&convoy.Travel.Position.Distance(convoy.Receiver.Position)>ConvoyTransferRange)return false;
            convoy.Travel.SetRoute(route);
            Report(convoy.Name+" is heading for "+convoy.RecipientName+"'s current position.");
            return true;
        }

        internal bool AssignedConvoyOrder(Host army)=>convoys.Exists(c=>c.Active&&(c.Escort==army||c.Raider==army));
        bool RaidingConvoy(Host army)=>convoys.Exists(c=>c.Active&&c.Raider==army);
        bool ProtectingConvoy(Host army)=>convoys.Exists(c=>c.Active&&c.Joined&&c.Escort==army);
        void ReleaseConvoyOrders(Host army){
            foreach(SupplyConvoy convoy in convoys){
                if(army==convoy.Escort){convoy.Escort=null;convoy.Joined=false;}
                if(army==convoy.Raider)convoy.Raider=null;
            }
        }

        void MoveConvoys(double seconds){
            foreach(SupplyConvoy convoy in convoys){
                if(!convoy.Active)continue;
                if(convoy.Receiver==null||!hosts.Contains(convoy.Receiver)){
                    EndConvoy(convoy,ConvoyResult.Lost,convoy.Name+" scattered when its receiving army was lost.");
                    continue;
                }
                if(convoy.Escort!=null){
                    if(!hosts.Contains(convoy.Escort)||!Supports(convoy.Escort,convoy.Realm)||convoy.Escort.Units.RalliedStrength==0){
                        convoy.Escort=null;convoy.Joined=false;
                    }else if(!convoy.Joined&&convoy.Escort.Position.Distance(convoy.Travel.Position)<=EscortJoinRange){
                        convoy.Joined=true;
                        convoy.Escort.Travel.SetRoute(Array.Empty<MapPoint>());
                        if(Controls(convoy.Escort))Report(convoy.Escort.Name+" joined "+convoy.Name+".");
                    }else if(!convoy.Joined&&!convoy.Escort.Marching){
                        convoy.Escort=null;
                    }
                }
                if(!convoy.WaitingForEscort&&convoy.Travel.Marching){
                    double before=convoy.Travel.MetresMarched;
                    Move(convoy.Travel,0,16,seconds/SecondsPerDay,out double rest,2.0/3);
                    if(convoy.Joined){
                        Host escort=convoy.Escort;
                        double travelled=convoy.Travel.MetresMarched-before;
                        escort.Position=convoy.Travel.Position;
                        escort.Travel.Heading=convoy.Travel.Heading;
                        escort.Travel.MetresMarched+=travelled;
                        foreach(Battalion unit in escort.Units.Battalions)
                            if(unit.Order==null)UpdateFatigue(unit,travelled,rest,escort.Provisions);
                    }
                }
                if(convoy.Raider!=null){
                    if(!hosts.Contains(convoy.Raider)||!Hostile(convoy.Raider.Realm,convoy.Realm)||convoy.Raider.Units.RalliedStrength==0){
                        convoy.Raider=null;
                    }else if(!convoy.Raider.Marching&&convoy.Raider.Position.Distance(convoy.Travel.Position)>RaidRange){
                        if(!Assign(convoy.Raider,convoy.Travel.Position))convoy.Raider=null;
                    }
                }
                ResolveConvoyContact(convoy);
                if(convoy.Active&&!convoy.Travel.Marching&&
                   convoy.Travel.Position.Distance(convoy.Receiver.Position)<=ConvoyTransferRange){
                    convoy.Received=DeliverProvisions(convoy.Receiver,CratesPerConvoy);
                    if(convoy.Received<CratesPerConvoy&&convoy.Joined)
                        convoy.Received+=DeliverProvisions(convoy.Escort,CratesPerConvoy-convoy.Received);
                    EndConvoy(convoy,ConvoyResult.Delivered,
                        convoy.Name+" delivered "+convoy.Received+" provisions to "+convoy.RecipientName+(convoy.Joined?" and its escort.":"."));
                }
            }
            if(convoys.Count>36)convoys.RemoveAll(c=>!c.Active&&c.Number!=reliefConvoyNumber&&c.Number<convoyNumber-24);
        }

        static int DeliverProvisions(Host army,int cargo){
            int delivered=Math.Min(cargo,16-army.Provisions);
            army.Provisions+=delivered;
            return delivered;
        }

        void ResolveConvoyContact(SupplyConvoy convoy){
            MapPoint at=convoy.Travel.Position;
            if(convoy.Repelled!=null&&(!hosts.Contains(convoy.Repelled)||convoy.Repelled.Position.Distance(at)>RaidRange*1.35))
                convoy.Repelled=null;
            Host raider=null;
            foreach(Host army in hosts){
                if(army==convoy.Repelled&&convoy.Joined||army.Units.RalliedStrength==0||!Hostile(army.Realm,convoy.Realm)||
                   army.Position.Distance(at)>RaidRange)continue;
                if(raider==null||army.Units.RalliedStrength>raider.Units.RalliedStrength)raider=army;
            }
            if(raider==null)return;
            int guard=convoy.Joined?convoy.Escort.Units.RalliedStrength:0;
            if(guard+3>=raider.Units.RalliedStrength){
                Inflict(new Force(raider),Math.Min(raider.Units.RalliedStrength,Math.Max(1,guard/10)));
                if(convoy.Joined)Inflict(new Force(convoy.Escort),Math.Min(guard-1,Math.Max(1,raider.Strength/16)));
                convoy.Repelled=raider;
                if(convoy.Raider==raider)convoy.Raider=null;
                raider.Travel.SetRoute(Array.Empty<MapPoint>());
                if(convoy.Realm==Player.Id||Controls(raider))Report(convoy.Name+" drove off "+raider.Name+".");
                return;
            }
            if(convoy.Joined)Inflict(new Force(convoy.Escort),Math.Min(guard,Math.Max(1,raider.Units.RalliedStrength/9)));
            convoy.Received=DeliverProvisions(raider,CratesPerConvoy);
            EndConvoy(convoy,ConvoyResult.Captured,raider.Name+" captured "+convoy.Name+" and took "+convoy.Received+" provisions.",raider);
        }

        internal static bool CheckSupplyConvoys(){
            Campaign Sample(out Host escort,out Host receiver,out Host raider){
                var game=new Campaign(Realm.Gondor){SecondsOfDay=60};
                MapPoint depot=WorldMap.Position(WorldMap.MinasTirith);
                escort=game.hosts[0];
                escort.Position=depot;
                receiver=game.hosts[1];
                receiver.Position=new MapPoint(depot.East+.38,depot.North);
                receiver.Provisions=4;
                raider=game.hosts.Find(h=>h.Name=="Black Gate Host");
                return game;
            }
            var run=Sample(out Host escort,out Host receiver,out Host raider);
            int balance=run.Treasury;
            SupplyConvoy convoy=run.DispatchSupply(WorldMap.MinasTirith,receiver);
            if(convoy==null){UnityEngine.Debug.LogError("Logistics fixture had no route.");return false;}
            bool dispatched=run.Treasury==balance-ConvoyCost&&run.DispatchSupply(WorldMap.MinasTirith,receiver)==null;
            bool joined=run.SendEscort(escort,convoy);
            run.ElapseSeconds(200);
            joined&=convoy.Joined&&escort.Position.Distance(convoy.Travel.Position)<1e-8;
            raider.Position=convoy.Travel.Position;
            int raiders=raider.Strength;
            run.ElapseSeconds(1);
            bool protectedCargo=convoy.Active&&convoy.Repelled==raider&&raider.Strength<raiders;
            raider.Position=WorldMap.Position(WorldMap.BlackGate);
            using var save=new System.IO.MemoryStream();
            run.Save(save);save.Position=0;
            Campaign copy=Load(save);
            SupplyConvoy resumed=copy.convoys[0];
            bool restored=resumed.Joined&&resumed.Escort==copy.hosts[0]&&resumed.Receiver==copy.hosts[1]&&
                resumed.Travel.Position.Distance(convoy.Travel.Position)<1e-9;
            run.ElapseSeconds(12000);
            copy.ElapseSeconds(12000);
            bool delivered=convoy.Result==ConvoyResult.Delivered&&resumed.Result==ConvoyResult.Delivered&&
                convoy.Received==CratesPerConvoy&&resumed.Received==convoy.Received&&
                receiver.Provisions==14&&copy.hosts[1].Provisions==14;
            var raid=Sample(out Host attacker,out _,out Host target);
            MapPoint dark=WorldMap.Position(WorldMap.BlackGate);
            target.Position=new MapPoint(dark.East+.42,dark.North);
            SupplyConvoy enemy=raid.CreateShipment(WorldMap.BlackGate,target);
            bool captured=false;
            if(enemy!=null){
                attacker.Provisions=2;
                attacker.Position=enemy.Travel.Position;
                captured=raid.Intercept(attacker,enemy);
                raid.ElapseSeconds(8);
                captured&=enemy.Result==ConvoyResult.Captured&&attacker.Provisions==12;
            }
            var redirect=Sample(out _,out Host mover,out _);
            var offer=redirect.DispatchSupply(WorldMap.MinasTirith,mover);
            bool rerouted=false;
            if(offer!=null){
                mover.Position=new MapPoint(mover.Position.East+.4,mover.Position.North);
                redirect.ElapseSeconds(9000);
                bool waiting=offer.Active&&!offer.Travel.Marching;
                rerouted=redirect.Redirect(offer)&&waiting;
                redirect.ElapseSeconds(9000);
                rerouted&=offer.Result==ConvoyResult.Delivered;
            }
            UnityEngine.Debug.Log($"MIDDLE_EARTH_CONVOYS: paid dispatch {dispatched}; escort joined {joined}; attack repelled {protectedCargo}; saved en route {restored}; delivered {delivered}; intercepted {captured}; rerouted {rerouted}");
            return dispatched&&joined&&protectedCargo&&restored&&delivered&&captured&&rerouted;
        }

        void EndConvoy(SupplyConvoy convoy,ConvoyResult outcome,string message,Host involved=null){
            convoy.Result=outcome;
            convoy.Travel.SetRoute(Array.Empty<MapPoint>());
            if(convoy.Escort!=null)convoy.Escort.Travel.SetRoute(Array.Empty<MapPoint>());
            if(convoy.Raider!=null)convoy.Raider.Travel.SetRoute(Array.Empty<MapPoint>());
            if(convoy.Realm==Player.Id||Controls(involved))Report(message);
            convoy.Escort=convoy.Raider=convoy.Repelled=null;
            convoy.Joined=false;
        }
    }
}
