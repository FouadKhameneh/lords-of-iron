using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MiddleEarth.Settlements;
using UnityEngine;

namespace MiddleEarth {
    sealed class PixelScenery : IDisposable {
        const float Unit=(float)WorldMap.HeightScale;
        const float NearTown=.95f,FarTown=3.8f,UnloadTown=4.4f;
        enum Art {
            Oak, Pine, Willow, Rock, Grass, Flowers, Reeds, Stump, Timber, Stone, Wall, Tower, Stall, Burrow, Ruin, Gate,
            SnowPine, AutumnOak, DarkStone, DarkWall, DarkTower, DarkGate, BlueRoof, RedStall,
            Arcade, IvyWall, BrokenTower, Rubble
        }

        readonly struct Card {
            public readonly Vector3 Foot,FixedSide;
            public readonly float Width,Height;
            public readonly Art Ink;
            public Card(float x,float z,float width,float height,Art ink,Vector3 edge=default){
                Foot=new Vector3(x*Unit,0,z*Unit);
                Width=width*Unit;Height=height*Unit;Ink=ink;
                FixedSide=edge*(Width*.5f);
            }
        }

        sealed class Billboards : IDisposable {
            readonly GameObject root;
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            readonly Mesh shadowMesh;
            readonly MeshRenderer shadowRenderer;
            readonly GroundRelief relief;
            readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
            Card[] cards=Array.Empty<Card>();
            Vector3[] vertices=Array.Empty<Vector3>();
            Vector2[] feet=Array.Empty<Vector2>();
            Quaternion facing;

            bool aligned;
            public MapPoint Centre;
            public float Opacity {get;private set;}=-1;

            public Billboards(Transform parent,Material material,Material shadow,GroundRelief relief,string name){
                this.relief=relief;
                root=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                root.transform.SetParent(parent,false);
                mesh=new Mesh{name=name};
                mesh.MarkDynamic();
                root.GetComponent<MeshFilter>().sharedMesh=mesh;
                renderer=root.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=material;
                if(shadow!=null){
                    var shade=new GameObject("Contact shadows",typeof(MeshFilter),typeof(MeshRenderer));
                    shade.transform.SetParent(root.transform,false);
                    shadowMesh=new Mesh{name=name+" contact shadows"};
                    shade.GetComponent<MeshFilter>().sharedMesh=shadowMesh;
                    shadowRenderer=shade.GetComponent<MeshRenderer>();
                    shadowRenderer.sharedMaterial=shadow;
                }
            }

            public void SetCards(List<Card> source,MapPoint centre){
                Centre=centre;
                cards=source.ToArray();
                aligned=false;
                mesh.Clear();
                vertices=new Vector3[cards.Length*4];
                feet=new Vector2[cards.Length];
                var uv=new Vector2[vertices.Length];
                var faces=new int[cards.Length*6];
                for(int i=0;i<cards.Length;i++){
                    int slot=(int)cards[i].Ink,vertex=i*4,face=i*6;
                    Card card=cards[i];
                    float a=Ground(card.Foot-card.FixedSide),b=card.FixedSide==Vector3.zero?a:Ground(card.Foot+card.FixedSide);
                    feet[i]=new Vector2(a,b);
                    float left=(slot%4*32+.5f)/128,right=left+31f/128;
                    float bottom=((6-slot/4)*32+.5f)/QuayPixelArt.SheetHeight,top=bottom+31f/QuayPixelArt.SheetHeight;
                    uv[vertex]=new Vector2(left,bottom);
                    uv[vertex+1]=new Vector2(left,top);
                    uv[vertex+2]=new Vector2(right,top);
                    uv[vertex+3]=new Vector2(right,bottom);
                    faces[face]=vertex;
                    faces[face+1]=vertex+1;
                    faces[face+2]=vertex+2;
                    faces[face+3]=vertex;
                    faces[face+4]=vertex+2;
                    faces[face+5]=vertex+3;
                }
                mesh.vertices=vertices;
                mesh.uv=uv;
                mesh.triangles=faces;
                if(shadowMesh!=null)SetShadows(faces);
            }

            float Ground(Vector3 point)=>relief.Height(new MapPoint(Centre.East+point.x,Centre.North+point.z));

