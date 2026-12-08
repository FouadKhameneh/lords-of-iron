using UnityEngine;

namespace MiddleEarth.Fieldcraft {
    public sealed partial class SoldierRig {
        static readonly Color Ivory=new Color(.79f,.75f,.57f,0);
        static readonly Color Oak=new Color(.34f,.23f,.13f,0);
        static readonly Color Moss=new Color(.39f,.48f,.23f,0);
        static readonly Color Flint=new Color(.31f,.32f,.28f,0);

        Color PolishedAccent(){Color accent=look.Accent;accent.a=.67f;return accent;}

        void DressCulture(SoldierMesh mesh,Color cloth,Color trim){
            Color hair=Diffuse(look.Hair),skin=Diffuse(look.Skin),accent=PolishedAccent();
            if(look.Head==Headwear.Open){
                mesh.Ball(0,.719f,-.020f,.204f,.135f,.192f,hair,SurfaceKind.Leather);
                mesh.Ball(0,.653f,-.065f,.198f,.169f,.106f,hair,SurfaceKind.Leather);
            }
            switch(look.Culture){
                case InfantryStyle.Elven:
                    for(int i=-1;i<=1;i+=2){
                        mesh.Add(SoldierMesh.Ear,i*.101f,.675f,-.006f,.078f,.070f,.039f,skin,-i*35);
                        mesh.Add(SoldierMesh.Capsule,i*.087f,.572f,-.071f,.058f,.122f,.064f,hair,-i*7,surface:SurfaceKind.Leather);
                        mesh.Add(SoldierMesh.Ridge,i*.092f,.26f,.148f,.067f,.249f,.028f,accent,i*24);
                    }
                    mesh.Add(SoldierMesh.Cape,0,.088f,-.154f,.466f,.725f,.042f,trim,surface:SurfaceKind.Cloth);
                    mesh.Add(SoldierMesh.Ridge,0,.409f,.153f,.061f,.081f,.024f,accent);
                    break;
                case InfantryStyle.Dwarven:
                    mesh.Add(SoldierMesh.Torso,0,.525f,.078f,.188f,.173f,.132f,hair,surface:SurfaceKind.Leather);
                    for(int i=-1;i<=1;i++){
                        float y=.435f+Mathf.Abs(i)*.035f;
                        mesh.Add(SoldierMesh.Capsule,i*.045f,y,.116f,.056f,.109f,.052f,hair,i*8,surface:SurfaceKind.Leather);
                        mesh.Box(i*.052f,y-.065f,.117f,.050f,.021f,.046f,accent,i*8);
                    }
                    mesh.Box(0,.289f,.153f,.269f,.032f,.018f,accent);
                    mesh.Box(-.114f,.357f,.148f,.048f,.104f,.021f,accent,-20);
                    mesh.Box(.114f,.357f,.148f,.048f,.104f,.021f,accent,20);
                    break;
                case InfantryStyle.Hobbit:
                    mesh.Add(SoldierMesh.Cape,0,.168f,-.152f,.421f,.503f,.035f,trim,surface:SurfaceKind.Cloth);
                    mesh.Box(0,.270f,.146f,.059f,.311f,.015f,trim,surface:SurfaceKind.Cloth);
                    for(int i=0;i<4;i++)mesh.Ball(0,.157f+i*.052f,.154f,.022f,.023f,.013f,Brass);
                    if(look.Head==Headwear.Open)for(int i=-1;i<=1;i++)
                        mesh.Ball(i*.056f,.730f,.046f,.078f,.087f,.096f,hair,SurfaceKind.Leather);
                    break;
                case InfantryStyle.Orc:case InfantryStyle.Uruk:case InfantryStyle.Goblin:
                    bool goblin=look.Culture==InfantryStyle.Goblin;
                    mesh.Ball(0,.602f,.062f,goblin?.161f:.204f,.112f,.146f,skin);
                    for(int i=-1;i<=1;i+=2){
                        mesh.Add(SoldierMesh.Ear,i*(goblin?.132f:.104f),.668f,-.016f,
                            goblin?.128f:.090f,.074f,.041f,skin,-i*53);
                        mesh.Add(SoldierMesh.Ridge,i*.050f,.611f,.134f,.021f,goblin?.035f:.052f,.018f,Ivory,-i*10);
                        mesh.Box(i*.049f,.681f,.113f,.048f,.021f,.023f,Diffuse(look.Skin*.67f),i*19);
                        mesh.Add(SoldierMesh.Ridge,i*.119f,.466f,-.085f,.077f,.137f,.065f,Iron,-i*19);
                    }
                    mesh.Box(.040f,.270f,.149f,.051f,.383f,.023f,Dark,-27,surface:SurfaceKind.Leather);
                    if(look.Culture==InfantryStyle.Uruk)mesh.Box(-.064f,.343f,.164f,.088f,.063f,.018f,Ivory,12, surface:SurfaceKind.Cloth);
                    break;
                default:
                    if(look.Head!=Headwear.Hood&&look.Heraldry==2)
                        mesh.Ball(0,.562f,.048f,.151f,.077f,.113f,hair,SurfaceKind.Leather);
                    mesh.Box(0,.156f,.149f,.277f,.042f,.025f,accent);
                    if(look.Role==TroopRole.Guard||look.Role==TroopRole.Standard)
                        mesh.Add(SoldierMesh.Cape,0,.067f,-.147f,.447f,.751f,.039f,cloth,surface:SurfaceKind.Cloth);
                    break;
            }
        }

