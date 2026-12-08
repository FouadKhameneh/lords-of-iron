using System.Collections.Generic;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class CampaignView {
        GameObject boatBridge;
        Mesh boatMesh;
        Material boatMaterial;
        Texture2D boatInk;

        void UpdateBoatBridge(){
            bool nearby=focus.Distance(WorldMap.OsgiliathBridge)<zoom*3+.4&&zoom<12;
            if(boatBridge==null&&nearby)BuildBoatBridge();
            if(boatBridge==null)return;
            boatBridge.SetActive(nearby);
            if(nearby)boatBridge.transform.position=Relative(WorldMap.OsgiliathBridge);
        }

        void BuildBoatBridge(){
            boatBridge=new GameObject("Osgiliath bridge of boats",typeof(MeshFilter),typeof(MeshRenderer));
            boatBridge.transform.SetParent(transform,false);
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var triangles=new List<int>();
            float baseline=terrain.Relief.Height(WorldMap.OsgiliathBridge);
            Vector3 At(float x,float z,float lift){
                var p=new MapPoint(774+x*Metre,181+z*Metre);
                return new Vector3(x*Metre,terrain.Relief.Height(p)-baseline+lift*Metre,z*Metre);
            }
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int shade){
                int first=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                var tone=new Vector2((shade+.5f)/5,.5f);
                for(int i=0;i<4;i++)uv.Add(tone);
                triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
                triangles.Add(first);triangles.Add(first+2);triangles.Add(first+3);
            }
            void Surface(float x0,float x1,float z0,float z1,float lift,int shade){
                Quad(At(x0,z0,lift),At(x1,z0,lift),At(x1,z1,lift),At(x0,z1,lift),shade);
            }
            void Rail(float x0,float x1,float z,int shade){
                Quad(At(x0,z,.75f),At(x1,z,.75f),At(x1,z,1.8f),At(x0,z,1.8f),shade);
            }
            for(int i=-15;i<=15;i++){
                float x=i*9.15f;
                Quad(At(x,-18,.34f),At(x+2.65f,-11,.42f),At(x+2.65f,11,.42f),At(x,19,.34f),0);
                Quad(At(x,19,.34f),At(x-2.65f,11,.42f),At(x-2.65f,-11,.42f),At(x,-18,.34f),0);
                Surface(x-1.6f,x+1.6f,-13,13,.48f,1);
                Surface(x-2.25f,x+2.25f,-9,-8.5f,.64f,3);
                Surface(x-2.25f,x+2.25f,8.5f,9,.64f,3);
                // Interior strakes and tie-downs remain visible beside the deck.
                for(int side=-1;side<=1;side+=2){
                    float z=side*12.2f;
                    Surface(x-1.6f,x+1.6f,z-.21f,z+.21f,.54f,3);
                    Quad(At(x-.08f,side*6,.79f),At(x+.08f,side*6,.79f),
                        At(x+.08f,side*13,.51f),At(x-.08f,side*13,.51f),2);
                    Surface(x-.21f,x+.21f,z+side*2-.18f,z+side*2+.18f,.52f,4);
                }
            }
            float span=(float)WorldMap.BridgeHalfSpan,width=(float)WorldMap.BridgeHalfWidth;
            for(float x=-span;x<span;x++){
                Surface(x,x+1,-width,width,.72f,(int)x%7==0?2:((int)x%2==0?3:4));
                float rut=(int)x%13==0?1.95f:1.75f;
                Surface(x,x+1,-rut-.26f,-rut+.26f,.725f,3);
                Surface(x,x+1,rut-.26f,rut+.26f,.725f,3);
                if((int)x%4==0){Rail(x,x+.26f,-width,2);Rail(x,x+.26f,width,2);}
                if((int)x%4==0){
                    for(int side=-1;side<=1;side+=2){
                        float z=side*width;
                        Quad(At(x,z,1.33f),At(x+4,z,1.33f),At(x+4,z,1.47f),At(x,z,1.47f),1);
                    }
                }
            }
            boatInk=new Texture2D(5,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            boatInk.SetPixels32(new[]{new Color32(52,37,29,255),new Color32(129,89,53,255),new Color32(97,75,54,255),
                new Color32(172,138,88,255),new Color32(189,156,109,255)});
            boatInk.Apply(false,true);
            boatMaterial=new Material(unitMaterial){mainTexture=boatInk};
            boatMesh=new Mesh{name="Timber deck and 31 moored barges"};
            boatMesh.SetVertices(vertices);boatMesh.SetUVs(0,uv);boatMesh.SetTriangles(triangles,0);
            boatBridge.GetComponent<MeshFilter>().sharedMesh=boatMesh;
            boatBridge.GetComponent<MeshRenderer>().sharedMaterial=boatMaterial;
        }

        void DisposeBoatBridge(){
            Destroy(boatBridge);Destroy(boatMesh);Destroy(boatMaterial);Destroy(boatInk);
        }
    }
}