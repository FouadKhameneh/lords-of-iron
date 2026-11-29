using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using MiddleEarth.Settlements;
using UnityEngine;

namespace MiddleEarth {
    sealed class CloseWorld {
        readonly Transform root;
        readonly Material scenery,unitMaterial,shadowMaterial;
        readonly Dictionary<int,GameObject> settlements=new Dictionary<int,GameObject>();
        readonly Dictionary<int,int> dressed=new Dictionary<int,int>();
        readonly List<int> remove=new List<int>();
        readonly List<SoldierRig> soldiers=new List<SoldierRig>();
        readonly List<Transform> shadows=new List<Transform>();
        Host army;
        readonly System.Func<MapPoint,float> height;
        readonly MedievalProps props=new MedievalProps();
        const float Unit=(float)WorldMap.HeightScale;

        public CloseWorld(Transform parent,Material scenery,Material unitMaterial,Material shadowMaterial,System.Func<MapPoint,float> height){
            this.scenery=scenery;this.unitMaterial=unitMaterial;this.shadowMaterial=shadowMaterial;this.height=height;
            root=new GameObject("Settlements and infantry").transform;
            root.SetParent(parent,false);
        }

        public void Update(MapPoint focus,MapPoint origin,float zoom,Host selected,MapPoint displayPosition,float animating){
            UpdateSettlements(focus,origin,zoom);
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
                Color color=army.Realm==Realm.Rohan?new Color(.30f,.44f,.24f):new Color(.21f,.27f,.42f);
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
            for(int i=0;i<soldiers.Count;i++){
                SoldierRig rig=soldiers[i];
                Vector3 spread=i==0?Vector3.zero:facing*new Vector3(((i-1)%3-1)*2.2f,0,-2.3f-(i-1)/3*2.3f);
                var p=new MapPoint(displayPosition.East+spread.x*Unit,displayPosition.North+spread.z*Unit);
                rig.Root.gameObject.SetActive(true);
                rig.Root.localPosition=Relative(p,origin,height(p));
                rig.Root.localScale=Vector3.one*Unit;
                rig.Root.localRotation=facing;
                rig.Pose(Time.unscaledTime*8+i*.81f,animating);
                var shadowAt=new MapPoint(p.East+.21*Unit,p.North-.16*Unit);
                shadows[i].gameObject.SetActive(true);
                shadows[i].localPosition=Relative(shadowAt,origin,height(shadowAt)+.032f*Unit);
            }
        }

        void UpdateSettlements(MapPoint focus,MapPoint origin,float zoom){
            double range=zoom<1.7f?System.Math.Max(.38,zoom*1.8):0;
            remove.Clear();
            foreach(var entry in settlements){
                if(WorldMap.Position(entry.Key).Distance(focus)>range+.2)remove.Add(entry.Key);
            }
            foreach(int i in remove){
                Object.Destroy(settlements[i].GetComponent<MeshFilter>().sharedMesh);
                Object.Destroy(settlements[i]);
                settlements.Remove(i);
                dressed.Remove(i);
            }
            if(range==0){
                foreach(GameObject place in settlements.Values)place.SetActive(false);
                return;
            }
            for(int i=0;i<WorldMap.Sites.Length;i++){
                MapPoint point=WorldMap.Position(i);
                if(point.Distance(focus)>range)continue;
                if(!settlements.TryGetValue(i,out GameObject place)){
                    Site data=WorldMap.Sites[i];
                    place=new GameObject(data.Name+" architecture",typeof(MeshFilter),typeof(MeshRenderer));
                    place.transform.SetParent(root,false);
                    place.transform.localScale=Vector3.one*Unit;
                    float Ground(float x,float z){return height(new MapPoint(point.East+x*Unit,point.North+z*Unit))/Unit;}
                    place.GetComponent<MeshFilter>().sharedMesh=SettlementKit.Build(data.Name,data.Style,data.Size,713+i,Ground);
                    place.GetComponent<MeshRenderer>().sharedMaterial=scenery;
                    dressed.Add(i,props.Dress(data,place.transform,Ground));
                    settlements.Add(i,place);
                }
            }
            foreach(var entry in settlements){
                MapPoint point=WorldMap.Position(entry.Key);
                entry.Value.SetActive(point.Distance(focus)<=range);
                entry.Value.transform.localPosition=Relative(point,origin,0);
            }
        }

        public bool HasSoldier { get { return soldiers.Count>0&&soldiers[0].Root.gameObject.activeSelf; } }
        public int VisibleSettlements { get { return settlements.Count; } }
        public int LoadedMedievalModels { get { return props.Count; } }
        public int PlacedMedievalModels {
            get {
                int count=0;
                foreach(int value in dressed.Values)count+=value;
                return count;
            }
        }
        public static Vector3 Relative(MapPoint point,MapPoint origin,float height){
            return new Vector3((float)(point.East-origin.East),height,(float)(point.North-origin.North));
        }

        public void Dispose(){
            foreach(GameObject place in settlements.Values)Object.Destroy(place.GetComponent<MeshFilter>().sharedMesh);
            props.Dispose();
        }
    }
}
