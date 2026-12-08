using System;
using UnityEngine;

namespace MiddleEarth.Fieldcraft {
    public sealed partial class SoldierRig : IDisposable {
        public const float HeightMetres=1.82f;
        public readonly Transform Root;
        readonly SoldierAppearance look;
        readonly Transform rider,body,leftLeg,rightLeg,leftArm,rightArm;
        readonly Transform[] mountLegs=new Transform[4];
        readonly MeshRenderer[] renderers=new MeshRenderer[10];
        readonly Mesh[] meshes=new Mesh[10];
        readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
        float visibility=1;

        static readonly Color Steel=new Color(.51f,.53f,.53f,.86f);
        static readonly Color Iron=new Color(.26f,.28f,.29f,.78f);
        static readonly Color Brass=new Color(.65f,.48f,.26f,.76f);
        static readonly Color Leather=new Color(.28f,.20f,.143f,0);
        static readonly Color Dark=new Color(.15f,.116f,.091f,0);

        public SoldierRig(string name,Transform parent,Material material,SoldierAppearance appearance){
            look=appearance;
            Root=Joint(name,parent,Vector3.zero);
            rider=Joint("Trooper",Root,Vector3.zero);
            rider.localScale=new Vector3(look.Width,look.Height,look.Width);
            body=Joint("Torso and head",rider,new Vector3(0,1.01f,0));
            leftLeg=Joint("Left leg",rider,new Vector3(-.108f,.92f,0));
            rightLeg=Joint("Right leg",rider,new Vector3(.108f,.92f,0));
            leftArm=Joint("Shield arm",body,new Vector3(-.231f,.382f,0));
            rightArm=Joint("Weapon arm",body,new Vector3(.231f,.382f,0));
            Attach(0,body,BuildBody(),material);
            SoldierMesh leg=BuildLeg();
            Attach(1,leftLeg,leg,material);
            meshes[2]=meshes[1];
            renderers[2]=MeshOn(rightLeg,meshes[2],material);
            Attach(3,leftArm,BuildArm(true),material);
            Attach(4,rightArm,BuildArm(false),material);
            if(look.Mount!=MountKind.None)BuildMount(material);
            properties.SetFloat("_CultureRow",(int)look.Culture);
            ApplyProperties();
        }

        public void Scale(float unit){Root.localScale=Vector3.one*unit;}

        public void SetVisibility(float coverage){
            if(coverage==visibility)return;
            visibility=coverage;
            properties.SetFloat("_Visibility",coverage);
            ApplyProperties();
        }

        void ApplyProperties(){
            foreach(MeshRenderer renderer in renderers)if(renderer!=null)renderer.SetPropertyBlock(properties);
        }

        public void Pose(float phase,float walking,float idleTime){
            float cycle=phase+look.Phase;
            float swing=Mathf.Sin(cycle)*30*walking;
            float idle=Mathf.Sin(idleTime*2.2f+look.Phase)*1.4f;
            body.localPosition=new Vector3(Mathf.Sin(cycle)*walking*.016f,1.01f+Mathf.Abs(Mathf.Sin(cycle))*.027f*walking,0);
            body.localRotation=Quaternion.Euler(idle*.36f,-swing*.11f,0);
            leftLeg.localRotation=Quaternion.Euler(swing,0,0);
            rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
            leftArm.localRotation=Quaternion.Euler(-20+idle-swing*.30f,0,8);
            float weaponAngle=look.Weapon switch {
                Weapon.Spear=>-54,Weapon.Pike=>-43,Weapon.Standard=>-19,
                Weapon.Crossbow=>-58,Weapon.Bow=>-13,Weapon.Boulder=>-48,_=>-23
            };
            if(look.Weapon==Weapon.Bow||look.Weapon==Weapon.Crossbow)
                leftArm.localRotation=Quaternion.Euler(-47+idle*.4f,0,17);
            rightArm.localRotation=Quaternion.Euler(weaponAngle+idle+swing*.38f,0,-8);
            if(look.Mount!=MountKind.None)PoseMount(cycle,walking);
            if(look.Culture==InfantryStyle.Orc||look.Culture==InfantryStyle.Goblin)
                body.localRotation*=Quaternion.Euler(11,0,0);
        }

