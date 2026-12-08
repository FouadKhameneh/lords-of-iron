using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiddleEarth {
    sealed class TerrainScenery {
        readonly struct Planting {
            public readonly MapPoint Position;
            public readonly double Density;
            public readonly float Rotation;
            public readonly Biome Biome;
            public readonly bool Highland;

            public Planting(MapPoint position,double density,float rotation,Land land){
                Position=position;Density=density;Rotation=rotation;Biome=land.Biome;Highland=land.Altitude>540;
            }
        }

        sealed class SceneryModel {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<int> triangles=new List<int>();

            public SceneryModel(GameObject source,Texture2D palette){
                Bounds bounds=default;
                if(source==null||palette==null||!palette.isReadable)return;
                foreach(MeshFilter part in source.GetComponentsInChildren<MeshFilter>()){
                    Mesh mesh=part.sharedMesh;
                    if(mesh==null||!mesh.isReadable)continue;
                    Matrix4x4 relative=source.transform.worldToLocalMatrix*part.transform.localToWorldMatrix;
                    int start=vertices.Count;
                    Vector2[] uv=mesh.uv;
                    foreach(Vector3 v in mesh.vertices){
                        Vector3 point=relative.MultiplyPoint3x4(v);
                        if(vertices.Count==0)bounds=new Bounds(point,Vector3.zero);
                        else bounds.Encapsulate(point);
                        vertices.Add(point);
                    }
                    foreach(Vector2 at in uv)colors.Add(palette.GetPixelBilinear(at.x,at.y));
                    foreach(int i in mesh.triangles)triangles.Add(start+i);
                }
                float length=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
                if(length<=0||vertices.Count!=colors.Count){vertices.Clear();return;}
                var pivot=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                for(int i=0;i<vertices.Count;i++)vertices[i]=(vertices[i]-pivot)/length;
            }

            public bool Append(List<Vector3> target,List<Color32> tints,List<int> faces,Vector3 point,float size,float yaw){
                if(vertices.Count==0)return false;
                int first=target.Count;
                Quaternion rotation=Quaternion.Euler(0,yaw,0);
                foreach(Vector3 v in vertices)target.Add(point+rotation*v*size);
                tints.AddRange(colors);
                foreach(int index in triangles)faces.Add(first+index);
                return true;
            }
        }

        readonly SceneryModel broadleaf, boulder;

        public TerrainScenery(){
            Texture2D palette=Resources.Load<Texture2D>("Medieval/KenneyPalette");
            broadleaf=new SceneryModel(Resources.Load<GameObject>("Medieval/tree-high-round"),palette);
            boulder=new SceneryModel(Resources.Load<GameObject>("Medieval/rock-large"),palette);
        }

        public GameObject BuildLocal(Transform parent,MapPoint centre,double width,Func<MapPoint,float> height,
                                     Func<MapPoint,float> parentHeight,Material material,out Mesh mesh){
            var vertices=new List<Vector3>();
            var triangles=new List<int>();
            var colors=new List<Color32>();
            var morph=new List<Vector2>();
            bool groundDetail=width<.1;
            double step=(groundDetail?1.54:18)*WorldMap.HeightScale;
            int firstEast=(int)Math.Ceiling((centre.East-width*.49)/step);
            int firstNorth=(int)Math.Ceiling((centre.North-width*.49)/step);
            int count=(int)(width*.97/step);
            double exclusion=groundDetail?.006:.044;
            int[] nearbySites=WorldMap.SitesInSquare(centre,width*.5+exclusion);
            var planting=new Planting[count*count];
            Parallel.For(0,count,DetailTerrain.SamplingWorkers,offset=>{
                int row=firstNorth+offset;
                for(int i=0;i<count;i++){
                    int col=firstEast+i;
                    double h=WorldMap.Noise(col*.89,row*1.09,32);
                    if(h<=(groundDetail?.38:.24))continue;
                    double x=(col+(h-.5)*.83)*step,z=(row+(WorldMap.Noise(col*.7,row*.85,33)-.5)*.81)*step;
                    var at=new MapPoint(x,z);
                    if(WorldMap.NearestSite(at,exclusion,nearbySites)>=0)continue;
                    Land land=WorldMap.Sample(at);
                    if(land.Water>.29||land.Biome==Biome.Sea)continue;
                    float rotation=(float)WorldMap.Noise(col*.87,row*.60,57)*360;
                    planting[offset*count+i]=new Planting(at,h,rotation,land);
                }
            });
            foreach(Planting plant in planting){
                double h=plant.Density;
                if(h<=0)continue;
                MapPoint at=plant.Position;
                float y=height(at);
                var point=new Vector3((float)(at.East-centre.East),y-(groundDetail?.025f:.11f)*(float)WorldMap.HeightScale,
                    (float)(at.North-centre.North));
                float rotation=plant.Rotation;
                int before=vertices.Count;
                if(groundDetail){
                    if(h>.88&&(plant.Biome==Biome.Hills||plant.Biome==Biome.Mountain)){
                        boulder.Append(vertices,colors,triangles,point,(float)(.23+h*.30)*.0004f,rotation);
                    }else if(plant.Biome==Biome.Plains||plant.Biome==Biome.Hills||plant.Biome==Biome.Woodland){
                        float tuft=(float)(.20+h*.40)*.0004f;
                        Color leaf=Color.Lerp(new Color(.20f,.273f,.115f),new Color(.34f,.39f,.18f),(float)h);
                        for(int i=0;i<3;i++)Blade(vertices,colors,triangles,point,tuft,leaf,rotation+i*122);
                    }
                }else if(plant.Biome==Biome.Woodland){
                    float tree=(float)(6.5+h*9)*(float)WorldMap.HeightScale;
                    bool pine=plant.Highland||at.North>565||h>.75;
                    if(pine||h<.63||!broadleaf.Append(vertices,colors,triangles,point,tree,rotation)){
                        Color leaf=Color.Lerp(new Color(.105f,.186f,.095f),new Color(.28f,.38f,.17f),(float)h);
                        Ring(vertices,colors,triangles,point,0,tree*.038f,tree*.78f,new Color(.30f,.23f,.164f),rotation);
                        Ring(vertices,colors,triangles,point,tree*.31f,tree*(pine?.25f:.29f),tree*.86f,leaf*.83f,rotation);
                        Ring(vertices,colors,triangles,point,tree*.52f,tree*(pine?.17f:.24f),tree,leaf,rotation);
                    }
                }else if(h>.84&&plant.Biome!=Biome.Marsh){
                    float rock=(float)(.4+h*1.9)*(float)WorldMap.HeightScale;
                    if(!boulder.Append(vertices,colors,triangles,point,rock,rotation))
                        Ring(vertices,colors,triangles,point,0,rock,rock*.62f,new Color(.34f,.32f,.29f),rotation);
                }
                if(vertices.Count==before)continue;
                float edge=1-Mathf.Max(Mathf.Abs(point.x),Mathf.Abs(point.z))/(float)(width*.49);
                var transition=new Vector2(parentHeight(at)-y,Mathf.SmoothStep(0,1,edge*8));
                for(int i=before;i<vertices.Count;i++)morph.Add(transition);
            }
            mesh=new Mesh{name="Metre-scale vegetation and stones",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            mesh.SetUVs(0,morph);
            Bounds bounds=mesh.bounds;
            for(int i=0;i<vertices.Count;i++)bounds.Encapsulate(vertices[i]+Vector3.up*morph[i].x);
            mesh.bounds=bounds;
            var obj=new GameObject("Nearby trees and outcrops",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=material;
            return obj;
        }

        static void Blade(List<Vector3> vertices,List<Color32> colors,List<int> triangles,Vector3 root,float height,
                          Color tint,float yaw){
            float angle=yaw*Mathf.Deg2Rad;
            Vector3 across=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*height;
            int i=vertices.Count;
            vertices.Add(root-across*.12f);vertices.Add(root+across*.12f);
            vertices.Add(root+Vector3.up*height+across*.51f);
            colors.Add(tint*.72f);colors.Add(tint*.78f);colors.Add(tint*1.22f);
            triangles.Add(i);triangles.Add(i+2);triangles.Add(i+1);
        }

        static void Ring(List<Vector3> vertices,List<Color32> colors,List<int> triangles,Vector3 origin,
                         float baseY,float radius,float peak,Color tint,float yaw){
            const int sides=6;
            int first=vertices.Count;
            for(int i=0;i<sides;i++){
                float angle=i*2*Mathf.PI/sides+yaw*Mathf.Deg2Rad;
                vertices.Add(origin+new Vector3(Mathf.Cos(angle)*radius,baseY,Mathf.Sin(angle)*radius));
                colors.Add(tint*.79f);
            }
            vertices.Add(origin+new Vector3(radius*.14f,peak,-radius*.11f));
            colors.Add(tint*1.10f);
            for(int i=0;i<sides;i++){
                triangles.Add(first+i);triangles.Add(first+sides);triangles.Add(first+(i+1)%sides);
            }
        }
    }
}
