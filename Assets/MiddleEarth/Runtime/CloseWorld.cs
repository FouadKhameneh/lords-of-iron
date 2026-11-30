using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using MiddleEarth.Settlements;
using UnityEngine;

namespace MiddleEarth {
    sealed class CloseWorld {
        sealed class Settlement {
            public readonly MeshFilter Architecture;
            public readonly Dictionary<Vector2,float> GroundSamples=new Dictionary<Vector2,float>();
            public List<Transform> Props;
            public Renderer[] Renderers;
            public int GroundRevision=-1;
            public float Detail=-1;
            public Settlement(MeshFilter architecture){Architecture=architecture;}
        }

        readonly Transform root;
        readonly Material scenery,unitMaterial,shadowMaterial;
        readonly DistantSettlements distant;
        readonly MaterialPropertyBlock fade=new MaterialPropertyBlock();
        readonly Dictionary<int,Settlement> settlements=new Dictionary<int,Settlement>();
        readonly List<int> remove=new List<int>();
        readonly List<SoldierRig> soldiers=new List<SoldierRig>();
        readonly List<Transform> shadows=new List<Transform>();
        Host army;
        readonly System.Func<MapPoint,float> height;
        readonly MedievalProps props=new MedievalProps();
        const float Unit=(float)WorldMap.HeightScale;
        const float GroundTolerance=.035f;
        int groundRevision;

        public CloseWorld(Transform parent,Material scenery,Material unitMaterial,Material shadowMaterial,Shader distantShader,
                          System.Func<MapPoint,float> height){
            this.scenery=scenery;this.unitMaterial=unitMaterial;this.shadowMaterial=shadowMaterial;this.height=height;
            root=new GameObject("Settlements and infantry").transform;
            root.SetParent(parent,false);
            distant=new DistantSettlements(root,distantShader,height);
        }

        public void Update(MapPoint focus,MapPoint origin,float zoom,Host selected,MapPoint displayPosition,float stridePhase,
                           Camera camera,bool groundChanged){
            if(groundChanged)groundRevision++;
            distant.Update(camera,origin,zoom);
            UpdateSettlements(origin);
            bool show=zoom<.075f&&selected!=null&&focus.Distance(displayPosition)<.11;
            if(!show){
                foreach(SoldierRig rig in soldiers)rig.Root.gameObject.SetActive(false);
                foreach(Transform shadow in shadows)shadow.gameObject.SetActive(false);
                return;
            }
            if(army!=selected){
                foreach(SoldierRig previous in soldiers)Object.Destroy(previous.Root.gameObject);
                foreach(Transform previous in shadows)Object.Destroy(previous.gameObject);
                soldiers.Clear();
                shadows.Clear();
                army=selected;
                Color color=CampaignView.FactionTint(army.Realm)*.57f;
                color.a=1;
                for(int i=0;i<8;i++){
                    soldiers.Add(new SoldierRig("Infantry "+(i+1),root,unitMaterial,color));
                    GameObject shade=GameObject.CreatePrimitive(PrimitiveType.Quad);
                    shade.name="Infantry contact shadow";
                    shade.transform.SetParent(root,false);
                    shade.transform.localRotation=Quaternion.Euler(90,0,-35);
                    shade.transform.localScale=new Vector3(1.37f,2.00f,1)*Unit;
                    Collider collider=shade.GetComponent<Collider>();
                    collider.enabled=false;
                    Object.Destroy(collider);
                    shade.GetComponent<MeshRenderer>().sharedMaterial=shadowMaterial;
                    shadows.Add(shade.transform);
                }
            }
            MapPoint goal=selected.Destination;
            float angle=goal.Distance(displayPosition)>.001?(float)System.Math.Atan2(goal.East-displayPosition.East,
                goal.North-displayPosition.North)*Mathf.Rad2Deg:204;
            Quaternion facing=Quaternion.Euler(0,angle,0);
            FactionGroup people=Factions.Get(army.Realm).Group;
            float figureScale=people==FactionGroup.Hobbits?.62f:people==FactionGroup.Dwarves?.82f:1;
            for(int i=0;i<soldiers.Count;i++){
                SoldierRig rig=soldiers[i];
                Vector3 spread=i==0?Vector3.zero:facing*new Vector3(((i-1)%3-1)*2.2f,0,-2.3f-(i-1)/3*2.3f);
                var p=new MapPoint(displayPosition.East+spread.x*Unit,displayPosition.North+spread.z*Unit);
                rig.Root.gameObject.SetActive(true);
                rig.Root.localPosition=Relative(p,origin,height(p));
                rig.Root.localScale=Vector3.one*(Unit*figureScale);
                rig.Root.localRotation=facing;
                rig.Pose(stridePhase+i*.81f,selected.Marching?1:0);
                var shadowAt=new MapPoint(p.East+.21*Unit,p.North-.16*Unit);
                shadows[i].gameObject.SetActive(true);
                shadows[i].localPosition=Relative(shadowAt,origin,height(shadowAt)+.032f*Unit);
            }
        }

