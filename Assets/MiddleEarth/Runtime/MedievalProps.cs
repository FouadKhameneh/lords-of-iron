using System;
using System.Collections.Generic;
using MiddleEarth.Settlements;
using UnityEngine;

namespace MiddleEarth {
    sealed class MedievalProps : IDisposable {
        readonly Material material;
        readonly Dictionary<string,GameObject> models=new Dictionary<string,GameObject>();
        static readonly string[] Names={
            "cart","fence","fountain-round","lantern","rock-large","stall-green","stall-red","tree-high-round","wall-block"
        };

        public MedievalProps(){
            Shader shader=Resources.Load<Shader>("MedievalProps");
            Texture2D palette=Resources.Load<Texture2D>("Medieval/KenneyPalette");
            if(shader==null||palette==null)return;
            material=new Material(shader){name="Kenney town palette"};
            material.SetTexture("_MainTex",palette);
            foreach(string name in Names){
                GameObject asset=Resources.Load<GameObject>("Medieval/"+name);
                if(asset!=null)models.Add(name,asset);
            }
        }

        public int Count { get { return models.Count; } }

        public List<Transform> Dress(Site site,Transform parent,Func<float,float,float> ground){
            var anchors=new List<Transform>();
            void Add(string name,float x,float z,float size,float heading){
                Transform anchor=Place(name,parent,ground,x,z,size,heading);
                if(anchor!=null)anchors.Add(anchor);
            }
            if(site.Style==BuildingStyle.Ruin||site.Style==BuildingStyle.Mordor){
                Add("wall-block",-9,18,2.15f,18);
                Add("rock-large",14,-17,1.75f,67);
                Add("rock-large",-26,22,1.33f,127);
                return anchors;
            }
            if(site.Style==BuildingStyle.Dwarven){
                Add("cart",-8,-13,2.4f,-22);
                Add("rock-large",17,-17,2.75f,63);
                Add("lantern",5,-20,1.7f,0);
                return anchors;
            }
            if(site.Size==PlaceSize.Fort){
                Add("cart",15,-20,2.4f,-22);
                Add("wall-block",-14,-18,1.7f,15);
                Add("lantern",8,-25,1.7f,0);
                return anchors;
            }
            Add("cart",-6,10,2.45f,39);
            Add("lantern",6,-9,2.28f,8);
            Add("fence",-17,4,2.8f,92);
            if(site.Style!=BuildingStyle.Hobbit)Add("stall-green",11,14,3.45f,-22);
            if(site.Size==PlaceSize.Town||site.Size==PlaceSize.City){
                Add("stall-red",-13,22,3.65f,30);
                Add("fountain-round",18,-16,4.4f,0);
            }
            Add("tree-high-round",-9,-22,site.Style==BuildingStyle.Elven?12:6,48);
            return anchors;
        }

        Transform Place(string name,Transform parent,Func<float,float,float> ground,float x,float z,float size,float heading){
            if(!models.TryGetValue(name,out GameObject template))return null;
            GameObject instance=UnityEngine.Object.Instantiate(template,Vector3.zero,Quaternion.identity);
            var renderers=instance.GetComponentsInChildren<MeshRenderer>();
            if(renderers.Length==0){UnityEngine.Object.Destroy(instance);return null;}
            Bounds bounds=renderers[0].bounds;
            foreach(MeshRenderer renderer in renderers){
                bounds.Encapsulate(renderer.bounds);
                var surfaces=renderer.sharedMaterials;
                for(int i=0;i<surfaces.Length;i++)surfaces[i]=material;
                renderer.sharedMaterials=surfaces;
            }
            float longest=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
            if(longest<.0001f){UnityEngine.Object.Destroy(instance);return null;}
            var anchor=new GameObject(name).transform;
            anchor.SetParent(parent,false);
            anchor.localPosition=new Vector3(x,ground(x,z),z);
            anchor.localRotation=Quaternion.Euler(0,heading,0);
            float scale=size/longest;
            var pivot=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            Vector3 initialScale=instance.transform.localScale;
            instance.transform.SetParent(anchor,false);
            instance.transform.localPosition=-pivot*scale;
            instance.transform.localRotation=Quaternion.identity;
            instance.transform.localScale=initialScale*scale;
            return anchor;
        }

        public void Dispose(){if(material!=null)UnityEngine.Object.Destroy(material);}
    }
}
