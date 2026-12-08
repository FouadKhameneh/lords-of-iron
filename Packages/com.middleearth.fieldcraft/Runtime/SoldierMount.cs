using UnityEngine;

namespace MiddleEarth.Fieldcraft {
    public sealed partial class SoldierRig {
        Transform mountBody;
        float saddleHeight;

        void BuildMount(Material material){
            bool wolf=look.Mount==MountKind.Wolf;
            float trunk=wolf?.76f:1.28f, legTop=wolf?.69f:1.17f;
            float halfWidth=wolf?.196f:.253f, fore=wolf?.455f:.62f,rear=wolf?-.47f:-.64f;
            saddleHeight=(wolf?1.00f:1.55f)-look.Height*.86f;
            mountBody=Joint(wolf?"Wolf":"Horse",Root,Vector3.zero);
            Color coat=wolf?Color.Lerp(new Color(.23f,.25f,.24f),new Color(.49f,.43f,.34f),look.Phase/6.28f):
                Color.Lerp(new Color(.30f,.17f,.11f),new Color(.54f,.34f,.23f),look.Phase/6.28f);
            coat=Diffuse(coat);
            var mesh=new SoldierMesh();
            mesh.Ball(0,trunk,0,wolf?.57f:.73f,wolf?.53f:.78f,wolf?1.50f:1.92f,coat,SurfaceKind.Leather);
            mesh.Ball(0,trunk-.08f,fore*.70f,wolf?.53f:.61f,.52f,.56f,coat,SurfaceKind.Leather);
            mesh.Ball(0,trunk,rear*.71f,wolf?.53f:.69f,.57f,.55f,coat,SurfaceKind.Leather);
            if(wolf){
                mesh.Beam(new Vector3(0,trunk,.34f),new Vector3(0,1.08f,.75f),.382f,coat,SurfaceKind.Leather);
                mesh.Ball(0,1.08f,.80f,.37f,.33f,.51f,coat,SurfaceKind.Leather);
                mesh.Ball(0,1.023f,1.074f,.224f,.159f,.399f,Dark,SurfaceKind.Leather);
                for(int sign=-1;sign<=1;sign+=2){
                    mesh.Add(SoldierMesh.Ear,sign*.109f,1.255f,.673f,.117f,.234f,.077f,coat,-sign*13,surface:SurfaceKind.Leather);
                    mesh.Ball(sign*.152f,1.14f,.921f,.032f,.037f,.043f,Diffuse(look.Accent));
                }
                mesh.Beam(new Vector3(0,.82f,-.58f),new Vector3(.055f,.57f,-1.03f),.107f,coat,SurfaceKind.Leather);
                mesh.Beam(new Vector3(.055f,.57f,-1.03f),new Vector3(.07f,.42f,-1.25f),.073f,Dark,SurfaceKind.Leather);
            }else{
                mesh.Add(SoldierMesh.Capsule,0,1.56f,.59f,.42f,.47f,.45f,coat,angleX:39,surface:SurfaceKind.Leather);
                mesh.Ball(0,1.86f,.883f,.322f,.43f,.62f,coat,SurfaceKind.Leather);
                mesh.Ball(0,1.715f,1.116f,.281f,.232f,.39f,Dark,SurfaceKind.Leather);
                for(int sign=-1;sign<=1;sign+=2){
                    mesh.Add(SoldierMesh.Ear,sign*.09f,2.095f,.764f,.09f,.204f,.106f,coat,-sign*10,surface:SurfaceKind.Leather);
                    mesh.Ball(sign*.132f,1.879f,.957f,.034f,.041f,.051f,Dark);
                    mesh.Beam(new Vector3(sign*.134f,1.741f,1.088f),new Vector3(sign*.24f,1.59f,.01f),.018f,Dark,SurfaceKind.Leather);
                }
                mesh.Beam(new Vector3(0,1.891f,.61f),new Vector3(0,1.48f,.33f),.102f,Dark,SurfaceKind.Leather);
                mesh.Beam(new Vector3(0,1.38f,-.87f),new Vector3(.04f,.59f,-1.21f),.135f,Dark,SurfaceKind.Leather);
            }
            mesh.Box(0,trunk+.214f,-.09f,halfWidth*2.7f,.102f,.606f,Leather,surface:SurfaceKind.Leather);
            for(int sign=-1;sign<=1;sign+=2)
                mesh.Add(SoldierMesh.Cape,sign*halfWidth*1.1f,trunk-.057f,-.102f,.601f,.409f,.038f,
                    Diffuse(look.Cloth),surface:SurfaceKind.Cloth,angleY:90);
            Attach(5,mountBody,mesh,material);
            var leg=new SoldierMesh();
            leg.Add(SoldierMesh.Capsule,0,-legTop*.29f,.015f,wolf?.148f:.218f,legTop*.31f,.193f,coat,surface:SurfaceKind.Leather);
            leg.Beam(new Vector3(0,-legTop*.48f,.013f),new Vector3(0,-legTop*.92f,-.023f),wolf?.087f:.114f,coat,SurfaceKind.Leather);
            leg.Box(0,-legTop+.054f,.020f,wolf?.113f:.151f,.099f,wolf?.173f:.212f,Dark,surface:SurfaceKind.Leather);
            Mesh legMesh=leg.Bake("Mount leg");
            meshes[6]=legMesh;
            for(int i=0;i<mountLegs.Length;i++){
                mountLegs[i]=Joint("Mount leg "+(i+1),mountBody,new Vector3(i%2==0?-halfWidth:halfWidth,legTop,i<2?fore:rear));
                renderers[6+i]=MeshOn(mountLegs[i],legMesh,material);
            }
            rider.localPosition=new Vector3(0,saddleHeight,-.16f);
        }

        void PoseMount(float phase,float walking){
            float stride=Mathf.Sin(phase)*24*walking;
            float rise=Mathf.Abs(Mathf.Sin(phase))*.048f*walking;
            mountBody.localPosition=Vector3.up*rise;
            rider.localPosition=new Vector3(0,saddleHeight+rise,-.16f);
            leftLeg.localRotation=Quaternion.Euler(-33,0,-22);
            rightLeg.localRotation=Quaternion.Euler(-33,0,22);
            for(int i=0;i<mountLegs.Length;i++)
                mountLegs[i].localRotation=Quaternion.Euler((i==0||i==3?1:-1)*stride,0,0);
        }
    }
}
