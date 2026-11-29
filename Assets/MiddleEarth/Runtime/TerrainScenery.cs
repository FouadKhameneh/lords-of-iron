using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiddleEarth {
    static class TerrainScenery {
        public static GameObject BuildLocal(Transform parent,MapPoint centre,double width,Func<MapPoint,float> height,
                                            Material material,out Mesh mesh){
            var vertices=new List<Vector3>();
            var triangles=new List<int>();
            var colors=new List<Color32>();
            bool groundDetail=width<.1;
            double step=(groundDetail?1.7:18)*WorldMap.HeightScale;
            int firstEast=(int)Math.Ceiling((centre.East-width*.49)/step);
            int firstNorth=(int)Math.Ceiling((centre.North-width*.49)/step);
            int count=(int)(width*.97/step);
            for(int row=firstNorth;row<firstNorth+count;row++)for(int col=firstEast;col<firstEast+count;col++){
                double h=WorldMap.Noise(col*.89,row*1.09,32);
                double x=(col+(h-.5)*.83)*step,z=(row+(WorldMap.Noise(col*.7,row*.85,33)-.5)*.81)*step;
                var at=new MapPoint(x,z);
                Land land=WorldMap.Sample(at);
                if(land.Water>.29||land.Biome==Biome.Sea||WorldMap.NearestSite(at,groundDetail?.006:.044)>=0)continue;
                var point=new Vector3((float)(x-centre.East),height(at)-.11f*(float)WorldMap.HeightScale,(float)(z-centre.North));
                if(groundDetail){
                    if(h>.50&&(land.Biome==Biome.Plains||land.Biome==Biome.Hills||land.Biome==Biome.Woodland)){
                        float tuft=(float)(.25+h*.44)*.0004f;
                        Ring(vertices,colors,triangles,point,0,tuft*.47f,tuft,new Color(.28f,.36f,.16f));
                    }
                }else if(land.Biome==Biome.Woodland&&h>.24){
                    float tree=(float)(6.5+h*9)*(float)WorldMap.HeightScale;
                    bool pine=land.Altitude>540||z>565||h>.75;
                    Color leaf=Color.Lerp(new Color(.105f,.186f,.095f),new Color(.28f,.38f,.17f),(float)h);
                    Ring(vertices,colors,triangles,point,0,tree*.038f,tree*.78f,new Color(.30f,.23f,.164f));
                    Ring(vertices,colors,triangles,point,tree*.31f,tree*(pine?.25f:.29f),tree*.86f,leaf*.83f);
                    Ring(vertices,colors,triangles,point,tree*.52f,tree*(pine?.17f:.24f),tree,leaf);
                }else if(h>.84&&land.Biome!=Biome.Marsh){
                    float rock=(float)(.4+h*1.9)*(float)WorldMap.HeightScale;
                    Ring(vertices,colors,triangles,point,0,rock,rock*.62f,new Color(.34f,.32f,.29f));
                }
            }
            mesh=new Mesh{name="Metre-scale vegetation and stones",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            var obj=new GameObject("Nearby trees and outcrops",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=material;
            return obj;
        }

        static void Ring(List<Vector3> vertices,List<Color32> colors,List<int> triangles,Vector3 origin,
                         float baseY,float radius,float peak,Color tint){
            const int sides=6;
            int first=vertices.Count;
            for(int i=0;i<sides;i++){
                float angle=i*2*Mathf.PI/sides+origin.x*21;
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
