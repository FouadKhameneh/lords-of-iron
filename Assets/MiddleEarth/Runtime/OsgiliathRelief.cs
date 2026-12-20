using System;
using System.IO;
using UnityEngine;

namespace MiddleEarth {
    enum ReliefResult { Inactive, Active, Secured, ConvoyLost, CrossingLost }

    public sealed partial class Campaign {
        const string ReliefRival = "Ithilien Vanguard";
        internal const int ReliefHoldDays = 5;
        internal const int ReliefReward = 8;
        int reliefConvoyNumber;
        internal ReliefResult Relief { get; private set; }
        internal SupplyConvoy ReliefConvoy => convoys.Find(c => c.Number == reliefConvoyNumber);
        internal Host ReliefVanguard => hosts.Find(h => h.Realm == Realm.Mordor && h.Name == ReliefRival);

        void BeginRelief(SupplyConvoy convoy) {
            if (convoy == null || Relief != ReliefResult.Inactive) return;
            reliefConvoyNumber = convoy.Number;
            Relief = ReliefResult.Active;
            // The patrol slipped north of the road before the campaign began.
            foreach (var camp in new[] { new MapPoint(768,197), new MapPoint(762,194), new MapPoint(760,187) }) {
                if (!WorldMap.Passable(camp, WorldMap.Sample(camp))) continue;
                if (navigation.Find(camp, WorldMap.Position(WorldMap.Osgiliath)).Length == 0) continue;
                AddStartingArmy(new Host(ReliefRival, Realm.Mordor, camp, 54));
                break;
            }
            Report("Relief of Osgiliath: keep the crossing and get the wagons to the guard.");
        }

        void PlanReliefRaid(Host host) {
            if (Day < 1 || host.Units.RalliedStrength == 0 || host.Provisions < 4 ||
                !Hostile(host.Realm, Player.Id) || AssignedConvoyOrder(host)) return;
            SupplyConvoy convoy = ReliefConvoy;
            int escort = convoy?.Escort?.Units.RalliedStrength ?? 0;
            if (convoy != null && convoy.Active && convoy.Raider == null && convoy.Repelled != host &&
                escort + 3 < host.Units.RalliedStrength && OrderInterception(host, convoy, RaidRendezvous(host, convoy))) {
                Report(host.Name + " is moving to cut the supply road.");
                return;
            }
            int crossing = WorldMap.Osgiliath;
            if (Hostile(host.Realm, Owner(crossing)) && Assign(host, WorldMap.Position(crossing))) {
                host.RaidSite = crossing;
                Report(host.Name + " is marching on Osgiliath.");
            }
        }

        static MapPoint RaidRendezvous(Host host, SupplyConvoy convoy) {
            MapPoint at = convoy.Travel.Position;
            double lead = host.Position.Distance(at);
            // Ride ahead of the slow wagons, then pursue if they pass the meeting point first.
            for (int i = convoy.Travel.Waypoint; i < convoy.Travel.Route.Length; i++) {
                MapPoint next = convoy.Travel.Route[i];
                double leg = at.Distance(next);
                if (leg > lead) return at.Towards(next, lead / leg);
                at = next;
                lead -= leg;
            }
            return at;
        }

        void CheckRelief() {
            if (Relief != ReliefResult.Active) return;
            if (Owner(WorldMap.Osgiliath) != Player.Id) {
                Relief = ReliefResult.CrossingLost;
                Report("Relief failed. Osgiliath fell.");
                return;
            }
            SupplyConvoy convoy = ReliefConvoy;
            if (convoy == null || convoy.Result == ConvoyResult.Captured || convoy.Result == ConvoyResult.Lost) {
                Relief = ReliefResult.ConvoyLost;
                Report("Relief failed. The Osgiliath shipment was lost.");
                return;
            }
            if (convoy.Result != ConvoyResult.Delivered || Day < ReliefHoldDays) return;
            Relief = ReliefResult.Secured;
            Treasury += ReliefReward;
            Report("Relief complete. The crossing held and the wagons arrived. +8 silver.");
        }

        void WriteRelief(BinaryWriter writer) {
            writer.Write((int)Relief);
            writer.Write(reliefConvoyNumber);
        }

        void ReadRelief(BinaryReader reader) {
            Relief = ReadEnum<ReliefResult>(reader);
            reliefConvoyNumber = Count(reader, convoyNumber);
            if (Relief != ReliefResult.Inactive && (Player.Id != Realm.Gondor || ReliefConvoy == null))
                throw new InvalidDataException("Invalid Osgiliath relief operation.");
        }