        void ShieldMark(SoldierMesh mesh,float x,float y,float w,float h){
            Color color=PolishedAccent();
            if(look.Culture==InfantryStyle.Elven||look.Culture==InfantryStyle.Treefolk){
                mesh.Add(SoldierMesh.Ridge,x,y,.226f,w*.21f,h*.80f,.012f,color);
                for(int sign=-1;sign<=1;sign+=2)
                    mesh.Box(x+sign*w*.13f,y+h*.09f,.228f,w*.035f,h*.34f,.010f,color,-sign*37);
            }else if(look.Culture==InfantryStyle.Dwarven){
                for(int i=-1;i<=1;i++){
                    mesh.Box(x+i*w*.22f,y+.023f,.226f,w*.059f,h*.57f,.010f,color);
                    mesh.Box(x+i*w*.20f,y+h*.19f,.228f,w*.22f,h*.05f,.009f,color,34);
                }
            }else if(look.Culture==InfantryStyle.Orc||look.Culture==InfantryStyle.Uruk||look.Culture==InfantryStyle.Goblin){
                for(int i=-1;i<=1;i++)mesh.Box(x+i*w*.14f,y,.229f,w*.048f,h*.61f,.014f,Ivory,-26+i*7);
            }else{
                if(look.Heraldry!=1)mesh.Box(x,y,.225f,.048f,h*.63f,.01f,color);
                if(look.Heraldry!=0)mesh.Box(x,y+.04f,.225f,w*.63f,.049f,.01f,color);
            }
        }

        void BuildBow(SoldierMesh mesh){
            Color wood=look.Culture==InfantryStyle.Elven?Diffuse(look.Accent):Oak;
            var grip=new Vector3(-.08f,-.413f,.111f);
            for(int sign=-1;sign<=1;sign+=2){
                Vector3 curve=grip+new Vector3(-.08f,sign*.282f,.045f);
                Vector3 tip=grip+new Vector3(-.255f,sign*.527f,.062f);
                mesh.Beam(grip,curve,.025f,wood,SurfaceKind.Bark);
                mesh.Beam(curve,tip,.017f,wood,SurfaceKind.Bark);
            }
            mesh.Beam(grip+new Vector3(-.255f,-.527f,.062f),grip+new Vector3(-.255f,.527f,.062f),.006f,Ivory,SurfaceKind.Cloth);
            mesh.Box(grip.x,grip.y,grip.z,.041f,.103f,.04f,Leather,surface:SurfaceKind.Leather);
        }

