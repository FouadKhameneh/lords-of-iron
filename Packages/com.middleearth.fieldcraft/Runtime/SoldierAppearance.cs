using System;
using UnityEngine;

namespace MiddleEarth.Fieldcraft {
    public enum Headwear { Nasal, Kettle, Coif, Hood, Open, Leaf, Crest }
    public enum Armour { Gambeson, Mail, Brigandine, Plate, Leather, Bark }
    public enum Shield { Round, Kite, Heater, Buckler, Leaf, Rune, Scrap, None }
    public enum Weapon { Sword, Spear, Axe, Bow, Crossbow, Pike, Halberd, Greatsword, Mace, Hammer, Sling, Dagger,
        Standard, Cleaver, Staff, Branch, Boulder }
    public enum InfantryStyle { Standard, Elven, Dwarven, Hobbit, Orc, Uruk, Goblin, Treefolk }

    [Serializable]
    public struct Uniform {
        // Zero uses the faction's mix. Positive values select a single option.
        public int headwear, armour, shield, weapon, livery, build;
        public int cloak, emblem, hairstyle;
        public string clothHex, trimHex, metalHex, skinHex, hairHex;

        public Uniform Validated(){
            return new Uniform {
                headwear=Mathf.Clamp(headwear,0,7), armour=Mathf.Clamp(armour,0,5),
                shield=Mathf.Clamp(shield,0,8), weapon=Mathf.Clamp(weapon,0,6),
                livery=Mathf.Clamp(livery,0,SoldierAppearance.Palette.Length), build=Mathf.Clamp(build,0,3),
                cloak=Mathf.Clamp(cloak,0,4), emblem=Mathf.Clamp(emblem,0,6), hairstyle=Mathf.Clamp(hairstyle,0,5),
                clothHex=NormalizeHex(clothHex),trimHex=NormalizeHex(trimHex),metalHex=NormalizeHex(metalHex),
                skinHex=NormalizeHex(skinHex),hairHex=NormalizeHex(hairHex)
            };
        }

        static string NormalizeHex(string value){
            if(string.IsNullOrEmpty(value))return "";
            string hex=value[0]=='#'?value.Substring(1):value;
            return hex.Length==6&&ColorUtility.TryParseHtmlString("#"+hex,out _)?hex.ToUpperInvariant():"";
        }
    }

