using System;
using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    readonly struct FallenTroop {
        public readonly MapPoint Position;
        public readonly Realm Realm;
        public readonly int Kit;
        public readonly float Heading,ImpactDelay;

        public FallenTroop(MapPoint position,Realm realm,int kit,float heading,float impactDelay=0){
            Position=position;Realm=realm;Kit=kit;Heading=heading;ImpactDelay=impactDelay;
        }
    }

    public sealed partial class Campaign {
        const double FallenCell=.08;
        readonly List<FallenTroop> fallen=new List<FallenTroop>();
        readonly Dictionary<(int x,int z),List<int>> fallenCells=new Dictionary<(int,int),List<int>>();
        internal IReadOnlyList<FallenTroop> Fallen=>fallen;
        static int FallenIndex(double axis)=>(int)Math.Floor(axis/FallenCell);

        void AddFallen(FallenTroop troop){
            var key=(FallenIndex(troop.Position.East),FallenIndex(troop.Position.North));
            if(!fallenCells.TryGetValue(key,out var indices))fallenCells[key]=indices=new List<int>();
            indices.Add(fallen.Count);
            fallen.Add(troop);
        }

        internal void FallenNear(MapPoint centre,double range,List<int> indices){
            indices.Clear();
            for(int z=FallenIndex(centre.North-range);z<=FallenIndex(centre.North+range);z++)
                for(int x=FallenIndex(centre.East-range);x<=FallenIndex(centre.East+range);x++)
                    if(fallenCells.TryGetValue((x,z),out var cell))indices.AddRange(cell);
        }

        void RecordFallen(Host host,Battalion brigade,int losses,MapPoint anchor,float impactDelay){
            for(int i=0;i<losses;i++){
                // Geography stays independent of visibility, frame timing, and the renderer's figure budget.
                uint serial=unchecked((uint)fallen.Count+1);
                uint hash=unchecked(serial*2654435761u);
                double angle=(hash&65535)*(Math.PI*2/65536);
                MapPoint point;
                if(brigade.Order!=null){
                    InfantryStyle people=UnitRoster.People(host.Realm);
                    bool mounted=host.Units.Kits[brigade.Kit].Mount!=MountKind.None;
                    int columns=FormationRanks.Columns(brigade.Strength,people);
                    Vector3 rank=FormationRanks.Offset(brigade.Strength-1-i,brigade.Strength,columns,mounted);
                    if(brigade.Wide){rank.x*=1.53f;rank.z*=.65f;}
                    rank.x+=(float)Math.Sin(angle)*.34f;
                    rank.z+=(float)Math.Cos(angle)*.34f;
                    Vector3 at=Quaternion.Euler(0,(float)brigade.Order.Heading,0)*rank*FormationRanks.Scale(people);
                    point=new MapPoint(anchor.East+at.x*WorldMap.HeightScale,anchor.North+at.z*WorldMap.HeightScale);
                }else{
                    double metres=1.2+Math.Sqrt((hash>>16)/65535.0)*32;
                    point=new MapPoint(anchor.East+Math.Sin(angle)*metres*WorldMap.HeightScale,
                        anchor.North+Math.Cos(angle)*metres*WorldMap.HeightScale);
                }
                if(!WorldMap.Contains(point)||!WorldMap.Passable(point,WorldMap.Sample(point)))point=anchor;
                if(WorldMap.OnBoatBridge(anchor)){
                    double north=181+Math.Max(-5.3,Math.Min(5.3,(point.North-181)*WorldMap.MetresPerMapUnit))*WorldMap.HeightScale;
                    point=new MapPoint(point.East,north);
                }
                AddFallen(new FallenTroop(point,host.Realm,brigade.Kit,(hash%360)+(float)(brigade.Order?.Heading??0),impactDelay));
            }
        }

        void TakeCasualties(Force force,int casualties,float impactDelay){
            if(force.Brigade!=null){
                RecordFallen(force.Army,force.Brigade,Math.Min(force.Strength,casualties),force.Position,impactDelay);
                force.Army.Units.LoseBrigade(force.Brigade,casualties);
                return;
            }
            force.Army.Units.Lose(casualties,true,(unit,lost)=>RecordFallen(force.Army,unit,lost,force.Position,impactDelay));
        }
    }

    public sealed partial class CampaignView {
        readonly Dictionary<(Realm realm,int kit,int pose),(Sprite sprite,float height)> fallenArt=
            new Dictionary<(Realm,int,int),(Sprite,float)>();
        readonly List<SpriteRenderer> fallenPool=new List<SpriteRenderer>();
        readonly List<int> nearbyFallen=new List<int>();
        readonly Dictionary<int,float> liveFalls=new Dictionary<int,float>();
        readonly List<int> expiredFalls=new List<int>();
        readonly List<(int body,int slot,Vector3 feet,Quaternion landing,Sprite prone)> visibleFalls=
            new List<(int,int,Vector3,Quaternion,Sprite)>();
        readonly Dictionary<(Realm realm,int kit,int pose),(Sprite[] sprites,float height)> collapseArt=
            new Dictionary<(Realm,int,int),(Sprite[],float)>();
        float fallClock;
        readonly MaterialPropertyBlock fallenProperties=new MaterialPropertyBlock();
        Material fallenMaterial;
        Campaign fallenCampaign;
        MapPoint fallenFocus;
        int fallenCount=-1,lastFallenDrawn;
        bool fallenVisible;
        MapPoint fallenOrigin;

        void UpdateFallenTroops(){
            bool same=fallenCampaign==campaign;
            int previous=same?Math.Max(0,fallenCount):int.MaxValue;
            int count=campaign?.Fallen.Count??0;
            bool rebuild=!fallenVisible||!same||count!=fallenCount||
                fallenFocus.Distance(focus)>=.025||fallenOrigin.Distance(origin)>=1e-8;
            fallenCampaign=campaign;fallenCount=count;
            if(!clockPaused)fallClock+=Time.unscaledDeltaTime;
            if(!same){liveFalls.Clear();fallClock=0;}
            bool visible=count>0&&zoom<.32f;
            if(!visible){
                if(fallenVisible)for(int i=0;i<lastFallenDrawn;i++)fallenPool[i].gameObject.SetActive(false);
                fallenVisible=false;
                liveFalls.Clear();
                return;
            }
            fallenMaterial??=new Material(unitMaterial);
            fallenMaterial.SetFloat("_Visibility",1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.32f,zoom)));
            if(!rebuild){AnimateFallen();return;}
            if(same&&zoom<.10f&&previous<count)
                for(int index=previous;index<count;index++){
                    FallenTroop troop=campaign.Fallen[index];
                    if(troop.Position.Distance(focus)<.21)liveFalls[index]=fallClock+troop.ImpactDelay;
                }
            fallenVisible=true;
            fallenFocus=focus;fallenOrigin=origin;
            visibleFalls.Clear();
            campaign.FallenNear(focus,.66,nearbyFallen);

            int drawn=0;
            foreach(int index in nearbyFallen){
                FallenTroop troop=campaign.Fallen[index];
                if(troop.Position.Distance(focus)>.68)continue;
                int variation=FallenVariation(index);
                var key=(troop.Realm,troop.Kit,variation);
                if(!fallenArt.TryGetValue(key,out var art)){
                    var kit=UnitRoster.For(troop.Realm)[troop.Kit];
                    Uniform uniform=LoadUniform(troop.Realm,kit);
                    var look=SoldierAppearance.Create(uniform,FactionTint(troop.Realm),UnitRoster.People(troop.Realm),193,variation,kit);
                    Sprite body=UnitPixelArt.CreateFallen(look,variation,out _);
                    float height=kit.Mount==MountKind.None?look.PreviewHeight:1.75f;
                    art=(body,height);
                    fallenArt.Add(key,art);
                }
                if(drawn==fallenPool.Count){
                    var obj=new GameObject("Fallen soldier",typeof(SpriteRenderer));
                    obj.transform.SetParent(transform,false);
                    var sprite=obj.GetComponent<SpriteRenderer>();
                    sprite.sharedMaterial=fallenMaterial;
                    sprite.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    fallenPool.Add(sprite);
                }
                SpriteRenderer marker=fallenPool[drawn++];
                marker.gameObject.SetActive(true);
                marker.flipX=false;
                SetFallenSprite(marker,art.sprite);
                float lift=(WorldMap.OnBoatBridge(troop.Position)?.80f:.11f)+(index%19)*.003f;
                Vector3 point=Relative(troop.Position);
                var east=new MapPoint(troop.Position.East+Metre,troop.Position.North);
                var north=new MapPoint(troop.Position.East,troop.Position.North+Metre);
                Vector3 normal=Vector3.Cross(Relative(north)-point,Relative(east)-point).normalized;
                Quaternion slope=Quaternion.FromToRotation(Vector3.up,normal);
                Vector3 feet=point+Vector3.up*(lift*Metre);
                Quaternion landing=slope*Quaternion.Euler(0,troop.Heading,0)*Quaternion.Euler(90,0,0);
                marker.transform.SetPositionAndRotation(feet,landing);
                marker.transform.localScale=Vector3.one*art.height*Metre;
                if(liveFalls.ContainsKey(index))visibleFalls.Add((index,drawn-1,feet,landing,art.sprite));
            }
            for(int i=drawn;i<lastFallenDrawn;i++)fallenPool[i].gameObject.SetActive(false);
            lastFallenDrawn=drawn;
            AnimateFallen();
        }

        static int FallenVariation(int index)=>(int)(unchecked((uint)index*2654435761u)%3);

        void SetFallenSprite(SpriteRenderer marker,Sprite sprite){
            if(marker.sprite==sprite)return;
            marker.sprite=sprite;
            fallenProperties.SetTexture("_MainTex",sprite.texture);
            marker.SetPropertyBlock(fallenProperties);
        }

        void AnimateFallen(){
            for(int i=visibleFalls.Count-1;i>=0;i--){
                var state=visibleFalls[i];
                float age=fallClock-liveFalls[state.body];
                FallenTroop troop=campaign.Fallen[state.body];
                SpriteRenderer actor=fallenPool[state.slot];
                var key=(troop.Realm,troop.Kit,FallenVariation(state.body));
                float height=fallenArt[key].height;
                if(age>=.48f){
                    actor.flipX=false;
                    SetFallenSprite(actor,state.prone);
                    actor.transform.SetPositionAndRotation(state.feet,state.landing);
                    actor.transform.localScale=Vector3.one*height*Metre;
                    liveFalls.Remove(state.body);
                    visibleFalls.RemoveAt(i);
                    continue;
                }
                if(age<.29f){
                    if(!collapseArt.TryGetValue(key,out var pose)){
                        TroopKit kit=UnitRoster.For(troop.Realm)[troop.Kit];
                        var look=SoldierAppearance.Create(LoadUniform(troop.Realm,kit),FactionTint(troop.Realm),
                            UnitRoster.People(troop.Realm),193,key.Item3,kit);
                        pose=(UnitPixelArt.CreateCollapse(look,out _),look.PreviewHeight);
                        collapseArt.Add(key,pose);
                    }
                    int frame=age<0?0:age<.13f?1:2;
                    SetFallenSprite(actor,pose.sprites[frame]);
                    float bank=frame==0?0:frame==1?10:17;
                    Vector3 direction=Quaternion.Euler(0,troop.Heading,0)*Vector3.forward;
                    bool flip=Vector3.Dot(direction,view.transform.right)<0;
                    actor.flipX=flip;
                    actor.transform.SetPositionAndRotation(state.feet,view.transform.rotation*Quaternion.Euler(0,0,flip?bank:-bank));
                    actor.transform.localScale=Vector3.one*(frame==2?height:pose.height)*Metre;
                }else{
                    actor.flipX=false;
                    SetFallenSprite(actor,state.prone);
                    float down=Mathf.SmoothStep(0,1,(age-.29f)/.19f);
                    actor.transform.SetPositionAndRotation(state.feet+Vector3.up*(.23f*(1-down)*Metre),
                        state.landing*Quaternion.Euler(0,(1-down)*47,0));
                    actor.transform.localScale=Vector3.one*height*Metre;
                }
            }
            expiredFalls.Clear();
            foreach(var pair in liveFalls)
                if(fallClock-pair.Value>=.48f)expiredFalls.Add(pair.Key);
            foreach(int index in expiredFalls)liveFalls.Remove(index);
        }

        void DisposeFallenTroops(){
            foreach(var art in fallenArt.Values){Destroy(art.sprite.texture);Destroy(art.sprite);}
            fallenArt.Clear();
            foreach(var art in collapseArt.Values){
                Destroy(art.sprites[0].texture);
                foreach(var sprite in art.sprites)Destroy(sprite);
            }
            collapseArt.Clear();
            foreach(SpriteRenderer marker in fallenPool)Destroy(marker.gameObject);
            fallenPool.Clear();
            Destroy(fallenMaterial);
        }
    }
}