        void BuildQuiver(SoldierMesh mesh){
            mesh.Add(SoldierMesh.Capsule,.12f,.25f,-.173f,.12f,.242f,.121f,Leather,-18,surface:SurfaceKind.Leather);
            for(int i=-1;i<=1;i++){
                float x=.18f+i*.031f;
                mesh.Box(x,.48f+i*.015f,-.172f,.012f,.177f,.012f,Oak,-17,surface:SurfaceKind.Bark);
                mesh.Add(SoldierMesh.Ridge,x+.023f,.551f+i*.015f,-.172f,.035f,.09f,.015f,Ivory,-15,surface:SurfaceKind.Cloth);
            }
        }

        void BuildSpecialWeapon(SoldierMesh mesh){
            const float x=.018f,z=.068f;
            switch(look.Weapon){
                case Weapon.Pike:case Weapon.Halberd:case Weapon.Staff:case Weapon.Branch:
                    float length=look.Weapon==Weapon.Pike?2.59f:look.Weapon==Weapon.Halberd?1.64f:1.13f;
                    float top=length*.63f-.46f;
                    mesh.Box(x,top-length*.50f,z,.034f,length,.034f,Oak,surface:SurfaceKind.Bark);
                    if(look.Weapon==Weapon.Pike||look.Weapon==Weapon.Halberd)
                        mesh.Add(SoldierMesh.Ridge,x,top+.078f,z,.081f,.244f,.030f,Steel);
                    if(look.Weapon==Weapon.Halberd)mesh.Add(SoldierMesh.Axe,x+.079f,top-.026f,z,.203f,.188f,.049f,Iron);
                    if(look.Weapon==Weapon.Branch){
                        Vector3 branch=new Vector3(x,top-.20f,z);
                        mesh.Beam(branch,branch+new Vector3(.21f,.31f,-.06f),.061f,Oak,SurfaceKind.Bark);
                        mesh.Beam(branch,branch+new Vector3(-.11f,-.21f,-.06f),.052f,Moss,SurfaceKind.Bark);
                    }
                    break;
                case Weapon.Crossbow:
                    mesh.Box(x,-.471f,.259f,.054f,.073f,.64f,Oak,surface:SurfaceKind.Bark);
                    mesh.Box(x,-.426f,.561f,.755f,.024f,.057f,Steel);
                    for(int sign=-1;sign<=1;sign+=2)
                        mesh.Beam(new Vector3(x,-.419f,.404f),new Vector3(x+sign*.366f,-.419f,.551f),.009f,Ivory);
                    mesh.Box(x,-.410f,.431f,.014f,.014f,.45f,Ivory);
                    break;
                case Weapon.Greatsword:case Weapon.Cleaver:case Weapon.Dagger:
                    float blade=look.Weapon==Weapon.Greatsword?.98f:look.Weapon==Weapon.Cleaver?.61f:.28f;
                    mesh.Box(x,-.467f,z,.046f,.174f,.044f,Dark,surface:SurfaceKind.Leather);
                    mesh.Box(x,-.548f,z,look.Weapon==Weapon.Greatsword?.256f:.146f,.027f,.051f,PolishedAccent());
                    mesh.Add(SoldierMesh.Blade,x,-.55f-blade*.42f,z+.038f,look.Weapon==Weapon.Cleaver?.141f:.071f,
                        blade,.033f,look.Weapon==Weapon.Cleaver?Iron:Steel,angleX:-14);
                    break;
                case Weapon.Mace:case Weapon.Hammer:
                    mesh.Box(x,-.58f,z,.049f,.70f,.048f,Oak,surface:SurfaceKind.Bark);
                    if(look.Weapon==Weapon.Hammer){
                        mesh.Box(x,-.892f,z,.255f,.132f,.155f,Iron);
                        mesh.Box(x+.128f,-.892f,z,.047f,.155f,.172f,Steel);
                    }else{
                        mesh.Ball(x,-.886f,z,.158f,.204f,.155f,Iron);
                        for(int i=-1;i<=1;i++)mesh.Box(x+i*.058f,-.89f,z+.051f,.025f,.153f,.051f,Steel,i*14);
                    }
                    break;
                case Weapon.Sling:
                    mesh.Beam(new Vector3(x,-.468f,z),new Vector3(x,-.82f,z+.043f),.012f,Leather,SurfaceKind.Leather);
                    mesh.Ball(x,-.823f,z+.053f,.090f,.054f,.064f,Leather,SurfaceKind.Leather);
                    break;
                case Weapon.Standard:
                    mesh.Box(x,.35f,z,.043f,1.89f,.045f,Oak,surface:SurfaceKind.Bark);
                    mesh.Add(SoldierMesh.Ridge,x,1.35f,z,.099f,.190f,.044f,PolishedAccent());
                    mesh.Box(x+.248f,1.20f,z,.54f,.037f,.034f,PolishedAccent());
                    mesh.Add(SoldierMesh.Pennant,x+.260f,.960f,z,.494f,.449f,.031f,Diffuse(look.Cloth),surface:SurfaceKind.Cloth);
                    mesh.Add(SoldierMesh.Ridge,x+.260f,1.013f,z+.021f,.148f,.201f,.012f,PolishedAccent());
                    break;
                case Weapon.Boulder:
                    mesh.Ball(x,-.505f,z+.03f,.292f,.231f,.279f,Flint,SurfaceKind.Bark);
                    break;
            }
        }

