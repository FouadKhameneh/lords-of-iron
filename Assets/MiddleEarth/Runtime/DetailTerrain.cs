using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiddleEarth {
    sealed class DetailTerrain : IDisposable {
        sealed class Patch {
            public readonly GameObject Object;
            public readonly Material Material;
            public readonly MaterialPropertyBlock FoliageProperties=new MaterialPropertyBlock();
            public Mesh Mesh, Foliage;
            public GameObject FoliageObject;
            public Renderer FoliageRenderer;
            public MapPoint Centre;
            public double Width;
            public float Blend;
            public float[] Heights, ParentHeights;
            public Land[] Samples;
            public Patch(string name,Transform parent,Material template){
                Object=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                Object.transform.SetParent(parent,false);
                Material=new Material(template);
                Object.GetComponent<MeshRenderer>().sharedMaterial=Material;
                Object.SetActive(false);
            }
            public bool Contains(MapPoint p){
                return Math.Abs(p.East-Centre.East)<Width*.5&&Math.Abs(p.North-Centre.North)<Width*.5;
            }
            public bool Covers(MapPoint p){return Blend>0&&Contains(p);}
            public float Height(int index){return Mathf.Lerp(ParentHeights[index],Heights[index],Blend);}
        }

        const int Resolution=129;
        static readonly int[] Faces=BuildFaces();
        internal static readonly ParallelOptions SamplingWorkers=new ParallelOptions{
            MaxDegreeOfParallelism=Math.Min(4,Environment.ProcessorCount)
        };
        readonly Patch region,local,ground;
        readonly Material overview,scenery;
        readonly TerrainScenery vegetation=new TerrainScenery();
        readonly Func<MapPoint,float> coarseHeight;
        readonly Func<Land,Color> groundColor;
        public bool LocalVisible { get { return local.Object.activeSelf; } }
        public int LocalVertexCount { get { return ground.Mesh==null?0:ground.Mesh.vertexCount; } }
        public bool Morphing=>Between(region)||Between(local)||Between(ground);

        static bool Between(Patch patch){return patch.Blend>0&&patch.Blend<1;}

        public DetailTerrain(Transform parent,Material overview,Material scenery,Func<MapPoint,float> coarseHeight,
                             Func<Land,Color> groundColor){
            this.overview=overview;this.scenery=scenery;this.coarseHeight=coarseHeight;this.groundColor=groundColor;
            region=new Patch("Regional terrain detail",parent,overview);
            local=new Patch("Ground terrain detail",parent,overview);
            ground=new Patch("Soldier-scale terrain detail",parent,overview);
        }

        public bool Update(MapPoint focus,MapPoint origin,float zoom){
            bool changed=false;
            if(zoom<22){
                bool rebuilt=Refresh(region,focus,20,coarseHeight,false);
                changed|=rebuilt;
                if(zoom<1.15f){
                    if(rebuilt)local.Width=0;
                    bool localRebuilt=Refresh(local,focus,.64,p=>FullHeight(region,p,coarseHeight),true);
                    changed|=localRebuilt;
                    if(zoom<.074f){
                        if(localRebuilt)ground.Width=0;
                        changed|=Refresh(ground,focus,.044,p=>FullHeight(local,p,q=>FullHeight(region,q,coarseHeight)),true);
                    }
                }
                else if(rebuilt){local.Width=0;ground.Width=0;}
                if(zoom>=.074f&&changed)ground.Width=0;
            }
            changed|=Display(region,overview,origin,zoom,5.2f,13.2f);
            changed|=Display(local,region.Material,origin,zoom,.27f,.70f);
            changed|=Display(ground,local.Material,origin,zoom,.010f,.039f);
            return changed;
        }

        static bool Display(Patch patch,Material parent,MapPoint origin,float zoom,float near,float far){
            float previous=patch.Blend;
            patch.Blend=patch.Width>0?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(near,far,zoom)):0;
            patch.Object.SetActive(patch.Blend>0);
            double east=patch.Centre.East-origin.East,north=patch.Centre.North-origin.North;
            patch.Object.transform.localPosition=new Vector3((float)east,0,(float)north);
            patch.Material.SetFloat("_DetailMorph",patch.Blend);
            double half=patch.Width*.5;
            parent.SetFloat("_Cutout",patch.Blend);
            parent.SetVector("_CutBounds",new Vector4((float)(east-half),(float)(north-half),(float)(east+half),(float)(north+half)));
            if(patch.FoliageRenderer!=null){
                patch.FoliageProperties.SetFloat("_SettlementDetail",Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.95f,patch.Blend)));
                patch.FoliageProperties.SetFloat("_GroundMorph",patch.Blend);
                patch.FoliageProperties.SetFloat("_SceneryPatch",1);
                patch.FoliageRenderer.SetPropertyBlock(patch.FoliageProperties);
            }
            return previous!=patch.Blend;
        }

        public float HeightAt(MapPoint point){
            if(ground.Covers(point))return SampleHeight(ground,point,true);
            if(local.Covers(point))return SampleHeight(local,point,true);
            if(region.Covers(point))return SampleHeight(region,point,true);
            return coarseHeight(point);
        }

        static float FullHeight(Patch patch,MapPoint p,Func<MapPoint,float> fallback){
            return patch.Contains(p)?SampleHeight(patch,p,false):fallback(p);
        }

        static float SampleHeight(Patch patch,MapPoint p,bool morph){
            double east=(p.East-patch.Centre.East+patch.Width*.5)/patch.Width*(Resolution-1);
            double north=(p.North-patch.Centre.North+patch.Width*.5)/patch.Width*(Resolution-1);
            int col=Math.Min(Resolution-2,(int)east),row=Math.Min(Resolution-2,(int)north);
            int i=row*Resolution+col;
            float x=(float)(east-col),z=(float)(north-row);
            return morph?TriangleHeight(patch.Height(i),patch.Height(i+1),patch.Height(i+Resolution),patch.Height(i+Resolution+1),x,z):
                TriangleHeight(patch.Heights[i],patch.Heights[i+1],patch.Heights[i+Resolution],patch.Heights[i+Resolution+1],x,z);
        }

        public static float TriangleHeight(float a,float b,float c,float d,float x,float z){
            if(x+z<=1)return a+(b-a)*x+(c-a)*z;
            return d+(c-d)*(1-x)+(b-d)*(1-z);
        }

        bool Refresh(Patch patch,MapPoint focus,double width,Func<MapPoint,float> parentHeight,bool detailed){
            if(patch.Width>0&&Math.Abs(focus.East-patch.Centre.East)<width*.22&&
                Math.Abs(focus.North-patch.Centre.North)<width*.22)return false;
            MapPoint previous=patch.Centre;
            Land[] oldSamples=patch.Samples;
            double step=width/8;
            patch.Centre=new MapPoint(Math.Round(focus.East/step)*step,Math.Round(focus.North/step)*step);
            int eastShift=(int)Math.Round((patch.Centre.East-previous.East)*(Resolution-1)/width);
            int northShift=(int)Math.Round((patch.Centre.North-previous.North)*(Resolution-1)/width);
            patch.Width=width;
            int[] sites=detailed?WorldMap.SitesInSquare(patch.Centre,width*.5+.09):Array.Empty<int>();
            var vertices=new Vector3[Resolution*Resolution];
            var uv=new Vector4[vertices.Length];
            var development=new Vector2[vertices.Length];
            var morph=new Vector4[vertices.Length];
            var colors=new Color32[vertices.Length];
            var heights=new float[vertices.Length];
            var parentHeights=new float[vertices.Length];
            var samples=new Land[vertices.Length];
            // These rows fill managed arrays. Unity mesh creation stays on the main thread.
            Parallel.For(0,Resolution,SamplingWorkers,row=>{
                double z=(row/(Resolution-1d)-.5)*width;
                for(int col=0;col<Resolution;col++){
                    int i=row*Resolution+col;
                    double x=(col/(Resolution-1d)-.5)*width;
                    var p=new MapPoint(patch.Centre.East+x,patch.Centre.North+z);
                    // Patch centres snap to the same grid, so overlap already has world samples.
                    int oldCol=col+eastShift,oldRow=row+northShift;
                    Land sample=oldSamples!=null&&(uint)oldCol<Resolution&&(uint)oldRow<Resolution?
                        oldSamples[oldRow*Resolution+oldCol]:WorldMap.Sample(p);
                    samples[i]=sample;
                    double roughness=detailed&&sample.Water<.5?
                        (WorldMap.Noise(p.East*1860,p.North*1620,93)-.5)*.62+
                        (WorldMap.Noise(p.East*420,p.North*460,43)-.5)*1.67:0;
                    float h=(float)((sample.Altitude+roughness)*WorldMap.HeightScale);
                    parentHeights[i]=parentHeight(p);
                    float edge=Mathf.Min(Mathf.Min(col,Resolution-1-col),Mathf.Min(row,Resolution-1-row));
                    if(edge<10)h=Mathf.Lerp(parentHeights[i],h,Mathf.SmoothStep(0,1,edge/10));
                    vertices[i]=new Vector3((float)x,h,(float)z);
                    heights[i]=h;
                    colors[i]=groundColor(sample);
                    uv[i]=Surface(sample);
                    int city=WorldMap.NearestSite(p,.09,sites);
                    double town=city<0?0:p.Distance(WorldMap.Position(city));
                    float paved=city<0||WorldMap.Sites[city].Style!=MiddleEarth.Settlements.BuildingStyle.Stone?
                        0:Mathf.Clamp01(1.38f-(float)(town/.061));
                    development[i]=new Vector2(paved*(1-(float)sample.Water),0);
                }
            });
            float stepSize=(float)(width/(Resolution-1));
            for(int row=0;row<Resolution;row++)for(int col=0;col<Resolution;col++){
                int i=row*Resolution+col;
                int left=col==0?i:i-1,right=col==Resolution-1?i:i+1;
                int down=row==0?i:i-Resolution,up=row==Resolution-1?i:i+Resolution;
                var normal=new Vector3((parentHeights[left]-parentHeights[right])/((right-left)*stepSize),1,
                    (parentHeights[down]-parentHeights[up])/((up-down)*stepSize/Resolution)).normalized;
                morph[i]=new Vector4(parentHeights[i]-heights[i],normal.x,normal.y,normal.z);
            }
            var mesh=new Mesh{name=patch.Object.name,indexFormat=IndexFormat.UInt32};
            mesh.vertices=vertices;
            mesh.triangles=Faces;
            mesh.colors32=colors;
            mesh.SetUVs(0,uv);
            mesh.SetUVs(1,development);
            mesh.SetUVs(2,morph);
            mesh.RecalculateNormals();
            Bounds bounds=mesh.bounds;
            for(int i=0;i<vertices.Length;i++)bounds.Encapsulate(new Vector3(vertices[i].x,parentHeights[i],vertices[i].z));
            mesh.bounds=bounds;
            patch.Object.GetComponent<MeshFilter>().sharedMesh=mesh;
            if(patch.Mesh!=null)UnityEngine.Object.Destroy(patch.Mesh);
            patch.Mesh=mesh;
            patch.Heights=heights;
            patch.ParentHeights=parentHeights;
            patch.Samples=samples;
            if(detailed){
                if(patch.FoliageObject!=null){patch.FoliageObject.SetActive(false);UnityEngine.Object.Destroy(patch.FoliageObject);}
                if(patch.Foliage!=null)UnityEngine.Object.Destroy(patch.Foliage);
                patch.FoliageObject=vegetation.BuildLocal(patch.Object.transform,patch.Centre,width,
                    p=>FullHeight(patch,p,parentHeight),parentHeight,scenery,out patch.Foliage);
                patch.FoliageRenderer=patch.FoliageObject.GetComponent<Renderer>();
            }
            return true;
        }

        static int[] BuildFaces(){
            var indices=new int[(Resolution-1)*(Resolution-1)*6];
            int face=0;
            for(int row=1;row<Resolution;row++)for(int col=1;col<Resolution;col++)
                Triangles(indices,ref face,row*Resolution+col,Resolution);
            return indices;
        }

        public static void Triangles(int[] indices,ref int face,int i,int columns){
            indices[face++]=i-columns-1;indices[face++]=i-1;indices[face++]=i-columns;
            indices[face++]=i-columns;indices[face++]=i-1;indices[face++]=i;
        }

        public static Vector4 Surface(Land land){
            return new Vector4((float)land.Water,Mathf.Clamp01((float)land.Relief/1900),
                Mathf.SmoothStep(0,1,Mathf.Clamp01(((float)land.Altitude-1580)/800)),(float)land.Moisture);
        }

        public bool Raycast(Ray ray,MapPoint origin,float range,float relief,out RaycastHit hit){
            hit=default;
            bool found=RaycastPatch(ground,null,ray,origin,range,relief,ref hit);
            found=RaycastPatch(local,ground,ray,origin,found?hit.distance:range,relief,ref hit)||found;
            return RaycastPatch(region,local,ray,origin,found?hit.distance:range,relief,ref hit)||found;
        }

        static bool RaycastPatch(Patch patch,Patch finer,Ray ray,MapPoint origin,float range,float relief,ref RaycastHit nearest){
            if(patch.Blend<=0)return false;
            float cell=(float)(patch.Width/(Resolution-1));
            float minX=(float)(patch.Centre.East-origin.East-patch.Width*.5);
            float minZ=(float)(patch.Centre.North-origin.North-patch.Width*.5);
            float maxX=minX+cell*(Resolution-1),maxZ=minZ+cell*(Resolution-1);
            // Walk the same cells and morphed triangles that the terrain shader draws.
            float enter=0,leave=range;
            if(!ClipAxis(ray.origin.x,ray.direction.x,minX,maxX,ref enter,ref leave)||
                !ClipAxis(ray.origin.z,ray.direction.z,minZ,maxZ,ref enter,ref leave))return false;
            Vector3 start=ray.GetPoint(enter);
            int col=Mathf.Clamp(Mathf.FloorToInt((start.x-minX)/cell),0,Resolution-2);
            int row=Mathf.Clamp(Mathf.FloorToInt((start.z-minZ)/cell),0,Resolution-2);
            int dx=ray.direction.x<0?-1:1,dz=ray.direction.z<0?-1:1;
            while(col>=0&&col<Resolution-1&&row>=0&&row<Resolution-1&&enter<=leave){
                float x=minX+col*cell,z=minZ+row*cell;
                float xExit=CellExit(ray.origin.x,ray.direction.x,x+(dx>0?cell:0));
                float zExit=CellExit(ray.origin.z,ray.direction.z,z+(dz>0?cell:0));
                float end=Mathf.Min(leave,Mathf.Min(xExit,zExit));
                int i=row*Resolution+col;
                var a=new Vector3(x,patch.Height(i)*relief,z);
                var b=new Vector3(x+cell,patch.Height(i+1)*relief,z);
                var c=new Vector3(x,patch.Height(i+Resolution)*relief,z+cell);
                var d=new Vector3(x+cell,patch.Height(i+Resolution+1)*relief,z+cell);
                bool first=HitTriangle(ray,a,c,b,enter,end,out RaycastHit ab);
                bool second=HitTriangle(ray,b,c,d,enter,end,out RaycastHit cd);
                if(first&&!Covered(finer,origin,ab.point)&&(!second||ab.distance<=cd.distance||Covered(finer,origin,cd.point))){
                    nearest=ab;
                    return true;
                }
                if(second&&!Covered(finer,origin,cd.point)){nearest=cd;return true;}
                if(end>=leave)break;
                enter=end;
                if(xExit<=zExit)col+=dx;
                if(zExit<=xExit)row+=dz;
            }
            return false;
        }

        static bool Covered(Patch patch,MapPoint origin,Vector3 point){
            return patch!=null&&patch.Covers(new MapPoint(origin.East+point.x,origin.North+point.z));
        }

        static float CellExit(float start,float direction,float edge){
            return Mathf.Abs(direction)<1e-8f?float.PositiveInfinity:(edge-start)/direction;
        }

        static bool ClipAxis(float start,float direction,float min,float max,ref float enter,ref float leave){
            if(Mathf.Abs(direction)<1e-8f)return start>=min&&start<=max;
            float a=(min-start)/direction,b=(max-start)/direction;
            enter=Mathf.Max(enter,Mathf.Min(a,b));
            leave=Mathf.Min(leave,Mathf.Max(a,b));
            return enter<=leave;
        }

        static bool HitTriangle(Ray ray,Vector3 a,Vector3 b,Vector3 c,float start,float end,out RaycastHit hit){
            hit=default;
            Vector3 normal=Vector3.Cross(b-a,c-a);
            float denominator=Vector3.Dot(normal,ray.direction);
            if(denominator>=-1e-13f)return false;
            float distance=Vector3.Dot(normal,a-ray.origin)/denominator;
            if(distance<start-1e-6f||distance>end+1e-6f||distance<0)return false;
            Vector3 point=ray.GetPoint(distance);
            // These grid triangles divide a rectangular cell along x + z = half the perimeter.
            const float tolerance=1e-7f;
            float diagonal=(b.x+c.x)+(b.z+c.z);
            if(a.x<c.x){
                if(point.x<a.x-tolerance||point.z<a.z-tolerance||point.x+point.z>diagonal*.5f+tolerance)return false;
            }else{
                if(point.x>c.x+tolerance||point.z>c.z+tolerance||point.x+point.z<(a.x+a.z+b.x+b.z)*.5f-tolerance)return false;
            }
            hit=new RaycastHit {point=point,normal=normal/normal.magnitude,distance=distance};
            return true;
        }

        public bool CoversOverview(MapPoint point){return region.Covers(point);}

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