            void SetShadows(int[] faces){
                shadowMesh.Clear();
                var plane=new Vector3[vertices.Length];
                var uv=new Vector2[vertices.Length];
                for(int i=0;i<cards.Length;i++){
                    Card card=cards[i];
                    float width=card.Width*.60f,depth=card.Height*.24f;
                    Vector3 middle=card.Foot+new Vector3(width*.15f,.025f*Unit,depth*.26f);
                    Vector3 side=(card.FixedSide==Vector3.zero?Vector3.right:card.FixedSide.normalized)*width;
                    Vector3 length=Vector3.Cross(side.normalized,Vector3.up)*depth;
                    int at=i*4;
                    plane[at]=middle-side-length;
                    plane[at+1]=middle-side+length;
                    plane[at+2]=middle+side+length;
                    plane[at+3]=middle+side-length;
                    for(int j=at;j<at+4;j++)plane[j].y=Ground(plane[j])+.045f*Unit;
                    uv[at]=Vector2.zero;uv[at+1]=Vector2.up;uv[at+2]=Vector2.one;uv[at+3]=Vector2.right;
                }
                shadowMesh.vertices=plane;
                shadowMesh.uv=uv;
                shadowMesh.triangles=faces;
            }

            public void Draw(MapPoint origin,Quaternion rotation,float opacity){
                if(Opacity!=opacity){
                    Opacity=opacity;
                    block.SetFloat("_Visibility",opacity);
                    renderer.SetPropertyBlock(block);
                    if(shadowRenderer!=null){
                        block.SetFloat("_Visibility",opacity*.63f);
                        shadowRenderer.SetPropertyBlock(block);
                    }
                    root.SetActive(opacity>0);
                }
                if(opacity<=0)return;
                root.transform.localPosition=CloseWorld.Relative(Centre,origin,0);
                if(aligned&&rotation==facing)return;
                facing=rotation;

                aligned=true;

                Vector3 right=rotation*Vector3.right,up=rotation*Vector3.up;
                for(int i=0;i<cards.Length;i++){
                    Card card=cards[i];
                    bool fixedWall=card.FixedSide!=Vector3.zero;
                    Vector3 side=fixedWall?card.FixedSide:right*(card.Width*.5f);
                    Vector3 height=(fixedWall?Vector3.up:up)*card.Height;
                    int vertex=i*4;
                    Vector3 left=card.Foot-side+Vector3.up*(feet[i].x);
                    Vector3 rightFoot=card.Foot+side+Vector3.up*(feet[i].y);
                    vertices[vertex]=left;
                    vertices[vertex+1]=left+height;
                    vertices[vertex+2]=rightFoot+height;
                    vertices[vertex+3]=rightFoot;
                }
                mesh.vertices=vertices;
                mesh.RecalculateBounds();
            }

            public void Dispose(){
                UnityEngine.Object.Destroy(mesh);
                UnityEngine.Object.Destroy(shadowMesh);
                UnityEngine.Object.Destroy(root);
            }
        }

        sealed class PlantChunk {
            public Task<List<Card>> Loading;
            public Billboards Art;
            public float Seen,Reveal;
        }

        sealed class PlantLayer {
            public readonly string Name;
            public readonly double Width,Metres;
            public readonly int Stride;
            public readonly float Full,Far;
            public readonly bool Shadows;
            public readonly Dictionary<(int x,int z),PlantChunk> Chunks=new Dictionary<(int,int),PlantChunk>();
            public PlantLayer(string name,double width,double metres,int stride,float full,float far,bool shadows){
                Name=name;Width=width;Metres=metres;Stride=stride;Full=full;Far=far;Shadows=shadows;
            }
        }

        readonly Transform root;
        readonly Texture2D texture;
        readonly Material material,shadow;
        readonly GroundRelief relief;
        readonly Dictionary<int,Billboards> towns=new Dictionary<int,Billboards>();
        readonly List<int> unload=new List<int>();
        readonly List<Card> cards=new List<Card>();
        readonly List<(int x,int z)> wanted=new List<(int,int)>();
        readonly List<(int x,int z)> discard=new List<(int,int)>();
        readonly PlantLayer[] layers={
            new PlantLayer("Ground plants",.062,4.6,0,.066f,.17f,false),
            new PlantLayer("Trees and rocks",.24,18,1,.65f,1.48f,true),
            new PlantLayer("Distant woodlands",1.14,18,3,3.8f,7.2f,false)
        };
        public int VisibleSettlements=>towns.Count;
        public int VisibleChunks {get;private set;}

        public PixelScenery(Transform parent,Shader shader,Material shadow,GroundRelief relief){
            root=parent;
            this.shadow=shadow;
            this.relief=relief;
            texture=QuayPixelArt.LoadAtlas();
            material=new Material(shader){mainTexture=texture};
        }

