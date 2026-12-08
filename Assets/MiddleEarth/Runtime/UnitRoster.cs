using System;
using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using A=MiddleEarth.Fieldcraft.Armour;
using H=MiddleEarth.Fieldcraft.Headwear;
using R=MiddleEarth.Fieldcraft.TroopRole;
using S=MiddleEarth.Fieldcraft.Shield;
using W=MiddleEarth.Fieldcraft.Weapon;

namespace MiddleEarth {
    static class UnitRoster {
        static readonly TroopKit[] Humans={
            Kit("March Swordsmen",R.Line,W.Sword,A.Mail,S.Round,H.Nasal),
            Kit("Town Spear Levy",R.Line,W.Spear,A.Gambeson,S.Round,H.Kettle),
            Kit("Tower Shield Guard",R.Guard,W.Sword,A.Plate,S.Heater,H.Nasal),
            Kit("River Pike Company",R.Pike,W.Pike,A.Brigandine,S.None,H.Kettle),
            Kit("Wardens of the Poleaxe",R.Shock,W.Halberd,A.Plate,S.None,H.Nasal),
            Kit("Heralds of the Realm",R.Standard,W.Standard,A.Mail,S.Heater,H.Crest),
            Kit("Border Trackers",R.Skirmisher,W.Bow,A.Leather,S.None,H.Hood),
            Kit("Vale Longbowmen",R.Archer,W.Bow,A.Gambeson,S.None,H.Kettle),
            Kit("City Crossbowmen",R.Crossbow,W.Crossbow,A.Brigandine,S.Buckler,H.Kettle),
            Kit("Banner Lancers",R.Mounted,W.Spear,A.Plate,S.Kite,H.Crest,MountKind.Horse)
        };
        static readonly TroopKit[] Elves={
            Kit("Silverleaf Swords",R.Line,W.Sword,A.Leather,S.Leaf,H.Open),
            Kit("Haven Spear Wardens",R.Line,W.Spear,A.Mail,S.Leaf,H.Leaf),
            Kit("Starlit Gate Guard",R.Guard,W.Sword,A.Plate,S.Leaf,H.Leaf),
            Kit("White Grove Pikes",R.Pike,W.Pike,A.Mail,S.None,H.Leaf),
            Kit("Moonblade Guard",R.Shock,W.Greatsword,A.Plate,S.None,H.Crest),
            Kit("Silver Bough Heralds",R.Standard,W.Standard,A.Mail,S.Leaf,H.Leaf),
            Kit("Glen Pathfinders",R.Skirmisher,W.Dagger,A.Leather,S.None,H.Hood),
            Kit("Starwood Longbows",R.Archer,W.Bow,A.Leather,S.None,H.Open),
            Kit("Mist Riders",R.Mounted,W.Spear,A.Mail,S.Leaf,H.Leaf,MountKind.Horse)
        };
        static readonly TroopKit[] Dwarves={
            Kit("Hall Axe Kin",R.Line,W.Axe,A.Mail,S.Rune,H.Crest),
            Kit("Deep Hall Spearmen",R.Line,W.Spear,A.Brigandine,S.Round,H.Kettle),
            Kit("Stone Gate Guard",R.Guard,W.Hammer,A.Plate,S.Rune,H.Crest),
            Kit("Tunnel Pike Holders",R.Pike,W.Pike,A.Mail,S.None,H.Nasal),
            Kit("Anvil Breakers",R.Shock,W.Hammer,A.Plate,S.None,H.Crest),
            Kit("Hall Standard Keepers",R.Standard,W.Standard,A.Brigandine,S.Rune,H.Crest),
            Kit("Deep Road Scouts",R.Skirmisher,W.Axe,A.Leather,S.Buckler,H.Hood),
            Kit("Forgebolt Crossbows",R.Crossbow,W.Crossbow,A.Brigandine,S.Rune,H.Nasal)
        };
        static readonly TroopKit[] Hobbits={
            Kit("Hedge Spearmen",R.Line,W.Spear,A.Gambeson,S.Buckler,H.Kettle),
            Kit("Lane Shiriffs",R.Line,W.Staff,A.Leather,S.Buckler,H.Open),
            Kit("Ferry Wardens",R.Guard,W.Sword,A.Mail,S.Round,H.Kettle),
            Kit("Green Dragon Standard",R.Standard,W.Standard,A.Gambeson,S.Buckler,H.Hood),
            Kit("Orchard Slings",R.Skirmisher,W.Sling,A.Gambeson,S.None,H.Open),
            Kit("Took Shortbows",R.Archer,W.Bow,A.Leather,S.None,H.Hood)
        };
        static readonly TroopKit[] Orcs={
            Kit("Ash Pit Cutters",R.Line,W.Cleaver,A.Leather,S.Scrap,H.Open),
            Kit("Slag Spear Mob",R.Line,W.Spear,A.Mail,S.Scrap,H.Crest),
            Kit("Ironjaw Guard",R.Guard,W.Mace,A.Plate,S.Scrap,H.Crest),
            Kit("Black Ditch Pikes",R.Pike,W.Pike,A.Brigandine,S.None,H.Nasal),
            Kit("Crag Smashers",R.Shock,W.Hammer,A.Brigandine,S.None,H.Open),
            Kit("Ash Banner Mob",R.Standard,W.Standard,A.Brigandine,S.Scrap,H.Crest),
            Kit("Cinder Bow Stalkers",R.Archer,W.Bow,A.Leather,S.None,H.Hood),
            Kit("Red Muzzle Riders",R.Mounted,W.Cleaver,A.Leather,S.Buckler,H.Nasal,MountKind.Wolf)
        };
        static readonly TroopKit[] Uruks={
            Kit("Furnace Blades",R.Line,W.Cleaver,A.Brigandine,S.Scrap,H.Crest),
            Kit("Isen Shield Rank",R.Guard,W.Sword,A.Plate,S.Scrap,H.Nasal),
            Kit("Orthanc Long Pikes",R.Pike,W.Pike,A.Mail,S.None,H.Crest),
            Kit("White Hand Cleavers",R.Shock,W.Greatsword,A.Plate,S.None,H.Crest),
            Kit("Iron Standard Rank",R.Standard,W.Standard,A.Plate,S.Scrap,H.Crest),
            Kit("Smoke Road Trackers",R.Skirmisher,W.Cleaver,A.Leather,S.Buckler,H.Open),
            Kit("Siege Crossbows",R.Crossbow,W.Crossbow,A.Brigandine,S.Scrap,H.Crest),
            Kit("Iron Collar Riders",R.Mounted,W.Spear,A.Mail,S.Scrap,H.Nasal,MountKind.Wolf)
        };
        static readonly TroopKit[] Goblins={
            Kit("Cave Knife Swarm",R.Line,W.Dagger,A.Leather,S.Buckler,H.Open),
            Kit("Bridge Spear Scrappers",R.Line,W.Spear,A.Gambeson,S.Scrap,H.Nasal),
            Kit("Deep Gate Scrappers",R.Guard,W.Mace,A.Brigandine,S.Scrap,H.Kettle),
            Kit("Cave Marker Bearers",R.Standard,W.Standard,A.Leather,S.Scrap,H.Hood),
            Kit("Bat Cave Slingers",R.Skirmisher,W.Sling,A.Leather,S.None,H.Open),
            Kit("Sootbow Creepers",R.Archer,W.Bow,A.Leather,S.None,H.Hood),
            Kit("Tunnel Wolf Packs",R.Mounted,W.Spear,A.Leather,S.None,H.Open,MountKind.Wolf)
        };
        static readonly TroopKit[] Treefolk={
            Kit("Rowan Walkers",R.Line,W.Branch,A.Bark,S.None,H.Open),
            Kit("Old Oak Sentinels",R.Guard,W.Branch,A.Bark,S.Leaf,H.Open),
            Kit("Thorn Bough Wardens",R.Pike,W.Pike,A.Bark,S.None,H.Open),
            Kit("Root Breakers",R.Shock,W.Boulder,A.Bark,S.None,H.Open),
            Kit("Willow Stone Throwers",R.Skirmisher,W.Boulder,A.Bark,S.None,H.Open)
        };