        SoldierMesh BuildBody(){
            var mesh=new SoldierMesh();
            Color cloth=Diffuse(look.Cloth), trim=Diffuse(look.Cloth*.67f);
            if(look.Body==Armour.Bark)return BuildTreeBody(mesh);
            mesh.Add(SoldierMesh.Torso,0,.245f,0,.431f,.535f,.242f,cloth,surface:SurfaceKind.Cloth);
            mesh.Add(SoldierMesh.Torso,0,-.055f,-.004f,.436f,.23f,.248f,trim,surface:SurfaceKind.Cloth);
            switch(look.Body){
                case Armour.Gambeson:
                    for(int i=-3;i<=3;i++)mesh.Box(i*.054f,.255f,.124f,.011f,.29f,.015f,trim,13*i/3f);
                    break;
                case Armour.Mail:
                    mesh.Add(SoldierMesh.Torso,0,.218f,.008f,.437f,.443f,.254f,Iron,surface:SurfaceKind.Mail);
                    for(int i=0;i<5;i++) mesh.Box(0,.074f+i*.067f,.139f,.34f,.012f,.009f,Steel);
                    break;
                case Armour.Brigandine:
                    mesh.Add(SoldierMesh.Torso,0,.238f,.009f,.415f,.451f,.262f,Leather,surface:SurfaceKind.Leather);
                    for(int y=0;y<5;y++)for(int x=-2;x<=2;x++)
                        mesh.Ball(x*.074f,.082f+y*.067f,.149f,.021f,.021f,.013f,Brass);
                    break;
                case Armour.Plate:
                    mesh.Add(SoldierMesh.Torso,0,.249f,.034f,.429f,.418f,.253f,Steel);
                    mesh.Add(SoldierMesh.Ridge,0,.26f,.166f,.036f,.32f,.036f,Iron);
                    for(int i=0;i<3;i++)mesh.Box(0,.077f+i*.045f,.157f,.29f,.028f,.019f,Iron);
                    break;
                case Armour.Leather:
                    mesh.Add(SoldierMesh.Torso,0,.229f,.025f,.422f,.429f,.248f,Leather,surface:SurfaceKind.Leather);
                    for(int i=-1;i<=1;i+=2)mesh.Box(i*.085f,.26f,.148f,.024f,.32f,.016f,trim,i*9,surface:SurfaceKind.Cloth);
                    break;
            }
            mesh.Box(0,.026f,0,.416f,.064f,.274f,Dark,surface:SurfaceKind.Leather);
            mesh.Box(0,.027f,.146f,.069f,.049f,.025f,Brass);
            mesh.Box(-.074f,.254f,-.139f,.048f,.42f,.026f,Leather,20);
            mesh.Ball(0,.52f,0,.104f,.151f,.106f,Diffuse(look.Skin));
            mesh.Ball(0,.644f,.015f,.193f,.228f,.189f,Diffuse(look.Skin));
            mesh.Ball(0,.632f,.111f,.035f,.048f,.04f,Diffuse(look.Skin*.88f));
            for(int i=-1;i<=1;i+=2)mesh.Box(i*.038f,.66f,.103f,.021f,.012f,.012f,Dark);
            switch(look.Head){
                case Headwear.Nasal:
                    mesh.Add(SoldierMesh.Helmet,0,.728f,.006f,.231f,.183f,.225f,Iron);
                    mesh.Add(SoldierMesh.Ridge,0,.744f,.11f,.039f,.153f,.042f,Steel);
                    mesh.Box(0,.645f,.123f,.027f,.088f,.018f,Steel);
                    break;
                case Headwear.Kettle:
                    mesh.Add(SoldierMesh.Helmet,0,.733f,.004f,.218f,.133f,.21f,Steel);
                    mesh.Add(SoldierMesh.Brim,0,.693f,.004f,.318f,.069f,.298f,Iron);
                    break;
                case Headwear.Coif:
                    mesh.Ball(0,.669f,-.018f,.226f,.281f,.20f,Iron);
                    mesh.Ball(0,.558f,-.007f,.249f,.105f,.214f,Steel);
                    mesh.Add(SoldierMesh.Brim,0,.733f,.008f,.204f,.034f,.224f,Steel);
                    break;
                case Headwear.Hood:
                    mesh.Add(SoldierMesh.Helmet,0,.725f,-.021f,.244f,.216f,.204f,trim,surface:SurfaceKind.Cloth);
                    mesh.Add(SoldierMesh.Torso,0,.544f,-.042f,.323f,.21f,.172f,cloth,surface:SurfaceKind.Cloth);
                    break;
                case Headwear.Leaf:
                    mesh.Add(SoldierMesh.Helmet,0,.729f,0,.227f,.19f,.216f,Steel);
                    mesh.Add(SoldierMesh.Ridge,0,.760f,.098f,.14f,.22f,.042f,PolishedAccent());
                    break;
                case Headwear.Crest:
                    mesh.Add(SoldierMesh.Helmet,0,.736f,.004f,.239f,.184f,.234f,Iron);
                    mesh.Add(SoldierMesh.Ridge,0,.795f,.023f,.039f,.146f,.211f,PolishedAccent());
                    mesh.Box(0,.702f,.115f,.174f,.027f,.025f,Steel);
                    break;
            }
            DressCulture(mesh,cloth,trim);
            if(look.Weapon==Weapon.Bow||look.Weapon==Weapon.Crossbow)BuildQuiver(mesh);
            if(look.Weapon==Weapon.Crossbow&&look.Shield!=Shield.None){
                var shape=SoldierMesh.Shields[(int)look.Shield];
                mesh.Add(shape,-.083f,.229f,-.200f,.31f,.36f,.044f,Iron,-14);
                mesh.Add(shape,-.083f,.229f,-.225f,.285f,.331f,.024f,cloth,-14,surface:SurfaceKind.Leather);
            }
            return mesh;
        }

