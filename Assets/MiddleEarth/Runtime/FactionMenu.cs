using System;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class CampaignView {
        static readonly string[] FactionFilters={"All","Men","Elves","Dwarves","Hobbits","Forest & North","Shadow"};
        bool choosingFaction=true;
        Realm menuFaction=Realm.Gondor;
        int factionFilter;
        string factionSearch="";
        Vector2 factionScroll;
        GUIStyle factionTitle;

        internal static Color FactionTint(Realm realm){
            uint hex=realm==Realm.Wild?0x85847Au:Factions.Get(realm).Tint;
            return new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
        }

        void OpenFactionMenu(){
            choosingFaction=true;
            menuFaction=campaign.Player.Id;
            factionFilter=0;
            factionSearch="";
            factionScroll=Vector2.zero;
            help=atlasOpen=false;
        }

        void BeginCampaign(Realm realm){
            campaign=new Campaign(realm);
            close.Interior=-1;
            ResetLogistics();
            diplomacyOpen=false;envoyRealm=Realm.Wild;realmScroll=Vector2.zero;
            selectedHost=campaign.Hosts[0];
            selectedSite=campaign.Player.Home;
            inspected=focus=focusGoal=WorldMap.Position(selectedSite);
            SyncBattalions(selectedHost);
            CancelFieldGesture();
            focus=focusGoal=selectedHost.Position;
            zoom=zoomGoal=.055f;
            yaw=0;
            manualPitch=39;
            followArmy=flying=dragging=dragged=orbitDragging=hasProbe=false;
            clockPaused=false;
            clockRate=NormalClockIndex;
            choosingFaction=help=atlasOpen=false;
            search="";
            status="Click a brigade or drag across formations to select. Right-click ground to move.";
            atlasScroll=Vector2.zero;
            layer=Layer.Terrain;
            Paint();
            RefreshWorld();
            RefreshRoute();
        }

        void DrawFactionMenu(){
            if(factionTitle==null)factionTitle=new GUIStyle(title){fontSize=27};
            float width=Mathf.Min(920,Screen.width-30),height=Mathf.Min(650,Screen.height-26);
            var bounds=new Rect((Screen.width-width)*.5f,(Screen.height-height)*.5f,width,height);
            Tinted(new Rect(0,0,Screen.width,Screen.height),new Color(.021f,.033f,.038f,.57f));
            Panel(bounds);
            float x=bounds.x+20,y=bounds.y+15,w=bounds.width-40;
            GUI.Label(new Rect(x,y,w,36),"CHOOSE YOUR FACTION",factionTitle);
            GUI.Label(new Rect(x,y+39,w,19),"LORDS OF IRON  /  WAR OF THE RING",small);

            float filterWidth=(w-5*(FactionFilters.Length-1))/FactionFilters.Length;
            for(int i=0;i<FactionFilters.Length;i++){
                var tab=new Rect(x+i*(filterWidth+5),y+67,filterWidth,29);
                if(Button(tab,FactionFilters[i],factionFilter==i)){
                    factionFilter=i;
                    factionScroll=Vector2.zero;
                    if(!MatchesFaction(Factions.Get(menuFaction)))SelectFirstFaction();
                }
            }
            GUI.Label(new Rect(x,y+105,100,22),"Find a faction",small);
            string query=GUI.TextField(new Rect(x+100,y+104,w-100,24),factionSearch);
            if(query!=factionSearch){
                factionSearch=query;
                factionScroll=Vector2.zero;
                if(!MatchesFaction(Factions.Get(menuFaction)))SelectFirstFaction();
            }

            float contentY=y+140,contentHeight=bounds.yMax-contentY-59;
            float listWidth=Mathf.Round(w*.53f);
            DrawFactionList(new Rect(x,contentY,listWidth,contentHeight));
            var detail=new Rect(x+listWidth+15,contentY,w-listWidth-15,contentHeight);
            bool matching=MatchesFaction(Factions.Get(menuFaction));
            if(matching)DrawFactionDetails(detail,Factions.Get(menuFaction));
            else GUI.Label(detail,"Clear your search or choose a different group.",body);
            float footer=bounds.yMax-42;
            if(campaign!=null&&Button(new Rect(x,footer,109,28),"Back to battle"))choosingFaction=false;
            if(System.IO.File.Exists(ReadableSavePath)&&Button(new Rect(x+117,footer,143,28),"Load saved campaign"))LoadCampaign();
            if(!matching)return;
            float actionWidth=Mathf.Min(188,w*.48f);
            if(Button(new Rect(x+w-actionWidth,footer,actionWidth,28),
                campaign==null?"Start campaign":"Start new campaign",true)){
                BeginCampaign(menuFaction);
                campaign.SeedOpeningSupplies();
                if(campaign.Relief==ReliefResult.Active){
                    clockPaused=true;
                    FlyTo(selectedHost.Position,26);
                    status="Assign an escort and reinforce the guard before resuming.";
                    return;
                }
                foreach(SupplyConvoy convoy in campaign.Convoys)
                    if(convoy.Realm==campaign.Player.Id){
                        status="A convoy is leaving your capital. Open Supply [L] to assign an escort.";
                        break;
                    }
            }
        }

        bool MatchesFaction(Faction faction){
            return (factionFilter==0||(int)faction.Group==factionFilter-1)&&
                (factionSearch.Length==0||ContainsText(faction.Name,factionSearch)||
                    ContainsText(WorldMap.Sites[faction.Home].Name,factionSearch));
        }

        static bool ContainsText(string text,string query){
            return System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(text,query,
                System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0;
        }

        void SelectFirstFaction(){
            foreach(Faction faction in Factions.Roster){
                if(!MatchesFaction(faction))continue;
                menuFaction=faction.Id;
                return;
            }
        }

        void DrawFactionList(Rect rect){
            int matches=0;
            foreach(Faction faction in Factions.Roster)if(MatchesFaction(faction))matches++;
            GUI.Label(new Rect(rect.x,rect.y,rect.width,23),matches+(matches==1?" playable faction":" playable factions"),small);
            if(matches==0)return;
            const float rowHeight=33;
            float rowWidth=rect.width-19;
            var viewport=new Rect(rect.x,rect.y+25,rect.width,rect.height-25);
            factionScroll=GUI.BeginScrollView(viewport,factionScroll,new Rect(0,0,rowWidth,matches*rowHeight));
            int row=0;
            foreach(Faction faction in Factions.Roster){
                if(!MatchesFaction(faction))continue;
                var item=new Rect(0,row++*rowHeight,rowWidth,29);
                if(GUI.Button(item,GUIContent.none,menuFaction==faction.Id?active:flat))menuFaction=faction.Id;
                Tinted(new Rect(item.x+8,item.y+7,5,15),FactionTint(faction.Id));
                GUI.Label(new Rect(item.x+22,item.y+4,item.width-27,23),faction.Name,body);
            }
            GUI.EndScrollView();
        }

        void DrawFactionDetails(Rect rect,Faction faction){
            Panel(rect);
            float x=rect.x+14,y=rect.y+13,w=rect.width-28;
            Site seat=WorldMap.Sites[faction.Home];
            Tinted(new Rect(x,y+4,7,20),FactionTint(faction.Id));
            GUI.Label(new Rect(x+16,y,w-16,27),faction.Name,section);
            GUI.Label(new Rect(x,y+31,w,20),faction.AlignmentName,small);
            GUI.Label(new Rect(x,y+55,w,22),"Starting seat",small);
            GUI.Label(new Rect(x,y+74,w,34),seat.Name+"  ·  "+seat.Region,body);
            GUI.Label(new Rect(x,y+107,w,22),"Starting army",small);
            GUI.Label(new Rect(x,y+125,w,32),faction.Army+"  ·  "+faction.Strength,body);
            if(faction.Id==Realm.Gondor||faction.Id==Realm.Mordor)
                GUI.Label(new Rect(x,y+148,w,21),faction.Id==Realm.Gondor?"Osgiliath Guard  ·  45":"Black Gate Host  ·  70",body);
            GUI.Label(new Rect(x,y+169,w,21),
                faction.StartingSites+" "+(faction.StartingSites==1?"settlement":"settlements")+"  ·  "+faction.Treasury+" silver",small);
            GUI.Label(new Rect(x,y+196,w,22),"Campaign objectives",small);
            GUI.Label(new Rect(x,y+217,w,Mathf.Max(40,rect.yMax-y-217)),faction.Objective,body);
        }

        static bool CheckFactionStarts(){
            bool valid=true;
            foreach(Faction faction in Factions.Roster){
                var game=new Campaign(faction.Id);
                Host own=game.Hosts[0],other=game.Hosts[game.Hosts.Count-1];
                valid&=game.Player==faction&&game.Owner(faction.Home)==faction.Id&&game.Controls(own)&&!game.Controls(other)&&
                    own.Position.Distance(WorldMap.Position(faction.Home))<.00001&&game.CanRecruit(own)&&
                    !game.March(other,WorldMap.Position(faction.Target))&&
                    !Factions.Allied(faction.Id,game.Owner(faction.Target))&&game.Treasury==faction.Treasury;
            }
            foreach(Realm realm in new[]{Realm.Shire,Realm.Ironfists,Realm.Blacklocks,Realm.Lossoth}){
                var game=new Campaign(realm);
                Host force=game.Hosts[0];
                valid&=game.March(force,WorldMap.Position(game.Player.Target));
                for(int day=0;day<9&&!game.Won&&!game.Lost;day++)game.Advance();
                valid&=game.Won&&game.Owner(game.Player.Target)==realm;
            }
            var mordor=new Campaign(Realm.Mordor);
            valid&=mordor.Controls(mordor.Hosts[1])&&mordor.March(mordor.Hosts[0],WorldMap.Position(WorldMap.Osgiliath));
            mordor.Advance();
            valid&=mordor.Day==1&&!mordor.Lost;
            Debug.Log($"MIDDLE_EARTH_FACTIONS: {Factions.Roster.Count} selectable starts; minor objectives and Shadow control {valid}");
            return valid;
        }
    }
}
