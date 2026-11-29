using System.Collections.Generic;
using MiddleEarth.Settlements;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiddleEarth {
    sealed class DistantSettlements {
        const int BatchSize=128; // Matches the position array in DistantSettlement.shader.
        const float Unit=(float)WorldMap.HeightScale;
        public const float FullDetail=.58f,DistantOnly=1.82f,Preload=2.08f,Unload=2.55f;
        readonly Batch[] batches;
        readonly MapPoint[] places;
        readonly float[] distances;
        readonly System.Func<MapPoint,float> height;
        public int BatchCount { get { return batches.Length; } }
        public int SiteCount { get { return places.Length; } }

        sealed class Batch {
            public readonly GameObject Object;
            public readonly Mesh Mesh;
            public readonly Material Material;
            public readonly Vector4[] Sites=new Vector4[BatchSize];
            public Batch(Transform parent,Shader shader,int first,int count){
                var vertices=new List<Vector3>();
                var normals=new List<Vector3>();
                var colors=new List<Color32>();
                var sites=new List<Vector3>();
                var indices=new List<int>();
                for(int j=0;j<count;j++){
                    int index=first+j;
                    Site site=WorldMap.Sites[index];
                    Mesh model=SettlementKit.BuildDistant(site.Name,site.Style,site.Size,713+index);
                    int start=vertices.Count;
                    float width=site.Size==PlaceSize.City?17:site.Size==PlaceSize.Hamlet?8:site.Size==PlaceSize.Village?11:14;
                    float pixelScale=width/(SettlementKit.Radius(site.Size)*2*Unit);
                    float heightScale=2.4f/((site.Style==BuildingStyle.Hobbit?4:8)*Unit);
                    foreach(Vector3 vertex in model.vertices){
                        vertices.Add(vertex*Unit);
                        sites.Add(new Vector3(j,pixelScale,heightScale));
                    }
                    normals.AddRange(model.normals);
                    colors.AddRange(model.colors32);
                    foreach(int triangle in model.triangles)indices.Add(start+triangle);
                    UnityEngine.Object.Destroy(model);
                }
                Mesh=new Mesh{name="Distant settlement silhouettes",indexFormat=IndexFormat.UInt32};
                Mesh.SetVertices(vertices);
                Mesh.SetNormals(normals);
                Mesh.SetColors(colors);
                Mesh.SetUVs(0,sites);
                Mesh.SetTriangles(indices,0,false);
                // The vertex shader positions the plots around the current floating origin.
                Mesh.bounds=new Bounds(Vector3.zero,new Vector3(WorldMap.Width*3,280,WorldMap.Depth*3));
                Mesh.UploadMeshData(true);
                Material=new Material(shader);
                Object=new GameObject("Distant settlement batch",typeof(MeshFilter),typeof(MeshRenderer));
                Object.transform.SetParent(parent,false);
                Object.GetComponent<MeshFilter>().sharedMesh=Mesh;
                Object.GetComponent<MeshRenderer>().sharedMaterial=Material;
            }
        }

        public DistantSettlements(Transform parent,Shader shader,System.Func<MapPoint,float> height){
            if(shader==null)throw new System.InvalidOperationException("Missing shader: DistantSettlement");
            this.height=height;
            places=new MapPoint[WorldMap.Sites.Length];
            distances=new float[places.Length];
            for(int i=0;i<places.Length;i++)places[i]=WorldMap.Position(i);
            batches=new Batch[(places.Length+BatchSize-1)/BatchSize];
            for(int i=0;i<batches.Length;i++){
                int first=i*BatchSize;
                batches[i]=new Batch(parent,shader,first,Mathf.Min(BatchSize,places.Length-first));
            }
        }

        public void Update(Camera camera,MapPoint origin,float zoom){
            Vector3 eye=camera.transform.position;
            float pixelToWorld=2*Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)/Mathf.Max(1,camera.pixelHeight);
            for(int i=0;i<batches.Length;i++){
                Batch batch=batches[i];
                int first=i*BatchSize,count=Mathf.Min(BatchSize,places.Length-first);
                for(int j=0;j<count;j++){
                    int index=first+j;
                    MapPoint point=places[index];
                    Vector3 anchor=CloseWorld.Relative(point,origin,height(point));
                    float distance=Mathf.Max(zoom,(eye-anchor).magnitude);
                    distances[index]=distance;
                    batch.Sites[j]=new Vector4(anchor.x,anchor.y,anchor.z,DetailAt(distance));
                }
                batch.Material.SetVectorArray("_SettlementSites",batch.Sites);
                batch.Material.SetFloat("_SettlementPixelScale",pixelToWorld);
            }
        }

        public float Distance(int site){return distances[site];}
        public float Detail(int site){return DetailAt(distances[site]);}

        static float DetailAt(float distance){
            return 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(FullDetail,DistantOnly,distance));
        }

        public void Dispose(){
            foreach(Batch batch in batches){
                UnityEngine.Object.Destroy(batch.Mesh);
                UnityEngine.Object.Destroy(batch.Material);
                UnityEngine.Object.Destroy(batch.Object);
            }
        }
    }
}
