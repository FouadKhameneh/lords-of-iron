using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiddleEarth {
    sealed class DetailTerrain : IDisposable {
        sealed class Patch {
            public readonly GameObject Object;
            public readonly Material Material;
            public readonly MeshCollider Collider;
            public Mesh Mesh, Foliage;
            public GameObject FoliageObject;
            public MapPoint Centre;
            public double Width;
            public float[] Heights;
            public Patch(string name,Transform parent,Material template){
                Object=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
                Object.transform.SetParent(parent,false);
                Material=new Material(template);
                Object.GetComponent<MeshRenderer>().sharedMaterial=Material;
                Collider=Object.GetComponent<MeshCollider>();
                Object.SetActive(false);
            }
            public bool Covers(MapPoint p){
                return Object.activeSelf&&Math.Abs(p.East-Centre.East)<Width*.5&&Math.Abs(p.North-Centre.North)<Width*.5;
            }
        }

        const int Resolution=129;
        readonly Patch region,local,ground;
        readonly Material overview,scenery;
        readonly Func<MapPoint,float> coarseHeight;
        readonly Func<Land,Color> groundColor;
        public bool LocalVisible { get { return local.Object.activeSelf; } }
        public int LocalVertexCount { get { return ground.Mesh==null?0:ground.Mesh.vertexCount; } }

        public DetailTerrain(Transform parent,Material overview,Material scenery,Func<MapPoint,float> coarseHeight,
                             Func<Land,Color> groundColor){
            this.overview=overview;this.scenery=scenery;this.coarseHeight=coarseHeight;this.groundColor=groundColor;
            region=new Patch("Regional terrain detail",parent,overview);
            local=new Patch("Ground terrain detail",parent,overview);
            ground=new Patch("Soldier-scale terrain detail",parent,overview);
            region.Material.SetFloat("_ReliefNormals",1.7f);
            local.Material.SetFloat("_ReliefNormals",1);
            ground.Material.SetFloat("_ReliefNormals",1);
        }

        public void Update(MapPoint focus,MapPoint origin,float zoom){
            bool regionVisible=zoom<10,localVisible=zoom<.48f,groundVisible=zoom<.023f;
            region.Object.SetActive(regionVisible);
            local.Object.SetActive(localVisible);
            ground.Object.SetActive(groundVisible);
            if(regionVisible){
                bool rebuilt=Refresh(region,focus,20,coarseHeight,false);
                Reposition(region,origin);
                if(localVisible){
                    if(rebuilt)local.Width=0;
                    bool localRebuilt=Refresh(local,focus,.64,p=>Height(region,p,coarseHeight),true);
                    Reposition(local,origin);
                    if(groundVisible){
                        if(localRebuilt)ground.Width=0;
                        Refresh(ground,focus,.044,p=>Height(local,p,q=>Height(region,q,coarseHeight)),true);
                        Reposition(ground,origin);
                    }
                }
            }
            Clip(overview,region);
            Clip(region.Material,local);
            Clip(local.Material,ground);
        }

        static void Reposition(Patch patch,MapPoint origin){
            patch.Object.transform.localPosition=new Vector3((float)(patch.Centre.East-origin.East),0,
                (float)(patch.Centre.North-origin.North));
        }

        static void Clip(Material material,Patch patch){
            double half=patch.Width*.5;
            material.SetFloat("_Cutout",patch.Object.activeSelf?1:0);
            material.SetVector("_CutBounds",new Vector4((float)(patch.Centre.East-half),(float)(patch.Centre.North-half),
                (float)(patch.Centre.East+half),(float)(patch.Centre.North+half)));
        }

        public float HeightAt(MapPoint point){return Height(ground,point,p=>Height(local,p,q=>Height(region,q,coarseHeight)));}

        static float Height(Patch patch,MapPoint p,Func<MapPoint,float> fallback){
            if(!patch.Covers(p)||patch.Heights==null)return fallback(p);
            double east=(p.East-patch.Centre.East+patch.Width*.5)/patch.Width*(Resolution-1);
            double north=(p.North-patch.Centre.North+patch.Width*.5)/patch.Width*(Resolution-1);
            int col=Math.Min(Resolution-2,(int)east),row=Math.Min(Resolution-2,(int)north);
            int i=row*Resolution+col;
            float x=(float)(east-col),z=(float)(north-row);
            return TriangleHeight(patch.Heights[i],patch.Heights[i+1],patch.Heights[i+Resolution],
                patch.Heights[i+Resolution+1],x,z);
        }

        public static float TriangleHeight(float a,float b,float c,float d,float x,float z){
            if(x+z<=1)return a+(b-a)*x+(c-a)*z;
            return d+(c-d)*(1-x)+(b-d)*(1-z);
        }

        bool Refresh(Patch patch,MapPoint focus,double width,Func<MapPoint,float> parentHeight,bool detailed){
            if(patch.Width>0&&Math.Abs(focus.East-patch.Centre.East)<width*.22&&
                Math.Abs(focus.North-patch.Centre.North)<width*.22)return false;
            patch.Width=width;
            double step=width/8;
            patch.Centre=new MapPoint(Math.Round(focus.East/step)*step,Math.Round(focus.North/step)*step);
            var vertices=new Vector3[Resolution*Resolution];
            var uv=new List<Vector4>(vertices.Length);
            var development=new List<Vector2>(vertices.Length);
            var colors=new Color32[vertices.Length];
            var triangles=new int[(Resolution-1)*(Resolution-1)*6];
            var heights=new float[vertices.Length];
            int face=0;
            for(int row=0;row<Resolution;row++)for(int col=0;col<Resolution;col++){
                int i=row*Resolution+col;
                double x=(col/(Resolution-1d)-.5)*width,z=(row/(Resolution-1d)-.5)*width;
                var p=new MapPoint(patch.Centre.East+x,patch.Centre.North+z);
                Land sample=WorldMap.Sample(p);
                double roughness=detailed&&sample.Water<.5?
                    (WorldMap.Noise(p.East*1860,p.North*1620,93)-.5)*.62+
                    (WorldMap.Noise(p.East*420,p.North*460,43)-.5)*1.67:0;
                float h=(float)((sample.Altitude+roughness)*WorldMap.HeightScale);
                float edge=Mathf.Min(Mathf.Min(col,Resolution-1-col),Mathf.Min(row,Resolution-1-row));
                if(edge<10)h=Mathf.Lerp(parentHeight(p),h,Mathf.SmoothStep(0,1,edge/10));
                vertices[i]=new Vector3((float)x,h,(float)z);
                heights[i]=h;
                colors[i]=groundColor(sample);
                uv.Add(Surface(sample));
                int city=detailed?WorldMap.NearestSite(p,.09):-1;
                double town=city<0?0:p.Distance(WorldMap.Position(city));
                float paved=city<0||WorldMap.Sites[city].Style!=MiddleEarth.Settlements.BuildingStyle.Stone?
                    0:Mathf.Clamp01(1.38f-(float)(town/.061));
                development.Add(new Vector2(paved*(1-(float)sample.Water),0));
                if(row>0&&col>0)Triangles(triangles,ref face,i,Resolution);
            }
            var mesh=new Mesh{name=patch.Object.name,indexFormat=IndexFormat.UInt32};
            mesh.vertices=vertices;
            mesh.triangles=triangles;
            mesh.colors32=colors;
            mesh.SetUVs(0,uv);
            mesh.SetUVs(1,development);
            mesh.RecalculateNormals();
            patch.Object.GetComponent<MeshFilter>().sharedMesh=mesh;
            patch.Collider.sharedMesh=mesh;
            if(patch.Mesh!=null)UnityEngine.Object.Destroy(patch.Mesh);
            patch.Mesh=mesh;
            patch.Heights=heights;
            if(detailed){
                if(patch.FoliageObject!=null)UnityEngine.Object.Destroy(patch.FoliageObject);
                if(patch.Foliage!=null)UnityEngine.Object.Destroy(patch.Foliage);
                patch.FoliageObject=TerrainScenery.BuildLocal(patch.Object.transform,patch.Centre,width,
                    p=>Height(patch,p,parentHeight),scenery,out patch.Foliage);
            }
            return true;
        }

        public static void Triangles(int[] indices,ref int face,int i,int columns){
            indices[face++]=i-columns-1;indices[face++]=i-1;indices[face++]=i-columns;
            indices[face++]=i-columns;indices[face++]=i-1;indices[face++]=i;
        }

        public static Vector4 Surface(Land land){
            return new Vector4((float)land.Water,Mathf.Clamp01((float)land.Relief/1900),
                Mathf.SmoothStep(0,1,Mathf.Clamp01(((float)land.Altitude-1580)/800)),(float)land.Moisture);
        }

        public bool Raycast(Ray ray,MapPoint origin,float range,out RaycastHit hit){
            if(ground.Object.activeSelf&&ground.Collider.Raycast(ray,out hit,range))return true;
            if(local.Object.activeSelf&&local.Collider.Raycast(ray,out hit,range)){
                return !ground.Covers(new MapPoint(origin.East+hit.point.x,origin.North+hit.point.z));
            }
            if(region.Object.activeSelf&&region.Collider.Raycast(ray,out hit,range)){
                return !local.Covers(new MapPoint(origin.East+hit.point.x,origin.North+hit.point.z));
            }
            hit=default;
            return false;
        }

        public void Dispose(){
            foreach(Patch patch in new[]{region,local,ground}){
                if(patch.Mesh!=null)UnityEngine.Object.Destroy(patch.Mesh);
                if(patch.Foliage!=null)UnityEngine.Object.Destroy(patch.Foliage);
                UnityEngine.Object.Destroy(patch.Material);
                UnityEngine.Object.Destroy(patch.Object);
            }
        }
    }
}