        internal static bool CheckOsgiliathRelief() {
            var exposed = new Campaign(Realm.Gondor);
            exposed.SeedOpeningSupplies();
            var convoy = exposed.ReliefConvoy;
            if (convoy == null || exposed.ReliefVanguard == null) return false;
            exposed.Advance();
            bool grace = !exposed.ReliefVanguard.Marching;
            exposed.ElapseSeconds(60);
            bool diversion = convoy.Raider == exposed.ReliefVanguard;
            using var save = new MemoryStream();
            exposed.Save(save);
            save.Position = 0;
            var restored = Load(save);
            bool saveRestored = restored.Relief == ReliefResult.Active &&
                restored.ReliefConvoy.Raider == restored.ReliefVanguard;
            bool truce = restored.Negotiate(Realm.Mordor,TreatyAction.Peace) &&
                restored.ReliefConvoy.Raider == null && !restored.ReliefVanguard.Marching;
            exposed.Elapse(ReliefHoldDays);
            bool loss = exposed.Relief == ReliefResult.ConvoyLost;

            var diverted = new Campaign(Realm.Gondor);
            diverted.SeedOpeningSupplies();
            bool escort = diverted.SendEscort(diverted.hosts[0],diverted.ReliefConvoy);
            diverted.Advance();
            diverted.ElapseSeconds(60);
            bool assault = diverted.ReliefVanguard?.RaidSite == WorldMap.Osgiliath;
            using var response = new MemoryStream();
            diverted.Save(response);
            response.Position = 0;
            var guarded = Load(response);
            Host garrison = guarded.ReliefConvoy.Receiver;
            bool reinforced = guarded.Recruit(garrison) && guarded.Recruit(garrison);
            diverted.Elapse(ReliefHoldDays);
            guarded.Elapse(ReliefHoldDays);
            bool crossingLost = diverted.Relief == ReliefResult.CrossingLost;
            bool defended = guarded.Relief == ReliefResult.Secured && guarded.ReliefConvoy.Result == ConvoyResult.Delivered;
            Debug.Log($"LORDS_OF_IRON_RELIEF: grace {grace}; diversion {diversion}; restored {saveRestored}; "+
                $"truce {truce}; convoy captured {loss}; escort {escort}; assault {assault}; " +
                $"crossing lost {crossingLost}; reinforced {reinforced}; defended {defended}; guarded outcome {guarded.Relief}");
            return grace && diversion && saveRestored && truce && loss && escort && assault &&
                crossingLost && reinforced && defended;
        }
    }

    public sealed partial class CampaignView {
        bool ShowRelief => campaign.Relief != ReliefResult.Inactive &&
            !atlasOpen && !help && !logisticsOpen && !diplomacyOpen && !showCompanies && Screen.height >= 490;

        Rect ReliefRect() {
            float width = Mathf.Min(314, Screen.width*.43f);
            return new Rect(Screen.width-width-16, ShowLegend ? 124 : 98, width, 158);
        }

        void DrawRelief() {
            Rect box = ReliefRect();
            Panel(box);
            float x = box.x+12, y = box.y+7, w = box.width-24;
            var convoy = campaign.ReliefConvoy;
            Host vanguard = campaign.ReliefVanguard;
            GUI.Label(new Rect(x,y,w,25), "Relief of Osgiliath", section);
            string convoyState = convoy.Result switch {
                ConvoyResult.Delivered => "Wagons delivered",
                ConvoyResult.Captured => "Wagons captured",
                ConvoyResult.Lost => "Wagons lost",
                _ => convoy.Escort == null ? "Wagons unescorted" : convoy.Joined ? "Wagons escorted" : "Waiting for escort"
            };
            bool held = campaign.Owner(WorldMap.Osgiliath) == campaign.Player.Id;
            int days = Mathf.Min(campaign.Day, Campaign.ReliefHoldDays);
            GUI.Label(new Rect(x,y+28,w,38), held ?
                $"Hold the crossing  •  {days}/{Campaign.ReliefHoldDays} days\n{convoyState}" : "Crossing lost\n"+convoyState, body);
            string intel = campaign.Relief switch {
                ReliefResult.Secured => "Relief complete. +8 silver.",
                ReliefResult.ConvoyLost => "Relief failed. The shipment was lost.",
                ReliefResult.CrossingLost => "Relief failed. Osgiliath fell.",
                _ when vanguard == null => "The vanguard has been defeated.",
                _ when campaign.Relations(campaign.Player.Id,vanguard.Realm) != Standing.AtWar => "The vanguard stands down under the truce.",
                _ when convoy.Raider == vanguard => "The vanguard is intercepting the wagons.",
                _ when vanguard.Marching && vanguard.RaidSite == WorldMap.Osgiliath => "The vanguard is marching on the crossing.",
                _ => "Ithilien Vanguard   /   " + vanguard.Strength + " troops\nScouts north of the supply road."
            };
            GUI.Label(new Rect(x,y+70,w,36), intel, body);
            bool canEscort = campaign.CanEscort(selectedHost,convoy);
            float width = canEscort ? (w-10)/3 : (w-5)*.5f;
            bool canReinforce = campaign.Relief == ReliefResult.Active && campaign.CanRecruit(convoy.Receiver) &&
                campaign.Station(convoy.Receiver) == WorldMap.Osgiliath;
            if (Button(new Rect(x,y+113,width,28), canReinforce ? "Reinforce" : "Crossing")) {
                MapPoint point = WorldMap.Position(WorldMap.Osgiliath);
                Inspect(point, WorldMap.Osgiliath);
                FlyTo(point, 26);
                if (canReinforce) {
                    SelectArmy(convoy.Receiver);
                    OpenCompanies(ArmySheet.Recruit);
                }
            }
            if (Button(new Rect(x+width+5,y+113,width,28), "Wagons")) {
                FlyTo(convoy.Travel.Position, 24);
                ToggleLogistics(convoy);
            }
            if (canEscort && Button(new Rect(x+2*(width+5),y+113,width,28), "Escort")) {
                status = campaign.SendEscort(selectedHost,convoy)
                    ? campaign.Dispatches[0] : "The selected army cannot reach the wagons.";
                RefreshRoute();
            }
        }
    }
}