        static TroopKit Kit(string name,R role,W weapon,A armour,S shield,H head,MountKind mount=MountKind.None){
            return new TroopKit(name,role,weapon,armour,shield,head,mount);
        }

        public static InfantryStyle People(Realm realm){
            switch(realm){
                case Realm.Fangorn:return InfantryStyle.Treefolk;
                case Realm.Isengard:return InfantryStyle.Uruk;
                case Realm.Moria:case Realm.GoblinTown:return InfantryStyle.Goblin;
                case Realm.Mordor:case Realm.Morgul:case Realm.DolGuldur:case Realm.Gundabad:return InfantryStyle.Orc;
                default:return Factions.Get(realm).Group switch{
                    FactionGroup.Elves=>InfantryStyle.Elven,FactionGroup.Dwarves=>InfantryStyle.Dwarven,
                    FactionGroup.Hobbits=>InfantryStyle.Hobbit,_=>InfantryStyle.Standard
                };
            }
        }

        public static IReadOnlyList<TroopKit> For(Realm realm){
            return People(realm) switch{
                InfantryStyle.Elven=>Elves,InfantryStyle.Dwarven=>Dwarves,InfantryStyle.Hobbit=>Hobbits,
                InfantryStyle.Orc=>Orcs,InfantryStyle.Uruk=>Uruks,InfantryStyle.Goblin=>Goblins,
                InfantryStyle.Treefolk=>Treefolk,_=>Humans
            };
        }

