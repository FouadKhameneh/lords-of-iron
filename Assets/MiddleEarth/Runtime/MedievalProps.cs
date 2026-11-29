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

        public int Dress(Site site,Transform parent,Func<float,float,float> ground){
            int count=0;
            if(site.Style==BuildingStyle.Ruin||site.Style==BuildingStyle.Mordor){
                count+=Place("wall-block",parent,ground,-9,18,2.15f,18);
                count+=Place("rock-large",parent,ground,14,-17,1.75f,67);
                count+=Place("rock-large",parent,ground,-26,22,1.33f,127);
                return count;
            }
            if(site.Style==BuildingStyle.Dwarven){
                count+=Place("cart",parent,ground,-8,-13,2.4f,-22);
                count+=Place("rock-large",parent,ground,17,-17,2.75f,63);
                count+=Place("lantern",parent,ground,5,-20,1.7f,0);
                return count;
            }
            if(site.Size==PlaceSize.Fort){
                count+=Place("cart",parent,ground,15,-20,2.4f,-22);
                count+=Place("wall-block",parent,ground,-14,-18,1.7f,15);
                count+=Place("lantern",parent,ground,8,-25,1.7f,0);
                return count;
            }
            count+=Place("cart",parent,ground,-6,10,2.45f,39);
            count+=Place("lantern",parent,ground,6,-9,2.28f,8);
            count+=Place("fence",parent,ground,-17,4,2.8f,92);
            if(site.Style!=BuildingStyle.Hobbit)
                count+=Place("stall-green",parent,ground,11,14,3.45f,-22);
            if(site.Size==PlaceSize.Town||site.Size==PlaceSize.City){
                count+=Place("stall-red",parent,ground,-13,22,3.65f,30);
                count+=Place("fountain-round",parent,ground,18,-16,4.4f,0);
            }
            count+=Place("tree-high-round",parent,ground,-9,-22,site.Style==BuildingStyle.Elven?12:6,48);
            return count;
        }

        int Place(string name,Transform parent,Func<float,float,float> ground,float x,float z,float size,float heading){
            if(!models.TryGetValue(name,out GameObject template))return 0;
            GameObject instance=UnityEngine.Object.Instantiate(template,Vector3.zero,Quaternion.identity);
            var renderers=instance.GetComponentsInChildren<MeshRenderer>();
            if(renderers.Length==0){UnityEngine.Object.Destroy(instance);return 0;}
            Bounds bounds=renderers[0].bounds;
            foreach(MeshRenderer renderer in renderers){
                bounds.Encapsulate(renderer.bounds);
                var surfaces=renderer.sharedMaterials;
                for(int i=0;i<surfaces.Length;i++)surfaces[i]=material;
                renderer.sharedMaterials=surfaces;
            }
            float longest=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
            if(longest<.0001f){UnityEngine.Object.Destroy(instance);return 0;}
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
            return 1;
        }

        public void Dispose(){if(material!=null)UnityEngine.Object.Destroy(material);}
    }
}