        SoldierMesh BuildLeg(){
            var mesh=new SoldierMesh();
            if(look.Body==Armour.Bark)return BuildTreeLeg(mesh);
            mesh.Add(SoldierMesh.Capsule,0,-.267f,0,.173f,.28f,.181f,Diffuse(look.Cloth*.62f),surface:SurfaceKind.Cloth);
            if(look.Culture==InfantryStyle.Hobbit){
                mesh.Add(SoldierMesh.Capsule,0,-.641f,.01f,.134f,.183f,.139f,Diffuse(look.Skin));
                mesh.Ball(0,-.858f,.064f,.158f,.123f,.270f,Diffuse(look.Skin));
                mesh.Ball(0,-.815f,.063f,.105f,.034f,.121f,Diffuse(look.Hair),SurfaceKind.Leather);
                return mesh;
            }
            mesh.Add(SoldierMesh.Capsule,0,-.648f,.01f,.137f,.23f,.148f,Leather,surface:SurfaceKind.Leather);
            mesh.Ball(0,-.853f,.052f,.145f,.132f,.25f,Dark);
            mesh.Box(0,-.891f,.053f,.143f,.038f,.229f,Leather);
            if(look.Body==Armour.Plate||look.Body==Armour.Brigandine)
                mesh.Add(SoldierMesh.Ridge,0,-.621f,.075f,.122f,.335f,.052f,Iron);
            return mesh;
        }