        static float Fade(float distance,float full,float far)=>1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(full,far,distance));

        public void Update(VisibleGround view,Camera camera){
            Quaternion rotation=camera.transform.rotation;
            VisibleChunks=0;
            foreach(PlantLayer layer in layers)UpdatePlants(layer,view,rotation);
            unload.Clear();
            foreach(var pair in towns)
                if(view.Distance(pair.Value.Centre)>UnloadTown)unload.Add(pair.Key);
            foreach(int site in unload){towns[site].Dispose();towns.Remove(site);}
            if(view.Elevation-relief.Height(view.Eye)>=UnloadTown&&towns.Count==0)return;
            for(int i=0;i<WorldMap.Sites.Length;i++){
                if(CitadelLandscape.IsLandmark(i))continue;
                MapPoint point=WorldMap.Position(i);
                float detail=Fade(view.Distance(point),NearTown,FarTown);
                if(!towns.TryGetValue(i,out Billboards town)){
                    if(detail<=0)continue;
                    Site site=WorldMap.Sites[i];
                    town=new Billboards(root,material,shadow,relief,site.Name+" pixel skyline");
                    TownCards(site,i);
                    town.SetCards(cards,point);
                    towns.Add(i,town);
                }
                town.Draw(view.Origin,rotation,detail);
            }
        }

        void UpdatePlants(PlantLayer layer,VisibleGround view,Quaternion rotation){
            float now=Time.unscaledTime;
            wanted.Clear();
            foreach(var cell in view.Cells(layer.Width,layer.Far,(layer.Stride==0?1:13)*Unit))wanted.Add(cell);
            wanted.Sort((a,b)=>view.Distance(VisibleGround.Centre(a,layer.Width)).CompareTo(view.Distance(VisibleGround.Centre(b,layer.Width))));
            int working=0,uploads=0;
            discard.Clear();
            foreach(var pair in layer.Chunks){
                PlantChunk chunk=pair.Value;
                bool visible=wanted.Contains(pair.Key);
                if(visible)chunk.Seen=now;
                float age=now-chunk.Seen;
                if(chunk.Loading!=null&&chunk.Loading.IsCompleted&&age<=2&&uploads<2){
                    List<Card> plants=chunk.Loading.GetAwaiter().GetResult();
                    chunk.Loading=null;
                    if(plants.Count>0){
                        chunk.Art=new Billboards(root,material,layer.Shadows?shadow:null,relief,layer.Name+" chunk");
                        chunk.Art.SetCards(plants,VisibleGround.Centre(pair.Key,layer.Width));
                        uploads++;
                    }
                }
                if(chunk.Loading!=null)working++;
                if(age>2&&(chunk.Loading==null||chunk.Loading.IsCompleted)){
                    discard.Add(pair.Key);
                    continue;
                }
                if(chunk.Art==null)continue;
                if(!visible){chunk.Art.Draw(view.Origin,rotation,0);continue;}
                chunk.Reveal=Mathf.MoveTowards(chunk.Reveal,1,Time.unscaledDeltaTime*7);
                float detail=Fade(view.Distance(chunk.Art.Centre),layer.Full,layer.Far);
                chunk.Art.Draw(view.Origin,rotation,detail*Mathf.SmoothStep(0,1,chunk.Reveal));
                if(detail>0)VisibleChunks++;
            }
            foreach(var cell in discard){layer.Chunks[cell].Art?.Dispose();layer.Chunks.Remove(cell);}
            foreach(var cell in wanted){
                if(working>=3)break;
                if(layer.Chunks.ContainsKey(cell))continue;
                MapPoint centre=VisibleGround.Centre(cell,layer.Width);
                layer.Chunks.Add(cell,new PlantChunk{Seen=now,Loading=Task.Run(()=>PlantCards(layer,centre))});
                working++;
            }
        }