        void UpdateSettlements(MapPoint origin){
            remove.Clear();
            foreach(var entry in settlements){
                if(distant.Distance(entry.Key)>DistantSettlements.Unload)remove.Add(entry.Key);
            }
            foreach(int i in remove){
                Object.Destroy(settlements[i].Architecture.sharedMesh);
                Object.Destroy(settlements[i].Architecture.gameObject);
                settlements.Remove(i);
            }
            for(int i=0;i<WorldMap.Sites.Length;i++){
                float detail=distant.Detail(i);
                MapPoint point=WorldMap.Position(i);
                if(!settlements.TryGetValue(i,out Settlement model)){
                    if(distant.Distance(i)>DistantSettlements.Preload)continue;
                    Site data=WorldMap.Sites[i];
                    var container=new GameObject(data.Name+" architecture",typeof(MeshFilter),typeof(MeshRenderer));
                    container.transform.SetParent(root,false);
                    container.transform.localScale=Vector3.one*Unit;
                    container.GetComponent<MeshRenderer>().sharedMaterial=scenery;
                    model=new Settlement(container.GetComponent<MeshFilter>());
                    settlements.Add(i,model);
                }
                GameObject place=model.Architecture.gameObject;
                place.transform.localPosition=Relative(point,origin,0);
                if(detail>0||model.Architecture.sharedMesh==null)GroundSettlement(i,point,model);
                if(detail>0&&detail!=model.Detail){
                    fade.SetFloat("_SettlementDetail",detail);
                    foreach(Renderer renderer in model.Renderers)renderer.SetPropertyBlock(fade);
                    model.Detail=detail;
                }
                place.SetActive(detail>0);
            }
        }

        float GroundMetres(MapPoint point,float x,float z){
            return height(new MapPoint(point.East+x*Unit,point.North+z*Unit))/Unit;
        }

        void GroundSettlement(int site,MapPoint point,Settlement model){
            if(model.GroundRevision==groundRevision)return;
            model.GroundRevision=groundRevision;
            Mesh oldMesh=model.Architecture.sharedMesh;
            if(oldMesh!=null&&GroundError(point,model)<=GroundTolerance)return;
            model.GroundSamples.Clear();
            float Ground(float x,float z){
                var offset=new Vector2(x,z);
                if(!model.GroundSamples.TryGetValue(offset,out float y)){
                    y=GroundMetres(point,x,z);
                    model.GroundSamples.Add(offset,y);
                }
                return y;
            }
            Site data=WorldMap.Sites[site];
            model.Architecture.sharedMesh=SettlementKit.Build(data.Name,data.Style,data.Size,713+site,Ground);
            if(oldMesh!=null)Object.Destroy(oldMesh);
            if(model.Props==null){
                model.Props=props.Dress(data,model.Architecture.transform,Ground);
                model.Renderers=model.Architecture.GetComponentsInChildren<Renderer>(true);
            }
            else {
                foreach(Transform prop in model.Props){
                    Vector3 at=prop.localPosition;
                    prop.localPosition=new Vector3(at.x,Ground(at.x,at.z),at.z);
                }
            }
        }

        float GroundError(MapPoint point,Settlement model){
            float error=0;
            foreach(var sample in model.GroundSamples)
                error=Mathf.Max(error,Mathf.Abs(sample.Value-GroundMetres(point,sample.Key.x,sample.Key.y)));
            return error;
        }

        public bool CheckGrounding(int site,out float error){
            error=float.PositiveInfinity;
            if(!settlements.TryGetValue(site,out Settlement model)||!model.Architecture.gameObject.activeSelf||
                model.GroundSamples.Count==0)return false;
            MapPoint point=WorldMap.Position(site);
            error=GroundError(point,model);
            foreach(Transform prop in model.Props){
                Vector3 at=prop.localPosition;
                error=Mathf.Max(error,Mathf.Abs(at.y-GroundMetres(point,at.x,at.z)));
            }
            return error<=GroundTolerance;
        }

        public bool HasSoldier { get { return soldiers.Count>0&&soldiers[0].Root.gameObject.activeSelf; } }
        public int VisibleSettlements { get { return settlements.Count; } }
        public int DistantSiteCount { get { return distant.SiteCount; } }
        public int DistantBatchCount { get { return distant.BatchCount; } }
        public bool CheckSettlementLod(int site,out float detail){
            detail=distant.Detail(site);
            bool visible=settlements.TryGetValue(site,out Settlement model)&&model.Architecture.gameObject.activeSelf;
            return detail>0?visible&&model.Detail==detail:!visible;
        }
        public int LoadedMedievalModels { get { return props.Count; } }
        public int PlacedMedievalModels {
            get {
                int count=0;
                foreach(Settlement model in settlements.Values)count+=model.Props.Count;
                return count;
            }
        }
        public static Vector3 Relative(MapPoint point,MapPoint origin,float height){
            return new Vector3((float)(point.East-origin.East),height,(float)(point.North-origin.North));
        }

        public void Dispose(){
            foreach(Settlement model in settlements.Values)Object.Destroy(model.Architecture.sharedMesh);
            distant.Dispose();
            props.Dispose();
        }
    }
}
