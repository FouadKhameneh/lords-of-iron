using System;
using System.Collections.Generic;
using UnityEngine;
using static MiddleEarth.CitadelLandscape;

namespace MiddleEarth {
    sealed class Citadels : IDisposable {
        sealed class Stronghold {
            public GameObject Root,Roof;
            public Mesh Exterior,Canopy;
            public float Opacity;
        }

        readonly Transform parent;
        readonly GroundRelief relief;
        readonly Dictionary<int,Stronghold> active=new();
        readonly Material material;
        readonly MaterialPropertyBlock properties=new();
        readonly Texture2D stonework;
        internal int Interior=-1;
        internal int Count=>active.Count;
        internal float Detail(int site)=>active.TryGetValue(site,out var town)?town.Opacity:0;

        public Citadels(Transform parent,Shader shader,GroundRelief relief){
            this.parent=parent;
            this.relief=relief;
            stonework=CitadelMesh.Stonework();
            material=new Material(shader){mainTexture=stonework};
        }

        GameObject Create(Transform root,Mesh mesh){
            var obj=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(root,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=material;
            return obj;
        }

        Stronghold Build(int site){
            var architecture=new CitadelMesh();
            bool dwarven=site!=WorldMap.BlackGate&&site!=WorldMap.MinasTirith;
            var roof=dwarven?new CitadelMesh():null;
            BuildMountains(architecture,roof,site);
            if(site==WorldMap.MinasTirith)CitadelArchitecture.WhiteCity(architecture);
            else if(site==WorldMap.BlackGate)CitadelArchitecture.BlackGate(architecture);
            else CitadelArchitecture.MountainHall(architecture,site);
            var city=new Stronghold{Exterior=architecture.Build(WorldMap.Sites[site].Name)};
            city.Root=Create(parent,city.Exterior);
            city.Root.transform.localScale=Vector3.one*(float)WorldMap.HeightScale;
            if(dwarven){
                city.Canopy=roof.Build("Mountain above the great hall");
                city.Roof=Create(city.Root.transform,city.Canopy);
            }
            return city;
        }

        public void Update(VisibleGround view){
            foreach(int site in Landmarks){
                MapPoint gate=WorldMap.Position(site);
                float distance=view.Distance(gate);
                if(distance>13){
                    if(active.TryGetValue(site,out var old)){
                        Release(old);
                        active.Remove(site);
                    }
                    continue;
                }
                float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,11,distance));
                if(!active.TryGetValue(site,out var city)){
                    if(fade<=0)continue;
                    city=Build(site);
                    active.Add(site,city);
                }
                city.Root.transform.localPosition=CloseWorld.Relative(gate,view.Origin,relief.BaseHeight(gate));
                if(city.Roof!=null)city.Roof.SetActive(Interior!=site);
                if(city.Opacity==fade)continue;
                city.Opacity=fade;
                city.Root.SetActive(fade>0);
                properties.SetFloat("_Visibility",fade);
                city.Root.GetComponent<MeshRenderer>().SetPropertyBlock(properties);
                if(city.Roof!=null)city.Roof.GetComponent<MeshRenderer>().SetPropertyBlock(properties);
            }
        }

        static void Release(Stronghold city){
            UnityEngine.Object.Destroy(city.Root);
            UnityEngine.Object.Destroy(city.Exterior);
            if(city.Canopy!=null)UnityEngine.Object.Destroy(city.Canopy);
        }

        public void Dispose(){
            foreach(var city in active.Values)Release(city);
            UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(stonework);
        }
    }

    public sealed partial class CampaignView {
        void VisitCitadel(int index,bool interior=false){
            var point=WorldMap.Position(index);
            Inspect(point,index);
            atlasOpen=false;
            float north=index==WorldMap.MinasTirith?530:interior?360:90;
            float distance=index==WorldMap.MinasTirith?.74f:index==WorldMap.BlackGate?.41f:interior?.405f:.211f;
            FlyTo(new MapPoint(point.East,point.North+north*WorldMap.HeightScale),distance);
            close.Interior=interior?index:-1;
            manualPitch=interior?61:index==WorldMap.MinasTirith?35:23;
            yaw=0;
        }

        void DrawCitadelControls(){
            if(!CitadelLandscape.IsLandmark(selectedSite))return;
            bool dwarven=WorldMap.Sites[selectedSite].Style==Settlements.BuildingStyle.Dwarven;
            float width=detailRect.width-24;
            float left=detailRect.x+12,y=detailRect.y+85;
            if(Button(new Rect(left,y,dwarven?(width-6)*.5f:width,25),dwarven?"View gate":"View fortress"))
                VisitCitadel(selectedSite);
            if(dwarven&&Button(new Rect(left+(width+6)*.5f,y,(width-6)*.5f,25),"Inside halls",close.Interior==selectedSite))
                VisitCitadel(selectedSite,true);
        }
    }
}
