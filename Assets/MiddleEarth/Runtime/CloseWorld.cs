using System;
using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    sealed class CloseWorld : IDisposable {
        readonly Transform root;
        readonly PixelScenery scenery;
        readonly Citadels citadels;
        public int Interior {get=>citadels.Interior;set=>citadels.Interior=value;}
        readonly FieldArmies armies;
        Host selected;

        public CloseWorld(Transform parent,Material unit,Material shadow,GroundRelief relief,Func<Realm,TroopKit,Uniform> uniform){
            root=new GameObject("Pixel scenery and armies").transform;
            root.SetParent(parent,false);
            scenery=new PixelScenery(root,unit.shader,shadow,relief);
            citadels=new Citadels(root,unit.shader,relief);
            armies=new FieldArmies(root,unit,shadow,relief.Height,uniform);
        }

        public void Update(VisibleGround view,MapPoint focus,MapPoint origin,float zoom,IReadOnlyList<Host> hosts,Host selected,
                           bool paused,Camera camera){
            scenery.Update(view,camera);
            citadels.Update(view);
            this.selected=selected;
            armies.Update(hosts,selected,focus,origin,zoom,camera,paused);
        }

        public float InfantryDetail(Host host)=>armies.Detail(host);
        public float ArmyRepresentation(Host host)=>armies.Representation(host);
        public bool TryFootprint(Host host,Battalion battalion,out FieldArmies.Footprint footprint,bool visibleOnly=true,bool formationOnly=false)
            =>armies.TryFootprint(host,battalion,out footprint,visibleOnly,formationOnly);
        public void RefreshUniform(Realm realm)=>armies.Invalidate(realm);
        public bool HasSoldier=>armies.VisibleFigures(selected)>0;
        public int VisibleSettlements=>scenery.VisibleSettlements+citadels.Count;
        public int VisibleSceneryChunks=>scenery.VisibleChunks;
        public float SettlementDetail(int site)=>CitadelLandscape.IsLandmark(site)?citadels.Detail(site):scenery.SettlementDetail(site);

        public static Vector3 Relative(MapPoint point,MapPoint origin,float height){
            return new Vector3((float)(point.East-origin.East),height,(float)(point.North-origin.North));
        }

        public void Dispose(){
            scenery.Dispose();
            citadels.Dispose();
            armies.Dispose();
            UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