    public readonly struct SoldierAppearance {
        public static readonly Color32[] Palette={
            new Color32(139,53,40,255),new Color32(73,99,59,255),new Color32(54,84,112,255),
            new Color32(127,98,53,255),new Color32(74,61,91,255),new Color32(130,121,102,255),
            new Color32(68,67,66,255),new Color32(29,101,103,255),new Color32(109,42,66,255),
            new Color32(180,104,57,255),new Color32(130,152,164,255),new Color32(92,112,46,255),
            new Color32(176,143,69,255),new Color32(107,73,55,255),new Color32(60,47,105,255)
        };
        static readonly Color32[] SkinTones={
            new Color32(208,165,129,255),new Color32(170,119,85,255),new Color32(132,86,63,255),
            new Color32(98,65,53,255),new Color32(190,143,99,255)
        };
        static readonly Color32[] HairTones={
            new Color32(52,35,27,255),new Color32(95,57,38,255),new Color32(147,114,76,255),
            new Color32(54,48,44,255),new Color32(148,145,131,255)
        };
        static readonly Color[] Accents={
            new Color(.73f,.61f,.41f),new Color(.65f,.73f,.45f),new Color(.81f,.56f,.31f),new Color(.83f,.69f,.38f),
            new Color(.72f,.42f,.27f),new Color(.68f,.65f,.57f),new Color(.60f,.53f,.36f),new Color(.57f,.66f,.32f)
        };
        static readonly Weapon[] LineArms={Weapon.Sword,Weapon.Spear,Weapon.Axe,Weapon.Mace,Weapon.Hammer,Weapon.Dagger};
        static readonly Color32[] Metals={
            new Color32(155,164,180,255),new Color32(176,183,153,255),new Color32(169,145,116,255),
            new Color32(144,148,141,255),new Color32(141,126,108,255),new Color32(106,115,131,255),
            new Color32(129,125,108,255),new Color32(128,144,82,255)
        };

        public readonly Headwear Head;
        public readonly Armour Body;
        public readonly Shield Shield;
        public readonly Weapon Weapon;
        public readonly Color Cloth, Skin, Hair, Accent, Metal;
        public readonly float Height, Width, BuildWidth, Phase;
        public readonly int Heraldry;
        public readonly int Cloak, Hairstyle;
        public readonly InfantryStyle Culture;
        public readonly MountKind Mount;
        public readonly TroopRole Role;

        SoldierAppearance(Headwear head,Armour body,Shield shield,Weapon weapon,Color cloth,Color skin,Color hair,Color accent,
                          Color metal,float height,float width,float buildWidth,float phase,int heraldry,int cloak,int hairstyle,
                          InfantryStyle culture,MountKind mount,TroopRole role){
            Head=head;Body=body;Shield=shield;Weapon=weapon;Cloth=cloth;Skin=skin;
            Hair=hair;Accent=accent;Metal=metal;Height=height;Width=width;BuildWidth=buildWidth;Phase=phase;
            Heraldry=heraldry;Cloak=cloak;Hairstyle=hairstyle;
            Culture=culture;Mount=mount;Role=role;
        }

        public float StandHeight=>Culture==InfantryStyle.Treefolk?Height*2.08f:
            Mount==MountKind.Horse?1.55f+Height*.96f:Mount==MountKind.Wolf?1+Height*.96f:Height*1.82f;
        public float PreviewHeight {
            get {
                float height=StandHeight;
                if(Weapon==Weapon.Standard)height=Mathf.Max(height,Height*2.85f);
                if(Weapon==Weapon.Pike)height=Mathf.Max(height,Height*2.60f);
                if(Mount!=MountKind.None&&Weapon==Weapon.Spear)height+=.56f;
                return height;
            }
        }

        public static SoldierAppearance Create(Uniform uniform,Color factionTint,InfantryStyle culture,uint seed,int slot,TroopKit kit){
            uniform=uniform.Validated();
            uint id=Hash(seed^(unchecked((uint)slot*0x9e3779b9u)));
            bool bark=culture==InfantryStyle.Treefolk;
            Headwear head=uniform.headwear>0&&!bark?(Headwear)(uniform.headwear-1):
                kit.Head==Headwear.Open&&!bark&&id%5==0?Headwear.Hood:kit.Head;
            Armour body=uniform.armour>0&&!bark?(Armour)(uniform.armour-1):kit.Armour;
            Shield shield=uniform.shield>0?(Shield)(uniform.shield-1):kit.Shield;
            bool commonArms=(kit.Role==TroopRole.Line||kit.Role==TroopRole.Guard)&&!bark;
            Weapon weapon=uniform.weapon>0&&commonArms?LineArms[uniform.weapon-1]:kit.Weapon;
            Color cloth=uniform.livery==0?factionTint:Palette[uniform.livery-1];
            float wear=(culture==InfantryStyle.Orc||culture==InfantryStyle.Goblin||culture==InfantryStyle.Uruk)?.28f:.11f;
            cloth=Color.Lerp(cloth,new Color(.25f,.23f,.20f),wear+Fraction(id,18)*.17f);
            var skin=(Color)SkinTones[Hash(id^0x77b3u)%SkinTones.Length];
            var hair=(Color)HairTones[Hash(id^0xfea8u)%HairTones.Length];
            float variation=Fraction(id,12);
            if(culture==InfantryStyle.Orc)skin=Color.Lerp(new Color(.29f,.34f,.19f),new Color(.55f,.52f,.29f),variation);
            if(culture==InfantryStyle.Uruk)skin=Color.Lerp(new Color(.30f,.19f,.14f),new Color(.54f,.34f,.25f),variation);
            if(culture==InfantryStyle.Goblin)skin=Color.Lerp(new Color(.36f,.42f,.24f),new Color(.65f,.64f,.34f),variation);
            if(bark)skin=Color.Lerp(new Color(.24f,.20f,.126f),new Color(.46f,.40f,.25f),variation);
            if(culture==InfantryStyle.Elven)hair=Color.Lerp(hair,new Color(.71f,.64f,.46f),.36f);
            cloth=Paint(uniform.clothHex,cloth);
            skin=Paint(uniform.skinHex,skin);
            hair=Paint(uniform.hairHex,hair);
            Color trim=Paint(uniform.trimHex,Accents[(int)culture]);
            Color metal=Paint(uniform.metalHex,Metals[(int)culture]);
            int cloak=uniform.cloak>0?uniform.cloak:
                culture==InfantryStyle.Elven?3:kit.Role==TroopRole.Standard||kit.Mount==MountKind.Horse?2:1;
            int hairStyle=uniform.hairstyle>0?uniform.hairstyle:culture switch{
                InfantryStyle.Elven=>2,InfantryStyle.Dwarven=>4,InfantryStyle.Hobbit=>5,
                _=>id%5==0?3:1
            };
            int mark=uniform.emblem>0?uniform.emblem:culture switch{
                InfantryStyle.Elven=>3,InfantryStyle.Dwarven=>6,InfantryStyle.Orc or InfantryStyle.Uruk=>5,
                _=>2+(int)(Hash(id^0x982fu)%3)
            };
            var frame=culture switch {
                InfantryStyle.Elven=>new Vector2(1.07f,.88f),InfantryStyle.Dwarven=>new Vector2(.80f,1.30f),
                InfantryStyle.Hobbit=>new Vector2(.59f,.71f),InfantryStyle.Orc=>new Vector2(.94f,1.12f),
                InfantryStyle.Uruk=>new Vector2(1.10f,1.26f),InfantryStyle.Goblin=>new Vector2(.70f,.83f),
                InfantryStyle.Treefolk=>new Vector2(2.40f,1.81f),_=>Vector2.one
            };
            float height=Mathf.Lerp(.94f,1.06f,Fraction(id,24));
            float width=uniform.build==0?Mathf.Lerp(.92f,1.14f,Fraction(Hash(id),2)):.86f+uniform.build*.10f;
            if(kit.Role==TroopRole.Guard||kit.Role==TroopRole.Shock)width*=1.08f;
            return new SoldierAppearance(head,body,shield,weapon,cloth,skin,hair,trim,metal,
                height*frame.x,width*frame.y,width,Fraction(Hash(id),9)*2*Mathf.PI,mark,cloak,hairStyle,culture,kit.Mount,kit.Role);
        }

        static Color Paint(string hex,Color fallback){
            return hex.Length>0&&ColorUtility.TryParseHtmlString("#"+hex,out Color color)?color:fallback;
        }

        static float Fraction(uint id,int shift){return ((id>>shift)&63)/63f;}

        static uint Hash(uint x){
            unchecked {
                x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;
                return x^(x>>16);
            }
        }
    }
}
