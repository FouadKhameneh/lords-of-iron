namespace MiddleEarth.Fieldcraft {
    public enum TroopRole { Line, Guard, Pike, Shock, Standard, Skirmisher, Archer, Crossbow, Mounted }
    public enum MountKind { None, Horse, Wolf }

    public sealed class TroopKit {
        public readonly string Name;
        public readonly TroopRole Role;
        public readonly Weapon Weapon;
        public readonly Armour Armour;
        public readonly Shield Shield;
        public readonly Headwear Head;
        public readonly MountKind Mount;
        public TroopKit(string name,TroopRole role,Weapon weapon,Armour armour,Shield shield,Headwear head,
                        MountKind mount=MountKind.None){
            Name=name;Role=role;Weapon=weapon;Armour=armour;Shield=shield;Head=head;Mount=mount;
        }

        public string RoleName=>Role switch {
            TroopRole.Pike=>"Pikes",TroopRole.Shock=>"Assault",TroopRole.Standard=>"Company standard",
            TroopRole.Mounted=>Mount==MountKind.Wolf?"Wolf riders":"Cavalry",
            TroopRole.Crossbow=>"Crossbows",TroopRole.Archer=>"Archers",TroopRole.Skirmisher=>"Skirmishers",
            TroopRole.Guard=>"Heavy infantry",_=>"Line infantry"
        };
        public string FieldUse=>Role switch {
            TroopRole.Pike=>"Braces the line against mounted troops.",
            TroopRole.Shock=>"Hits hard on the attack.",
            TroopRole.Standard=>"Defends the formation and carries its colours.",
            TroopRole.Mounted=>"Strong on the attack and in open country.",
            TroopRole.Crossbow=>"Strong ranged attack and steady defence.",
            TroopRole.Archer=>"Adds ranged attack power to the army.",
            TroopRole.Skirmisher=>"Shields the main body with ranged harassment.",
            TroopRole.Guard=>"Holds ground better when attacked.",
            _=>"General-purpose infantry for the main line."
        };
        public int Cost=>Role==TroopRole.Mounted?10:
            Role==TroopRole.Guard||Role==TroopRole.Shock||Role==TroopRole.Crossbow?8:
            Role==TroopRole.Archer||Role==TroopRole.Standard?7:6;
        public int Batch=>Role==TroopRole.Mounted?10:
            Role==TroopRole.Guard||Role==TroopRole.Shock||Role==TroopRole.Crossbow?12:16;
    }
}
