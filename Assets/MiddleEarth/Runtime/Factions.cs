using System;
using System.Collections.Generic;

namespace MiddleEarth {
    public enum Realm {
        Wild,Gondor,DolAmroth,Ithilien,Rohan,Westfold,Dale,LakeTown,Beornings,Woodmen,Bree,Dunedain,Lindon,Rivendell,Lorien,Woodland,Erebor,IronHills,Firebeards,Broadbeams,Ironfists,Stiffbeards,Blacklocks,Stonefoots,Shire,Buckland,Tookland,Fangorn,Druedain,Lossoth,Mordor,Morgul,Isengard,DolGuldur,Moria,GoblinTown,Gundabad,Dunland,Rhun,NearHarad,FarHarad,Umbar,Khand
    }
    public enum Alignment { Independent, West, Shadow }
    public enum FactionGroup { Men, Elves, Dwarves, Hobbits, Other, Shadow }

    public sealed class Faction {
        public readonly Realm Id;
        public readonly string Name, Army;
        public readonly FactionGroup Group;
        public readonly Alignment Side;
        public readonly int Home, Target, SecondTarget, Strength, Treasury;
        public readonly uint Tint;

        internal Faction(Realm id,string name,FactionGroup group,Alignment side,string home,string target,
                         string army,int strength,int treasury,uint tint,string secondTarget=null){
            Id=id;Name=name;Group=group;Side=side;Army=army;
            Home=FindSite(home);
            Target=FindSite(target);
            SecondTarget=secondTarget==null?-1:FindSite(secondTarget);
            Strength=strength;Treasury=treasury;Tint=tint;
            if(WorldMap.Sites[Home].Allegiance!=id)
                throw new InvalidOperationException(home+" is not held by "+name+" at the start.");
        }

        static int FindSite(string name){
            int index=Array.FindIndex(WorldMap.Sites,site=>site.Name==name);
            if(index<0)throw new InvalidOperationException("Missing campaign settlement: "+name);
            return index;
        }

        public string Objective {
            get {
                string targets=WorldMap.Sites[Target].Name;
                if(SecondTarget>=0)targets+=" and "+WorldMap.Sites[SecondTarget].Name;
                return "Hold "+WorldMap.Sites[Home].Name+". Capture "+targets+".";
            }
        }
        public string AlignmentName {
            get { return Side==Alignment.West?"Free Peoples":Side==Alignment.Shadow?"Shadow coalition":"Independent"; }
        }
        public int StartingSites {
            get {
                int count=0;
                foreach(Site site in WorldMap.Sites)if(site.Allegiance==Id)count++;
                return count;
            }
        }
    }