        static List<Card> PlantCards(PlantLayer layer,MapPoint centre){
            bool ground=layer.Stride==0;
            double step=layer.Metres*Unit,half=layer.Width*.5;
            int firstX=(int)Math.Ceiling((centre.East-half)/step),lastX=(int)Math.Ceiling((centre.East+half)/step);
            int firstZ=(int)Math.Ceiling((centre.North-half)/step),lastZ=(int)Math.Ceiling((centre.North+half)/step);
            int[] sites=WorldMap.SitesInSquare(centre,half+.54);
            var cards=new List<Card>();
            for(int z=firstZ;z<lastZ;z++)for(int x=firstX;x<lastX;x++){
                bool sparse=x%3==0&&z%3==0;
                if(!ground&&(layer.Stride==3)!=sparse)continue;
                uint variation=PixelWorldPack.Hash(x,z);
                float roll=(variation&255)/255f;
                double east=(x+((variation>>8&15)/15.0-.5)*.8)*step;
                double north=(z+((variation>>12&15)/15.0-.5)*.8)*step;
                double dx=(east-centre.East)/Unit,dz=(north-centre.North)/Unit;
                var point=new MapPoint(east,north);
                if(!WorldMap.Contains(point)||WorldMap.NearestSite(point,ground?.007:.027,sites)>=0||
                    CitadelLandscape.ClearOfPlants(point,sites))continue;
                if(WorldMap.NearCrossing(east,north)){
                    double roadEast=(east-WorldMap.OsgiliathBridge.East)*WorldMap.MetresPerMapUnit;
                    double roadNorth=(north-WorldMap.OsgiliathBridge.North)*WorldMap.MetresPerMapUnit;
                    if(Math.Abs(roadEast)<480&&Math.Abs(roadNorth-WorldMap.CrossingRoadNorth(roadEast))<6)continue;
                }
                Land land=WorldMap.Sample(point);
                if(land.Biome==Biome.Sea||land.Water>.42)continue;
                Art art;
                float tall,wide;
                if(ground){
                    if(roll<.65f||land.Biome==Biome.Snow)continue;
                    art=land.Biome==Biome.Marsh||land.Biome==Biome.River?Art.Reeds:
                        land.Biome==Biome.Mountain||land.Biome==Biome.Ash?Art.Rock:
                        roll>.92f?Art.Flowers:roll>.88f?Art.Stump:Art.Grass;
                    tall=.36f+roll*.37f;
                    wide=tall*1.2f;
                }else if(land.Biome==Biome.Woodland&&roll>.21f||
                         land.Biome==Biome.Plains&&roll>.94f||land.Biome==Biome.Marsh&&roll>.83f){
                    art=land.Biome==Biome.Marsh?Art.Willow:land.Altitude>840?Art.SnowPine:
                        land.Altitude>470||roll>.62f?Art.Pine:roll>.48f?Art.AutumnOak:Art.Oak;
                    tall=4.7f+roll*5.7f;
                    wide=tall*(art==Art.Pine?.62f:.96f);
                }else if((land.Biome==Biome.Hills||land.Biome==Biome.Mountain)&&roll>.76f){
                    art=Art.Rock;
                    tall=1.3f+roll*2.7f;
                    wide=tall*1.3f;
                }else continue;
                cards.Add(new Card((float)dx,(float)dz,wide,tall,art));
            }
            return cards;
        }

