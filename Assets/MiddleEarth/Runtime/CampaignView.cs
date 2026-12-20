using System;
using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using MiddleEarth.Settlements;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MiddleEarth {
    public sealed partial class CampaignView : MonoBehaviour {
        enum Layer { Terrain, Realms, Weather }
        const int Spacing=2,Columns=WorldMap.Width/Spacing,Rows=WorldMap.Depth/Spacing;
        const float MinZoom=.0012f,MaxZoom=2200,Metre=(float)WorldMap.HeightScale;
        const float MinPitch=-18,MaxPitch=89;
        const double NormalDaySeconds=45,NormalClockRate=Campaign.SecondsPerDay/NormalDaySeconds;
        const int NormalClockIndex=1;
        static readonly double[] ClockRates={NormalClockRate/16,NormalClockRate,NormalClockRate*2,NormalClockRate*4};
        static readonly string[] ClockLabels={"1/16x","1x","2x","4x"};
        static readonly MapPoint FirstView=new MapPoint(690,340);
        static readonly Color Gold=new Color(.91f,.77f,.50f);
        static readonly Color Ivory=new Color(.92f,.90f,.82f);
        static readonly Color Muted=new Color(.70f,.75f,.70f);
        static readonly Color[] WeatherColors={
            new Color(.74f,.66f,.42f),new Color(.56f,.60f,.63f),new Color(.32f,.52f,.78f),
            new Color(.71f,.78f,.71f),new Color(.76f,.87f,.97f),new Color(.65f,.39f,.32f)
        };

        Camera view;
        Material unitMaterial,skyMaterial,routeMaterial,shadowMaterial,precipitationMaterial;
        PixelTerrain terrain;
        readonly VisibleGround groundView=new VisibleGround();
        CloseWorld close;
        FieldWeather air;
        readonly List<Vector3> armyRoute=new List<Vector3>();
        readonly List<List<Vector3>> brigadeRoutes=new List<List<Vector3>>();
        Land[] land;
        int[] nearest;
        Campaign campaign;
        Host selectedHost;
        int selectedSite=WorldMap.MinasTirith;
        MapPoint inspected=WorldMap.Position(WorldMap.MinasTirith),focus=FirstView,focusGoal=FirstView,origin;
        float zoom=615,zoomGoal=615,yaw,nextRouteRefresh;
        int clockRate=NormalClockIndex;
        bool clockPaused;
        float? manualPitch;
        bool flying,followArmy,dragging,dragged,orbitDragging,atlasOpen,labels=true,help,hasProbe;
        Layer layer;
        Vector3 dragStart;
        MapPoint probePoint,orbitAnchor;
        float probeAltitude,probeGrade;
        string status="",search="";
        Vector2 atlasScroll;
        Rect atlasRect,armyRect,toolbarRect,detailRect;
        GUIStyle title,section,body,small,center,flat,active,placeLabel,strategicPlaceLabel;
        Texture2D panel,chip,selected,hover,edge;
        readonly List<Rect> occupied=new List<Rect>();
        readonly List<(int site,Vector2 anchor,Rect box,float opacity)> settlementLabels=new();
        const float StrategicLabelZoom=65;
        static readonly Vector2Int[] LabelDirections={
            new(1,0),new(-1,0),new(0,1),new(0,-1),new(1,1),new(-1,1),new(1,-1),new(-1,-1)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Enter(){
            if(SceneManager.GetActiveScene().name!="MiddleEarth"||FindAnyObjectByType<CampaignView>()!=null)return;
            new GameObject("Lords of Iron campaign").AddComponent<CampaignView>();
        }

        void Start(){
            Application.targetFrameRate=60;
            view=new GameObject("Campaign Camera",typeof(Camera)).GetComponent<Camera>();
            view.transform.SetParent(transform);
            view.fieldOfView=49;
            view.clearFlags=CameraClearFlags.Skybox;
            view.cullingMask&=~(1<<UniformPreviewLayer);
            view.backgroundColor=new Color(.39f,.49f,.56f);
            unitMaterial=Make("UnitSprite");
            skyMaterial=Make("WorldSky");
            routeMaterial=Make("MarchLine");
            shadowMaterial=Make("ContactShadow");
            precipitationMaterial=Make("FieldPrecipitation");
            view.gameObject.AddComponent<Skybox>().material=skyMaterial;
            terrain=new PixelTerrain(transform,view,unitMaterial.shader,Columns,Rows);
            BuildOverview();
            close=new CloseWorld(transform,unitMaterial,shadowMaterial,terrain.Relief,LoadUniform);
            air=new FieldWeather(transform,precipitationMaterial);
            RefreshWorld();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--middle-earth-smoke")>=0){
                BeginCampaign(Realm.Gondor);
                clockPaused=true;
                focus=focusGoal=FirstView;
                zoom=zoomGoal=615;
                RefreshWorld();
                StartCoroutine(Smoke());
            }else ImportLegacyUniforms();
        }

        static Material Make(string name){
            Shader shader=Resources.Load<Shader>(name);
            if(shader==null)throw new InvalidOperationException("Missing shader: "+name);
            return new Material(shader);
        }

        void BuildOverview(){
            land=new Land[Columns*Rows];
            nearest=new int[land.Length];
            Array.Fill(nearest,-1);
            for(int z=0;z<Rows;z++)for(int x=0;x<Columns;x++){
                land[z*Columns+x]=WorldMap.Sample(OverviewPoint(x,z));
            }
            Paint();
        }

        static MapPoint OverviewPoint(int x,int z)=>new MapPoint((x+.5)*Spacing,(z+.5)*Spacing);

        void Paint(){
            var colors=new Color32[land.Length*4];
            Sky[,] weather=null;
            if(layer==Layer.Weather){
                weather=new Sky[31,21];
                for(int x=0;x<31;x++)for(int z=0;z<21;z++)weather[x,z]=WorldMap.Weather(x*40,z*40,campaign.Day).Sky;
            }
            for(int z=0;z<Rows;z++)for(int x=0;x<Columns;x++){
                int i=z*Columns+x;
                Color pigment=terrain.MapColor(land[i]);
                if(land[i].Biome!=Biome.Sea){
                    if(layer==Layer.Realms){
                        if(nearest[i]<0)nearest[i]=WorldMap.NearestSite(OverviewPoint(x,z),double.PositiveInfinity);
                        pigment=Color.Lerp(pigment,FactionTint(campaign.Owner(nearest[i])),.64f);
                    }else if(weather!=null){
                        float u=(x+.5f)*Spacing/40f,v=(z+.5f)*Spacing/40f;
                        int a=Mathf.Min(29,(int)u),b=Mathf.Min(19,(int)v);
                        Color low=Color.Lerp(WeatherColors[(int)weather[a,b]],WeatherColors[(int)weather[a+1,b]],u-a);
                        Color high=Color.Lerp(WeatherColors[(int)weather[a,b+1]],WeatherColors[(int)weather[a+1,b+1]],u-a);
                        pigment=Color.Lerp(pigment,Color.Lerp(low,high,v-b),.70f);
                    }
                }
                Land west=land[Math.Max(0,i-(x>0?1:0))],east=land[i+(x<Columns-1?1:0)];
                Land south=land[i-(z>0?Columns:0)],north=land[i+(z<Rows-1?Columns:0)];
                for(int ty=0;ty<2;ty++)for(int tx=0;tx<2;tx++){
                    int px=x*2+tx,pz=z*2+ty;
                    colors[pz*Columns*2+px]=terrain.MapInk(pigment,land[i],west,east,south,north,px,pz,layer!=Layer.Terrain);
                }
            }
            terrain.Paint(colors);
        }

        void SetLayer(Layer next){if(next!=layer){layer=next;Paint();}}

        void Update(){
            if(view==null||choosingFaction)return;
            if(Input.GetKeyDown(KeyCode.F5)){SaveCampaign();return;}
            if(Input.GetKeyDown(KeyCode.F9)){LoadCampaign();return;}
            if(EditingUniform){
                if(Input.GetKeyDown(KeyCode.Escape))CloseUniformEditor(false);
                else UpdateUniformPreview();
                return;
            }
            if(logisticsOpen&&Input.GetKeyDown(KeyCode.Escape)){ToggleLogistics();return;}
            if(Input.GetKeyDown(KeyCode.L)&&!(showCompanies&&sheet==ArmySheet.Raise&&namingArmy))ToggleLogistics();
            if(diplomacyOpen&&Input.GetKeyDown(KeyCode.Escape)){diplomacyOpen=false;return;}
            if(Input.GetKeyDown(KeyCode.P)&&!(showCompanies&&sheet==ArmySheet.Raise&&namingArmy)){
                if(diplomacyOpen)diplomacyOpen=false;
                else OpenDiplomacy();
            }
            if(showCompanies&&Input.GetKeyDown(KeyCode.Escape)){showCompanies=false;return;}
            if(showCompanies&&sheet==ArmySheet.Raise&&namingArmy){
                if(!clockPaused&&Application.isFocused)TickCampaign();
                RefreshWorld();
                return;
            }
            Vector3 mouse=Input.mousePosition;
            bool overHud=OverHud(new Vector2(mouse.x,Screen.height-mouse.y));
            float wheel=overHud?0:Input.mouseScrollDelta.y;
            float mouseX=Input.GetAxisRaw("Mouse X"),mouseY=Input.GetAxisRaw("Mouse Y");
            if(Input.GetMouseButtonDown(2)&&!overHud){
                orbitDragging=true;
                hasProbe=TryPick(mouse,out probePoint,out probeAltitude,out probeGrade);
                orbitAnchor=hasProbe?probePoint:focus;
                dragging=false;
            }
            if(!Input.GetMouseButton(2))orbitDragging=false;
            if(orbitDragging&&(mouseX!=0||mouseY!=0))OrbitAround(orbitAnchor,mouseX*4,mouseY*2.1f);
            if(wheel!=0){
                if(wheel>0&&!orbitDragging&&!followArmy&&TryPick(mouse,out MapPoint target)){
                    focusGoal=focusGoal.Towards(target,.26);
                    flying=true;
                }
                zoomGoal=Mathf.Clamp(zoomGoal*Mathf.Pow(.72f,wheel),MinZoom,MaxZoom);
            }
            if(Input.GetMouseButtonDown(1)&&!orbitDragging){dragging=!overHud;dragged=false;dragStart=mouse;}
            if(dragging&&Input.GetMouseButton(1))dragged|=(mouse-dragStart).sqrMagnitude>16;
            float lateral=(Key(KeyCode.D,KeyCode.RightArrow)?1:0)-(Key(KeyCode.A,KeyCode.LeftArrow)?1:0);
            float forward=(Key(KeyCode.W,KeyCode.UpArrow)?1:0)-(Key(KeyCode.S,KeyCode.DownArrow)?1:0);
            if(atlasOpen||orbitDragging)lateral=forward=0;
            if(dragging&&dragged){
                if(Key(KeyCode.LeftShift,KeyCode.RightShift)){
                    RotateCamera(mouseX*4,-mouseY*2.1f);
                }else{
                    lateral-=mouseX*.32f;
                    forward-=mouseY*.32f;
                }
            }
            if(lateral!=0||forward!=0){
                followArmy=flying=false;
                Vector3 motion=Quaternion.Euler(0,yaw,0)*new Vector3(lateral,0,forward)*
                    Mathf.Max(zoom,.0017f)*Time.unscaledDeltaTime*.85f;
                focusGoal=focus=ClampMap(new MapPoint(focus.East+motion.x,focus.North+motion.z));
            }
            if(!atlasOpen){
                if(Input.GetKeyDown(KeyCode.Space))clockPaused=!clockPaused;
                if(Input.GetKeyDown(KeyCode.F))FocusSelection();
                if(Input.GetKeyDown(KeyCode.M)&&pickedBattalions.Count>0)placingOrder=!placingOrder;
                if(Input.GetKeyDown(KeyCode.H))HoldSelection();
                if(Input.GetKeyDown(KeyCode.G)){
                    if(Key(KeyCode.LeftControl,KeyCode.RightControl))GroupSelected();
                    else RallySelection();
                }
                if(Input.GetKeyDown(KeyCode.U)){OpenUniformEditor(selectedBattalion?.Kit??0);if(EditingUniform)return;}
                if(Input.GetKeyDown(KeyCode.R))ToggleSheet(ArmySheet.Groups);
                if(Input.GetKeyDown(KeyCode.L))labels=!labels;
                if(Input.GetKeyDown(KeyCode.Home))SkyView();
                bool mapKeys=selectedHost==null||Key(KeyCode.LeftAlt,KeyCode.RightAlt);
                for(int n=0;n<9;n++){
                    if(!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+n)))continue;
                    if(mapKeys){if(n<3)SetLayer((Layer)n);}
                    else if(n<selectedHost.Units.Groups.Count)PickGroup(selectedHost,selectedHost.Units.Groups[n]);
                }
            }
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(placingOrder||fieldPress)CancelFieldGesture();
                else{atlasOpen=false;help=false;ClearFieldSelection();}
            }
            if(!clockPaused&&Application.isFocused)TickCampaign();
            float ease=1-Mathf.Exp(-Time.unscaledDeltaTime*8);
            if(followArmy&&selectedHost!=null){
                MapPoint target=FollowPoint();
                focus=new MapPoint(focus.East+target.East-focusGoal.East,focus.North+target.North-focusGoal.North);
                focusGoal=target;
            }
            if(flying){
                focus=focus.Towards(focusGoal,1-Mathf.Exp(-Time.unscaledDeltaTime*26));
                if(focus.Distance(focusGoal)<.000004){focus=focusGoal;flying=false;}
            }
            float targetZoom=zoomGoal;
            if(flying&&zoomGoal<zoom)targetZoom=Mathf.Min(zoom,Mathf.Max(zoomGoal,(float)focus.Distance(focusGoal)*.38f));
            zoom=Mathf.Exp(Mathf.Lerp(Mathf.Log(zoom),Mathf.Log(targetZoom),ease));
            RefreshWorld();
            if(selectedHost!=pickedHost)SyncBattalions(selectedHost);
            if((selectedHost!=null||logisticsOpen)&&Time.unscaledTime>=nextRouteRefresh)RefreshRoute();
            if(!orbitDragging)hasProbe=!overHud&&TryPick(mouse,out probePoint,out probeAltitude,out probeGrade);
            if(Input.GetMouseButtonUp(1)&&dragging){
                dragging=false;
                if(!dragged&&!overHud&&!TryAttackAt(new Vector2(mouse.x,Screen.height-mouse.y))&&TryPick(mouse,out MapPoint world)){
                    Inspect(world,WorldMap.NearestSite(world,Math.Max(.00018,zoom*.012)));
                    March();
                }
            }
        }

        void OnApplicationFocus(bool focused){if(!focused){CancelFieldGesture();dragging=orbitDragging=false;}}

        void OrbitAround(MapPoint target,float turn,float tilt){
            if(!followArmy){
                focusGoal=target;
                flying=true;
            }
            RotateCamera(turn,tilt);
        }

        void RotateCamera(float turn,float tilt){
            yaw=Mathf.Repeat(yaw+turn,360);
            manualPitch=Mathf.Clamp(CameraPitch+tilt,MinPitch,MaxPitch);
        }

        float CameraPitch=>manualPitch??Mathf.Lerp(12,49,Mathf.InverseLerp(-2.5f,2.5f,Mathf.Log10(zoom)));

        static bool Key(KeyCode a,KeyCode b){return Input.GetKey(a)||Input.GetKey(b);}
        static MapPoint ClampMap(MapPoint p){
            return new MapPoint(Math.Max(0,Math.Min(WorldMap.Width,p.East)),Math.Max(0,Math.Min(WorldMap.Depth,p.North)));
        }

        void RefreshWorld(){

            if(origin.Distance(focus)>(zoom<2?.19:75)){
                origin=focus;
                RefreshRoute();
            }
            float followLift=followArmy?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.010f,.045f,zoom)):0;
            float groundViewBlend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,1.5f,zoom));
            float eyeLine=followArmy?Metre*FollowerScale()*.95f*followLift:Mathf.Min(1.45f*Metre,zoom*.08f)*groundViewBlend;
            Vector3 center=Relative(focus)+Vector3.up*eyeLine;
            Vector3 at=center-Quaternion.Euler(CameraPitch,yaw,0)*Vector3.forward*zoom;
            float underCamera=terrain.Relief.Height(Geographic(at));
            // Keep the close orbit parallel to the local hillside as the ground rises behind or ahead of the unit.
            at.y+=(underCamera-terrain.Relief.Height(focus))*groundViewBlend;
            at.y=Mathf.Max(at.y,underCamera+.36f*Metre);
            view.nearClipPlane=Mathf.Clamp(zoom*.004f,.085f*Metre,9);
            view.farClipPlane=Mathf.Clamp(zoom*8+2,160,6500);
            view.transform.SetPositionAndRotation(at,Quaternion.LookRotation(center-at));
            groundView.Update(view,origin,terrain.Relief);
            terrain.Update(groundView,focus,focusGoal,zoom,zoomGoal,layer==Layer.Terrain);
            UpdateBoatBridge();
            UpdateConvoyWagons();
            UpdateFallenTroops();
            UpdateBattleProjectiles();
            air.Update(at,WorldMap.Weather(focus.East,focus.North,campaign?.Day??0),zoom);
            close.Update(groundView,focus,origin,zoom,campaign?.Hosts,selectedHost,clockPaused||!Application.isFocused,view);
        }

        MapPoint Geographic(Vector3 local){return new MapPoint(origin.East+local.x,origin.North+local.z);}
        Vector3 Relative(MapPoint point){return CloseWorld.Relative(point,origin,terrain.Relief.Height(point));}

        bool TryPick(Vector3 screen,out MapPoint point){
            return TryGround(view.ScreenPointToRay(screen),view.farClipPlane,out point);
        }

        bool TryPick(Vector3 screen,out MapPoint point,out float altitude,out float grade){
            if(TryGround(view.ScreenPointToRay(screen),view.farClipPlane,out point)){
                altitude=(float)WorldMap.Sample(point).Altitude;
                const double span=20*WorldMap.HeightScale;
                double dx=terrain.Relief.Height(new MapPoint(point.East+span,point.North))-terrain.Relief.Height(new MapPoint(point.East-span,point.North));
                double dz=terrain.Relief.Height(new MapPoint(point.East,point.North+span))-terrain.Relief.Height(new MapPoint(point.East,point.North-span));
                grade=(float)(Math.Sqrt(dx*dx+dz*dz)*100/(2*span));
                return true;
            }
            point=default;
            altitude=0;
            grade=0;
            return false;
        }

        bool TryGround(Ray ray,float range,out MapPoint point)=>terrain.Relief.Raycast(ray,origin,range,out point);

        void Inspect(MapPoint point,int site){
            inspected=point;selectedSite=site;status="";
            if(logisticsOpen&&campaign.SupplyDepot(site))supplyDepot=site;
        }
        void FlyTo(MapPoint point,float distance,bool follow=false){
            close.Interior=-1;
            focusGoal=point;
            zoomGoal=distance;
            flying=true;
            followArmy=follow;
            manualPitch=null;
            orbitDragging=false;
        }
        void FocusSoldier(){
            if(selectedHost==null){status="Select one of your armies.";return;}
            FlyTo(FollowPoint(),MinZoom*1.7f*Mathf.Max(1,FollowerScale()),true);
        }
        MapPoint FollowPoint(){
            return fieldFollow!=null&&close.TryFootprint(selectedHost,fieldFollow,out FieldArmies.Footprint block,false)?
                block.Centre:selectedHost.Position;
        }
        float FollowerScale(){
            if(selectedHost==null)return 1;
            return UnitRoster.People(selectedHost.Realm) switch {
                InfantryStyle.Treefolk=>2.4f,InfantryStyle.Hobbit=>.60f,InfantryStyle.Dwarven=>.80f,
                InfantryStyle.Goblin=>.70f,_=>1
            };
        }
        void SkyView(){FlyTo(new MapPoint(623,397),1270);}
        void SelectArmy(Host army){showCompanies=false;selectedHost=army;SyncBattalions(army);status="";followArmy=false;RefreshRoute();}
        void CycleArmy(int direction){
            Host first=null,last=null,previous=null,next=null;
            bool passed=false;
            foreach(Host army in campaign.Hosts){
                if(!campaign.Controls(army))continue;
                first??=army;
                if(passed&&next==null)next=army;
                if(army==selectedHost){previous=last;passed=true;}
                last=army;
            }
            Host target=direction<0?previous??last:next??first;
            if(target!=null&&target!=selectedHost)SelectArmy(target);
        }
        void March(){
            if(selectedHost==null){status="Select one of your armies.";return;}
            SyncBattalions(selectedHost);
            bool accepted;
            if(pickedBattalions.Count>0){
                accepted=campaign.MarchBrigades(selectedHost,pickedBattalions,inspected,BrigadeSlot);
                status=accepted?campaign.Dispatches[0]:"Choose ground the selected brigades can reach.";
            }else{
                accepted=campaign.March(selectedHost,inspected);
                status=accepted?"Army march ordered.":"Choose reachable ground.";
            }
            if(accepted)placingOrder=false;
            RefreshRoute();
        }

        MapPoint BrigadeSlot(Battalion brigade){
            return close.TryFootprint(selectedHost,brigade,out FieldArmies.Footprint slot,false,true)?
                slot.Centre:selectedHost.Position;
        }

        void HoldSelection(){
            placingOrder=placingFacing=false;
            if(!campaign.Controls(selectedHost))return;
            SyncBattalions(selectedHost);
            if(pickedBattalions.Count>0){
                campaign.HaltBrigades(selectedHost,pickedBattalions,BrigadeSlot);
                status="Selected brigades holding position.";
            }else campaign.Halt(selectedHost);
            RefreshRoute();
        }

        void RallySelection(){
            placingOrder=placingFacing=false;
            if(!campaign.Controls(selectedHost))return;
            SyncBattalions(selectedHost);
            int sent=campaign.RallyBrigades(selectedHost,pickedBattalions,BrigadeSlot);
            status=sent==1?"Brigade ordered back to formation.":sent>1?$"{sent} brigades ordered back to formation.":
                selectedHost.Marching?"Halt the army before rallying brigades.":"Select a deployed brigade to rally.";
            RefreshRoute();
        }

        void TickCampaign(){
            int day=campaign.Day,territory=campaign.TerritoryRevision,dispatch=campaign.DispatchRevision;
            bool wasMarching=selectedHost!=null&&selectedHost.Marching;
            // The clock does not catch up after a suspended window or a lengthy frame.
            double rate=ViewClockRate(zoom,clockRate);
            campaign.ElapseSeconds(Math.Min(Time.unscaledDeltaTime,.25)*rate);
            if(selectedHost!=null&&!campaign.Controls(selectedHost)){
                selectedHost=null;
                followArmy=false;
                foreach(Host host in campaign.Hosts)if(campaign.Controls(host)){selectedHost=host;break;}
            }
            if((layer==Layer.Weather&&campaign.Day!=day)||
                (layer==Layer.Realms&&campaign.TerritoryRevision!=territory))Paint();
            if(campaign.DispatchRevision!=dispatch)status=campaign.Dispatches[0];
            if(wasMarching&&(selectedHost==null||!selectedHost.Marching))RefreshRoute();
        }

        static double ViewClockRate(float distance,int rate){
            float band=Mathf.SmoothStep(0,1,Mathf.InverseLerp(Mathf.Log(.12f),Mathf.Log(4.5f),Mathf.Log(distance)));
            double normal=Math.Exp(Mathf.Lerp(Mathf.Log(3.15f),(float)Math.Log(NormalClockRate),band));
            return normal*ClockRates[rate]/NormalClockRate;
        }

        void RefreshRoute(){
            if(campaign==null)return;
            nextRouteRefresh=Time.unscaledTime+.18f;
            int paths=0;
            bool selected=selectedHost!=null&&pickedHost==selectedHost&&pickedBattalions.Count>0;
            PaintRoute(armyRoute,selected||selectedHost==null?null:selectedHost.Travel);
            PaintRoute(convoyRoute,logisticsOpen&&selectedConvoy?.Active==true?selectedConvoy.Travel:null);
            if(selected)foreach(Battalion brigade in selectedHost.Units.Battalions){
                if(brigade.Order?.Marching!=true||!pickedBattalions.Contains(brigade))continue;
                if(paths==brigadeRoutes.Count)brigadeRoutes.Add(new List<Vector3>());
                PaintRoute(brigadeRoutes[paths++],brigade.Order);
            }
            for(int i=paths;i<brigadeRoutes.Count;i++)brigadeRoutes[i].Clear();
        }

        void PaintRoute(List<Vector3> routePoints,MarchPath order){
            routePoints.Clear();
            if(order?.Marching!=true)return;
            MapPoint point=order.Position;
            float lift=Mathf.Clamp(zoom*.001f,.23f*Metre,.6f);
            routePoints.Add(Relative(point)+Vector3.up*lift);
            for(int i=order.Waypoint;i<order.Route.Length;i++){
                MapPoint target=order.Route[i];
                int count=Mathf.Clamp((int)Math.Ceiling(point.Distance(target)/Mathf.Max(.002f,zoom*.035f)),1,400);
                for(int j=1;j<=count;j++)routePoints.Add(Relative(point.Towards(target,(double)j/count))+Vector3.up*lift);
                point=target;
            }
        }

        void OnRenderObject(){
            if(Camera.current!=view||view==null||choosingFaction||EditingUniform||routeMaterial==null)return;
            if(volleys.Count==0&&armyRoute.Count<2&&convoyRoute.Count<2&&!brigadeRoutes.Exists(path=>path.Count>=2))return;
            if(!routeMaterial.SetPass(0))return;
            // Keep the camera projection (including its depth test) and submit vertices in eye space.
            Matrix4x4 toEye=view.worldToCameraMatrix;
            float halfWidth=2.5f*Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f)/Mathf.Max(1,view.pixelHeight);
            GL.PushMatrix();
            GL.modelview=Matrix4x4.identity;
            GL.Begin(GL.TRIANGLES);
            DrawRouteRibbon(armyRoute,Gold,toEye,halfWidth);
            DrawRouteRibbon(convoyRoute,new Color(.63f,.85f,.60f,.93f),toEye,halfWidth*.8f);
            foreach(var path in brigadeRoutes)DrawRouteRibbon(path,OrderBlue,toEye,halfWidth);
            DrawBattleProjectiles(toEye,halfWidth);
            GL.End();
            GL.PopMatrix();
        }

        void DrawRouteRibbon(List<Vector3> path,Color tint,Matrix4x4 toEye,float halfWidth){
            if(path.Count<2)return;
            float near=-view.nearClipPlane*1.001f;
            Vector3 last=toEye.MultiplyPoint3x4(path[0]);
            GL.Color(tint);
            for(int i=1;i<path.Count;i++){
                Vector3 a=last,b=toEye.MultiplyPoint3x4(path[i]);
                last=b;
                if(a.z>near&&b.z>near)continue;
                if(a.z>near)a=Vector3.Lerp(a,b,(near-a.z)/(b.z-a.z));
                else if(b.z>near)b=Vector3.Lerp(b,a,(near-b.z)/(a.z-b.z));
                Vector2 direction=new Vector2(b.x/-b.z-a.x/-a.z,b.y/-b.z-a.y/-a.z);
                float length=direction.magnitude;
                if(length<.0000001f)continue;
                Vector3 normal=new Vector3(-direction.y,direction.x,0)*(halfWidth/length);
                Vector3 sideA=normal*-a.z,sideB=normal*-b.z;
                GL.Vertex(a-sideA);GL.Vertex(a+sideA);GL.Vertex(b+sideB);
                GL.Vertex(a-sideA);GL.Vertex(b+sideB);GL.Vertex(b-sideB);
            }
        }

        System.Collections.IEnumerator Smoke(){
            yield return null;
            MapPoint home=selectedHost.Position;
            var clearing=new MapPoint(710.35,206.83);
            Vector3 p=Relative(clearing);
            bool good=WorldMap.Sites.Length>=90&&unitMaterial.shader.isSupported&&WorldMap.MetresPerMapUnit==2500&&
                TryGround(new Ray(p+Vector3.up*10,Vector3.down),20,out MapPoint hit)&&hit.Distance(clearing)<.0001;
            good&=CheckGeographicTravel();
            good&=CheckDiplomacyAndCounters();
            focus=focusGoal=home;
            zoom=zoomGoal=MinZoom*1.7f;
            followArmy=true;
            RefreshWorld();
            for(int i=0;i<90&&close.InfantryDetail(selectedHost)<.40f;i++)yield return null;
            Vector3 local=Relative(home);
            float cameraMetres=Vector3.Distance(view.transform.position,local)/Metre;
            good&=close.HasSoldier&&close.VisibleSettlements>=1&&terrain.DetailVisible&&cameraMetres<14&&
                TryGround(new Ray(local+Vector3.up*.05f,Vector3.down),.1f,out MapPoint closeHit)&&
                closeHit.Distance(home)<.00001;
            Debug.Log($"MIDDLE_EARTH_FIELD: {cameraMetres:F2} m perspective camera; elevated terrain; " +
                $"soldier {close.HasSoldier}; sprite settlements {close.VisibleSettlements}; scale checks {good}");
            good&=CheckBattlefieldRoster();
            good&=CheckFieldGestures(home);
            good&=CheckCameraOrbit(home);
            good&=CheckDistantArmy(home);
            good&=CheckSettlementLod(home);
            good&=CheckTerrainRelief(home);
            good&=CheckUniforms();
            good&=CheckUnitRoster();
            good&=CheckRosterCards();
            good&=CheckArmyCommands();
            good&=CheckBrigadeOrders();
            good&=CheckUnitSprites();
            good&=CheckBattleSpriteAnchors();
            good&=CheckUniformPreview();
            var footsteps=new MapPoint(home.East+2.5*WorldMap.HeightScale,home.North+1.0*WorldMap.HeightScale);
            bool march=campaign.March(selectedHost,footsteps);
            campaign.Advance();
            march&=selectedHost.Position.Distance(footsteps)<.1*WorldMap.HeightScale;
            zoom=zoomGoal=1270;
            RefreshWorld();
            bool distant=!close.HasSoldier&&!terrain.DetailVisible;
            bool route=campaign.March(selectedHost,clearing);
            int until=campaign.Day+14;
            while(campaign.Day<until&&selectedHost.Marching&&campaign.Controls(selectedHost))campaign.Advance();
            SetLayer(Layer.Weather);
            bool arrives=selectedHost.Position.Distance(clearing)<.01;
            bool waterRejected=!campaign.March(selectedHost,new MapPoint(50,350));
            Debug.Log($"MIDDLE_EARTH_MARCH_ORDERS: footsteps {march}; wide camera {distant}; ordered {route}; arrived {arrives} on day {campaign.Day}; water rejected {waterRejected}");
            good&=march&&distant&&route&&arrives&&waterRejected;
            good&=CheckVictoryContinuation();
            good&=CheckFactionStarts();
            Debug.Log($"LORDS_OF_IRON_PRODUCT: {Application.productName}");
            good&=CheckCampaignSaveRename();
            good&=CheckCombatSave();
            good&=Campaign.CheckBattleFormations();
            good&=Campaign.CheckCaptainOrders();
            good&=Campaign.CheckSupplyConvoys();
            good&=Campaign.CheckOsgiliathRelief();
            good&=CheckContinuousClock();
            good&=CheckSlowClock();
            good&=CheckFieldPace();
            if(good)Debug.Log("MIDDLE_EARTH_SMOKE_PASS");
            else Debug.LogError("Middle-earth camera, terrain, or campaign smoke check failed.");
            Application.Quit(good?0:1);
        }

        bool CheckTerrainRelief(MapPoint home){
            followArmy=false;
            bool raised=true;
            foreach(float distance in new[]{.009f,.044f,.30f,6f,76f,.009f}){
                zoom=zoomGoal=distance;
                focus=focusGoal=home;
                RefreshWorld();
                var ground=new MapPoint(home.East+.0015,home.North+.0021);
                Vector3 point=Relative(ground);
                Vector3 eye=point+new Vector3(-.014f,.08f,.008f);
                raised&=point.y>0&&!view.orthographic&&
                    TryGround(new Ray(eye,(point-eye).normalized),.18f,out MapPoint hit)&&hit.Distance(ground)<.00001;
            }
            MapPoint ridge=new MapPoint(510,604),valley=new MapPoint(600,604);
            float reference=terrain.Relief.Height(ridge)-terrain.Relief.Height(valley);
            float steepest=0;
            foreach(float distance in new[]{615f,65f,6f,.04f,.002f}){
                zoom=zoomGoal=distance;
                focus=focusGoal=ridge;
                RefreshWorld();
                raised&=Mathf.Abs(Relative(ridge).y-Relative(valley).y-reference)<.0001f;
            }
            for(int i=0;i<32;i++){
                var a=new MapPoint(ridge.East+i*.5,ridge.North);
                var b=new MapPoint(a.East+.5,a.North);
                steepest=Mathf.Max(steepest,Mathf.Abs(terrain.Relief.Height(b)-terrain.Relief.Height(a))*2);
            }
            raised&=reference>4&&steepest>.30f;
            Debug.Log($"MIDDLE_EARTH_MOUNTAIN: fixed crest-valley relief {reference:F2}, steepest sampled grade {steepest:P0}, stable {raised}");
            focus=focusGoal=home;
            followArmy=true;
            zoom=zoomGoal=MinZoom*1.7f;
            RefreshWorld();
            raised&=Relative(new MapPoint(510,604)).y-Relative(new MapPoint(600,604)).y>.15f;
            Debug.Log($"MIDDLE_EARTH_RELIEF: raised ground and perspective picking across zoom bands {raised}");
            return raised;
        }

        static bool CheckBrigadeOrders(){
            var game=new Campaign(Realm.Gondor);
            Host army=game.Hosts[0];
            Battalion first=army.Units.Battalions[0],second=army.Units.Battalions[1],idle=army.Units.Battalions[2];
            var start=army.Position;
            MapPoint Slot(Battalion unit)=>new MapPoint(start.East,start.North+(unit==second?.0008:0));
            var a=new MapPoint(start.East+.007,start.North);
            var b=new MapPoint(start.East-.006,start.North+.0008);
            bool good=game.MarchBrigades(army,new[]{first},a,Slot)&&game.MarchBrigades(army,new[]{second},b,Slot);
            if(!good)return false;
            game.ElapseSeconds(18);
            good&=first.Order.Position.East>start.East&&second.Order.Position.East<start.East&&
                idle.Order==null&&army.Position.Distance(start)==0;
            MapPoint stopped=first.Order.Position;
            game.HaltBrigades(army,new[]{first},Slot);
            game.ElapseSeconds(200);
            good&=first.Order.Position.Distance(stopped)==0&&!first.Order.Marching&&
                second.Order.Position.Distance(b)<.00001&&army.Units.RalliedStrength==army.Strength-first.Strength-second.Strength;
            good&=game.RallyBrigades(army,new[]{first,second},Slot)==2;
            game.ElapseSeconds(220);
            good&=first.Order==null&&second.Order==null&&army.Units.RalliedStrength==army.Strength;
            good&=!game.MarchBrigades(army,new[]{idle},new MapPoint(50,350),Slot)&&idle.Order==null;
            Debug.Log($"MIDDLE_EARTH_BRIGADE_ORDERS: separate routes, hold, rally and water rejection {good}");
            return good;
        }

        bool CheckBattlefieldRoster(){
            Host army=selectedHost;
            bool good=army.Units.Battalions.Count>=4;
            var centres=new HashSet<MapPoint>();
            foreach(Battalion battalion in army.Units.Battalions){
                if(!close.TryFootprint(army,battalion,out FieldArmies.Footprint block)){good=false;continue;}
                good&=centres.Add(block.Centre)&&block.Half.x>0&&block.Half.y>0;
            }
            if(!good)return false;
            var battalions=army.Units.Battalions;
            PickBattalion(army,battalions[0],false,false);
            PickBattalion(army,battalions[1],true,false);
            good&=pickedBattalions.Count==2;
            PickBattalion(army,battalions[3],false,true);
            good&=pickedBattalions.Count==3;
            fieldFollow=battalions[2];
            good&=close.TryFootprint(army,battalions[2],out FieldArmies.Footprint tracked)&&
                FollowPoint().Distance(tracked.Centre)<.000001;
            PickGroup(army,battalions[0].Group);
            foreach(Battalion unit in pickedBattalions)good&=unit.Group==battalions[0].Group;
            fieldFollow=null;
            pickedBattalions.Clear();
            selectedBattalion=null;
            Debug.Log($"MIDDLE_EARTH_BATTLEFIELD_ROSTER: {centres.Count} distinct blocks, batch selection and follow {good}");
            return good;
        }

        bool CheckFieldGestures(MapPoint home){
            // Exercise the same screen projections and mouse handlers used by the field HUD.
            var army=selectedHost;
            float previousZoom=zoom;
            var previousPitch=manualPitch;
            focus=focusGoal=home;
            manualPitch=55;
            zoom=zoomGoal=.055f;
            followArmy=false;
            RefreshWorld();
            LayoutHud();
            var visible=new List<(Battalion unit,Vector2 point)>();
            foreach(var unit in army.Units.Battalions)
                if(close.TryFootprint(army,unit,out var block,false)&&Project(block.Centre,block.Height*.48f,out var point)&&!OverHud(point))
                    visible.Add((unit,point));
            bool good=visible.Count>=2;
            if(good){
                void Box(Vector2 point,bool add){
                    Vector2 half=new Vector2(4,4);
                    var down=new Event{type=EventType.MouseDown,button=0,mousePosition=point-half,shift=add};
                    BeginGroundGesture(down,home);
                    HandleFieldGesture(new Event{type=EventType.MouseDrag,button=0,mousePosition=point+half},EventType.MouseDrag);
                    HandleFieldGesture(new Event{type=EventType.MouseUp,button=0,mousePosition=point+half},EventType.MouseUp);
                }
                var first=visible[0];
                var second=visible.FindLast(entry=>Vector2.Distance(entry.point,first.point)>12);
                good=second.unit!=null;
                if(good){
                    Box(first.point,false);
                    good&=pickedBattalions.Contains(first.unit)&&!pickedBattalions.Contains(second.unit);
                    Box(second.point,true);
                    good&=pickedBattalions.Contains(first.unit)&&pickedBattalions.Contains(second.unit);
                    PickBattalion(army,first.unit,false,false);
                    var slot=BrigadeSlot(first.unit);
                    Vector2 click=default;
                    bool found=false;
                    for(int i=0;i<8&&!found;i++){
                        double angle=i*Math.PI/4;
                        var destination=new MapPoint(slot.East+.006*Math.Cos(angle),slot.North+.006*Math.Sin(angle));
                        found=Project(destination,0,out click)&&!OverHud(click);
                    }
                    good&=found;
                    CommandGroup captain=SelectedCaptain();
                    if(found&&captain!=null){
                        placingFallback=true;
                        var fallbackPress=new Event{type=EventType.MouseDown,button=0,mousePosition=click};
                        HandleFieldGesture(fallbackPress,fallbackPress.rawType);
                        good&=captain.Fallback.HasValue&&!placingFallback&&
                            captain.Fallback.Value.Distance(slot)<.008;
                        campaign.SetFallback(army,captain,null);
                    }else good=false;
                    placingOrder=true;
                    var press=new Event{type=EventType.MouseDown,button=0,mousePosition=click};
                    HandleFieldGesture(press,press.rawType);
                    good&=first.unit.Order?.Marching==true&&second.unit.Order==null&&!placingOrder;
                    HoldSelection();
                    good&=first.unit.Order?.Marching==false;
                    RallySelection();
                    campaign.ElapseSeconds(1);
                    good&=first.unit.Order==null;
                    FocusSelection();
                    good&=fieldFollow==first.unit&&followArmy&&zoomGoal>=.018f;
                }
            }
            ClearFieldSelection();
            zoom=zoomGoal=previousZoom;
            focus=focusGoal=home;
            followArmy=true;
            flying=false;
            manualPitch=previousPitch;
            RefreshWorld();
            Debug.Log($"MIDDLE_EARTH_FIELD_INPUT: {visible.Count} visible formations; box, additive selection, point order, hold, rally and focus {good}");
            return good;
        }

        bool CheckDistantArmy(MapPoint home){
            focus=focusGoal=home;
            zoom=zoomGoal=32;
            RefreshWorld();
            bool distant=close.ArmyRepresentation(selectedHost)>.5f&&!close.HasSoldier;
            zoom=zoomGoal=.28f;
            RefreshWorld();
            distant&=close.ArmyRepresentation(selectedHost)>.95f;
            zoom=zoomGoal=MinZoom*1.7f;
            RefreshWorld();
            Debug.Log($"MIDDLE_EARTH_DISTANT_ARMY: formation visible at 80 km and during close preload {distant}");
            return distant;
        }

        bool CheckUniforms(){
            var variants=new HashSet<(Headwear,Armour,Shield,Weapon)>();
            foreach(TroopKit kit in selectedHost.Units.Kits){
                SoldierAppearance look=FieldArmies.AppearanceFor(selectedHost,default,kit,0);
                variants.Add((look.Head,look.Body,look.Shield,look.Weapon));
            }
            var saved=new Uniform{headwear=4,armour=2,shield=3,weapon=2,livery=3,build=3,cloak=4,emblem=6,hairstyle=4,
                clothHex="#317f79",trimHex="E3AA52",skinHex="B47951",hairHex="392131",metalHex="949DAD"};
            var roundTrip=JsonUtility.FromJson<Uniform>(JsonUtility.ToJson(saved));
            TroopKit line=selectedHost.Units.Kits[0];
            SoldierAppearance forced=FieldArmies.AppearanceFor(selectedHost,roundTrip,line,7);
            SoldierAppearance repeated=FieldArmies.AppearanceFor(selectedHost,roundTrip,line,7);
            TroopKit ranged=selectedHost.Units.Kits[7];
            SoldierAppearance archer=FieldArmies.AppearanceFor(selectedHost,roundTrip,ranged,7);
            bool good=variants.Count>=9&&forced.Head==Headwear.Hood&&forced.Body==Armour.Mail&&
                forced.Shield==Shield.Heater&&forced.Weapon==Weapon.Spear&&forced.Cloth==repeated.Cloth&&
                forced.Width==repeated.Width&&forced.Phase==repeated.Phase&&
                archer.Weapon==Weapon.Bow&&archer.Shield==Shield.Heater&&forced.Cloak==4&&
                forced.Heraldry==6&&forced.Hairstyle==4&&ColorUtility.ToHtmlStringRGB(forced.Cloth)=="317F79"&&
                ColorUtility.ToHtmlStringRGB(forced.Metal)=="949DAD";
            Debug.Log($"MIDDLE_EARTH_UNIFORMS: {variants.Count} equipment combinations; saved preset and stable variation {good}");
            return good;
        }

        bool CheckUnitRoster(){
            var match=new Campaign(Realm.Gondor);
            var kits=new HashSet<TroopKit>();
            var peoples=new HashSet<InfantryStyle>();
            bool good=true;
            foreach(Host host in match.Hosts){
                int count=0;
                for(int i=0;i<host.Units.Kits.Count;i++){
                    kits.Add(host.Units.Kits[i]);
                    count+=host.Units.Count(i);
                }
                peoples.Add(UnitRoster.People(host.Realm));
                good&=host.Strength==count&&host.Units.Figure(0,48)!=null;
            }
            Host selected=match.Hosts[0];
            int mounted=selected.Units.Kits.Count-1,previous=selected.Units.Count(mounted);
            int treasury=match.Treasury,start=selected.Strength;
            good&=match.Recruit(selected,mounted)&&selected.Strength==start+10&&
                selected.Units.Count(mounted)==previous+10&&match.Treasury==treasury-10;
            good&=selected.Units.Power(true,true,0)>selected.Units.Power(true,false,0);
            selected.Units.Lose(26);
            int remaining=0;
            for(int i=0;i<selected.Units.Kits.Count;i++)remaining+=selected.Units.Count(i);
            good&=remaining==start-16&&selected.Strength==remaining&&kits.Count>=60&&peoples.Count==8;
            Debug.Log($"MIDDLE_EARTH_COMPANIES: {kits.Count} types across {peoples.Count} peoples; recruit, losses and troop effects {good}");
            return good;
        }

        bool CheckUnitSprites(){
            var represented=new HashSet<TroopKit>();
            var peoples=new HashSet<InfantryStyle>();
            bool good=true;
            foreach(Host host in campaign.Hosts){
                foreach(TroopKit kit in host.Units.Kits){
                    if(!represented.Add(kit))continue;
                    SoldierAppearance look=FieldArmies.AppearanceFor(host,default,kit,0);
                    Sprite[] frames=UnitPixelArt.Create(look,out Texture2D texture);
                    peoples.Add(look.Culture);
                    good&=frames.Length==3&&texture.filterMode==FilterMode.Point&&texture.width==UnitPixelArt.Cell;
                    foreach(Sprite image in frames){
                        good&=image.pivot.y==0&&image.rect.height>=15;
                        Destroy(image);
                    }
                    Destroy(texture);
                }
            }
            good&=represented.Count==61&&peoples.Count==8;
            Debug.Log($"MIDDLE_EARTH_UNIT_SPRITES: {represented.Count} layered native-pixel kits across {peoples.Count} peoples; {good}");
            return good;
        }

        bool CheckBattleSpriteAnchors(){
            var checkedWeapons=new HashSet<Weapon>();
            bool stable=true;
            foreach(Host army in campaign.Hosts)foreach(TroopKit kit in army.Units.Kits){
                if(!checkedWeapons.Add(kit.Weapon))continue;
                SoldierAppearance look=FieldArmies.AppearanceFor(army,default,kit,0);
                Sprite[] idle=UnitPixelArt.Create(look,out var idleTexture);
                Sprite[] action=UnitPixelArt.Create(look,out var actionTexture,true);
                var fallen=UnitPixelArt.CreateFallen(look,1,out var fallenTexture);
                Sprite[] collapse=UnitPixelArt.CreateCollapse(look,out var collapseTexture);
                stable&=action.Length==(int)UnitPose.Hit+1&&fallen.pivot==new Vector2(32,32)&&
                    actionTexture.filterMode==FilterMode.Point&&fallenTexture.filterMode==FilterMode.Point&&
                    collapse.Length==3&&collapse[0].pixelsPerUnit==idle[0].pixelsPerUnit;
                foreach(Sprite sprite in action){
                    stable&=sprite.pivot==idle[0].pivot&&sprite.pixelsPerUnit==idle[0].pixelsPerUnit;
                    Destroy(sprite);
                }
                foreach(Sprite sprite in idle)Destroy(sprite);
                foreach(Sprite sprite in collapse){stable&=sprite.pivot==idle[0].pivot;Destroy(sprite);}
                Destroy(idleTexture);Destroy(actionTexture);Destroy(fallenTexture);Destroy(fallen);Destroy(collapseTexture);
            }
            Debug.Log($"MIDDLE_EARTH_BATTLE_ART: {checkedWeapons.Count} weapon sets; shared foot anchors and prone sprites {stable}");
            return checkedWeapons.Count>=12&&stable;
        }

        bool CheckSettlementLod(MapPoint home){
            int haysend=Array.FindIndex(WorldMap.Sites,site=>site.Name=="Haysend");
            if(haysend<0)return false;
            focus=focusGoal=WorldMap.Position(haysend);
            followArmy=false;
            bool continuous=true;
            float previous=0;
            foreach(float distance in new[]{40f,4f,3.2f,2.2f,1.35f,.80f,.008f}){
                zoom=zoomGoal=distance;
                RefreshWorld();
                float detail=close.SettlementDetail(haysend);
                continuous&=detail>=previous&&(distance>=3.8f?detail==0:distance<=.95f?detail==1:detail>0&&detail<1);
                previous=detail;
            }
            zoom=zoomGoal=1.35f;
            RefreshWorld();
            float departure=close.SettlementDetail(haysend);
            continuous&=departure>0&&departure<1;
            zoom=zoomGoal=1270;
            RefreshWorld();
            continuous&=close.SettlementDetail(haysend)==0&&close.VisibleSettlements==0;
            focus=focusGoal=home;
            followArmy=true;
            zoom=zoomGoal=MinZoom*1.7f;
            RefreshWorld();
            Debug.Log($"MIDDLE_EARTH_PIXEL_SETTLEMENTS: sprite fade in and out {continuous}");
            return continuous;
        }

        static bool CheckArmyCommands(){
            var game=new Campaign(Realm.Gondor);
            Host source=game.Hosts[0];
            Battalion first=source.Units.Battalions[0],second=source.Units.Battalions[1];
            int total=source.Strength,firstStrength=first.Strength,secondStrength=second.Strength;
            CommandGroup group=game.CreateGroup(source,"River Guard");
            Officer captain=game.Officers.Find(game.Available);
            bool good=group!=null&&game.AssignBattalion(source,first,group)&&game.AssignBattalion(source,second,group)&&
                game.Appoint(source,group,captain)&&!game.Appoint(source,null,captain);
            Officer commander=game.Officers.Find(game.Available);
            Host army=game.FormArmy(source,group,commander,"River Column");
            if(army==null)return false;
            good&=game.Controls(army)&&army.Commander==commander&&source.Commander!=commander&&
                army.Units.Groups[0].Captain==captain&&army.Units.Battalions.Contains(first)&&army.Units.Battalions.Contains(second)&&
                first.Strength==firstStrength&&second.Strength==secondStrength&&source.Strength+army.Strength==total&&
                !source.Units.Battalions.Contains(first)&&!game.Available(captain)&&!game.Available(commander);
            MapPoint depot=source.Position,start=army.Position,goal=new MapPoint(start.East+.005,start.North);
            good&=game.March(army,goal)&&!source.Marching;
            game.ElapseSeconds(12);
            good&=source.Position.Distance(depot)==0&&army.Position.Distance(start)>0;
            int troops=army.Strength;
            army.Units.Lose(1);
            good&=army.Strength==troops-1&&first.Group==group&&second.Group==group;
            Officer reserveOfficer=game.Officers.Find(game.Available);
            int silver=game.Treasury;
            Host reserve=game.Muster(WorldMap.MinasTirith,reserveOfficer);
            if(reserve==null)return false;
            good&=reserve.Commander==reserveOfficer&&reserve.Strength==28&&
                game.Treasury==silver-Campaign.MusterCost&&!game.Available(reserveOfficer);
            var moved=new[]{source.Units.Battalions[0],source.Units.Battalions[1]};
            int before=source.Strength+reserve.Strength;
            CommandGroup targetGroup=reserve.Units.Groups[0];
            good&=game.MoveBattalions(source,reserve,targetGroup,moved)&&source.Strength+reserve.Strength==before;
            foreach(Battalion unit in moved)good&=unit.Group==targetGroup&&reserve.Units.Battalions.Contains(unit)&&
                !source.Units.Battalions.Contains(unit);
            var numbers=new HashSet<int>();
            foreach(Battalion unit in reserve.Units.Battalions)good&=numbers.Add(unit.Number);
            Debug.Log($"MIDDLE_EARTH_COMMAND: independent battalions, captain and commander, split and march {good}");
            return good;
        }

        static bool CheckFieldPace(){
            var game=new Campaign(Realm.Gondor);
            Host army=game.Hosts[0];
            var target=new MapPoint(army.Position.East+.004,army.Position.North);
            double pace=ViewClockRate(.012f,NormalClockIndex);
            bool good=game.March(army,target)&&ViewClockRate(15,NormalClockIndex)>pace*100&&
                Math.Abs(ViewClockRate(.012f,0)*16-pace)<1e-8;
            game.ElapseSeconds(pace);
            good&=army.MetresMarched>.25&&army.MetresMarched<2;
            Debug.Log($"MIDDLE_EARTH_FIELD_PACE: {army.MetresMarched:F2} m per real second at 1x; realistic walk {good}");
            return good;
        }

        static bool CheckGeographicTravel(){
            var crest=new MapPoint(510,604);
            var valley=new MapPoint(600,604);
            var west=new MapPoint(427,604);
            double elevation=WorldMap.Sample(crest).Altitude-WorldMap.Sample(valley).Altitude;
            double uphill=TerrainRoutes.MovementCost(valley,crest),downhill=TerrainRoutes.MovementCost(crest,valley);
            double crossRange=TerrainRoutes.MovementCost(west,valley);
            bool marching=uphill>downhill&&crossRange>west.Distance(valley)*1.10;
            Debug.Log($"MIDDLE_EARTH_GEOGRAPHY: {elevation:F0} m in the map data; slope-aware marching {marching}");
            return elevation>1500&&marching;
        }

        bool CheckCameraOrbit(MapPoint home){
            float distance=zoomGoal;
            MapPoint nearby=new MapPoint(home.East+5*WorldMap.HeightScale,home.North);
            OrbitAround(nearby,0,60);
            bool followsSoldier=followArmy&&focusGoal.Distance(home)<.001;
            followArmy=false;
            OrbitAround(nearby,0,0);
            bool targetsGround=focusGoal.Distance(nearby)<.00001;
            focus=focusGoal;
            RefreshWorld();
            Vector3 pivot=Relative(nearby),start=view.transform.position-pivot;
            bool fullTurn=true;
            for(int side=1;side<=4;side++){
                OrbitAround(nearby,90,0);
                RefreshWorld();
                Vector3 expected=Quaternion.Euler(0,side*90,0)*start;
                fullTurn&=Vector3.Distance(view.transform.position-pivot,expected)<.05f*Metre;
            }
            OrbitAround(nearby,0,180);
            bool pitchRange=CameraPitch==MaxPitch;
            OrbitAround(nearby,0,-180);
            pitchRange&=CameraPitch==MinPitch;
            RefreshWorld();
            bool clearsTerrain=view.transform.position.y>=terrain.Relief.Height(Geographic(view.transform.position))+.35f*Metre;
            bool fixedDistance=zoomGoal==distance;
            Debug.Log($"MIDDLE_EARTH_ORBIT: full turn {fullTurn}; pitch range {pitchRange}; fixed zoom {fixedDistance}; " +
                $"terrain clearance {clearsTerrain}; ground pivot {targetsGround}; soldier tracking {followsSoldier}");
            followArmy=true;
            focus=focusGoal=home;
            manualPitch=null;
            RefreshWorld();
            return fullTurn&&pitchRange&&fixedDistance&&clearsTerrain&&targetsGround&&followsSoldier;
        }

        static bool CheckVictoryContinuation(){
            var match=new Campaign(Realm.Gondor);
            Host guard=match.Hosts[0],reserve=match.Hosts[1];
            while(match.Recruit(guard)){}
            if(!match.March(guard,WorldMap.Position(WorldMap.BlackGate))||
                !match.March(reserve,WorldMap.Position(WorldMap.MinasTirith)))return false;
            while(match.Day<60&&!match.Won&&!match.Lost&&match.Controls(guard)){
                if(!guard.Marching&&match.Owner(WorldMap.BlackGate)!=Realm.Mordor){
                    while(match.Recruit(guard)){}
                    match.March(guard,WorldMap.Position(WorldMap.BaradDur));
                }
                match.Advance();
            }
            if(!match.Won)return false;
            int victory=match.OutcomeDay;
            var target=new MapPoint(guard.Position.East+.001,guard.Position.North+.0004);
            if(!match.March(guard,target))return false;
            int later=match.Day+2;
            while(match.Day<later)match.Advance();
            bool continued=match.Won&&match.OutcomeDay==victory&&match.Day==later&&guard.Position.Distance(target)<.00005;
            Debug.Log($"MIDDLE_EARTH_POST_VICTORY: outcome on day {victory+1}; current day {match.Day+1}; marching after victory {continued}");
            return continued;
        }

        static bool CheckContinuousClock(){
            var game=new Campaign(Realm.Ironfists);
            var partitioned=new Campaign(Realm.Ironfists);
            Host host=game.Hosts[0],other=partitioned.Hosts[0];
            MapPoint start=host.Position,target=WorldMap.Position(game.Player.Target);
            bool valid=game.March(host,target)&&partitioned.March(other,target);
            game.Elapse(.153);
            for(int i=0;i<17;i++)partitioned.Elapse(.009);
            MapPoint partial=host.Position;
            double elapsed=game.ElapsedDays;
            valid&=game.Day==0&&host.Marching&&partial.Distance(start)>1&&partial.Distance(target)>1&&
                partial.Distance(other.Position)<.00001;
            game.Elapse(0);
            valid&=game.ElapsedDays==elapsed&&host.Position.Distance(partial)<.00001;
            for(int i=0;i<80&&!game.Won;i++)game.Elapse(.025);
            valid&=game.Won&&game.Owner(game.Player.Target)==game.Player.Id&&game.ElapsedDays<2;
            game.Elapse(2);
            valid&=game.Day>=2&&game.Won&&game.Treasury>game.Player.Treasury;
            Debug.Log($"MIDDLE_EARTH_CLOCK: continuous movement, arrival, pause, frame-partitioned march and free play {valid}");
            return valid;
        }

        static bool CheckSlowClock(){
            var game=new Campaign(Realm.Ironfists);
            var singleFrame=new Campaign(Realm.Ironfists);
            Host host=game.Hosts[0],other=singleFrame.Hosts[0];
            MapPoint start=host.Position,target=WorldMap.Position(game.Player.Target);
            bool valid=ClockRates.Length==4&&ClockRates.Length==ClockLabels.Length&&ClockLabels[0]=="1/16x"&&
                ClockRates[0]*16==ClockRates[NormalClockIndex]&&ClockRates[NormalClockIndex]==NormalClockRate&&
                game.March(host,target)&&singleFrame.March(other,target);
            double slowSeconds=NormalClockRate/16;
            double frameSeconds=ClockRates[0]/60;
            game.ElapseSeconds(frameSeconds);
            bool respondsImmediately=host.Position.Distance(start)*WorldMap.MetresPerMapUnit>.001;
            for(int i=1;i<60;i++)game.ElapseSeconds(frameSeconds);
            singleFrame.ElapseSeconds(slowSeconds);
            double metres=host.Position.Distance(start)*WorldMap.MetresPerMapUnit;
            valid&=respondsImmediately&&Math.Abs(game.SecondsOfDay-slowSeconds)<.000001&&metres>.1&&
                host.Position.Distance(other.Position)<1e-8&&Math.Abs(host.MetresMarched-metres)<.0001&&host.Marching;
            MapPoint paused=host.Position;
            game.ElapseSeconds(0);
            valid&=host.Position.Distance(paused)==0;
            game.ElapseSeconds(slowSeconds);
            valid&=host.Position.Distance(paused)>0&&Math.Abs(game.SecondsOfDay-2*slowSeconds)<.000001;
            Debug.Log($"MIDDLE_EARTH_SLOW_CLOCK: {slowSeconds} campaign seconds per real second at 1/16x; valid {valid}");
            return valid;
        }

        void OnGUI(){
            if(view==null)return;
            Styles();
            if(choosingFaction){DrawFactionMenu();return;}
            LayoutHud();
            if(EditingUniform){DrawUniformEditor();return;}
            DrawMapLabels();
            DrawFallbackFlag();
            DrawToolbar();
            if(ShowRelief)DrawRelief();
            DrawCaptainOrders();
            DrawBattalionStrip();
            DrawArmy();
            DrawElevation();
            if(atlasOpen)DrawAtlas();
            if(help)DrawHelp();
            if(showCompanies)DrawCompanies();
            if(ShowLegend)DrawRelationLegend();
            if(diplomacyOpen)DrawDiplomacy();
            if(logisticsOpen)DrawLogistics();
        }

        void LayoutHud(){
            float w=Screen.width,h=Screen.height;
            toolbarRect=new Rect(16,14,Mathf.Max(1,w-32),68);
            float wantedWidth=(selectedHost?.Units.Battalions.Count??0)*89+130;
            float stripWidth=Mathf.Min(Mathf.Min(1350,w-32),Mathf.Max(670,wantedWidth));
            float deckWidth=selectedHost!=null&&!atlasOpen&&!help&&zoom<65?stripWidth:Mathf.Min(662,w-28);
            armyRect=new Rect((w-deckWidth)*.5f,h-91,deckWidth,79);
            float cardHeight=h<620?124:169;
            battalionRect=selectedHost!=null&&!atlasOpen&&!help&&zoom<65&&h>=440?
                new Rect(armyRect.x,armyRect.y-cardHeight,deckWidth,cardHeight):default;
            atlasRect=new Rect(16,91,Mathf.Min(364,w-32),Mathf.Max(140,h-213));
            detailRect=new Rect(16,98,Mathf.Min(264,Mathf.Max(190,w*.26f)),pickedBattalions.Count>0?(battalionRect.width>0?110:141):88);
            if(pickedBattalions.Count==0&&CitadelLandscape.IsLandmark(selectedSite))detailRect.height=120;
        }
        bool OverHud(Vector2 point){
            return (logisticsOpen&&LogisticsRect().Contains(point))||(ShowCaptainOrders&&CaptainOrdersRect().Contains(point))||(diplomacyOpen&&EmbassyRect().Contains(point))||(ShowLegend&&LegendRect().Contains(point))||(showCompanies&&ArmySheetRect().Contains(point))||toolbarRect.Contains(point)||armyRect.Contains(point)||battalionRect.Contains(point)||(atlasOpen&&atlasRect.Contains(point))||
                (!atlasOpen&&detailRect.Contains(point))||(help&&HelpRect().Contains(point))||
                (ShowRelief&&ReliefRect().Contains(point));
        }

        void DrawMapLabels(){
            occupied.Clear();
            settlementLabels.Clear();
            if(showCompanies&&Event.current.type==EventType.MouseDown&&!OverHud(Event.current.mousePosition))showCompanies=false;
            if(HandleFieldGesture(Event.current,Event.current.type))return;
            bool strategic=zoom>=StrategicLabelZoom;
            if(strategic)LayoutSettlementLabels(0,2);
            if(zoom>=CounterZoom&&!help)DrawStrategicContacts();
            else DrawFieldBattalions();
            DrawConvoyCounters();
            DrawHoverUnit();
            Event ev=Event.current;
            if(!atlasOpen&&!help&&ev.type==EventType.MouseDown&&ev.button==0&&!OverHud(ev.mousePosition)&&PickBrigadeOnField(ev.mousePosition))
                ev.Use();
            LayoutSettlementLabels(strategic?3:0,4);
            DrawSettlementLabels();
            if(zoom<CounterZoom)foreach(Host host in campaign.Hosts){
                if(host.Units.RalliedStrength==0)continue;
                float detail=close.InfantryDetail(host),figures=close.ArmyRepresentation(host);
                float opacity=Mathf.Clamp01(1-detail-figures);
                MapPoint p=host.Position;
                bool owned=campaign.Controls(host);
                if(!Project(p,Mathf.Clamp(zoom*.019f,.90f*Metre,6),out Vector2 at)||OverHud(at))continue;
                float size=host==selectedHost?13:owned?10:7;
                Rect sign=new Rect(at.x-size*.5f,at.y-size*.5f,size,size);
                Color marker=StandingTint(host.Realm);
                marker.a=opacity;
                if(opacity>.001f)Tinted(sign,marker);
                Rect click=figures>.1f?new Rect(at.x-30,at.y-36,60,44):sign;
                if(owned&&Clicked(click,0)){SelectArmy(host);Event.current.Use();}
            }
            if(selectedSite<0&&Project(inspected,Mathf.Clamp(zoom*.0017f,.35f*Metre,.32f),out Vector2 cross)&&!OverHud(cross)){
                Tinted(new Rect(cross.x-6,cross.y-1,13,2),Gold);
                Tinted(new Rect(cross.x-1,cross.y-6,2,13),Gold);
            }
            if(!atlasOpen&&!help&&ev.type==EventType.MouseDown&&ev.button==0&&!OverHud(ev.mousePosition)&&
                TryPick(new Vector3(ev.mousePosition.x,Screen.height-ev.mousePosition.y),out MapPoint ground)){
                BeginGroundGesture(ev,ground);
                ev.Use();
            }
        }

        bool Project(MapPoint point,float lift,out Vector2 at){
            Vector3 pixel=view.WorldToScreenPoint(Relative(point)+Vector3.up*lift);
            at=new Vector2(pixel.x,Screen.height-pixel.y);
            return pixel.z>0&&at.x>8&&at.x<Screen.width-8&&at.y>8&&at.y<Screen.height-8;
        }
        int SettlementPriority(int index){
            if(index==selectedSite)return 0;
            if(index==campaign.Player.Home||index==campaign.Player.Target||index==campaign.Player.SecondTarget||
                index==WorldMap.Osgiliath&&campaign.Relief==ReliefResult.Active)return 1;
            var place=WorldMap.Sites[index];
            if(index<23||place.Size==PlaceSize.City)return 2;
            return place.Size==PlaceSize.Fort?3:4;
        }

        bool OverlapsMapLabel(Rect box){
            foreach(Rect previous in occupied)if(previous.Overlaps(box))return true;
            return false;
        }

        void LayoutSettlementLabels(int first,int last){
            if(!labels)return;
            float nearOpacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.11f,zoom));
            if(nearOpacity<=.025f)return;
            float minorOpacity=nearOpacity*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(110,180,zoom)));
            bool strategic=zoom>=StrategicLabelZoom;
            GUIStyle style=strategic?strategicPlaceLabel:placeLabel;
            float lift=Mathf.Clamp(zoom*.0043f,.34f*Metre,.65f);
            for(int priority=first;priority<=last;priority++){
                float opacity=priority==4?minorOpacity:nearOpacity;
                if(opacity<=.025f)continue;
                for(int i=0;i<WorldMap.Sites.Length;i++){
                    if(SettlementPriority(i)!=priority)continue;
                    MapPoint point=WorldMap.Position(i);
                    if(i!=selectedSite&&point.Distance(focus)>zoom*2.2+.18||!Project(point,lift,out Vector2 at))continue;
                    float width=style.CalcSize(new GUIContent(WorldMap.Sites[i].Name)).x+10;
                    int rings=strategic&&priority<=2?3:1;
                    if(!TryPlaceSettlementLabel(at,width,strategic?21:18,rings,out Rect box))continue;
                    occupied.Add(box);
                    settlementLabels.Add((i,at,box,opacity));
                }
            }
        }

        bool TryPlaceSettlementLabel(Vector2 at,float width,float height,int rings,out Rect box){
            for(int ring=0;ring<rings;ring++){
                float gap=8+ring*15;
                foreach(Vector2Int direction in LabelDirections){
                    float x=at.x+(direction.x==0?-width*.5f:direction.x>0?gap:-gap-width);
                    float y=at.y+(direction.y==0?-height*.5f:direction.y>0?gap:-gap-height);
                    var candidate=new Rect(x,y,width,height);
                    if(candidate.xMin<4||candidate.yMin<4||candidate.xMax>Screen.width-4||
                        candidate.yMax>Screen.height-4||CoveredByMapHud(candidate)||OverlapsMapLabel(candidate))continue;
                    box=candidate;
                    return true;
                }
            }
            box=default;
            return false;
        }

        void DrawSettlementLabels(){
            GUIStyle style=zoom>=StrategicLabelZoom?strategicPlaceLabel:placeLabel;
            foreach(var item in settlementLabels){
                Rect box=item.box;
                Vector2 at=item.anchor;
                Color pin=StandingTint(campaign.Owner(item.site));
                pin.a*=item.opacity;
                if(Event.current.type==EventType.Repaint&&!OverHud(at)){
                    var end=new Vector2(Mathf.Clamp(at.x,box.xMin,box.xMax),Mathf.Clamp(at.y,box.yMin,box.yMax));
                    DrawHudEdge(at,end,new Color(pin.r,pin.g,pin.b,pin.a*.6f));
                    Tinted(new Rect(at.x-2,at.y-2,5,5),pin);
                }
                GUI.color=new Color(1,1,1,item.opacity);
                GUI.DrawTexture(box,item.site==selectedSite?selected:chip);
                GUI.Label(new Rect(box.x+4,box.y,box.width-6,box.height),WorldMap.Sites[item.site].Name,style);
                GUI.color=Color.white;
                if(Clicked(box,0)){
                    Inspect(WorldMap.Position(item.site),item.site);
                    Event.current.Use();
                }
            }
        }

        void DrawToolbar(){
            float w=Screen.width;
            Panel(toolbarRect);
            GUI.Label(new Rect(31,20,230,34),"LORDS OF IRON",title);
            int seconds=(int)campaign.SecondsOfDay;
            string time=$"{seconds/3600:00}:{seconds/60%60:00}";
            GUI.Label(new Rect(33,52,249,20),
                $"{campaign.Player.Name}  /  DAY {campaign.Day+1}  ·  {time}",small);
            float gap=5;
            bool narrow=w<880;
            float left=narrow?Mathf.Min(170,w*.24f):Mathf.Max(205,(w-610)*.5f);
            float item=Mathf.Min(82,(w-left-(narrow?24:183)-gap*6)/7);
            for(int i=0;i<3;i++)if(Button(new Rect(left+i*(item+gap),35,item,31),((Layer)i).ToString(),layer==(Layer)i))SetLayer((Layer)i);
            if(Button(new Rect(left+3*(item+gap),35,item,31),"Atlas",atlasOpen)){logisticsOpen=diplomacyOpen=showCompanies=false;CancelFieldGesture();atlasOpen=!atlasOpen;help=false;}
            if(Button(new Rect(left+4*(item+gap),35,item,31),"Sky"))SkyView();
            if(Button(new Rect(left+5*(item+gap),35,item,31),item<63?"Treaties":"Diplomacy",diplomacyOpen)){
                if(diplomacyOpen)diplomacyOpen=false;else OpenDiplomacy();
            }
            if(Button(new Rect(left+6*(item+gap),35,item,31),"Supply",logisticsOpen))ToggleLogistics();
            if(!narrow){
                GUI.Label(new Rect(w-177,28,90,38),campaign.Treasury+" silver",center);
                if(Button(new Rect(w-80,35,48,31),"?",help)){logisticsOpen=diplomacyOpen=showCompanies=false;CancelFieldGesture();help=!help;atlasOpen=false;}
            }
            if(!diplomacyOpen&&!atlasOpen&&detailRect.width>=172){
                if(pickedBattalions.Count>0&&campaign.Controls(selectedHost)){DrawSelectionInspector(detailRect);return;}
                Panel(detailRect);
                DrawCitadelControls();
                Site site=selectedSite<0?null:WorldMap.Sites[selectedSite];
                Land ground=WorldMap.Sample(inspected);
                Conditions weather=WorldMap.Weather(inspected.East,inspected.North,campaign.Day);
                GUI.Label(new Rect(detailRect.x+12,detailRect.y+6,detailRect.width-22,26),site?.Name??"Selected ground",section);
                GUI.Label(new Rect(detailRect.x+12,detailRect.y+34,detailRect.width-22,22),
                    $"{ground.Altitude:0} m   ·   {ground.Biome}   ·   {weather.Temperature:0} °C",small);
                GUI.Label(new Rect(detailRect.x+12,detailRect.y+57,detailRect.width-22,18),
                    site==null?weather.Sky.ToString():site.Region+"  ·  "+RealmName(campaign.Owner(selectedSite))+"  /  "+RelationName(campaign.Owner(selectedSite)),small);
            }
        }

        void DrawArmy(){
            Panel(armyRect);
            float x=armyRect.x+12,y=armyRect.y+9,w=armyRect.width;
            float rateWidth=Mathf.Clamp(w*.056f,25,36),pauseWidth=Mathf.Clamp(w*.10f,44,58);
            float slowWidth=Mathf.Max(42,rateWidth);
            float clockWidth=pauseWidth+slowWidth+(ClockRates.Length-1)*rateWidth+ClockRates.Length*4;
            float clockX=armyRect.xMax-12-clockWidth;
            float armyWidth=Mathf.Max(22,clockX-x-9);
            if(battalionRect.width>0&&pickedBattalions.Count>0)
                DrawOrderButtons(new Rect(x,y,Mathf.Min(armyWidth,380),25));
            else if(battalionRect.width>0)
                GUI.Label(new Rect(x,y,armyWidth,25),selectedHost.Units.Battalions.Count+" brigades   /   "+selectedHost.Strength+" troops",body);
            else if(armyWidth>=98){
                if(Button(new Rect(x,y,25,25),"<"))CycleArmy(-1);
                if(Button(new Rect(x+armyWidth-25,y,25,25),">"))CycleArmy(1);
                string army=selectedHost==null?"No field army":selectedHost.Name+"   "+selectedHost.Strength;
                if(Button(new Rect(x+29,y,armyWidth-58,25),army,selectedHost!=null))OpenCompanies();
            }
            if(Button(new Rect(clockX,y,pauseWidth,25),clockPaused?"Resume":"Pause",clockPaused))clockPaused=!clockPaused;
            float rateX=clockX+pauseWidth+4;
            for(int i=0;i<ClockRates.Length;i++){
                float width=i==0?slowWidth:rateWidth;
                if(Button(new Rect(rateX,y,width,25),ClockLabels[i],i==clockRate))clockRate=i;
                rateX+=width+4;
            }
            if(selectedHost!=null){
                GUI.Label(new Rect(x,y+32,103,20),selectedHost.Provisions+"/16 supplies",small);
                if(selectedHost.Provisions<4)Tinted(new Rect(x-3,y+35,2,14),RedStrength);
                if((battalionRect.width==0||pickedBattalions.Count==0)&&Button(new Rect(x+104,y+30,100,25),pickedBattalions.Count>0?"Frame brigade":"Soldier [F]",followArmy))FocusSelection();
                if(w>=460&&Button(new Rect(x+209,y+30,86,25),"Uniform [U]"))OpenUniformEditor(selectedBattalion?.Kit??0);
                if(w>=565&&battalionRect.width==0&&!selectedHost.Marching&&Button(new Rect(x+299,y+30,96,25),"Command [R]"))OpenCompanies();
                if(pickedBattalions.Count==0&&(selectedHost.Marching||campaign.AssignedConvoyOrder(selectedHost))&&Button(new Rect(x+300,y+30,55,25),"Halt"))HoldSelection();
            }
            else{
                int site=selectedSite>=0&&campaign.Owner(selectedSite)==campaign.Player.Id?selectedSite:campaign.Player.Home;
                Officer officer=campaign.Officers.Find(campaign.Available);
                bool enabled=GUI.enabled;
                GUI.enabled=enabled&&campaign.CanMuster(site,officer);
                if(Button(new Rect(x,y+30,185,25),"Muster reserve · "+Campaign.MusterCost+" silver")){
                    Host army=campaign.Muster(site,officer);
                    if(army!=null)SelectArmy(army);
                }
                GUI.enabled=enabled;
            }
            string scale=zoom*WorldMap.MetresPerMapUnit<1000?
                $"{zoom*WorldMap.MetresPerMapUnit:0.#} m camera":$"{zoom*WorldMap.MetresPerMapUnit/1000:0.#} km camera";
            if(zoom<.12f)scale="Field time · "+scale;
            GUI.Label(new Rect(armyRect.xMax-150,y+35,141,20),scale,small);
            string outcome=campaign.OutcomeDay<0?"":(campaign.Won?"Victory":"Defeat")+$" on day {campaign.OutcomeDay+1} · Free play";
            string feedback=string.IsNullOrEmpty(status)?
                "Click a brigade or drag to select   /   Right-click ground to move":status;
            GUI.Label(new Rect(x,armyRect.yMax-21,w-18,18),feedback,small);
            if(outcome.Length>0)GUI.Label(new Rect(Screen.width-198,83,187,20),outcome,small);
        }

        void DrawElevation(){
            if(!hasProbe)return;
            var rect=new Rect(Screen.width-244,Screen.height-51,227,34);
            if(rect.Overlaps(armyRect)||rect.Overlaps(battalionRect))return;
            Panel(rect);
            GUI.Label(new Rect(rect.x+9,rect.y+6,rect.width-16,23),
                $"Elevation {probeAltitude:N0} m  ·  Slope {probeGrade:0.#}%",small);
        }

        void DrawAtlas(){
            Panel(atlasRect);
            GUILayout.BeginArea(new Rect(atlasRect.x+12,atlasRect.y+10,atlasRect.width-24,atlasRect.height-18));
            GUILayout.Label("SETTLEMENT ATLAS",section);
            GUILayout.Label(WorldMap.Sites.Length+" named places",small);
            search=GUILayout.TextField(search);
            atlasScroll=GUILayout.BeginScrollView(atlasScroll);
            for(int i=0;i<WorldMap.Sites.Length;i++){
                Site site=WorldMap.Sites[i];
                if(search.Length>0&&site.Name.IndexOf(search,StringComparison.OrdinalIgnoreCase)<0&&
                    site.Region.IndexOf(search,StringComparison.OrdinalIgnoreCase)<0)continue;
                if(GUILayout.Button(site.Name+"  ·  "+site.Region,i==selectedSite?active:flat,GUILayout.Height(26))){
                    MapPoint p=WorldMap.Position(i);
                    Inspect(p,i);
                    if(CitadelLandscape.IsLandmark(i))VisitCitadel(i);
                    else FlyTo(p,site.Size==PlaceSize.City?.55f:.28f);
                    atlasOpen=false;
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
        Rect HelpRect(){return new Rect(Screen.width*.5f-220,94,440,177);}

        void DrawHelp(){
            Rect rect=HelpRect();
            Panel(rect);
            GUI.Label(new Rect(rect.x+14,rect.y+8,410,98),
                "Click cards or drag to select brigades. Shift-drag adds to the selection.\nRight-click ground to move or a nearby enemy to attack.\nH holds, G rallies, F focuses. Space pauses the clock.\nFace points brigades at a ground target. Tight/Wide sets frontage.\nL opens supply. F5 saves. F9 loads and pauses.",body);
            GUI.Label(new Rect(rect.x+14,rect.y+86,410,40),campaign.Player.Objective,body);
            if(Button(new Rect(rect.x+14,rect.y+132,134,29),"New campaign"))OpenFactionMenu();
            if(Button(new Rect(rect.x+157,rect.y+132,122,29),"Save campaign")){SaveCampaign();help=false;}
            if(Button(new Rect(rect.x+288,rect.y+132,122,29),"Load campaign")){LoadCampaign();help=false;}
        }

        static string RealmName(Realm realm){
            return realm==Realm.Wild?"Unaligned":Factions.Get(realm).Name;
        }
        static bool Clicked(Rect rect,int button){
            Event ev=Event.current;
            return ev.type==EventType.MouseDown&&ev.button==button&&rect.Contains(ev.mousePosition);
        }
        void Panel(Rect rect){
            GUI.DrawTexture(rect,panel);
            GUI.DrawTexture(new Rect(rect.x,rect.y,rect.width,1),edge);
        }
        static void Tinted(Rect rect,Color color){
            GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        bool Button(Rect rect,string text,bool isActive=false){return GUI.Button(rect,text,isActive?active:flat);}
        void Styles(){
            if(title!=null)return;
            panel=Solid(new Color(.062f,.085f,.087f,.94f));
            chip=Solid(new Color(.16f,.20f,.197f,.92f));
            selected=Solid(new Color(.29f,.255f,.17f,.96f));
            hover=Solid(new Color(.26f,.31f,.28f,.96f));
            edge=Solid(new Color(.46f,.40f,.29f,.90f));
            title=new GUIStyle(GUI.skin.label){fontSize=24,fontStyle=FontStyle.Bold};
            title.normal.textColor=Gold;
            section=new GUIStyle(title){fontSize=16};
            body=new GUIStyle(GUI.skin.label){fontSize=13,wordWrap=true};
            body.normal.textColor=Ivory;
            small=new GUIStyle(body){fontSize=11,wordWrap=false};
            small.normal.textColor=Muted;
            center=new GUIStyle(body){alignment=TextAnchor.MiddleCenter};
            placeLabel=new GUIStyle(small){alignment=TextAnchor.MiddleLeft};
            placeLabel.normal.textColor=Ivory;
            strategicPlaceLabel=new GUIStyle(placeLabel){fontSize=13,fontStyle=FontStyle.Bold};
            flat=new GUIStyle(GUI.skin.button){fontSize=12,alignment=TextAnchor.MiddleCenter,border=new RectOffset(),padding=new RectOffset(6,6,2,2)};
            flat.normal.background=chip;flat.normal.textColor=Ivory;
            flat.hover.background=hover;flat.hover.textColor=Ivory;
            flat.active.background=selected;flat.active.textColor=Gold;
            active=new GUIStyle(flat);
            active.normal.background=selected;active.normal.textColor=Gold;
        }
        static Texture2D Solid(Color color){
            var texture=new Texture2D(1,1,TextureFormat.RGBA32,false);
            texture.SetPixel(0,0,color);texture.Apply();
            return texture;
        }

        void OnDestroy(){
            DisposeUniformEditor();
            ClearRosterPortraits();
            DisposeCommandHud();
            DisposeBoatBridge();
            DisposeConvoyWagons();
            DisposeFallenTroops();
            DisposeCombatAudio();
            terrain?.Dispose();
            close?.Dispose();
            foreach(UnityEngine.Object asset in new UnityEngine.Object[]{unitMaterial,skyMaterial,routeMaterial,shadowMaterial,precipitationMaterial,panel,chip,selected,hover,edge})
                if(asset!=null)Destroy(asset);
        }
    }
}