    public static class Factions {
        static readonly Faction[] roster={
            new Faction(Realm.Gondor,"Gondor",FactionGroup.Men,Alignment.West,"Minas Tirith","Black Gate",
                "Guard of the White City",94,18,0x69A8D2,"Barad-dûr"),
            new Faction(Realm.DolAmroth,"Dol Amroth",FactionGroup.Men,Alignment.West,"Dol Amroth","Umbar",
                "Swan Knights",74,18,0x749DD7),
            new Faction(Realm.Ithilien,"Rangers of Ithilien",FactionGroup.Men,Alignment.West,"Henneth Annûn","Minas Morgul",
                "Ithilien Rangers",56,15,0x72996B),
            new Faction(Realm.Rohan,"Rohan",FactionGroup.Men,Alignment.West,"Edoras","Isengard",
                "Riders of the Mark",82,18,0xD1B56D),
            new Faction(Realm.Westfold,"Westfold",FactionGroup.Men,Alignment.West,"Helm's Deep","Dunland Stockade",
                "Hornburg Guard",66,15,0xC79051),
            new Faction(Realm.Dale,"Dale",FactionGroup.Men,Alignment.West,"Dale","East Road Muster",
                "Bardings",68,15,0x91A4AD),
            new Faction(Realm.LakeTown,"Lake-town",FactionGroup.Men,Alignment.West,"Lake-town","Running River Landing",
                "Lake-town Watch",48,15,0x628F9C),
            new Faction(Realm.Beornings,"Beornings",FactionGroup.Men,Alignment.West,"Beorn’s House","Goblin-town",
                "Ford Wardens",62,15,0xA99662),
            new Faction(Realm.Woodmen,"Woodmen of Mirkwood",FactionGroup.Men,Alignment.West,"Woodmen’s Hall","East Bight Outpost",
                "Forest Hunters",54,14,0x7F9B57),
            new Faction(Realm.Bree,"Bree-land",FactionGroup.Men,Alignment.West,"Bree","Amon Sûl",
                "Bree Watch",44,13,0xA18B71),
            new Faction(Realm.Dunedain,"Northern Dúnedain",FactionGroup.Men,Alignment.West,"Rangers’ Camp","Fornost",
                "Northern Rangers",52,14,0x91A098),
            new Faction(Realm.Lindon,"Lindon",FactionGroup.Elves,Alignment.West,"Grey Havens","Western Road Watch",
                "Haven Guard",70,17,0x73A6BB),
            new Faction(Realm.Rivendell,"Rivendell",FactionGroup.Elves,Alignment.West,"Rivendell","Goblin-town",
                "Imladris Guard",69,16,0x89BDCB),
            new Faction(Realm.Lorien,"Lothlórien",FactionGroup.Elves,Alignment.West,"Caras Galadhon","Dol Guldur",
                "Galadhrim",74,17,0xC3C776),
            new Faction(Realm.Woodland,"Woodland Realm",FactionGroup.Elves,Alignment.West,"Woodland Realm","East Bight Outpost",
                "Woodland Guard",75,17,0x80AE72),
            new Faction(Realm.Erebor,"Erebor · Longbeards",FactionGroup.Dwarves,Alignment.West,"Erebor","East Road Muster",
                "Guard of Erebor",78,18,0xD1A264),
            new Faction(Realm.IronHills,"Iron Hills · Longbeards",FactionGroup.Dwarves,Alignment.West,"Dáin's Hall","Eastern Muster",
                "Iron Hills Guard",71,16,0xAF9290),
            new Faction(Realm.Firebeards,"Firebeards",FactionGroup.Dwarves,Alignment.West,"Firebeard Hold","Nogrod",
                "Firebeard Company",61,15,0xC78165),
            new Faction(Realm.Broadbeams,"Broadbeams",FactionGroup.Dwarves,Alignment.West,"Broadbeam Hold","Belegost",
                "Broadbeam Company",60,15,0xD6A280),
            new Faction(Realm.Ironfists,"Ironfists",FactionGroup.Dwarves,Alignment.Independent,"Ironfist Outpost","Northern Mine",
                "Ironfist Company",59,15,0xA29CB3),
            new Faction(Realm.Stiffbeards,"Stiffbeards",FactionGroup.Dwarves,Alignment.Independent,"Stiffbeard Outpost","Highland Mine",
                "Stiffbeard Company",58,15,0xAC917B),
            new Faction(Realm.Blacklocks,"Blacklocks",FactionGroup.Dwarves,Alignment.Independent,"Blacklock Outpost","East Ridge Mine",
                "Blacklock Company",58,15,0xA982A9),
            new Faction(Realm.Stonefoots,"Stonefoots",FactionGroup.Dwarves,Alignment.Independent,"Stonefoot Outpost","Southern Mine",
                "Stonefoot Company",61,15,0xA7A399),
            new Faction(Realm.Shire,"The Shire",FactionGroup.Hobbits,Alignment.West,"Hobbiton","Shire Road Camp",
                "Shire Shiriffs",43,14,0x89AC67),
            new Faction(Realm.Buckland,"Buckland",FactionGroup.Hobbits,Alignment.West,"Bucklebury","Old Forest Watch",
                "Buckland Watch",42,13,0x9DAD68),
            new Faction(Realm.Tookland,"Tookland",FactionGroup.Hobbits,Alignment.West,"Tuckborough","Southfarthing Road Camp",
                "Took Archers",45,14,0xB2AA5E),
            new Faction(Realm.Fangorn,"Ents of Fangorn",FactionGroup.Other,Alignment.West,"Derndingle","Isengard",
                "Fangorn Host",72,16,0x7E9C54),
            new Faction(Realm.Druedain,"Drúedain",FactionGroup.Other,Alignment.West,"Drúadan Forest","Forest Road Camp",
                "Forest Scouts",46,13,0xB19D74),
            new Faction(Realm.Lossoth,"Lossoth of Forochel",FactionGroup.Other,Alignment.Independent,"Forochel Camp","Icebay Watch",
                "Snow Scouts",46,13,0xA9C4D2),
            new Faction(Realm.Mordor,"Mordor",FactionGroup.Shadow,Alignment.Shadow,"Barad-dûr","Osgiliath",
                "Gorgoroth Levy",67,24,0xBF5247,"Minas Tirith"),
            new Faction(Realm.Morgul,"Minas Morgul",FactionGroup.Shadow,Alignment.Shadow,"Minas Morgul","Henneth Annûn",
                "Morgul Guard",65,16,0xA77DB1),
            new Faction(Realm.Isengard,"Isengard",FactionGroup.Shadow,Alignment.Shadow,"Isengard","Helm's Deep",
                "Uruk-hai of Orthanc",81,18,0x9A9B91),
            new Faction(Realm.DolGuldur,"Dol Guldur",FactionGroup.Shadow,Alignment.Shadow,"Dol Guldur","Caras Galadhon",
                "Host of Dol Guldur",67,16,0x96698D),
            new Faction(Realm.Moria,"Orcs of Moria",FactionGroup.Shadow,Alignment.Shadow,"Moria","Ost-in-Edhil",
                "Moria Warband",66,14,0x927877),
            new Faction(Realm.GoblinTown,"Goblin-town",FactionGroup.Shadow,Alignment.Shadow,"Goblin-town","Rivendell",
                "High Pass Goblins",60,14,0xB28560),
            new Faction(Realm.Gundabad,"Orcs of Gundabad",FactionGroup.Shadow,Alignment.Shadow,"Mount Gundabad","Framsburg",
                "Gundabad Warband",63,15,0x99705E),
            new Faction(Realm.Dunland,"Dunlendings",FactionGroup.Shadow,Alignment.Shadow,"Dunland Stockade","Helm's Deep",
                "Dunland Clans",57,14,0xAD824E),
            new Faction(Realm.Rhun,"Easterlings of Rhûn",FactionGroup.Shadow,Alignment.Shadow,"Eastern Muster","Dale",
                "Easterling Vanguard",71,16,0xBD9051),
            new Faction(Realm.NearHarad,"Near Harad",FactionGroup.Shadow,Alignment.Shadow,"Near Harad Camp","South Ithilien Watch",
                "Harad Vanguard",64,16,0xCFA361),
            new Faction(Realm.FarHarad,"Far Harad Expedition",FactionGroup.Shadow,Alignment.Shadow,"Far Harad Camp","Southern Road Watch",
                "Far Harad Host",59,15,0xCA8055),
            new Faction(Realm.Umbar,"Corsairs of Umbar",FactionGroup.Shadow,Alignment.Shadow,"Umbar","Pelargir",
                "Corsair Landing Force",70,16,0x876FA1),
            new Faction(Realm.Khand,"Variags of Khand",FactionGroup.Shadow,Alignment.Shadow,"Khand Camp","Eastern March Watch",
                "Variag Riders",62,15,0xCB836D),
        };
        public static IReadOnlyList<Faction> Roster { get { return roster; } }
        public static Faction Get(Realm realm){return roster[(int)realm-1];}

        public static bool Allied(Realm first,Realm second){
            if(first==second)return true;
            if(first==Realm.Wild||second==Realm.Wild)return false;
            Alignment side=Get(first).Side;
            return side!=Alignment.Independent&&side==Get(second).Side;
        }
    }
}