        SoldierMesh BuildArm(bool shieldArm){
            var mesh=new SoldierMesh();
            if(look.Body==Armour.Bark){
                BuildTreeArm(mesh);
                if(!shieldArm)BuildWeapon(mesh);
                else if(look.Shield!=Shield.None)BuildShield(mesh);
                return mesh;
            }
            mesh.Add(SoldierMesh.Capsule,0,-.147f,0,.154f,.184f,.157f,Diffuse(look.Cloth),surface:SurfaceKind.Cloth);
            Color shoulder=look.Body==Armour.Plate?Steel:look.Body==Armour.Mail?Iron:Leather;
            mesh.Ball(0,-.031f,.006f,.195f,.149f,.195f,shoulder);
            mesh.Add(SoldierMesh.Capsule,0,-.32f,.039f,.111f,.123f,.122f,Leather,surface:SurfaceKind.Leather);
            mesh.Ball(0,-.459f,.057f,.103f,.108f,.099f,look.Body==Armour.Gambeson?Diffuse(look.Skin):Dark);
            if(shieldArm){
                if(look.Weapon==Weapon.Bow)BuildBow(mesh);
                else if(look.Shield!=Shield.None&&look.Weapon!=Weapon.Crossbow)BuildShield(mesh);
            }else BuildWeapon(mesh);
            return mesh;
        }

        void BuildShield(SoldierMesh mesh){
            float w=look.Shield==Shield.Buckler?.27f:look.Shield==Shield.Kite?.422f:.465f;
            float h=look.Shield==Shield.Kite?.70f:look.Shield==Shield.Leaf?.65f:look.Shield==Shield.Heater?.50f:w;
            const float x=-.082f,y=-.31f;
            var shape=SoldierMesh.Shields[(int)look.Shield];
            mesh.Add(shape,x,y,.176f,w,h,.064f,look.Shield==Shield.Buckler?Iron:Leather);
            mesh.Add(shape,x,y,.208f,w*.93f,h*.934f,.028f,Diffuse(look.Cloth),surface:SurfaceKind.Leather);
            ShieldMark(mesh,x,y,w,h);
            mesh.Ball(x,y,.234f,w*.26f,w*.26f,.069f,Steel);
        }

        void BuildWeapon(SoldierMesh mesh){
            const float x=.014f,z=.061f;
            switch(look.Weapon){
                case Weapon.Sword:
                    mesh.Box(x,-.467f,z,.044f,.175f,.043f,Dark);
                    mesh.Box(x,-.553f,z,.189f,.028f,.048f,Brass);
                    mesh.Add(SoldierMesh.Blade,x,-.855f,z+.051f,.063f,.62f,.024f,Steel,angleX:-15);
                    mesh.Ball(x,-.381f,z,.066f,.056f,.051f,Brass);
                    break;
                case Weapon.Spear:
                    mesh.Box(x,-.244f,z,.031f,1.71f,.031f,Leather);
                    mesh.Add(SoldierMesh.Ridge,x,.702f,z,.091f,.268f,.028f,Steel);
                    break;
                case Weapon.Axe:
                    mesh.Box(x,-.616f,z,.039f,.64f,.038f,Leather,angleX:-12);
                    mesh.Add(SoldierMesh.Axe,x+.10f,-.879f,z+.056f,.23f,.196f,.044f,Steel,angleX:-12);
                    break;
                default:BuildSpecialWeapon(mesh);break;
            }
        }

        static Color Diffuse(Color color){color.a=0;return color;}

        Transform Joint(string name,Transform parent,Vector3 at){
            var joint=new GameObject(name){layer=parent.gameObject.layer}.transform;
            joint.SetParent(parent,false);
            joint.localPosition=at;
            return joint;
        }

        void Attach(int index,Transform joint,SoldierMesh parts,Material material){
            meshes[index]=parts.Bake(joint.name);
            renderers[index]=MeshOn(joint,meshes[index],material);
        }

        static MeshRenderer MeshOn(Transform joint,Mesh mesh,Material material){
            joint.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            MeshRenderer renderer=joint.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        public void Dispose(){
            UnityEngine.Object.Destroy(Root.gameObject);
            for(int i=0;i<meshes.Length;i++)if(i!=2&&meshes[i]!=null)UnityEngine.Object.Destroy(meshes[i]);
        }
    }
}