        SoldierMesh BuildTreeBody(SoldierMesh mesh){
            Color bark=Diffuse(look.Skin);
            mesh.Add(SoldierMesh.Torso,0,.210f,0,.407f,.599f,.292f,bark,surface:SurfaceKind.Bark);
            mesh.Ball(0,.603f,.015f,.231f,.294f,.213f,bark,SurfaceKind.Bark);
            for(int sign=-1;sign<=1;sign+=2){
                mesh.Beam(new Vector3(sign*.070f,.09f,.133f),new Vector3(sign*.11f,.493f,.121f),.055f,Oak,SurfaceKind.Bark);
                mesh.Ball(sign*.042f,.637f,.117f,.043f,.025f,.021f,Diffuse(look.Accent));
                mesh.Beam(new Vector3(sign*.081f,.668f,-.024f),new Vector3(sign*.24f,.982f,-.04f),.053f,bark,SurfaceKind.Bark);
                mesh.Beam(new Vector3(sign*.176f,.844f,-.042f),new Vector3(sign*.34f,.916f,-.096f),.031f,Oak,SurfaceKind.Bark);
                mesh.Ball(sign*.26f,.96f,-.035f,.237f,.194f,.222f,Moss,SurfaceKind.Cloth);
                mesh.Ball(sign*.16f,.844f,-.081f,.19f,.15f,.263f,Diffuse(look.Cloth),SurfaceKind.Cloth);
            }
            return mesh;
        }

        SoldierMesh BuildTreeLeg(SoldierMesh mesh){
            Color bark=Diffuse(look.Skin);
            mesh.Beam(new Vector3(0,.055f,0),new Vector3(.024f,-.44f,.083f),.163f,bark,SurfaceKind.Bark);
            mesh.Beam(new Vector3(.024f,-.37f,.083f),new Vector3(-.016f,-.89f,.038f),.117f,bark,SurfaceKind.Bark);
            for(int i=-1;i<=1;i++)mesh.Beam(new Vector3(-.016f,-.86f,.04f),
                new Vector3(i*.077f,-.895f,.171f),.037f,Oak,SurfaceKind.Bark);
            return mesh;
        }

        void BuildTreeArm(SoldierMesh mesh){
            Color bark=Diffuse(look.Skin);
            mesh.Beam(Vector3.zero,new Vector3(0,-.413f,.056f),.125f,bark,SurfaceKind.Bark);
            mesh.Beam(new Vector3(0,-.378f,.056f),new Vector3(.015f,-.49f,.077f),.086f,bark,SurfaceKind.Bark);
            mesh.Ball(0,-.056f,-.021f,.238f,.218f,.223f,Moss,SurfaceKind.Cloth);
            mesh.Beam(new Vector3(0,-.245f,.005f),new Vector3(.08f,-.073f,-.111f),.045f,Oak,SurfaceKind.Bark);
        }
    }
}
