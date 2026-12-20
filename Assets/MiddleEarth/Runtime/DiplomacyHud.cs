using System.Collections.Generic;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class CampaignView {
        bool diplomacyOpen;
        Realm envoyRealm;
        Vector2 realmScroll;
        const float CounterZoom=.12f;
        readonly List<ArmyContact> contacts=new List<ArmyContact>();
        readonly List<Rect> contactRects=new List<Rect>();

        struct ArmyContact {
            public Host Army;
            public Battalion Brigade;
            public Vector2 Anchor;
            public int Strength;
            public bool Combined;
        }

        static readonly string[] StandingNames={"Own","Allied","Friendly","Neutral","At war"};
        static readonly string[] Marks={"O","A","+","~","X"};
        static readonly Color32[] StandingColors={
            new Color32(105,203,246,255),new Color32(112,211,145,255),new Color32(175,213,101,255),
            new Color32(222,198,150,255),new Color32(251,114,95,255)
        };
        Standing FromPlayer(Realm realm)=>campaign.Relations(campaign.Player.Id,realm);
        Color StandingTint(Realm realm)=>StandingColors[(int)FromPlayer(realm)];
        string RelationName(Realm realm)=>StandingNames[(int)FromPlayer(realm)];

        Rect EmbassyRect()=>new Rect(16,91,Mathf.Min(350,Screen.width-32),Mathf.Max(220,
            Mathf.Min(510,(battalionRect.width>0?battalionRect.y:armyRect.y)-99)));
        Rect LegendRect()=>new Rect(Screen.width-333,91,317,25);
        bool ShowLegend=>zoom>=CounterZoom&&Screen.width>=760&&!help&&!atlasOpen;

        void OpenDiplomacy(Realm preferred=Realm.Wild){
            if(preferred!=Realm.Wild&&preferred!=campaign.Player.Id)envoyRealm=preferred;
            if(envoyRealm==Realm.Wild||envoyRealm==campaign.Player.Id){
                envoyRealm=campaign.Owner(campaign.Player.Target);
                if(envoyRealm==Realm.Wild||envoyRealm==campaign.Player.Id){
                    foreach(Faction faction in Factions.Roster)if(faction.Id!=campaign.Player.Id){envoyRealm=faction.Id;break;}
                }
            }
            diplomacyOpen=true;
            logisticsOpen=false;
            showCompanies=atlasOpen=help=false;
            CancelFieldGesture();
            orbitDragging=dragging=false;
        }

        void DrawDiplomacy(){
            Rect box=EmbassyRect();
            Panel(box);
            float x=box.x+10,w=box.width-20;
            GUI.Label(new Rect(x,box.y+6,w-60,24),"Diplomacy",section);
            if(Button(new Rect(box.xMax-63,box.y+6,53,24),"Close")){diplomacyOpen=false;return;}
            float listHeight=Mathf.Max(48,box.height-174);
            var list=new Rect(x,box.y+36,w,listHeight);
            var inner=new Rect(0,0,w-17,(Factions.Roster.Count-1)*25);
            realmScroll=GUI.BeginScrollView(list,realmScroll,inner);
            int i=0;
            foreach(var faction in Factions.Roster){
                if(faction.Id==campaign.Player.Id)continue;
                var row=new Rect(0,i++*25,inner.width,24);
                if(GUI.Button(row,GUIContent.none,envoyRealm==faction.Id?active:flat))envoyRealm=faction.Id;
                Tinted(new Rect(0,row.y,3,row.height),StandingTint(faction.Id));
                GUI.Label(new Rect(8,row.y+2,row.width-77,20),faction.Name,small);
                GUI.Label(new Rect(row.width-67,row.y+2,66,20),RelationName(faction.Id),small);
            }
            GUI.EndScrollView();
            float y=list.yMax+6;
            var realm=Factions.Get(envoyRealm);
            Standing standing=FromPlayer(envoyRealm);
            Tinted(new Rect(x,y,3,41),StandingTint(envoyRealm));
            GUI.Label(new Rect(x+8,y,w-12,23),realm.Name,section);
            string effect=standing switch{
                Standing.AtWar=>"Armies fight and can capture settlements.",
                Standing.Allied=>"Armies share settlement supplies.",
                Standing.Friendly=>"Peaceful relations. An alliance is available.",
                _=>"Armies can pass without fighting."
            };
            GUI.Label(new Rect(x+8,y+24,w-12,19),RelationName(envoyRealm)+"   /   "+effect,small);
            TreatyAction next=standing switch{
                Standing.AtWar=>TreatyAction.Peace,Standing.Neutral=>TreatyAction.Envoy,
                Standing.Friendly=>TreatyAction.Alliance,_=>TreatyAction.EndAlliance
            };
            string label=next switch{
                TreatyAction.Peace=>"Sign peace",TreatyAction.Envoy=>"Send envoy",
                TreatyAction.Alliance=>"Form alliance",_=>"End alliance"
            };
            int cost=Campaign.TreatyCost(next);
            float wide=standing==Standing.AtWar?w:w*.61f;
            DrawTreatyButton(new Rect(x,y+47,wide,28),next,label+(cost>0?"  /  "+cost+" silver":""));
            if(standing!=Standing.AtWar)DrawTreatyButton(new Rect(x+wide+4,y+47,w-wide-4,28),TreatyAction.DeclareWar,"Declare war");
            GUI.Label(new Rect(x,y+81,w,20),"Treasury   "+campaign.Treasury+" silver",small);
        }

        void DrawTreatyButton(Rect box,TreatyAction action,string label){
            bool previous=GUI.enabled;
            GUI.enabled=previous&&campaign.CanNegotiate(envoyRealm,action);
            if(Button(box,label)&&campaign.Negotiate(envoyRealm,action))status=campaign.Dispatches[0];
            GUI.enabled=previous;
        }

        void DrawRelationLegend(){
            Rect box=LegendRect();
            Tinted(box,Ink);
            float x=box.x+6;
            for(int i=0;i<StandingNames.Length;i++){
                Tinted(new Rect(x,box.y+5,3,15),StandingColors[i]);
                GUI.Label(new Rect(x+4,box.y+2,12,20),Marks[i],small);
                GUI.Label(new Rect(x+16,box.y+2,50,21),StandingNames[i],small);
                x+=61;
            }
        }

        void AddContact(Host army,Battalion brigade,MapPoint point,int strength,int first){
            if(strength<=0||!Project(point,Mathf.Clamp(zoom*.003f,.3f*Metre,.3f),out Vector2 anchor))return;
            for(int i=first;i<contacts.Count;i++){
                ArmyContact previous=contacts[i];
                if((anchor-previous.Anchor).sqrMagnitude>16*16)continue;
                previous.Strength+=strength;
                previous.Combined=true;
                contacts[i]=previous;
                return;
            }
            contacts.Add(new ArmyContact{Army=army,Brigade=brigade,Anchor=anchor,Strength=strength});
        }

        bool CoveredByMapHud(Rect rect){
            return logisticsOpen&&rect.Overlaps(LogisticsRect())||rect.Overlaps(toolbarRect)||rect.Overlaps(armyRect)||rect.Overlaps(battalionRect)||
                (diplomacyOpen?rect.Overlaps(EmbassyRect()):!atlasOpen&&rect.Overlaps(detailRect))||
                atlasOpen&&rect.Overlaps(atlasRect)||showCompanies&&rect.Overlaps(ArmySheetRect())||
                ShowLegend&&rect.Overlaps(LegendRect())||ShowRelief&&rect.Overlaps(ReliefRect())||
                help&&rect.Overlaps(HelpRect());
        }

        Rect PlaceCounter(Vector2 anchor){
            const int w=45,h=20;
            // Keep co-located armies independently clickable, with a leader line back to each map position.
            for(int ring=0;ring<=10;ring++){
                for(int row=-ring;row<=ring;row++)for(int col=-ring;col<=ring;col++){
                    if(Mathf.Max(Mathf.Abs(row),Mathf.Abs(col))!=ring)continue;
                    var rect=new Rect(Mathf.Clamp(anchor.x-w*.5f+col*(w+2),3,Screen.width-w-3),
                        Mathf.Clamp(anchor.y-h-4+row*(h+2),3,Screen.height-h-3),w,h);
                    if(CoveredByMapHud(rect)||contactRects.Exists(old=>old.Overlaps(rect))||OverlapsMapLabel(rect))continue;
                    return rect;
                }
            }
            return default;
        }

        void BuildContacts(){
            contacts.Clear();
            contactRects.Clear();
            foreach(Host army in campaign.Hosts){
                int first=contacts.Count;
                AddContact(army,null,army.Position,army.Units.RalliedStrength,first);
                foreach(var unit in army.Units.Battalions)
                    if(unit.Order!=null)AddContact(army,unit,unit.Order.Position,unit.Strength,first);
            }
            foreach(var contact in contacts)contactRects.Add(PlaceCounter(contact.Anchor));
        }

        void DrawStrategicContacts(){
            BuildContacts();
            int hovered=-1;
            for(int i=0;i<contacts.Count;i++){
                ArmyContact contact=contacts[i];
                Rect rect=contactRects[i];
                if(rect.width<=0)continue;
                Color tint=StandingTint(contact.Army.Realm);
                Vector2 end=new Vector2(Mathf.Clamp(contact.Anchor.x,rect.x,rect.xMax),Mathf.Clamp(contact.Anchor.y,rect.y,rect.yMax));
                if(Event.current.type==EventType.Repaint&&(end-contact.Anchor).sqrMagnitude>4)
                    DrawHudEdge(contact.Anchor,end,new Color(tint.r,tint.g,tint.b,.68f));
            }
            for(int i=0;i<contacts.Count;i++){
                ArmyContact contact=contacts[i];
                Rect rect=contactRects[i];
                if(rect.width<=0)continue;
                Host army=contact.Army;
                Standing relation=FromPlayer(army.Realm);
                Color tint=StandingColors[(int)relation];
                bool chosen=army==selectedHost&&(contact.Brigade==null||contact.Combined||pickedBattalions.Contains(contact.Brigade));
                Tinted(rect,chosen?Gold:tint);
                Tinted(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),Ink);
                Tinted(new Rect(rect.x+2,rect.y+2,3,rect.height-4),tint);
                GUI.Label(new Rect(rect.x+6,rect.y,rect.width-6,rect.height),Marks[(int)relation]+" "+contact.Strength,center);
                occupied.Add(rect);
                if(!rect.Contains(Event.current.mousePosition))continue;
                hovered=i;
                if(!Clicked(rect,0)||placingOrder)continue;
                if(campaign.Controls(army)){
                    SelectArmy(army);
                    if(contact.Brigade!=null&&!contact.Combined)PickBattalion(army,contact.Brigade,false,false);
                    else ClearFieldSelection();
                }else OpenDiplomacy(army.Realm);
                Event.current.Use();
            }
            if(hovered>=0){
                ArmyContact contact=contacts[hovered];
                string description=contact.Army.Name+(contact.Brigade!=null&&!contact.Combined?"  #"+contact.Brigade.Number:"")+
                    "   /   "+RelationName(contact.Army.Realm)+"   /   "+contact.Strength+" troops";
                DrawContactTip(contactRects[hovered],description);
            }
        }

        bool CheckDiplomacyAndCounters(){
            var match=new Campaign(Realm.Gondor);
            Host guard=match.Hosts[0],raid=null;
            foreach(Host army in match.Hosts)if(army.Realm==Realm.Mordor&&army.Name=="Black Gate Host")raid=army;
            int purse=match.Treasury;
            match.ElapseSeconds(1);
            bool good=raid!=null&&raid.Marching&&match.Negotiate(Realm.Mordor,TreatyAction.Peace)&&!raid.Marching&&
                match.Treasury==purse-6&&!match.Negotiate(Realm.Mordor,TreatyAction.Peace)&&
                match.Relations(Realm.Mordor,Realm.Gondor)==Standing.Neutral;
            guard.Position=WorldMap.Position(WorldMap.BlackGate);
            int strength=guard.Strength;
            var near=new MapPoint(guard.Position.East+.001,guard.Position.North);
            good&=match.March(guard,near);
            match.ElapseSeconds(100);
            good&=match.Owner(WorldMap.BlackGate)==Realm.Mordor&&guard.Strength==strength;
            good&=match.Negotiate(Realm.Mordor,TreatyAction.Envoy)&&match.Negotiate(Realm.Mordor,TreatyAction.Alliance)&&
                match.Relations(Realm.Mordor,Realm.Gondor)==Standing.Allied&&
                match.Negotiate(Realm.Mordor,TreatyAction.EndAlliance)&&match.Negotiate(Realm.Mordor,TreatyAction.DeclareWar)&&
                match.Relations(Realm.Gondor,Realm.Mordor)==Standing.AtWar;
            var home=focus;
            float previous=zoom;
            zoom=zoomGoal=MaxZoom;
            focus=focusGoal=FirstView;
            RefreshWorld();
            LayoutHud();
            occupied.Clear();
            int[] landmarks={WorldMap.MinasTirith,WorldMap.Osgiliath,WorldMap.BlackGate,WorldMap.BaradDur};
            foreach(int site in landmarks){
                if(Project(WorldMap.Position(site),.65f,out Vector2 anchor)&&
                    TryPlaceSettlementLabel(anchor,108,21,3,out Rect box))occupied.Add(box);
            }
            bool named=occupied.Count==landmarks.Length;
            BuildContacts();
            int own=0,enemy=0,total=0;
            for(int i=0;i<contacts.Count;i++){
                if(contactRects[i].width<=0){good=false;continue;}
                if(OverlapsMapLabel(contactRects[i]))good=false;
                for(int j=0;j<i;j++)if(contactRects[i].Overlaps(contactRects[j]))good=false;
                Standing relation=FromPlayer(contacts[i].Army.Realm);
                if(relation==Standing.Own)own++;
                if(relation==Standing.AtWar)enemy++;
                total+=contacts[i].Strength;
            }
            good&=named&&own>=2&&enemy>0&&total>0;
            Debug.Log($"LORDS_OF_IRON_SKY_LABELS: {occupied.Count}/{landmarks.Length} landmark positions reserved at maximum zoom");
            occupied.Clear();
            zoom=zoomGoal=previous;
            focus=focusGoal=home;
            RefreshWorld();
            LayoutHud();
            Debug.Log($"MIDDLE_EARTH_DIPLOMACY: treaty effects and max-zoom counters {good}; {own} own and {enemy} enemy counters");
            return good;
        }

        void DrawContactTip(Rect rect,string description){
            float width=small.CalcSize(new GUIContent(description)).x+16;
            Rect label=new Rect(Mathf.Clamp(rect.center.x-width*.5f,3,Screen.width-width-3),rect.y>110?rect.y-23:rect.yMax+2,width,21);
            Tinted(label,Ink);
            GUI.Label(new Rect(label.x+7,label.y+2,width-12,18),description,small);
            occupied.Add(label);
        }
    }
}