        public static int StartingWeight(Realm realm,R role){
            if(role==R.Mounted)return realm==Realm.Rohan||realm==Realm.Khand||realm==Realm.DolAmroth?58:8;
            if((realm==Realm.Ithilien||realm==Realm.Dunedain||realm==Realm.Woodland||realm==Realm.Lorien)&&
                (role==R.Skirmisher||role==R.Archer))return 32;
            return role switch { R.Line=>20,R.Guard=>15,R.Archer=>15,R.Pike=>11,R.Standard=>3,_=>9 };
        }
    }

    sealed class Companies {
        public readonly IReadOnlyList<TroopKit> Kits;
        public readonly List<Battalion> Battalions=new List<Battalion>();
        public readonly List<CommandGroup> Groups=new List<CommandGroup>();
        int nextNumber=1;
        internal int Serial {get=>nextNumber;set=>nextNumber=value;}
        internal void Restore(Battalion unit){
            Battalions.Add(unit);
            Strength+=unit.Strength;
        }
        public int Strength {get;private set;}
        public int RalliedStrength {
            get{
                int count=0;
                foreach(Battalion battalion in Battalions)if(battalion.Order==null)count+=battalion.Strength;
                return count;
            }
        }
        public int Revision {get;private set;}

        public Companies(Realm realm,int strength){
            Kits=UnitRoster.For(realm);
            Groups.Add(new CommandGroup("Vanguard"));
            Groups.Add(new CommandGroup("Main body"));
            if(strength==0)return;
            int total=0;
            foreach(TroopKit kit in Kits)total+=UnitRoster.StartingWeight(realm,kit.Role);
            int cumulative=0,assigned=0;
            for(int i=0;i<Kits.Count;i++){
                cumulative+=UnitRoster.StartingWeight(realm,Kits[i].Role);
                int next=(cumulative*strength+total/2)/total;
                R role=Kits[i].Role;
                Add(i,next-assigned,Groups[role==R.Line||role==R.Guard||role==R.Pike||role==R.Shock?0:1]);
                assigned=next;
            }
        }

        public int Count(int index){
            int count=0;
            foreach(Battalion battalion in Battalions)if(battalion.Kit==index)count+=battalion.Strength;
            return count;
        }

        public void Add(int index,int amount,CommandGroup group=null){
            if(amount<=0)return;
            int capacity=Kits[index].Batch;
            for(int remaining=amount;remaining>0;remaining-=capacity)
                Battalions.Add(new Battalion(nextNumber++,index,Math.Min(remaining,capacity),group));
            Strength+=amount;
            Revision++;
        }

