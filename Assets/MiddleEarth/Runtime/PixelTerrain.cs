using System;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiddleEarth {
    static class PixelWorldPack {
        public static Texture2D Load(string file,int width,int height,bool readable){
            string path=Path.Combine(Application.streamingAssetsPath,"PixelWorld",file);
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false){
                name=file,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            if(File.Exists(path)&&ImageConversion.LoadImage(texture,File.ReadAllBytes(path),!readable)&&
                texture.width==width&&texture.height==height)return texture;
            UnityEngine.Object.Destroy(texture);
            throw new InvalidDataException($"PixelWorld/{file} must be a {width} × {height} PNG.");
        }

        public static uint Hash(int x,int y){
            uint value=unchecked((uint)x*0x9e3779b9u^(uint)y*0x85ebca6bu);
            value^=value>>16;
            value=unchecked(value*0x7feb352du);
            return value^(value>>15);
        }
    }

    sealed class PixelTerrain : IDisposable {
        const int Tile=16,Variants=4,TileRows=11;
        const int Dirt=9,Flagstone=10;
        static readonly ParallelOptions Workers=new ParallelOptions{MaxDegreeOfParallelism=Math.Min(4,Environment.ProcessorCount)};

        sealed class Surface : IDisposable {
            public readonly Transform Root;
            public readonly Texture2D Texture;
            readonly Material material;
            readonly bool blend;
            float opacity=-1;

            public Surface(Transform parent,Mesh mesh,Shader shader,string name,int cols,int rows,int order,bool blend){
                this.blend=blend;
                Root=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
                Root.SetParent(parent,false);
                Root.GetComponent<MeshFilter>().sharedMesh=mesh;
                Texture=new Texture2D(cols,rows,TextureFormat.RGBA32,true){
                    name=name,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=8
                };
                material=new Material(shader){mainTexture=Texture,renderQueue=2010+order};
                Root.GetComponent<MeshRenderer>().sharedMaterial=material;
            }

            public void Fade(float amount){
                if(opacity==amount)return;
                opacity=amount;
                if(blend)material.color=new Color(1,1,1,amount);
                else material.SetFloat("_Visibility",amount);
                Root.gameObject.SetActive(amount>0);
            }

            public void Dispose(){
                UnityEngine.Object.Destroy(Texture);
                UnityEngine.Object.Destroy(material);
                UnityEngine.Object.Destroy(Root.gameObject);
            }
        }

        sealed class Layer {
            public readonly string Name;
            public readonly float Full,Far,Preload;
            public readonly int Size,Order;
            public readonly double Width;
            public readonly Dictionary<(int x,int z),Chunk> Chunks=new Dictionary<(int,int),Chunk>();

            public Layer(string name,double width,int size,float full,float far,float preload,int order){
                Name=name;Width=width;Size=size;Full=full;Far=far;Preload=preload;Order=order;
            }
        }

        sealed class Chunk {
            public readonly MapPoint Centre;
            public Task<Color32[]> Pending;
            public Surface Surface;
            public Mesh Mesh;
            public Color32[] Fade;
            public Vector3[] Vertices;
            public Vector3 LastEye=new Vector3(float.NaN,0,0);
            public bool Lit;
            public int Resolution;
            public float Seen,Reveal;

            public Chunk(MapPoint centre){Centre=centre;}

            public void Release(){
                Surface?.Dispose();
                UnityEngine.Object.Destroy(Mesh);
            }
        }

        readonly Surface overview;
        readonly Mesh[] overviewMeshes;
        readonly Material overviewMaterial;
        readonly Camera camera;
        readonly CommandBuffer overviewPass=new CommandBuffer{name="Continental terrain"};

        public readonly GroundRelief Relief=GroundRelief.Shared;
        readonly Shader blend;
        readonly Transform parent;
        readonly Layer[] layers;
        readonly Color32[] tiles;
        readonly Color[] pigments=new Color[9];
        readonly List<(int x,int z)> wanted=new List<(int,int)>();
        readonly List<(int x,int z)> discard=new List<(int,int)>();
        public bool DetailVisible {get;private set;}
        public int VisibleChunks {get;private set;}

        public PixelTerrain(Transform parent,Camera camera,Shader shader,int cols,int rows){
            this.camera=camera;
            this.parent=parent;
            Texture2D atlas=PixelWorldPack.Load("terrain.png",Tile*Variants,Tile*TileRows,true);
            tiles=atlas.GetPixels32();
            UnityEngine.Object.Destroy(atlas);
            for(int biome=0;biome<pigments.Length;biome++){
                Color sum=Color.clear;
                for(int y=0;y<Tile;y++)for(int x=0;x<Tile;x++)sum+=(Color)tiles[AtlasIndex(biome,0,x,y)];
                pigments[biome]=sum/(Tile*Tile);
            }

            overview=new Surface(parent,null,shader,"Continent elevation map",cols*2,rows*2,0,false);
            var overviewRenderer=overview.Root.GetComponent<MeshRenderer>();
            overviewRenderer.enabled=false;
            overviewMaterial=overviewRenderer.sharedMaterial;
            overviewMeshes=Relief.BuildOverview();
            camera.AddCommandBuffer(CameraEvent.BeforeForwardOpaque,overviewPass);
            overview.Fade(1);
            blend=Shader.Find("Sprites/Default");
            if(blend==null||!blend.isSupported)throw new InvalidOperationException("The pixel terrain blend shader is unavailable.");
            layers=new[]{
                new Layer("Regional",48,384,36,82,290,1),
                new Layer("District",8,384,5,12,100,2),
                new Layer("Local",1,384,.75f,1.9f,45,3),
                new Layer("Settlement",.25,320,.16f,.43f,14,4),
                new Layer("Field",.0625,320,.046f,.115f,9,5),
                new Layer("Footpath",.0078125,192,.003f,.012f,.04f,6)
            };
        }

        static int AtlasIndex(int row,int variant,int x,int y)=>((TileRows-1-row)*Tile+y)*Tile*Variants+variant*Tile+x;

        public Color MapColor(Land ground)=>pigments[(int)ground.Biome];

        public Color32 MapInk(Color pigment,Land ground,Land west,Land east,Land south,Land north,int x,int z,bool overlay){
            uint noise=PixelWorldPack.Hash(x,z);
            bool sea=ground.Biome==Biome.Sea;
            if(sea){
                float shelf=1-(float)ground.Water;
                pigment=Color.Lerp(pigment,new Color(.36f,.53f,.52f),shelf*.62f);
                if(west.Biome!=Biome.Sea||east.Biome!=Biome.Sea||south.Biome!=Biome.Sea||north.Biome!=Biome.Sea)
                    pigment=Color.Lerp(pigment,new Color(.66f,.73f,.57f),.18f);
                float wave=(z&3)==((x>>3)&3)&&(x+(z>>2)*7)%19<6?.028f:0;
                return Shade(pigment,wave+((int)(noise&7)-3)*.002f);
            }
            if(ground.Biome==Biome.River)
                return Shade(pigment,((int)(noise&7)-3)*.009f);
            float slope=(float)((west.Altitude-east.Altitude+north.Altitude-south.Altitude)/630);
            float shade=Mathf.Clamp(slope,-.42f,.34f)*(overlay?.45f:.84f);
            int contour=(int)(ground.Altitude/145),lower=(int)(Math.Min(west.Altitude,south.Altitude)/145);
            if(contour>lower&&ground.Altitude>450)shade-=.045f;
            if(!overlay&&(ground.Biome==Biome.Woodland||ground.Biome==Biome.Marsh)){
                int col=x%5,row=z%5;
                if(row<3&&Math.Abs(col-2)<=row/2)shade-=.145f;
                else if(row==3&&col>=1&&col<=3)shade+=.08f;
            }
            if(!overlay&&ground.Altitude>500&&((x+z*2)&9)==0)shade-=.036f;
            if(!overlay&&ground.Biome==Biome.Plains){
                float moisture=(float)ground.Moisture;
                pigment=Color.Lerp(pigment,moisture>.57f?new Color(.31f,.49f,.31f):new Color(.70f,.59f,.36f),
                    Mathf.Abs(moisture-.57f)*.65f);
            }
            return Shade(pigment,shade+((int)(noise&15)-7)*.0042f);
        }

        static Color32 Shade(Color pigment,float inset){
            return new Color(pigment.r+inset,pigment.g+inset*.91f,pigment.b+inset*.71f,1);
        }

        public void Paint(Color32[] map){
            overview.Texture.SetPixels32(map);
            overview.Texture.Apply(true);
        }

        public void Update(VisibleGround view,MapPoint focus,MapPoint destination,float zoom,float targetZoom,bool tilesVisible){
            Vector3 offset=CloseWorld.Relative(new MapPoint(WorldMap.Width*.5,WorldMap.Depth*.5),view.Origin,0);
            var matrix=Matrix4x4.Translate(offset);
            overviewPass.Clear();
            // Bias in depth-buffer units so distant texture layers can cover the same triangles at a low camera angle.
            overviewPass.SetGlobalDepthBias(4,1);
            foreach(Mesh mesh in overviewMeshes){
                Bounds bounds=mesh.bounds;
                bounds.center+=offset;
                if(view.Sees(bounds))overviewPass.DrawMesh(mesh,matrix,overviewMaterial,0,0);
            }
            overviewPass.SetGlobalDepthBias(0,0);
            VisibleChunks=0;
            DetailVisible=false;
            foreach(Layer layer in layers)UpdateLayer(layer,view,focus,destination,zoom,targetZoom,tilesVisible);
            DetailVisible=VisibleChunks>0;
        }

        void UpdateLayer(Layer layer,VisibleGround view,MapPoint focus,MapPoint destination,float zoom,float targetZoom,bool visible){
            float now=Time.unscaledTime;
            wanted.Clear();
            if(visible){
                foreach(var cell in view.Cells(layer.Width,layer.Far))wanted.Add(cell);
                wanted.Sort((a,b)=>view.Distance(VisibleGround.Centre(a,layer.Width)).CompareTo(view.Distance(VisibleGround.Centre(b,layer.Width))));
                if(Mathf.Min(zoom,targetZoom)<layer.Preload){
                    var ahead=VisibleGround.Cell(zoom>layer.Far&&targetZoom<layer.Far?destination:focus,layer.Width);
                    if(!wanted.Contains(ahead))wanted.Add(ahead);
                }
            }

            int working=0,uploads=0;
            discard.Clear();
            foreach(var pair in layer.Chunks){
                Chunk chunk=pair.Value;
                if(wanted.Contains(pair.Key))chunk.Seen=now;
                if(chunk.Pending!=null&&chunk.Pending.IsCompleted&&now-chunk.Seen<=1.4f&&uploads<2){
                    Color32[] ink=chunk.Pending.GetAwaiter().GetResult();
                    chunk.Pending=null;
                    InitializeChunk(layer,chunk,ink);
                    uploads++;
                }
                if(chunk.Pending!=null)working++;
                if(now-chunk.Seen>1.4f&&(chunk.Pending==null||chunk.Pending.IsCompleted)){
                    discard.Add(pair.Key);
                    continue;
                }
                if(chunk.Surface==null)continue;
                if(!visible){chunk.Surface.Fade(0);continue;}
                DrawChunk(layer,chunk,view);
            }
            foreach(var cell in discard){layer.Chunks[cell].Release();layer.Chunks.Remove(cell);}

            foreach(var cell in wanted){
                if(working>=3)break;
                if(layer.Chunks.ContainsKey(cell))continue;
                MapPoint centre=VisibleGround.Centre(cell,layer.Width);
                var chunk=new Chunk(centre){Seen=now,Pending=Task.Run(()=>Bake(layer,centre))};
                layer.Chunks.Add(cell,chunk);
                working++;
            }
        }

        void InitializeChunk(Layer layer,Chunk chunk,Color32[] ink){
            int resolution=Mathf.Max(4,(int)(layer.Width/Relief.MeshSpacing(chunk.Centre,layer.Width)))+1;
            chunk.Resolution=resolution;
            var vertices=new Vector3[resolution*resolution];
            var uv=new Vector2[vertices.Length];
            var indices=new int[(resolution-1)*(resolution-1)*6];
            int face=0;
            for(int z=0;z<resolution;z++)for(int x=0;x<resolution;x++){
                int i=z*resolution+x;
                float u=x/(resolution-1f),v=z/(resolution-1f);
                double east=(u-.5)*layer.Width,north=(v-.5)*layer.Width;
                float elevation=Relief.BaseHeight(new MapPoint(chunk.Centre.East+east,chunk.Centre.North+north));
                vertices[i]=new Vector3((float)east,elevation,(float)north);
                uv[i]=new Vector2(u,v);
                if(x>0&&z>0){
                    indices[face++]=i-resolution-1;indices[face++]=i-1;indices[face++]=i-resolution;
                    indices[face++]=i-resolution;indices[face++]=i-1;indices[face++]=i;
                }
            }
            chunk.Vertices=vertices;
            chunk.Mesh=new Mesh{name=layer.Name+" chunk",vertices=vertices,uv=uv,triangles=indices};
            chunk.Mesh.MarkDynamic();
            chunk.Fade=new Color32[vertices.Length];
            Array.Fill(chunk.Fade,new Color32(255,255,255,0));
            chunk.Mesh.colors32=chunk.Fade;
            chunk.Surface=new Surface(parent,chunk.Mesh,blend,layer.Name+" terrain "+chunk.Centre.East.ToString("0.000")+
                " / "+chunk.Centre.North.ToString("0.000"),layer.Size,layer.Size,layer.Order,true);
            if(layer.Order>=5)chunk.Surface.Texture.filterMode=FilterMode.Point;
            chunk.Surface.Texture.SetPixels32(ink);
            chunk.Surface.Texture.Apply(true,true);
        }

        void DrawChunk(Layer layer,Chunk chunk,VisibleGround view){
            // Evaluate the same distance at both sides of each world-grid border.
            float centre=view.Distance(chunk.Centre);
            if(centre>layer.Far+layer.Width*5){chunk.Surface.Fade(0);return;}
            chunk.Surface.Root.localPosition=CloseWorld.Relative(chunk.Centre,view.Origin,0);

            chunk.Reveal=Mathf.MoveTowards(chunk.Reveal,1,Time.unscaledDeltaTime*7);
            Vector3 eye=new Vector3((float)(view.Eye.East-chunk.Centre.East),view.Elevation,(float)(view.Eye.North-chunk.Centre.North));
            if(!eye.Equals(chunk.LastEye)){
                chunk.LastEye=eye;
                bool changed=false;
                chunk.Lit=false;
                var bounds=chunk.Mesh.bounds;
                bool full=(bounds.center-eye).magnitude+bounds.extents.magnitude<layer.Full;
                bool outside=bounds.SqrDistance(eye)>layer.Far*layer.Far;
                for(int i=0;i<chunk.Vertices.Length;i++){
                    float weight=full?1:outside?0:1-Mathf.SmoothStep(0,1,
                        Mathf.InverseLerp(layer.Full,layer.Far,(eye-chunk.Vertices[i]).magnitude));
                    byte coverage=(byte)(weight*255);
                    chunk.Lit|=coverage>0;
                    if(chunk.Fade[i].a==coverage)continue;
                    chunk.Fade[i].a=coverage;
                    changed=true;
                }
                if(changed)chunk.Mesh.colors32=chunk.Fade;
            }
            chunk.Surface.Fade(chunk.Lit?Mathf.SmoothStep(0,1,chunk.Reveal):0);
            if(chunk.Lit)VisibleChunks++;
        }

        Color32[] Bake(Layer layer,MapPoint centre){
            double step=layer.Width/layer.Size;
            double east=centre.East-layer.Width*.5,north=centre.North-layer.Width*.5;
            int eastTile=(int)Math.Round(east/(step*Tile)),northTile=(int)Math.Round(north/(step*Tile));
            int size=layer.Size,count=size/Tile;
            bool near=layer.Order>=4;
            int[] sites=near?WorldMap.SitesInSquare(centre,layer.Width*.5+.058):Array.Empty<int>();
            double tileSize=Tile*step;
            var geography=new Land[count*count];
            var ink=new Color32[size*size];
            Parallel.For(0,count,Workers,row=>{
                double z=north+(row+.5)*tileSize;
                for(int col=0;col<count;col++){
                    double x=east+(col+.5)*tileSize;
                    if(WorldMap.Contains(new MapPoint(x,z)))geography[row*count+col]=WorldMap.Sample(x,z);
                }
            });
            Parallel.For(0,count,Workers,row=>{
                double z=north+(row+.5)*tileSize;
                for(int col=0;col<count;col++){
                    double x=east+(col+.5)*tileSize;
                    var point=new MapPoint(x,z);
                    if(!WorldMap.Contains(point))continue;
                    Land land=geography[row*count+col];
                    uint variation=PixelWorldPack.Hash(eastTile+col,northTile+row);
                    double region=WorldMap.Noise(x/(step*Tile*4),z/(step*Tile*4),177);
                    int biome=(int)land.Biome;
                    int nearSite=near&&land.Water<.27?WorldMap.NearestSite(point,.058,sites):-1;
                    Site town=nearSite>=0?WorldMap.Sites[nearSite]:null;
                    Site gate=WorldMap.Sites[WorldMap.BlackGate];
                    bool paved=town?.Style==MiddleEarth.Settlements.BuildingStyle.Stone;
                    double townRadius=town?.Size==MiddleEarth.Settlements.PlaceSize.City?.036:.021;
                    int variant=(int)(variation&3);
                    float warmth=biome==Flagstone?-.01f:((float)region-.5f)*.024f;
                    if(land.Biome!=Biome.Sea&&land.Biome!=Biome.River){
                        const double span=.20;
                        float dx=Relief.Height(new MapPoint(x-span,z))-Relief.Height(new MapPoint(x+span,z));
                        float dz=Relief.Height(new MapPoint(x,z+span))-Relief.Height(new MapPoint(x,z-span));
                        warmth+=Mathf.Clamp((dx+dz)*.32f,-.21f,.16f);
                    }
                    bool crossing=WorldMap.NearCrossing(x,z);
                    float grainSW=FieldGrain(x-tileSize*.5,z-tileSize*.5,step);
                    float grainSE=FieldGrain(x+tileSize*.5,z-tileSize*.5,step);
                    float grainNW=FieldGrain(x-tileSize*.5,z+tileSize*.5,step);
                    float grainNE=FieldGrain(x+tileSize*.5,z+tileSize*.5,step);
                    for(int ty=0;ty<Tile;ty++)for(int tx=0;tx<Tile;tx++){
                        int px=col*Tile+tx,py=row*Tile+ty;
                        int surface=biome;
                        float u=(tx+.5f)/Tile,v=(ty+.5f)/Tile;
                        float grain=Mathf.Lerp(Mathf.Lerp(grainSW,grainSE,u),Mathf.Lerp(grainNW,grainNE,u),v);
                        float shoreTint=0,roadWeight=0,bankSediment=0,quay=0,wheelWear=0;
                        int roadSurface=Dirt;
                        double wx=east+(px+.5)*step,wz=north+(py+.5)*step;
                        if(town!=null){
                            double xFromTown=Math.Abs(wx-town.East),zFromTown=Math.Abs(wz-town.North);
                            float length=(float)Math.Max(xFromTown,zFromTown);
                            float distance=(float)Math.Min(xFromTown,zFromTown);
                            float end=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp((float)townRadius*.85f,(float)townRadius,length));
                            float edge=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.00115f,.00215f,distance+(grain-.5f)*.00050f));
                            roadWeight=edge*end;
                            if(paved){
                                roadSurface=Flagstone;
                                float plaza=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.00245f,.00375f,length));
                                roadWeight=Mathf.Max(roadWeight,plaza);
                            }
                        }
                        if(crossing){
                            double dx=(wx-774)*WorldMap.MetresPerMapUnit,dz=(wz-181)*WorldMap.MetresPerMapUnit;
                            double bank=WorldMap.ChannelBank(wx,wz);
                            if(bank<step*.30){
                                surface=(int)Biome.River;
                                if(step<.005)shoreTint=.11f*Mathf.Clamp01(1+(float)(bank/.0034));
                            }else if(near){
                                float bankMetres=(float)(bank*WorldMap.MetresPerMapUnit);
                                float edge=bankMetres+(grain-.5f)*4.5f;
                                bankSediment=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.2f,9f,edge));
                                if(Math.Abs(dz)<125&&Math.Abs(dz)>11){
                                    quay=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.2f,6f,edge)))*
                                        Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.58f,grain));
                                }
                            }
                            if(bank>=step*.30&&Math.Abs(dx)<850){
                                float margin=(float)Math.Abs(dz-WorldMap.CrossingRoadNorth(dx));
                                float approach=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.6f,6.2f,margin+(grain-.5f)*2));
                                if(approach>roadWeight){
                                    roadWeight=approach;roadSurface=Dirt;
                                    float rut=Mathf.Abs(margin-1.6f+(grain-.5f)*.65f);
                                    wheelWear=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.78f,rut)))*approach;
                                }
                            }
                            if(bank>=step*.30&&biome==(int)Biome.River)surface=(int)Biome.Plains;
                        }
                        Color32 color=tiles[AtlasIndex(surface,variant,tx,ty)];
                        bool vegetation=surface==(int)Biome.Plains||surface==(int)Biome.Woodland||surface==(int)Biome.Hills;
                        if(vegetation){
                            float bare=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.54f,.85f,grain));
                            color=MixInk(color,tiles[AtlasIndex(Dirt,variant,tx,ty)],bare*.62f);
                        }
                        if(bankSediment>0){
                            Color32 damp=MixInk(tiles[AtlasIndex(Dirt,variant,tx,ty)],
                                tiles[AtlasIndex((int)Biome.Marsh,variant,tx,ty)],.46f);
                            color=MixInk(color,damp,bankSediment*.84f);
                        }
                        if(quay>0)color=MixInk(color,tiles[AtlasIndex(Flagstone,variant,tx,ty)],quay*.78f);
                        if(roadWeight>0&&surface!=(int)Biome.River)
                            color=MixInk(color,tiles[AtlasIndex(roadSurface,variant,tx,ty)],roadWeight);
                        if(Math.Abs(wx-gate.East)<.6&&Math.Abs(wz-gate.North)<.6){
                            float gx=(float)((wx-gate.East)*WorldMap.MetresPerMapUnit);
                            float gz=(float)((wz-gate.North)*WorldMap.MetresPerMapUnit)-85;
                            float distance=Mathf.Sqrt(gx*gx+gz*gz)+(grain-.5f)*215;
                            float ash=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(405,1270,distance));
                            Color32 scree=MixInk(tiles[AtlasIndex(Dirt,variant,tx,ty)],new Color32(49,43,46,255),.73f);
                            color=MixInk(color,scree,ash);
                        }
                        float natural=(grain-.5f)*(vegetation?.18f:.055f);
                        if(surface==(int)Biome.River||surface==(int)Biome.Sea){
                            // The long current bands stay in world space as the pixel scale changes.
                            float band=Mathf.Sin((float)(wx*215+Math.Sin(wz*35)*1.38));
                            float current=Mathf.Sin((float)(wz*147+Math.Sin(wx*46)*.84));
                            natural+=band*.027f+Mathf.Max(0,current-.60f)*(.043f+.044f*band);
                        }
                        ink[py*size+px]=Shade(color,warmth+shoreTint+natural-wheelWear*.091f);
                    }
                }
            });
            return ink;
        }

        static float FieldGrain(double x,double z,double step){
            float broad=(float)WorldMap.Noise(x*84,z*96,711);
            float meadow=(float)WorldMap.Noise(x*520,z*650,713);
            float detail=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.0007f,.004f,(float)step));
            return Mathf.Lerp(broad,meadow,detail*.44f);
        }

        static Color32 MixInk(Color32 a,Color32 b,float weight){
            return new Color32((byte)Mathf.Lerp(a.r,b.r,weight),(byte)Mathf.Lerp(a.g,b.g,weight),
                (byte)Mathf.Lerp(a.b,b.b,weight),a.a);
        }

        public void Dispose(){
            camera.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque,overviewPass);
            overviewPass.Release();
            foreach(var mesh in overviewMeshes)UnityEngine.Object.Destroy(mesh);
            overview.Dispose();
            foreach(Layer layer in layers)foreach(Chunk chunk in layer.Chunks.Values)chunk.Release();

        }
    }
}
