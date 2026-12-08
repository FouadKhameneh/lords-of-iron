using System;
using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    sealed class FieldArmies : IDisposable {
        const float Unit=(float)WorldMap.HeightScale;
        const float FullDetail=.023f,FarDetail=.105f,Preload=.32f,Unload=.43f;
        const float FullDistant=24,FarDistant=46;
        const float FadeRate=3.7f;
        const int MaximumFigures=72,BuildPerFrame=16;

        public readonly struct Footprint {
            public readonly MapPoint Centre;
            public readonly Vector2 Half;
            public readonly Quaternion Facing;
            public readonly float Height;
            public Footprint(MapPoint centre,Vector2 half,Quaternion facing,float height){
                Centre=centre;Half=half;Facing=facing;Height=height;
            }
        }

        sealed class Figure {
            public readonly UnitSprite Art;
            public readonly TroopKit Kit;
            public readonly Transform Shadow;
            public readonly MeshRenderer ShadowRenderer;
            public readonly float FadeStart;
            public float Opacity=-1;
            public int AttackBeat,ImpactBeat;
            public float AttackAge=10,ImpactAge=10;
            public Battalion Assigned;
            public Figure(UnitSprite art,MeshRenderer shadow,TroopKit kit,bool fadeIndividually){
                Art=art;Shadow=shadow.transform;ShadowRenderer=shadow;Kit=kit;
                FadeStart=fadeIndividually?Time.unscaledTime:float.NegativeInfinity;
            }

            public void Dispose(){
                Art.Root.gameObject.SetActive(false);
                Shadow.gameObject.SetActive(false);
                Art.Dispose();
                UnityEngine.Object.Destroy(Shadow.gameObject);
            }
        }

        sealed class Formation {
            public Transform Root {get;private set;}
            public readonly List<Figure> Figures=new List<Figure>();
            public readonly UnitSprite[] Representatives=new UnitSprite[3];
            public readonly TroopKit[] RepresentativeKits=new TroopKit[3];
            public readonly Vector3[] Offsets=new Vector3[MaximumFigures];
            public readonly Battalion[] Assignments=new Battalion[MaximumFigures];
            public readonly Dictionary<Battalion,Bounds> Blocks=new Dictionary<Battalion,Bounds>();
            readonly Dictionary<CommandGroup,int> ranks=new Dictionary<CommandGroup,int>();
            int rosterRevision=-1;
            public readonly float Scale;
            readonly InfantryStyle people;
            public float Facing=204,Detail,Walk,Phase;
            public bool FacingLeft;
            public float Representation;
            public float ReadyAge;
            public bool Ready;
            MapPoint lastPosition;
            double lastMetres;
            float targetFacing=204;

            public Formation(Host host){
                lastPosition=host.Position;
                lastMetres=host.MetresMarched;
                people=UnitRoster.People(host.Realm);
                Scale=FormationRanks.Scale(people);
            }

            public void Load(string name,Transform parent){
                Root=new GameObject(name+" formation").transform;
                Root.SetParent(parent,false);
                Root.gameObject.SetActive(false);
            }

            public void TrackMarch(Host host,Vector3 cameraRight,bool paused,float dt,float turn){
                MapPoint start=host.Marching?host.Position:lastPosition;
                MapPoint goal=host.Marching?host.Route[host.Waypoint]:host.Position;
                double east=goal.East-start.East,north=goal.North-start.North;
                if(east*east+north*north>1e-16)targetFacing=(float)Math.Atan2(east,north)*Mathf.Rad2Deg;
                lastPosition=host.Position;
                Facing=Mathf.LerpAngle(Facing,targetFacing,turn);
                float moved=(float)Math.Max(0,host.MetresMarched-lastMetres);
                lastMetres=host.MetresMarched;
                Walk=Mathf.MoveTowards(Walk,!paused&&moved>.0001f?1:0,dt*5);
                Phase=Mathf.Repeat(Phase+Mathf.Min(dt*15,moved*4.25f),2*Mathf.PI);
                Vector3 heading=Quaternion.Euler(0,Facing,0)*Vector3.forward;
                float side=Vector3.Dot(heading,cameraRight);
                if(Mathf.Abs(side)>.13f)FacingLeft=side<0;
            }

            public void Arrange(Host host,int count){
                if(rosterRevision==host.Units.Revision)return;
                rosterRevision=host.Units.Revision;
                ranks.Clear();
                Blocks.Clear();
                int reserves=0,cumulative=0,assigned=0,index=0;
                int listed=host.Units.Battalions.Count;
                bool everyBattalion=count>=listed;
                int pool=everyBattalion?count-listed:count;
                int total=everyBattalion?host.Strength-listed:host.Strength;
                foreach(Battalion battalion in host.Units.Battalions){
                    cumulative+=battalion.Strength-(everyBattalion?1:0);
                    int next=total>0?(cumulative*pool+total/2)/total:0;
                    int figures=next-assigned+(everyBattalion?1:0);
                    assigned=next;
                    if(figures==0)continue;
                    CommandGroup group=battalion.Group;
                    int block;
                    if(group==null)block=reserves++;
                    else{
                        ranks.TryGetValue(group,out block);
                        ranks[group]=block+1;
                    }
                    int wing=group==null?host.Units.Groups.Count:host.Units.Groups.IndexOf(group);
                    int lateral=wing%3==0?0:wing%3==1?1:-1;
                    bool mounted=host.Units.Kits[battalion.Kit].Mount!=MountKind.None;
                    float rankGap=mounted?2.75f:2.1f, fileGap=mounted?2.15f:1.75f;
                    int columns=FormationRanks.Columns(figures,people);
                    var centre=new Vector3(lateral*21+block%2*8.6f,0,-wing/3*35-block/2*11.5f);
                    int rows=(figures+columns-1)/columns;
                    Vector3 size=new Vector3(columns*fileGap, mounted?3.5f:2.1f,rows*rankGap);
                    Blocks.Add(battalion,new Bounds(centre*(Unit*Scale),size*(Unit*Scale)));
                    for(int i=0;i<figures;i++){
                        Assignments[index]=battalion;
                        Offsets[index]=(centre+FormationRanks.Offset(i,figures,columns,mounted))*(Unit*Scale);
                        index++;
                    }
                }
            }

            public void Unload(){
                if(Root==null)return;
                Root.gameObject.SetActive(false);
                foreach(Figure figure in Figures)figure.Dispose();
                UnityEngine.Object.Destroy(Root.gameObject);
                Root=null;
                Figures.Clear();
                Detail=ReadyAge=0;
                Ready=false;
            }

            public void UnloadRepresentatives(){
                for(int i=0;i<Representatives.Length;i++){
                    if(Representatives[i]==null)continue;
                    Representatives[i].Root.gameObject.SetActive(false);
                    Representatives[i].Dispose();
                    Representatives[i]=null;
                }
                Representation=0;
            }
        }

        readonly Transform root;
        readonly Material material,shadow;
        readonly Func<MapPoint,float> height;
        readonly Func<Realm,TroopKit,Uniform> uniform;
        readonly Dictionary<Host,Formation> formations=new Dictionary<Host,Formation>();
        readonly List<Host> release=new List<Host>();
        readonly HashSet<Host> activeArmies=new HashSet<Host>();
        readonly List<(Host host,float distance)> nearby=new List<(Host,float)>();
        readonly MaterialPropertyBlock shadowProperties=new MaterialPropertyBlock();

        public FieldArmies(Transform root,Material material,Material shadow,Func<MapPoint,float> height,Func<Realm,TroopKit,Uniform> uniform){
            this.root=root;this.material=material;this.shadow=shadow;this.height=height;this.uniform=uniform;
        }

        public void Update(IReadOnlyList<Host> hosts,Host selected,MapPoint focus,MapPoint origin,float zoom,
                           Camera camera,bool paused){
            release.Clear();nearby.Clear();activeArmies.Clear();
            float dt=Time.unscaledDeltaTime;
            float turn=1-Mathf.Exp(-dt*8);
            Vector3 cameraRight=camera.transform.right;
            if(hosts!=null){
                foreach(Host host in hosts){
                    if(host.Strength<=0)continue;
                    activeArmies.Add(host);
                    if(!formations.TryGetValue(host,out Formation field)){
                        field=new Formation(host);
                        formations.Add(host,field);
                    }
                    field.TrackMarch(host,cameraRight,paused,dt,turn);
                    if(zoom>=Unload){field.Unload();continue;}
                    Vector3 anchor=CloseWorld.Relative(host.Position,origin,height(host.Position));
                    float nearest=Vector3.Distance(camera.transform.position,anchor);
                    foreach(Battalion battalion in host.Units.Battalions){
                        if(battalion.Order==null)continue;
                        MapPoint at=battalion.Order.Position;
                        nearest=Mathf.Min(nearest,Vector3.Distance(camera.transform.position,
                            CloseWorld.Relative(at,origin,height(at))));
                    }
                    float distance=Mathf.Max(zoom,nearest);
                    if(distance>=Unload){field.Unload();continue;}
                    if(distance<Preload||field.Root!=null)nearby.Add((host,distance));
                }
            }
            foreach(Host host in formations.Keys)if(!activeArmies.Contains(host))release.Add(host);
            foreach(Host host in release)Remove(host);
            nearby.Sort((a,b)=>a.host==b.host?0:a.host==selected?-1:b.host==selected?1:a.distance.CompareTo(b.distance));
            int budget=BuildPerFrame;
            foreach(var item in nearby){
                Formation field=formations[item.host];
                if(field.Root==null){
                    if(budget<=0)continue;
                    field.Load(item.host.Name,root);
                }
                UpdateFormation(item.host,field,item.distance,origin,camera,dt,paused,ref budget);
            }
            if(hosts==null)return;
            foreach(Host host in hosts){
                if(formations.TryGetValue(host,out Formation field))
                    DrawRepresentatives(host,field,origin,camera,zoom,host==selected);
            }
        }

        void DrawRepresentatives(Host host,Formation field,MapPoint origin,Camera camera,float zoom,bool selected){
            int rallied=host.Units.RalliedStrength;
            if(rallied==0){field.UnloadRepresentatives();return;}
            Vector3 foot=CloseWorld.Relative(host.Position,origin,height(host.Position));
            Vector3 viewport=camera.WorldToViewportPoint(foot);
            bool onScreen=viewport.z>0&&viewport.x>-.1f&&viewport.x<1.1f&&viewport.y>-.1f&&viewport.y<1.1f;
            float distance=Mathf.Max(zoom,Vector3.Distance(camera.transform.position,foot));
            if(distance>FarDistant*1.12f||!onScreen){
                field.UnloadRepresentatives();
                return;
            }
            float preferred=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(FullDistant,FarDistant,distance));
            // Keep the distant group until the near formation has finished streaming.
            field.Representation=preferred*(1-field.Detail);
            int count=Mathf.Clamp(rallied,1,field.Representatives.Length);
            float pixels=Mathf.Lerp(9,selected?32:25,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.96f,distance)));
            float span=2*viewport.z*Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad)*pixels/Mathf.Max(1,camera.pixelHeight);
            Vector3 right=camera.transform.right;
            for(int i=0;i<field.Representatives.Length;i++){
                UnitSprite unit=field.Representatives[i];
                if(i>=count||field.Representation<=.001f){
                    if(unit!=null)unit.Root.gameObject.SetActive(false);
                    continue;
                }
                int slot=Mathf.Min(rallied-1,(int)((i+.40f)*rallied/count));
                TroopKit kit=host.Units.Kits[host.Units.FigureBattalion(slot,rallied,true).Kit];
                if(unit==null||field.RepresentativeKits[i]!=kit){
                    if(unit!=null){unit.Root.gameObject.SetActive(false);unit.Dispose();}
                    var appearance=AppearanceFor(host,uniform(host.Realm,kit),kit,slot);
                    unit=new UnitSprite(kit.Name+" campaign figure",root,material,appearance,Unit);
                    field.Representatives[i]=unit;
                    field.RepresentativeKits[i]=kit;
                }
                float across=(i-(count-1)*.5f)*span*.66f;
                unit.Root.localPosition=foot+right*across+Vector3.up*(i==1?span*.15f:0);
                unit.Root.gameObject.SetActive(true);
                unit.SetHeight(Mathf.Max(Unit*.9f,span)*Mathf.Clamp(unit.Height/1.82f,.72f,1.35f));
                unit.Face(field.FacingLeft);
                unit.Pose(camera,field.Phase,field.Walk);
                unit.SetVisibility(field.Representation);
            }
        }

        void UpdateFormation(Host host,Formation field,float distance,MapPoint origin,Camera camera,float dt,bool paused,ref int budget){
            int count=Mathf.Min(MaximumFigures,host.Strength);
            field.Arrange(host,count);
            for(int i=field.Figures.Count-1;i>=count;i--){
                field.Figures[i].Dispose();
                field.Figures.RemoveAt(i);
            }
            if(distance<Preload){
                for(int i=0;i<field.Figures.Count&&budget>0;i++){
                    TroopKit kit=host.Units.Kits[field.Assignments[i].Kit];
                    if(field.Figures[i].Kit==kit)continue;
                    field.Figures[i].Dispose();
                    field.Figures[i]=CreateFigure(host,field,kit,i);
                    budget--;
                }
            }
            while(field.Figures.Count<count&&budget>0&&distance<Preload){
                budget--;
                int slot=field.Figures.Count;
                field.Figures.Add(CreateFigure(host,field,host.Units.Kits[field.Assignments[slot].Kit],slot));
            }
            if(field.Figures.Count==count)field.Ready=true;
            if(field.Ready)field.ReadyAge=Mathf.Min(1,field.ReadyAge+dt*FadeRate);
            float viewDetail=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(FullDetail,FarDetail,distance));
            field.Detail=viewDetail*Mathf.SmoothStep(0,1,field.ReadyAge);
            field.Root.gameObject.SetActive(field.Detail>0);
            if(field.Detail<=0)return;
            Quaternion facing=Quaternion.Euler(0,field.Facing,0);
            for(int i=0;i<field.Figures.Count;i++){
                Figure figure=field.Figures[i];
                Battalion brigade=field.Assignments[i];
                MarchPath independent=brigade.Order;
                Vector3 offset;
                MapPoint anchor;
                bool facesLeft=field.FacingLeft;
                float phase=field.Phase,walk=field.Walk;
                if(independent==null){
                    offset=facing*field.Offsets[i];
                    anchor=host.Position;
                }else{
                    var ownFacing=Quaternion.Euler(0,(float)independent.Heading,0);
                    Vector3 rank=field.Offsets[i]-field.Blocks[brigade].center;
                    if(brigade.Wide){rank.x*=1.53f;rank.z*=.65f;}
                    offset=ownFacing*rank;
                    anchor=independent.Position;
                    facesLeft=Vector3.Dot(ownFacing*Vector3.forward,camera.transform.right)<0;
                    phase=(float)(independent.MetresMarched*4.25%(2*Math.PI));
                    walk=!paused&&independent.Marching?1:0;
                }
                if(figure.Assigned!=brigade){
                    figure.Assigned=brigade;
                    figure.AttackBeat=brigade.AttackBeat;
                    figure.ImpactBeat=brigade.ImpactBeat;
                    figure.AttackAge=figure.ImpactAge=10;
                }
                if(!paused){
                    figure.AttackAge+=dt;
                    figure.ImpactAge+=dt;
                    if(figure.AttackBeat!=brigade.AttackBeat){
                        figure.AttackBeat=brigade.AttackBeat;
                        figure.AttackAge=0;
                    }
                    if(figure.ImpactBeat!=brigade.ImpactBeat){
                        figure.ImpactBeat=brigade.ImpactBeat;
                        figure.ImpactAge=-brigade.ImpactDelay;
                    }
                }
                Weapon weapon=figure.Art.Weapon;
                float release=BattleTiming.Release(weapon),age=figure.AttackAge;
                bool ranged=UnitPixelArt.RangedWeapon(weapon);
                if(!ranged)age-=((i*7)%11)*.010f;
                bool inAction=age>=0&&age<release+BattleTiming.Recovery(weapon);
                float flinch=figure.ImpactAge-(i%3)*.035f;
                bool recoil=flinch>=0&&flinch<.25f&&(i+figure.ImpactBeat)%3!=0;
                UnitPose pose=recoil?UnitPose.Hit:age<0?UnitPose.Ready:age<release?UnitPose.Windup:
                    age<release+.16f?UnitPose.Strike:inAction?UnitPose.Recover:UnitPose.Ready;
                if(inAction||recoil){
                    Vector2 aim=new Vector2((float)(brigade.Aim.East-anchor.East),(float)(brigade.Aim.North-anchor.North)).normalized;
                    if(inAction&&aim!=Vector2.zero){
                        float face=Vector3.Dot(new Vector3(aim.x,0,aim.y),camera.transform.right);
                        if(Mathf.Abs(face)>.12f)facesLeft=face<0;
                    }
                    if(inAction&&!ranged&&!recoil){
                        float thrust=Mathf.Max(0,1-Mathf.Abs(age-release-.08f)/.22f);
                        offset+=new Vector3(aim.x,0,aim.y)*(thrust*Unit*(figure.Kit.Mount==MountKind.None?.63f:1.55f));
                    }
                }
                bool deck=WorldMap.OnBoatBridge(anchor);
                double north=anchor.North+offset.z;
                if(deck)north=Math.Max(181-5.3*Unit,Math.Min(181+5.3*Unit,north));
                var point=new MapPoint(anchor.East+offset.x,north);
                float opacity=field.Detail*Mathf.SmoothStep(0,1,(Time.unscaledTime-figure.FadeStart)*FadeRate);
                float lift=WorldMap.OnBoatBridge(point)?.76f*Unit:0;
                figure.Art.Root.localPosition=CloseWorld.Relative(point,origin,height(point)+lift);
                figure.Art.Face(facesLeft);
                if(recoil||inAction||brigade.Firing&&walk<.1f)figure.Art.BattlePose(camera,pose);
                else figure.Art.Pose(camera,phase,walk);
                var shadeAt=new MapPoint(point.East+.20*Unit,point.North-.14*Unit);
                figure.Shadow.localPosition=CloseWorld.Relative(shadeAt,origin,height(shadeAt)+.039f*Unit);
                if(figure.Opacity==opacity)continue;
                figure.Opacity=opacity;
                figure.Art.SetVisibility(opacity);
                shadowProperties.SetFloat("_Visibility",opacity);
                figure.ShadowRenderer.SetPropertyBlock(shadowProperties);
            }
        }

        Figure CreateFigure(Host host,Formation field,TroopKit kit,int slot){
            SoldierAppearance appearance=AppearanceFor(host,uniform(host.Realm,kit),kit,slot);
            var soldier=new UnitSprite(kit.Name+" "+(slot+1),field.Root,material,appearance,Unit,true);
            GameObject shade=GameObject.CreatePrimitive(PrimitiveType.Quad);
            shade.name="Infantry contact shadow";
            shade.transform.SetParent(field.Root,false);
            shade.transform.localRotation=Quaternion.Euler(90,0,-35);
            shade.transform.localScale=(kit.Mount==MountKind.None?
                new Vector3(1.27f*appearance.Width,1.75f*appearance.Height,1):new Vector3(1.57f,3.10f,1))*Unit;
            Collider collider=shade.GetComponent<Collider>();
            collider.enabled=false;
            UnityEngine.Object.Destroy(collider);
            MeshRenderer renderer=shade.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=shadow;
            return new Figure(soldier,renderer,kit,field.Ready);
        }

        public static SoldierAppearance AppearanceFor(Host host,Uniform uniform,TroopKit kit,int slot){
            InfantryStyle style=UnitRoster.People(host.Realm);
            uint seed=unchecked((uint)host.Realm+2166136261u);
            foreach(char letter in host.Name)seed=unchecked((seed^letter)*16777619u);
            return SoldierAppearance.Create(uniform,CampaignView.FactionTint(host.Realm),style,seed,slot,kit);
        }

        public int VisibleFigures(Host host){
            return host!=null&&formations.TryGetValue(host,out Formation field)&&field.Detail>0?field.Figures.Count:0;
        }

        public float Detail(Host host){
            return formations.TryGetValue(host,out Formation field)?field.Detail:0;
        }

        public float Representation(Host host){
            return formations.TryGetValue(host,out Formation field)?field.Representation:0;
        }

        public bool TryFootprint(Host host,Battalion battalion,out Footprint footprint,bool visibleOnly=true,bool formationOnly=false){
            footprint=default;
            if(!formations.TryGetValue(host,out Formation formation)||visibleOnly&&formation.Detail<.32f)return false;
            if(!visibleOnly)formation.Arrange(host,Mathf.Min(MaximumFigures,host.Strength));
            if(!formation.Blocks.TryGetValue(battalion,out Bounds block))return false;
            MarchPath order=formationOnly?null:battalion.Order;
            if(order!=null){
                float width=battalion.Wide?1.53f:1,depth=battalion.Wide?.65f:1;
                footprint=new Footprint(order.Position,new Vector2(block.extents.x*width,block.extents.z*depth),
                    Quaternion.Euler(0,(float)order.Heading,0),block.size.y);
                return true;
            }
            Quaternion facing=Quaternion.Euler(0,formation.Facing,0);
            Vector3 offset=facing*block.center;
            var position=new MapPoint(host.Position.East+offset.x,host.Position.North+offset.z);
            footprint=new Footprint(position,new Vector2(block.extents.x,block.extents.z),facing,block.size.y);
            return true;
        }

        void Remove(Host host){
            formations[host].Unload();
            formations[host].UnloadRepresentatives();
            formations.Remove(host);
        }

        public void Invalidate(Realm realm){
            foreach(var entry in formations)if(entry.Key.Realm==realm){
                entry.Value.Unload();
                entry.Value.UnloadRepresentatives();
            }
        }

        public void Dispose(){
            foreach(Formation field in formations.Values){field.Unload();field.UnloadRepresentatives();}
            formations.Clear();
        }
    }
}