        void TownCards(Site site,int index){
            cards.Clear();
            var random=new System.Random(1889+index);
            if(index==WorldMap.Osgiliath){
                double originEast=(774-site.East)*WorldMap.MetresPerMapUnit;
                for(int bank=-1;bank<=1;bank+=2){
                    for(int run=-14;run<=14;run++){
                        float north=run*13.4f+random.Next(-3,4);
                        if(Math.Abs(north)<12)continue;
                        float east=bank*75;
                        double z=WorldMap.OsgiliathBridge.North+north*WorldMap.HeightScale;
                        while(Math.Abs(east)<255&&WorldMap.ChannelBank(774+east*WorldMap.HeightScale,z)<0) east+=bank*2;
                        float quay=(float)originEast+east+bank*(4+random.Next(3));
                        if(Math.Abs(run)<8&&run%3!=0){
                            cards.Add(new Card(quay,north,10,2.25f,Art.Wall,new Vector3(bank*.18f,0,1).normalized));
                            cards.Add(new Card(quay+bank*2,north+3,4,1.3f,Art.Rubble));
                        }else{
                            for(int reed=0;reed<3;reed++)
                                cards.Add(new Card(quay+bank*reed,north+reed*1.6f,1.7f,1.3f+random.Next(4)*.26f,Art.Reeds));
                            if(run%5==1)cards.Add(new Card(quay+bank*6,north-5,8,7.5f,Art.Willow));
                        }
                    }
                    for(int row=-5;row<=5;row++){
                        if(row==0)continue;
                        for(int col=0;col<5;col++){
                            float x=(float)originEast+bank*(187+col*16+random.Next(-5,9));
                            float z=row*22+random.Next(-7,8);
                            bool gate=col==0&&Math.Abs(row)==1;
                            var art=gate?Art.Tower:col==1&&row%3==0?Art.Stone:((row+col+9)%4) switch {
                                0=>Art.Arcade,1=>Art.IvyWall,2=>Art.BrokenTower,_=>Art.Ruin
                            };
                            float frontage=gate?12:art==Art.Arcade?15:5+random.Next(7);
                            float height=gate?15:art==Art.BrokenTower?10+random.Next(4):3.5f+random.Next(8)*.8f;
                            if(Math.Abs(x)<frontage*.5f+6)x=Mathf.Sign(x==0?1:x)*(frontage*.5f+6);
                            cards.Add(new Card(x,z,frontage,height,art));
                            if(!gate&&(row+col)%3==0)
                                cards.Add(new Card(x+bank*5,z-3,4,1.5f,Art.Rubble));
                            if(col==0&&Math.Abs(row)>1)
                                cards.Add(new Card(x-bank*5,z,21,6,Art.Wall,Vector3.forward));
                        }
                    }
                    cards.Add(new Card((float)originEast+bank*203,10,8,7,Art.BlueRoof));
                    cards.Add(new Card((float)originEast+bank*203,-10,8,7,Art.BlueRoof));
                }
                return;
            }

            bool fortress=site.Size==PlaceSize.Fort,city=site.Size==PlaceSize.City;
            bool dark=site.Style==BuildingStyle.Mordor;
            int homes=city?44:fortress?10:site.Size==PlaceSize.Hamlet?4:site.Size==PlaceSize.Village?11:20;
            float radius=city?125:fortress?48:site.Size==PlaceSize.Hamlet?28:60;
            Art house=site.Style switch {
                BuildingStyle.Hobbit=>Art.Burrow,BuildingStyle.Ruin=>Art.Ruin,
                BuildingStyle.Mordor=>Art.DarkStone,BuildingStyle.Elven or BuildingStyle.Harbour=>Art.BlueRoof,
                BuildingStyle.Stone=>Art.Stone,_=>Art.Timber
            };
            for(int i=0;i<homes;i++){
                float angle=i*2.39996f,range=20+radius*Mathf.Sqrt((i+.5f)/homes)*.7f;
                float x=Mathf.Cos(angle)*range,z=Mathf.Sin(angle)*range;
                if(Mathf.Abs(x)<3)x=Mathf.Sign(x)*5;
                if(Mathf.Abs(z)<3)z=Mathf.Sign(z)*5;
                float tall=3.9f+(float)random.NextDouble()*2.2f;
                cards.Add(new Card(x,z,tall*1.25f,tall,house));
            }
            for(int i=0;i<(city?5:3);i++){
                float x=(i/2)*6-10,z=i%2==0?12:-14;
                cards.Add(new Card(x,z,3.8f,3.2f,i%2==0?Art.Stall:Art.RedStall));
            }
            if(city||fortress){
                int walls=city?28:14;
                float ring=city?135:51;
                float half=Mathf.PI/walls;
                float spacing=ring*2*Mathf.Sin(half),centre=ring*Mathf.Cos(half);
                Art tower=dark?Art.DarkTower:Art.Tower;
                for(int i=0;i<walls;i++){
                    float angle=(i*2+1)*half;
                    float x=Mathf.Cos(angle),z=Mathf.Sin(angle);
                    bool gate=i==walls*3/4;
                    Art wall=gate?(dark?Art.DarkGate:Art.Gate):(dark?Art.DarkWall:Art.Wall);
                    cards.Add(new Card(x*centre,z*centre,spacing,gate?11:7,wall,new Vector3(-z,0,x)));
                    cards.Add(new Card(x*centre,z*centre,1.55f,gate?11:7,wall,new Vector3(x,0,z)));
                    if(i%7==0)cards.Add(new Card(Mathf.Cos(angle-half)*ring,Mathf.Sin(angle-half)*ring,14,city?19:12,tower));
                }
                cards.Add(new Card(-8,34,city?16:12,city?26:16,tower));
            }
        }

        public float SettlementDetail(int site)=>towns.TryGetValue(site,out Billboards town)?town.Opacity:0;

        public void Dispose(){
            foreach(Billboards town in towns.Values)town.Dispose();
            foreach(PlantLayer layer in layers)foreach(PlantChunk chunk in layer.Chunks.Values)chunk.Art?.Dispose();
            UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(texture);
        }
    }
}
