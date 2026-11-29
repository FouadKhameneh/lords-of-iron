using UnityEngine;

namespace MiddleEarth.Fieldcraft {
    public sealed class SoldierRig {
        public const float HeightMetres=1.82f;
        public readonly Transform Root;
        readonly Transform body,leftLeg,rightLeg,leftArm,rightArm;
        readonly Material material;
        readonly MaterialPropertyBlock tint=new MaterialPropertyBlock();
        static readonly Color Steel=new Color(.50f,.52f,.54f);
        static readonly Color Leather=new Color(.28f,.205f,.15f);
        static readonly Color Iron=new Color(.24f,.252f,.27f);

        public SoldierRig(string name,Transform parent,Material material,Color livery){
            this.material=material;
            Root=Joint(name,parent,Vector3.zero);
            body=Joint("Body",Root,new Vector3(0,1.01f,0));
            Part(PrimitiveType.Capsule,body,"Gambeson",new Vector3(0,.24f,0),new Vector3(.40f,.32f,.23f),livery);
            Part(PrimitiveType.Sphere,body,"Breastplate",new Vector3(0,.34f,.035f),new Vector3(.44f,.42f,.27f),Steel);
            Part(PrimitiveType.Cube,body,"Belt",new Vector3(0,.03f,0),new Vector3(.40f,.065f,.245f),Leather);
            Part(PrimitiveType.Cube,body,"Buckle",new Vector3(0,.03f,.13f),new Vector3(.074f,.055f,.022f),new Color(.70f,.56f,.33f));
            Part(PrimitiveType.Capsule,body,"Cloak",new Vector3(0,.13f,-.151f),new Vector3(.43f,.455f,.052f),livery*.63f);
            Part(PrimitiveType.Sphere,body,"Head",new Vector3(0,.64f,.018f),new Vector3(.203f,.236f,.202f),new Color(.69f,.52f,.39f));
            Part(PrimitiveType.Sphere,body,"Helmet",new Vector3(0,.69f,-.005f),new Vector3(.241f,.240f,.237f),Iron);
            Part(PrimitiveType.Cube,body,"Nasal",new Vector3(0,.651f,.108f),new Vector3(.038f,.101f,.024f),Steel);
            leftLeg=Leg(-.112f,"Left leg",livery);
            rightLeg=Leg(.112f,"Right leg",livery);
            leftArm=Arm(-.235f,"Shield arm",livery);
            rightArm=Arm(.235f,"Sword arm",livery);
            Part(PrimitiveType.Sphere,leftArm,"Shield",new Vector3(-.12f,-.33f,.17f),new Vector3(.47f,.55f,.075f),Leather);
            Part(PrimitiveType.Sphere,leftArm,"Shield face",new Vector3(-.12f,-.33f,.21f),new Vector3(.42f,.50f,.035f),livery*.85f);
            Part(PrimitiveType.Sphere,leftArm,"Shield boss",new Vector3(-.12f,-.33f,.242f),new Vector3(.136f,.136f,.069f),Steel);
            Part(PrimitiveType.Cube,rightArm,"Sword grip",new Vector3(.018f,-.48f,.048f),new Vector3(.046f,.13f,.045f),Leather);
            Part(PrimitiveType.Cube,rightArm,"Crossguard",new Vector3(.018f,-.556f,.048f),new Vector3(.19f,.028f,.04f),Steel);
            var blade=Part(PrimitiveType.Cube,rightArm,"Blade",new Vector3(.018f,-.847f,.056f),new Vector3(.043f,.58f,.022f),Steel);
            blade.localRotation=Quaternion.Euler(-23,0,0);
        }

        public void Pose(float phase,float walking){
            float swing=Mathf.Sin(phase)*32*walking;
            float idle=Mathf.Sin(phase*.21f)*1.4f;
            body.localPosition=new Vector3(0,1.01f+Mathf.Abs(Mathf.Sin(phase))*.023f*walking,0);
            leftLeg.localRotation=Quaternion.Euler(swing,0,0);
            rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
            leftArm.localRotation=Quaternion.Euler(-22+idle-swing*.31f,0,5);
            rightArm.localRotation=Quaternion.Euler(-14+idle+swing*.53f,0,-4);
        }

        Transform Leg(float x,string name,Color livery){
            Transform joint=Joint(name,Root,new Vector3(x,.92f,0));
            Part(PrimitiveType.Capsule,joint,"Trousers",new Vector3(0,-.23f,0),new Vector3(.164f,.26f,.167f),livery*.60f);
            Part(PrimitiveType.Capsule,joint,"Greave",new Vector3(0,-.65f,.018f),new Vector3(.141f,.22f,.149f),Iron);
            Part(PrimitiveType.Sphere,joint,"Boot",new Vector3(0,-.856f,.059f),new Vector3(.149f,.126f,.247f),Leather);
            return joint;
        }

        Transform Arm(float x,string name,Color livery){
            Transform joint=Joint(name,body,new Vector3(x,.39f,0));
            Part(PrimitiveType.Capsule,joint,"Sleeve",new Vector3(0,-.16f,0),new Vector3(.144f,.19f,.145f),livery);
            Part(PrimitiveType.Sphere,joint,"Pauldron",new Vector3(0,-.028f,0),new Vector3(.196f,.132f,.207f),Steel);
            Part(PrimitiveType.Capsule,joint,"Bracer",new Vector3(0,-.326f,.042f),new Vector3(.110f,.134f,.110f),Iron);
            Part(PrimitiveType.Sphere,joint,"Gauntlet",new Vector3(0,-.466f,.051f),new Vector3(.099f,.114f,.096f),Leather);
            return joint;
        }

        static Transform Joint(string name,Transform parent,Vector3 at){
            var transform=new GameObject(name).transform;
            transform.SetParent(parent,false);
            transform.localPosition=at;
            return transform;
        }

        Transform Part(PrimitiveType type,Transform parent,string name,Vector3 at,Vector3 scale,Color color){
            GameObject piece=GameObject.CreatePrimitive(type);
            piece.name=name;
            piece.transform.SetParent(parent,false);
            piece.transform.localPosition=at;
            piece.transform.localScale=scale;
            Collider collider=piece.GetComponent<Collider>();
            collider.enabled=false;
            Object.Destroy(collider);
            var renderer=piece.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            tint.SetColor("_Tint",color);
            renderer.SetPropertyBlock(tint);
            return piece.transform;
        }
    }
}