        public void Transfer(CommandGroup group,Companies target){
            Groups.Remove(group);
            target.Groups.Clear();
            target.Groups.Add(group);
            for(int i=0;i<Battalions.Count;){
                Battalion battalion=Battalions[i];
                if(battalion.Group!=group){i++;continue;}
                Battalions.RemoveAt(i);
                Strength-=battalion.Strength;
                if(battalion.Order!=null)battalion.Order.Rally=false;
                target.Receive(battalion);
            }
            Revision++;
            target.Revision++;
        }

        void Receive(Battalion battalion){
            if(Battalions.Exists(entry=>entry.Number==battalion.Number))battalion.Number=nextNumber;
            Battalions.Add(battalion);
            Strength+=battalion.Strength;
            nextNumber=Math.Max(nextNumber,battalion.Number+1);
        }

        public void TransferBattalions(IReadOnlyCollection<Battalion> battalions,Companies target,CommandGroup group){
            foreach(Battalion battalion in battalions){
                Battalions.Remove(battalion);
                Strength-=battalion.Strength;
                battalion.Group=group;
                if(battalion.Order!=null)battalion.Order.Rally=false;
                target.Receive(battalion);
            }
            Revision++;
            target.Revision++;
        }

        public void Assign(Battalion battalion,CommandGroup group){
            if(battalion.Group==group)return;
            battalion.Group=group;
            if(battalion.Order!=null)battalion.Order.Rally=false;
            Revision++;
        }

        public void Lose(int amount,bool ralliedOnly=false,Action<Battalion,int> recordLoss=null){
            int before=ralliedOnly?RalliedStrength:Strength;
            int after=Math.Max(0,before-amount);
            if(after==before)return;
            int cumulative=0,assigned=0;
            foreach(Battalion battalion in Battalions){
                if(ralliedOnly&&battalion.Order!=null)continue;
                cumulative+=battalion.Strength;
                int next=(cumulative*after+before/2)/before;
                recordLoss?.Invoke(battalion,battalion.Strength-(next-assigned));
                battalion.Strength=next-assigned;
                assigned=next;
            }
            Battalions.RemoveAll(battalion=>battalion.Strength==0);
            Strength-=before-after;
            Revision++;
        }

        public void LoseBrigade(Battalion brigade,int losses){
            int lost=Math.Min(brigade.Strength,losses);
            brigade.Strength-=lost;
            Strength-=lost;
            if(brigade.Strength==0)Battalions.Remove(brigade);
            Revision++;
        }

        public double Share(R role,bool ralliedOnly=false){
            int total=ralliedOnly?RalliedStrength:Strength;
            if(total==0)return 0;
            int count=0;
            foreach(Battalion battalion in Battalions)
                if((!ralliedOnly||battalion.Order==null)&&Kits[battalion.Kit].Role==role)count+=battalion.Strength;
            return (double)count/total;
        }

        public double Power(bool attacking,bool open,double enemyMounted,bool ralliedOnly=false)=>
            Power(ralliedOnly?RalliedStrength:Strength,role=>Share(role,ralliedOnly),attacking,open,enemyMounted);

        public static double Power(int strength,Func<R,double> share,bool attacking,bool open,double enemyMounted){
            double bonus=attacking?.16*share(R.Shock)+.09*share(R.Archer)+.14*share(R.Crossbow):
                .18*share(R.Guard)+.11*share(R.Crossbow)+.11*share(R.Standard)+.06*share(R.Skirmisher);
            bonus+=share(R.Mounted)*(open?(attacking?.24:.12):-.05);
            bonus+=share(R.Pike)*(.025+enemyMounted*.58);
            return strength*(1+bonus);
        }

        public Battalion FigureBattalion(int slot,int shown,bool ralliedOnly=false){
            int point=(int)((slot+.5)*(ralliedOnly?RalliedStrength:Strength)/Math.Max(1,shown));
            foreach(Battalion battalion in Battalions){
                if(ralliedOnly&&battalion.Order!=null)continue;
                if(point<battalion.Strength)return battalion;
                point-=battalion.Strength;
            }
            return null;
        }

        public TroopKit Figure(int slot,int shown){
            Battalion battalion=FigureBattalion(slot,shown);
            return Kits[battalion?.Kit??0];
        }
    }
}
