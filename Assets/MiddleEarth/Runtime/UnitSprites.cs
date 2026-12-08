using System;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    sealed class UnitSprite : IDisposable {
        public readonly Transform Root;
        readonly Transform picture;
        readonly SpriteRenderer renderer;
        readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
        readonly Sprite[] frames;
        readonly Texture2D texture;
        readonly float strideOffset;
        readonly float width;
        float visibility=1;
        public readonly float Height;
        internal readonly Weapon Weapon;

        public UnitSprite(string name,Transform parent,Material material,SoldierAppearance look,float unit,bool combat=false){
            Height=look.PreviewHeight;
            Weapon=look.Weapon;
            strideOffset=look.Phase;
            width=look.BuildWidth;
            Root=new GameObject(name){layer=parent.gameObject.layer}.transform;
            Root.SetParent(parent,false);
            picture=new GameObject("Pixel troop sprite",typeof(SpriteRenderer)){layer=parent.gameObject.layer}.transform;
            picture.SetParent(Root,false);
            renderer=picture.GetComponent<SpriteRenderer>();
            renderer.sharedMaterial=material;
            frames=UnitPixelArt.Create(look,out texture,combat);
            renderer.sprite=frames[0];
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            SetHeight(Height*unit);
            // The shared material can otherwise sample another troop's atlas when Unity batches sprites.
            properties.SetTexture("_MainTex",texture);
            properties.SetFloat("_Visibility",1);
            renderer.SetPropertyBlock(properties);
        }

        public void SetHeight(float height){picture.localScale=new Vector3(height*width,height,height);}

        public void Face(bool left){renderer.flipX=left;}

        public void Pose(Camera viewer,float phase,float walking){
            picture.rotation=viewer.transform.rotation;
            float step=Mathf.Sin(phase+strideOffset);
            Sprite frame=walking<.15f||Mathf.Abs(step)<.36f?frames[0]:frames[step>0?1:2];
            if(renderer.sprite!=frame)renderer.sprite=frame;
        }

        internal void BattlePose(Camera viewer,UnitPose pose){
            picture.rotation=viewer.transform.rotation;
            Sprite frame=frames[(int)pose];
            if(renderer.sprite!=frame)renderer.sprite=frame;
        }

        public void SetVisibility(float coverage){
            if(visibility==coverage)return;
            visibility=coverage;
            properties.SetFloat("_Visibility",coverage);
            renderer.SetPropertyBlock(properties);
        }

        public void Dispose(){
            foreach(Sprite frame in frames)UnityEngine.Object.Destroy(frame);
            UnityEngine.Object.Destroy(texture);
            UnityEngine.Object.Destroy(Root.gameObject);
        }
    }
}
