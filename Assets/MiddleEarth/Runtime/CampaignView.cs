using System;
using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using MiddleEarth.Settlements;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MiddleEarth {
    public sealed partial class CampaignView : MonoBehaviour {
        enum Layer { Terrain, Realms, Weather }
        const int Columns=601,Rows=401,Spacing=2;
        const float MinZoom=.0012f,MaxZoom=2200,Metre=(float)WorldMap.HeightScale;
        const float MinPitch=2,MaxPitch=89;
        const double SecondsPerDay=45;
        static readonly float[] ClockRates={.25f,1,2,4};
        static readonly string[] ClockLabels={"¼×","1×","2×","4×"};
        static readonly MapPoint FirstView=new MapPoint(690,340);
        static readonly Color Gold=new Color(.91f,.77f,.50f);
        static readonly Color Ivory=new Color(.92f,.90f,.82f);
        static readonly Color Muted=new Color(.70f,.75f,.70f);
        static readonly Color[] BiomeColors={
            new Color(.09f,.23f,.27f),new Color(.14f,.32f,.33f),new Color(.40f,.47f,.25f),
            new Color(.20f,.31f,.155f),new Color(.27f,.33f,.20f),new Color(.43f,.45f,.28f),
            new Color(.44f,.42f,.37f),new Color(.82f,.87f,.89f),new Color(.35f,.24f,.20f)
        };
        static readonly Color[] WeatherColors={
            new Color(.74f,.66f,.42f),new Color(.56f,.60f,.63f),new Color(.32f,.52f,.78f),
            new Color(.71f,.78f,.71f),new Color(.76f,.87f,.97f),new Color(.65f,.39f,.32f)
        };

        Camera view;
        Transform terrainRoot,overviewRoot;
        Mesh overviewMesh;
        MeshCollider overviewCollider;
        Material terrainMaterial,sceneryMaterial,unitMaterial,skyMaterial,routeMaterial,shadowMaterial,precipitationMaterial;
        DetailTerrain details;
        CloseWorld close;
        FieldWeather air;
        LineRenderer route;
        Land[] land;
        float[] elevations;
        int[] nearest;
        Campaign campaign;
        Host selectedHost;
        int selectedSite=WorldMap.MinasTirith;
        MapPoint inspected=WorldMap.Position(WorldMap.MinasTirith),focus=FirstView,focusGoal=FirstView,origin;
        float zoom=615,zoomGoal=615,yaw,nextRouteRefresh;
        int clockRate=1;
        bool clockPaused;
        float reliefScale=1;
        float? manualPitch;
        bool flying,followArmy,dragging,dragged,orbitDragging,atlasOpen,labels=true,help,hasProbe;
        Layer layer;
        Vector3 dragStart;
        MapPoint probePoint,orbitAnchor;
        float probeAltitude,probeGrade;
        string status="",search="";
        Vector2 atlasScroll;
        Rect atlasRect,armyRect,toolbarRect,detailRect;
        GUIStyle title,section,body,small,center,flat,active,placeLabel;
        Texture2D panel,chip,selected,hover,edge;
        readonly List<Rect> occupied=new List<Rect>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Enter(){
            if(SceneManager.GetActiveScene().name!="MiddleEarth"||FindAnyObjectByType<CampaignView>()!=null)return;
            new GameObject("Middle-earth campaign").AddComponent<CampaignView>();
        }

        void Start(){
            Application.targetFrameRate=60;
            view=new GameObject("Campaign Camera",typeof(Camera)).GetComponent<Camera>();
            view.transform.SetParent(transform);
            view.fieldOfView=49;
            view.clearFlags=CameraClearFlags.Skybox;
            view.backgroundColor=new Color(.39f,.49f,.56f);
            terrainRoot=new GameObject("Terrain geometry").transform;
            terrainRoot.SetParent(transform,false);
            terrainMaterial=Make("CampaignTerrain");
            Texture2D cobbles=Resources.Load<Texture2D>("Medieval/Cobblestone");
            if(cobbles!=null){
                terrainMaterial.SetTexture("_Cobblestone",cobbles);
                terrainMaterial.SetFloat("_HasCobblestone",1);
            }
            sceneryMaterial=Make("TerrainScenery");
            unitMaterial=Make("FieldLit");
            skyMaterial=Make("WorldSky");
            routeMaterial=Make("MarchLine");
            shadowMaterial=Make("ContactShadow");
            precipitationMaterial=Make("FieldPrecipitation");
            view.gameObject.AddComponent<Skybox>().material=skyMaterial;
            BuildOverview();
            details=new DetailTerrain(terrainRoot,terrainMaterial,sceneryMaterial,CoarseHeight,GroundColor);
            close=new CloseWorld(transform,sceneryMaterial,unitMaterial,shadowMaterial,
                Resources.Load<Shader>("DistantSettlement"),TerrainHeight);
            air=new FieldWeather(transform,precipitationMaterial);
            route=new GameObject("Planned march",typeof(LineRenderer)).GetComponent<LineRenderer>();
            route.transform.SetParent(transform);
            route.sharedMaterial=routeMaterial;
            route.startColor=Gold;
            route.endColor=new Color(.85f,.59f,.31f);
            route.numCapVertices=4;
            route.positionCount=0;
            RefreshWorld();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--middle-earth-smoke")>=0){
                BeginCampaign(Realm.Gondor);
                clockPaused=true;
                focus=focusGoal=FirstView;
                zoom=zoomGoal=615;
                RefreshWorld();
                StartCoroutine(Smoke());
            }
        }

        static Material Make(string name){
            Shader shader=Resources.Load<Shader>(name);
            if(shader==null)throw new InvalidOperationException("Missing shader: "+name);
            return new Material(shader);
        }

        void BuildOverview(){
            overviewRoot=new GameObject("Continental terrain",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider)).transform;
            overviewRoot.SetParent(terrainRoot,false);
            overviewMesh=new Mesh{name="Middle-earth mapped elevation",indexFormat=IndexFormat.UInt32};
            var vertices=new Vector3[Columns*Rows];
            land=new Land[vertices.Length];
            elevations=new float[vertices.Length];
            nearest=new int[vertices.Length];
            Array.Fill(nearest,-1);
            var surface=new List<Vector4>(vertices.Length);
            var faces=new int[(Columns-1)*(Rows-1)*6];
            int face=0;
            for(int z=0;z<Rows;z++)for(int x=0;x<Columns;x++){
                int i=z*Columns+x;
                var point=new MapPoint(x*Spacing,z*Spacing);
                Land ground=WorldMap.Sample(point);
                land[i]=ground;
                elevations[i]=(float)ground.Altitude*Metre;
                vertices[i]=new Vector3(x*Spacing,elevations[i],z*Spacing);
                surface.Add(DetailTerrain.Surface(ground));
                if(x>0&&z>0)DetailTerrain.Triangles(faces,ref face,i,Columns);
            }
            overviewMesh.vertices=vertices;
            overviewMesh.triangles=faces;
            overviewMesh.SetUVs(0,surface);
            overviewMesh.RecalculateNormals();
            overviewRoot.GetComponent<MeshFilter>().sharedMesh=overviewMesh;
            overviewRoot.GetComponent<MeshRenderer>().sharedMaterial=terrainMaterial;
            overviewCollider=overviewRoot.GetComponent<MeshCollider>();
            overviewCollider.sharedMesh=overviewMesh;
            Paint();
        }

        static Color GroundColor(Land ground){return BiomeColors[(int)ground.Biome];}

        float CoarseHeight(MapPoint p){
            double east=Math.Max(0,Math.Min(WorldMap.Width,p.East))/Spacing;
            double north=Math.Max(0,Math.Min(WorldMap.Depth,p.North))/Spacing;
            int x=Math.Min(Columns-2,(int)east),z=Math.Min(Rows-2,(int)north),index=z*Columns+x;
            return DetailTerrain.TriangleHeight(elevations[index],elevations[index+1],elevations[index+Columns],
                elevations[index+Columns+1],(float)(east-x),(float)(north-z));
        }

        void Paint(){
            var colors=new Color32[land.Length];
            Sky[,] weather=null;
            if(layer==Layer.Weather){
                weather=new Sky[31,21];
                for(int x=0;x<31;x++)for(int z=0;z<21;z++)weather[x,z]=WorldMap.Weather(x*40,z*40,campaign.Day).Sky;
            }
            for(int z=0;z<Rows;z++)for(int x=0;x<Columns;x++){
                int i=z*Columns+x;
                Color pigment=GroundColor(land[i]);
                if(land[i].Biome!=Biome.Sea){
                    if(layer==Layer.Realms){
                        if(nearest[i]<0)nearest[i]=WorldMap.NearestSite(new MapPoint(x*Spacing,z*Spacing),double.PositiveInfinity);
                        pigment=Color.Lerp(pigment,FactionTint(campaign.Owner(nearest[i])),.64f);
                    }else if(weather!=null){
                        float u=x*Spacing/40f,v=z*Spacing/40f;
                        int a=Mathf.Min(29,(int)u),b=Mathf.Min(19,(int)v);
                        Color low=Color.Lerp(WeatherColors[(int)weather[a,b]],WeatherColors[(int)weather[a+1,b]],u-a);
                        Color high=Color.Lerp(WeatherColors[(int)weather[a,b+1]],WeatherColors[(int)weather[a+1,b+1]],u-a);
                        pigment=Color.Lerp(pigment,Color.Lerp(low,high,v-b),.70f);
                    }
                }
                colors[i]=pigment;
            }
            overviewMesh.colors32=colors;
            terrainMaterial.SetFloat("_Overlay",layer==Layer.Terrain?0:1);
        }

        void SetLayer(Layer next){if(next!=layer){layer=next;Paint();}}

        void Update(){
            if(view==null||choosingFaction)return;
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
                if(Input.GetKeyDown(KeyCode.F))FocusSoldier();
                if(Input.GetKeyDown(KeyCode.L))labels=!labels;
                if(Input.GetKeyDown(KeyCode.Home))SkyView();
                if(Input.GetKeyDown(KeyCode.Alpha1))SetLayer(Layer.Terrain);
                if(Input.GetKeyDown(KeyCode.Alpha2))SetLayer(Layer.Realms);
                if(Input.GetKeyDown(KeyCode.Alpha3))SetLayer(Layer.Weather);
            }
            if(Input.GetKeyDown(KeyCode.Escape)){atlasOpen=false;help=false;}
            if(!clockPaused&&Application.isFocused)TickCampaign();
            float ease=1-Mathf.Exp(-Time.unscaledDeltaTime*8);
            zoom=Mathf.Exp(Mathf.Lerp(Mathf.Log(zoom),Mathf.Log(zoomGoal),ease));
            if(followArmy&&selectedHost!=null){
                focusGoal=campaign.DisplayPosition(selectedHost);
                flying=zoom>=.075f;
                if(!flying)focus=focusGoal;
            }
            if(flying){
                focus=focus.Towards(focusGoal,1-Mathf.Exp(-Time.unscaledDeltaTime*26));
                if(focus.Distance(focusGoal)<.00008){focus=focusGoal;flying=followArmy;}
            }
            RefreshWorld();
            if(selectedHost!=null&&selectedHost.Marching&&Time.unscaledTime>=nextRouteRefresh)RefreshRoute();
            if(!orbitDragging)hasProbe=!overHud&&TryPick(mouse,out probePoint,out probeAltitude,out probeGrade);
            if(Input.GetMouseButtonUp(1)&&dragging){
                dragging=false;
                if(!dragged&&!overHud&&TryPick(mouse,out MapPoint world)){
                    Inspect(world,WorldMap.NearestSite(world,Math.Max(.00018,zoom*.012)));
                    March();
                }
            }
        }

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

        // Keep the metre scale around soldiers and settlements. Raise the actual terrain
        // geometry at strategic distances so a 3 km peak reads across a 3,000 km map.
        static float DisplayRelief(float distance){
            return Mathf.SmoothStep(1,32,Mathf.InverseLerp(Mathf.Log10(DistantSettlements.Preload),2.35f,
                Mathf.Log10(distance)));
        }

        static bool Key(KeyCode a,KeyCode b){return Input.GetKey(a)||Input.GetKey(b);}
        static MapPoint ClampMap(MapPoint p){
            return new MapPoint(Math.Max(0,Math.Min(WorldMap.Width,p.East)),Math.Max(0,Math.Min(WorldMap.Depth,p.North)));
        }

        void RefreshWorld(){
            float nextRelief=DisplayRelief(zoom);
            bool reliefChanged=nextRelief!=reliefScale;
            if(reliefChanged){
                reliefScale=nextRelief;
                terrainRoot.localScale=new Vector3(1,reliefScale,1);
            }
            bool rebased=false;
            if(origin.Distance(focus)>(zoom<2?.19:75)){
                rebased=true;
                origin=focus;
                overviewRoot.localPosition=CloseWorld.Relative(new MapPoint(0,0),origin,0);
                Shader.SetGlobalVector("_WorldMapOrigin",new Vector4((float)origin.East,(float)origin.North,0,0));
            }
            bool terrainChanged=details.Update(focus,origin,zoom);
            Physics.SyncTransforms();
            if(rebased||reliefChanged||terrainChanged)RefreshRoute();
            Vector3 center=Relative(focus)+(followArmy&&zoom<.025f?Vector3.up*Metre*.95f:Vector3.zero);
            Vector3 at=center-Quaternion.Euler(CameraPitch,yaw,0)*Vector3.forward*zoom;
            MapPoint under=Geographic(at);
            if(WorldMap.Contains(under))at.y=Mathf.Max(at.y,TerrainHeight(under)+.36f*Metre);
            view.nearClipPlane=Mathf.Clamp(zoom*.012f,.085f*Metre,9);
            view.farClipPlane=Mathf.Clamp(zoom*8+2,4,6500);
            view.transform.SetPositionAndRotation(at,Quaternion.LookRotation(center-at));
            route.widthMultiplier=Mathf.Clamp(zoom*.0027f,.20f*Metre,2.8f);
            air.Update(at,WorldMap.Weather(focus.East,focus.North,campaign?.Day??0),zoom);
            MapPoint armyPoint=selectedHost==null?focus:campaign.DisplayPosition(selectedHost);
            float stridePhase=(float)((campaign?.ElapsedDays??0)*SecondsPerDay*8%10000);
            close.Update(focus,origin,zoom,selectedHost,armyPoint,stridePhase,view,terrainChanged||reliefChanged);
        }

        MapPoint Geographic(Vector3 local){return new MapPoint(origin.East+local.x,origin.North+local.z);}
        float TerrainHeight(MapPoint point){return details.HeightAt(point)*reliefScale;}
        Vector3 Relative(MapPoint point){return CloseWorld.Relative(point,origin,TerrainHeight(point));}

        bool TryPick(Vector3 screen,out MapPoint point){
            return TryPick(screen,out point,out _,out _);
        }

        bool TryPick(Vector3 screen,out MapPoint point,out float altitude,out float grade){
            Ray ray=view.ScreenPointToRay(screen);
            if(RaycastTerrain(ray,view.farClipPlane,out RaycastHit hit)){
                point=Geographic(hit.point);
                altitude=GroundAltitude(hit);
                grade=GroundGrade(hit);
                return WorldMap.Contains(point);
            }
            point=default;
            altitude=0;
            grade=0;
            return false;
        }

        float GroundAltitude(RaycastHit hit){return hit.point.y/(Metre*reliefScale);}

        float GroundGrade(RaycastHit hit){
            float horizontal=new Vector2(hit.normal.x,hit.normal.z).magnitude;
            return 100*horizontal/(Mathf.Max(.0001f,hit.normal.y)*reliefScale);
        }

        bool RaycastTerrain(Ray ray,float range,out RaycastHit hit){
            bool found=details.Raycast(ray,origin,range,out hit);
            if(overviewCollider.Raycast(ray,out RaycastHit overview,found?hit.distance:range)&&
                !details.CoversOverview(Geographic(overview.point))){
                hit=overview;
                return true;
            }
            return found;
        }

        void Inspect(MapPoint point,int site){inspected=point;selectedSite=site;status="";}
        void FlyTo(MapPoint point,float distance,bool follow=false){
            focusGoal=point;
            zoomGoal=distance;
            flying=true;
            followArmy=follow;
            manualPitch=null;
            orbitDragging=false;
        }
        void FocusSoldier(){
            if(selectedHost==null){status="Select one of your armies.";return;}
            FlyTo(campaign.DisplayPosition(selectedHost),MinZoom*1.7f,true);
        }
        void SkyView(){FlyTo(new MapPoint(623,397),1270);}
        void SelectArmy(Host army){selectedHost=army;status="";followArmy=false;RefreshRoute();}
        void March(){
            if(selectedHost==null){status="Select one of your armies.";return;}
            status=campaign.March(selectedHost,inspected)?"March ordered.":"Choose reachable ground.";
            RefreshRoute();
        }
        void TickCampaign(){
            int day=campaign.Day,territory=campaign.TerritoryRevision,dispatch=campaign.DispatchRevision;
            bool wasMarching=selectedHost!=null&&selectedHost.Marching;
            // The clock does not catch up after a suspended window or a lengthy frame.
            campaign.Elapse(Math.Min(Time.unscaledDeltaTime,.25)*ClockRates[clockRate]/SecondsPerDay);
            if(selectedHost!=null&&!campaign.Controls(selectedHost)){
                selectedHost=null;
                followArmy=false;
            }
            if((layer==Layer.Weather&&campaign.Day!=day)||
                (layer==Layer.Realms&&campaign.TerritoryRevision!=territory))Paint();
            if(campaign.DispatchRevision!=dispatch)status=campaign.Dispatches[0];
            if(wasMarching&&(selectedHost==null||!selectedHost.Marching))RefreshRoute();
        }

        void RefreshRoute(){
            if(route==null||details==null)return;
            nextRouteRefresh=Time.unscaledTime+.18f;
            if(selectedHost==null||!selectedHost.Marching){route.positionCount=0;return;}
            var vertices=new List<Vector3>();
            MapPoint point=campaign.DisplayPosition(selectedHost);
            float lift=Mathf.Clamp(zoom*.001f,.23f*Metre,.6f);
            vertices.Add(Relative(point)+Vector3.up*lift);
            for(int i=selectedHost.Waypoint;i<selectedHost.Route.Length;i++){
                MapPoint target=selectedHost.Route[i];
                int count=Mathf.Clamp((int)Math.Ceiling(point.Distance(target)/.5),1,160);
                for(int j=1;j<=count;j++)vertices.Add(Relative(point.Towards(target,(double)j/count))+Vector3.up*lift);
                point=target;
            }
            route.positionCount=vertices.Count;
            route.SetPositions(vertices.ToArray());
        }

        System.Collections.IEnumerator Smoke(){
            yield return null;
            MapPoint home=selectedHost.Position;
            var clearing=new MapPoint(710.35,206.83);
            Vector3 p=Relative(clearing);
            bool good=WorldMap.Sites.Length>=90&&overviewMesh.vertexCount==Columns*Rows&&
                terrainMaterial.shader.isSupported&&WorldMap.MetresPerMapUnit==2500&&
                overviewCollider.Raycast(new Ray(p+Vector3.up*10,Vector3.down),out RaycastHit hit,20)&&Mathf.Abs(hit.point.y-p.y)<.002f;
            good&=CheckTerrainRelief();
            focus=focusGoal=home;
            zoom=zoomGoal=MinZoom*1.7f;
            followArmy=true;
            RefreshWorld();
            yield return null;
            Vector3 local=Relative(home);
            float cameraMetres=Vector3.Distance(view.transform.position,local)/Metre;
            good&=reliefScale==1&&close.HasSoldier&&close.VisibleSettlements>=1&&details.LocalVertexCount==16641&&cameraMetres<14&&
                Mathf.Abs(SoldierRig.HeightMetres-1.82f)<.001f;
            good&=close.LoadedMedievalModels==9&&close.PlacedMedievalModels>=5&&terrainMaterial.GetTexture("_Cobblestone")!=null;
            good&=details.Raycast(new Ray(local+Vector3.up*.05f,Vector3.down),origin,.1f,out RaycastHit closeHit)&&
                Mathf.Abs(closeHit.point.y-local.y)<.001f;
            Debug.Log($"MIDDLE_EARTH_SCALE: {WorldMap.Sites.Length} places; {cameraMetres:F2} m camera; " +
                $"{details.LocalVertexCount} near vertices; soldier {close.HasSoldier}; settlements {close.VisibleSettlements}; " +
                $"assets {close.LoadedMedievalModels}/{close.PlacedMedievalModels}; scale checks {good}");
            good&=CheckCameraOrbit(home);
            good&=CheckSettlementGrounding(home);
            good&=CheckSettlementLod(home);
            var footsteps=new MapPoint(home.East+2.5*WorldMap.HeightScale,home.North+1.0*WorldMap.HeightScale);
            good&=campaign.March(selectedHost,footsteps);
            campaign.Advance();
            good&=selectedHost.Position.Distance(footsteps)<.1*WorldMap.HeightScale;
            zoom=zoomGoal=1270;
            RefreshWorld();
            good&=!close.HasSoldier&&!details.LocalVisible&&campaign.March(selectedHost,clearing);
            while(campaign.Day<4&&selectedHost.Marching)campaign.Advance();
            SetLayer(Layer.Weather);
            good&=selectedHost.Position.Distance(clearing)<.01&&!campaign.March(selectedHost,new MapPoint(50,350));
            good&=CheckVictoryContinuation();
            good&=CheckFactionStarts();
            good&=CheckContinuousClock();
            if(good)Debug.Log("MIDDLE_EARTH_SMOKE_PASS");
            else Debug.LogError("Middle-earth camera, terrain, or campaign smoke check failed.");
            Application.Quit(good?0:1);
        }

        bool CheckSettlementGrounding(MapPoint home){
            int haysend=Array.FindIndex(WorldMap.Sites,site=>site.Name=="Haysend");
            if(haysend<0)return false;
            bool grounded=true;
            float worst=0;
            followArmy=false;
            foreach(int site in new[]{haysend,WorldMap.MinasTirith}){
                focus=focusGoal=WorldMap.Position(site);
                foreach(float distance in new[]{1.65f,.39f,.008f,.39f,1.65f}){
                    zoom=zoomGoal=distance;
                    RefreshWorld();
                    grounded&=close.CheckGrounding(site,out float error)&&reliefScale==1;
                    worst=Mathf.Max(worst,error);
                }
            }
            focus=focusGoal=home;
            followArmy=true;
            zoom=zoomGoal=MinZoom*1.7f;
            RefreshWorld();
            Debug.Log($"MIDDLE_EARTH_FOUNDATIONS: Haysend and Minas Tirith through terrain detail changes; " +
                $"largest ground sample error {worst:F3} m; grounded {grounded}");
            return grounded;
        }

        bool CheckSettlementLod(MapPoint home){
            int haysend=Array.FindIndex(WorldMap.Sites,site=>site.Name=="Haysend");
            if(haysend<0)return false;
            focus=focusGoal=WorldMap.Position(haysend);
            followArmy=false;
            var distances=new[]{MaxZoom,1270,40,2.2f,1.72f,1.18f,.64f,.21f,.008f};
            bool continuous=close.DistantSiteCount==WorldMap.Sites.Length&&
                close.DistantBatchCount==(WorldMap.Sites.Length+127)/128;
            float previous=0;
            for(int i=0;i<distances.Length;i++){
                zoom=zoomGoal=distances[i];
                RefreshWorld();
                continuous&=close.CheckSettlementLod(haysend,out float detail)&&detail>=previous;
                if(i<4)continuous&=detail==0;
                else if(i<7)continuous&=detail>0&&detail<1;
                else continuous&=detail==1;
                previous=detail;
            }
            zoom=zoomGoal=1.18f;
            RefreshWorld();
            continuous&=close.CheckSettlementLod(haysend,out float departing)&&departing>0&&departing<1;
            zoom=zoomGoal=1270;
            RefreshWorld();
            continuous&=close.CheckSettlementLod(haysend,out float distant)&&distant==0&&close.VisibleSettlements==0;
            focus=focusGoal=home;
            followArmy=true;
            zoom=zoomGoal=MinZoom*1.7f;
            RefreshWorld();
            Debug.Log($"MIDDLE_EARTH_SETTLEMENT_LOD: {close.DistantSiteCount} sites in {close.DistantBatchCount} distant batch; " +
                $"overlap in both directions; continuous {continuous}");
            return continuous;
        }

        bool CheckTerrainRelief(){
            var crest=new MapPoint(510,604);
            var valley=new MapPoint(600,604);
            Vector3 peak=Relative(crest),low=Relative(valley);
            bool hits=RaycastTerrain(new Ray(peak+Vector3.up*8,Vector3.down),16,out RaycastHit crestHit);
            hits&=RaycastTerrain(new Ray(low+Vector3.up*8,Vector3.down),16,out RaycastHit valleyHit);
            float range=GroundAltitude(crestHit)-GroundAltitude(valleyHit);
            bool geometry=hits&&range>1500&&Mathf.Abs(GroundAltitude(crestHit)-(float)WorldMap.Sample(crest).Altitude)<1&&
                crestHit.point.y-valleyHit.point.y>15&&GroundGrade(crestHit)>.1f&&GroundGrade(crestHit)<20;
            var west=new MapPoint(427,604);
            double uphill=TerrainRoutes.MovementCost(valley,crest),downhill=TerrainRoutes.MovementCost(crest,valley);
            double crossRange=TerrainRoutes.MovementCost(west,valley);
            bool marching=uphill>downhill&&crossRange>west.Distance(valley)*1.5;
            Debug.Log($"MIDDLE_EARTH_RELIEF: {range:F0} m peak-to-valley; display {reliefScale:F0}x; " +
                $"slope {GroundGrade(crestHit):F2}%; geometry {geometry}; slope-aware marching {marching}");
            return geometry&&marching;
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
            MapPoint under=Geographic(view.transform.position);
            bool clearsTerrain=view.transform.position.y>=TerrainHeight(under)+.35f*Metre;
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
            while(match.Day<25&&!match.Won&&!match.Lost){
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
            while(match.Day<26)match.Advance();
            bool continued=match.Won&&match.OutcomeDay==victory&&match.Day==26&&guard.Position.Distance(target)<.00005;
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
            MapPoint partial=game.DisplayPosition(host);
            double elapsed=game.ElapsedDays;
            valid&=game.Day==0&&host.Marching&&partial.Distance(start)>1&&partial.Distance(target)>1&&
                partial.Distance(partitioned.DisplayPosition(other))<.00001;
            game.Elapse(0);
            valid&=game.ElapsedDays==elapsed&&game.DisplayPosition(host).Distance(partial)<.00001;
            for(int i=0;i<40&&!game.Won;i++)game.Elapse(.025);
            valid&=game.Won&&game.Owner(game.Player.Target)==game.Player.Id&&game.ElapsedDays<1;
            game.Elapse(2);
            valid&=game.Day>=2&&game.Won&&game.Treasury>game.Player.Treasury;
            Debug.Log($"MIDDLE_EARTH_CLOCK: same-day movement, arrival, pause, frame-independent ticks and free play {valid}");
            return valid;
        }

        void OnGUI(){
            if(view==null)return;
            Styles();
            if(choosingFaction){DrawFactionMenu();return;}
            LayoutHud();
            DrawMapLabels();
            DrawToolbar();
            DrawArmy();
            DrawElevation();
            if(atlasOpen)DrawAtlas();
            if(help)DrawHelp();
        }

        void LayoutHud(){
            float w=Screen.width,h=Screen.height;
            toolbarRect=new Rect(16,14,Mathf.Max(1,w-32),68);
            armyRect=new Rect(Mathf.Max(14,(w-662)*.5f),h-100,Mathf.Min(662,w-28),86);
            atlasRect=new Rect(16,91,Mathf.Min(364,w-32),Mathf.Max(140,h-213));
            detailRect=new Rect(16,98,Mathf.Min(264,w*.28f),88);
        }
        bool OverHud(Vector2 point){
            return toolbarRect.Contains(point)||armyRect.Contains(point)||(atlasOpen&&atlasRect.Contains(point))||
                (!atlasOpen&&detailRect.Contains(point))||(help&&HelpRect().Contains(point));
        }

        void DrawMapLabels(){
            occupied.Clear();
            float nearOpacity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.11f,zoom));
            if(labels&&nearOpacity>0){
                float smallPlaceOpacity=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(110,180,zoom));
                for(int order=0;order<3;order++){
                    for(int i=0;i<WorldMap.Sites.Length;i++){
                        Site place=WorldMap.Sites[i];
                        int priority=i==selectedSite?0:i<23||place.Size==PlaceSize.City||place.Size==PlaceSize.Fort?1:2;
                        float opacity=nearOpacity*(priority==2?smallPlaceOpacity:1);
                        if(priority!=order||opacity<=.025f)continue;
                        MapPoint point=WorldMap.Position(i);
                        if(i!=selectedSite&&point.Distance(focus)>zoom*2.2+.18)continue;
                        DrawPin(i,point,i==selectedSite,opacity);
                    }
                }
            }
            if(zoom>.075f){
                foreach(Host host in campaign.Hosts){
                    MapPoint p=campaign.DisplayPosition(host);
                    bool owned=campaign.Controls(host);
                    if(!owned&&zoom>120)continue;
                    if(!Project(p,Mathf.Clamp(zoom*.019f,.028f,6),out Vector2 at)||OverHud(at))continue;
                    float size=host==selectedHost?13:owned?10:7;
                    Rect sign=new Rect(at.x-size*.5f,at.y-size*.5f,size,size);
                    Tinted(sign,host==selectedHost?Gold:FactionTint(host.Realm));
                    if(owned&&Clicked(sign,0)){SelectArmy(host);Event.current.Use();}
                }
            }
            if(selectedSite<0&&Project(inspected,Mathf.Clamp(zoom*.0017f,.35f*Metre,.32f),out Vector2 cross)&&!OverHud(cross)){
                Tinted(new Rect(cross.x-6,cross.y-1,13,2),Gold);
                Tinted(new Rect(cross.x-1,cross.y-6,2,13),Gold);
            }
            Event ev=Event.current;
            if(ev.type==EventType.MouseDown&&ev.button==0&&!OverHud(ev.mousePosition)&&
                TryPick(new Vector3(ev.mousePosition.x,Screen.height-ev.mousePosition.y),out MapPoint ground)){
                Inspect(ground,WorldMap.NearestSite(ground,Mathf.Clamp(zoom*.014f,.0003f,3)));
                ev.Use();
            }
        }

        bool Project(MapPoint point,float lift,out Vector2 at){
            Vector3 pixel=view.WorldToScreenPoint(Relative(point)+Vector3.up*lift);
            at=new Vector2(pixel.x,Screen.height-pixel.y);
            return pixel.z>0&&at.x>8&&at.x<Screen.width-8&&at.y>8&&at.y<Screen.height-8;
        }
        void DrawPin(int index,MapPoint point,bool focusPin,float opacity){
            if(!Project(point,Mathf.Clamp(zoom*.0043f,.34f*Metre,.65f),out Vector2 at)||OverHud(at))return;
            string name=WorldMap.Sites[index].Name;
            float width=placeLabel.CalcSize(new GUIContent(name)).x;
            Rect tag=new Rect(at.x+7,at.y-8,width+10,18);
            foreach(Rect existing in occupied)if(existing.Overlaps(tag)&&!focusPin)return;
            Color pin=focusPin?Gold:FactionTint(campaign.Owner(index));
            pin.a*=opacity;
            Tinted(new Rect(at.x-2,at.y-2,5,5),pin);
            GUI.color=new Color(1,1,1,opacity);
            GUI.DrawTexture(tag,chip);
            GUI.Label(new Rect(tag.x+4,tag.y,tag.width-6,tag.height),name,placeLabel);
            GUI.color=Color.white;
            occupied.Add(tag);
            if(Clicked(new Rect(at.x-5,at.y-7,width+20,16),0)){
                Inspect(point,index);
                Event.current.Use();
            }
        }

        void DrawToolbar(){
            float w=Screen.width;
            Panel(toolbarRect);
            GUI.Label(new Rect(31,20,230,34),"MIDDLE-EARTH",title);
            int minute=(int)((campaign.ElapsedDays-campaign.Day)*1440);
            GUI.Label(new Rect(33,52,249,20),
                $"{campaign.Player.Name}  /  DAY {campaign.Day+1}  ·  {minute/60:00}:{minute%60:00}",small);
            float gap=5;
            float item=Mathf.Clamp((w-275)/5,47,82);
            float left=Mathf.Max(w<640?173:232,(w-(item*5+gap*4))*.5f);
            for(int i=0;i<3;i++)if(Button(new Rect(left+i*(item+gap),35,item,31),((Layer)i).ToString(),layer==(Layer)i))SetLayer((Layer)i);
            if(Button(new Rect(left+3*(item+gap),35,item,31),"Atlas",atlasOpen)){atlasOpen=!atlasOpen;help=false;}
            if(Button(new Rect(left+4*(item+gap),35,item,31),"Sky"))SkyView();
            if(w>=760){
                GUI.Label(new Rect(w-202,28,100,38),campaign.Treasury+" silver",center);
                if(Button(new Rect(w-94,35,53,31),"?",help)){help=!help;atlasOpen=false;}
            }
            if(!atlasOpen&&detailRect.width>=172){
                Panel(detailRect);
                Site site=selectedSite<0?null:WorldMap.Sites[selectedSite];
                Land ground=WorldMap.Sample(inspected);
                Conditions weather=WorldMap.Weather(inspected.East,inspected.North,campaign.Day);
                GUI.Label(new Rect(detailRect.x+12,detailRect.y+6,detailRect.width-22,26),site?.Name??"Selected ground",section);
                GUI.Label(new Rect(detailRect.x+12,detailRect.y+34,detailRect.width-22,22),
                    $"{details.HeightAt(inspected)/Metre:0} m   ·   {ground.Biome}   ·   {weather.Temperature:0} °C",small);
                GUI.Label(new Rect(detailRect.x+12,detailRect.y+57,detailRect.width-22,18),
                    site==null?weather.Sky.ToString():site.Region+"  ·  "+RealmName(campaign.Owner(selectedSite)),small);
            }
        }

        void DrawArmy(){
            Panel(armyRect);
            float x=armyRect.x+12,y=armyRect.y+9,w=armyRect.width;
            float rateWidth=Mathf.Clamp(w*.06f,26,39),pauseWidth=Mathf.Clamp(w*.12f,45,63);
            float clockWidth=pauseWidth+ClockRates.Length*(rateWidth+4);
            float clockX=armyRect.xMax-12-clockWidth;
            float armyWidth=Mathf.Clamp((clockX-x-12)*.5f,48,164);
            float cursor=x;
            foreach(Host host in campaign.Hosts){
                if(!campaign.Controls(host))continue;
                if(Button(new Rect(cursor,y,armyWidth,25),host.Name+"   "+host.Strength,host==selectedHost))SelectArmy(host);
                cursor+=armyWidth+5;
            }
            if(Button(new Rect(clockX,y,pauseWidth,25),clockPaused?"Resume":"Pause",clockPaused))clockPaused=!clockPaused;
            for(int i=0;i<ClockRates.Length;i++){
                float rateX=clockX+pauseWidth+4+i*(rateWidth+4);
                if(Button(new Rect(rateX,y,rateWidth,25),ClockLabels[i],i==clockRate))clockRate=i;
            }
            if(selectedHost!=null){
                GUI.Label(new Rect(x,y+32,103,20),selectedHost.Provisions+"/16 supplies",small);
                if(Button(new Rect(x+104,y+30,88,25),"Soldier [F]",followArmy))FocusSoldier();
                if(selectedHost.Marching){
                    if(Button(new Rect(x+197,y+30,52,25),"Halt")){campaign.Halt(selectedHost);RefreshRoute();}
                }else if(campaign.CanRecruit(selectedHost)){
                    if(Button(new Rect(x+197,y+30,114,25),"Reinforce · 6"))campaign.Recruit(selectedHost);
                }
            }
            string scale=zoom*WorldMap.MetresPerMapUnit<1000?
                $"{zoom*WorldMap.MetresPerMapUnit:0.#} m camera":$"{zoom*WorldMap.MetresPerMapUnit/1000:0.#} km camera";
            GUI.Label(new Rect(armyRect.xMax-117,y+35,108,20),scale,small);
            string outcome=campaign.OutcomeDay<0?"":(campaign.Won?"Victory":"Defeat")+$" on day {campaign.OutcomeDay+1} · Free play";
            string feedback=string.IsNullOrEmpty(status)?
                (outcome.Length>0?outcome:"Right-click to march  ·  Middle-drag to orbit  ·  Scroll to zoom"):status;
            GUI.Label(new Rect(x,armyRect.yMax-21,w-18,18),feedback,small);
            if(outcome.Length>0)GUI.Label(new Rect(Screen.width-198,83,187,20),outcome,small);
        }

        void DrawElevation(){
            if(!hasProbe)return;
            var rect=new Rect(Screen.width-244,Screen.height-51,227,34);
            if(rect.Overlaps(armyRect))rect.y=armyRect.y-45;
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
                    FlyTo(p,site.Size==PlaceSize.City?.55f:.28f);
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
                "Middle-drag left or right to orbit and up or down to tilt.\nScroll to zoom. Hover over terrain for elevation.\nWASD pans  ·  Right-click marches  ·  F follows a soldier\nHome shows the map  ·  Space pauses or resumes time.",body);
            GUI.Label(new Rect(rect.x+14,rect.y+86,410,40),campaign.Player.Objective,body);
            if(Button(new Rect(rect.x+14,rect.y+132,134,29),"New campaign"))OpenFactionMenu();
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
            details?.Dispose();
            close?.Dispose();
            foreach(UnityEngine.Object asset in new UnityEngine.Object[]{overviewMesh,terrainMaterial,sceneryMaterial,
                unitMaterial,skyMaterial,routeMaterial,shadowMaterial,precipitationMaterial,panel,chip,selected,hover,edge})
                if(asset!=null)Destroy(asset);
        }
    }
}
