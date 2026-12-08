using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class CampaignView {
        enum RosterRole { All, Infantry, Ranged, Mounted, Support }

        sealed class RosterPortrait {
            public readonly Texture2D Texture;
            public readonly Rect Crop;
            public readonly float Aspect;

            public RosterPortrait(SoldierAppearance look){
                Sprite[] frames=UnitPixelArt.Create(look,out Texture2D texture);
                Texture=texture;
                Rect pose=frames[0].rect;
                Aspect=pose.width/pose.height;
                Crop=new Rect(pose.x/texture.width,pose.y/texture.height,pose.width/texture.width,pose.height/texture.height);
                foreach(Sprite frame in frames)Destroy(frame);
            }

            public void Draw(Rect frame){
                float wide=Mathf.Min(frame.width,frame.height*Aspect),high=wide/Aspect;
                var fit=new Rect(frame.center.x-wide*.5f,frame.center.y-high*.5f,wide,high);
                GUI.DrawTextureWithTexCoords(fit,Texture,Crop,true);
            }
        }

        static readonly string[] RosterRoles={"All","Infantry","Ranged","Mounted","Support"};
        static readonly Color CardSurface=new Color32(46,53,52,255);
        static readonly Color CardEdge=new Color32(91,93,76,255);
        static readonly Color CardWell=new Color32(24,33,34,255);

        enum ArmySheet { Groups, Officers, Recruit, Transfer, Raise }
        bool showCompanies;
        ArmySheet sheet;
        CommandGroup officerGroup;
        bool choosingOfficer;
        Officer candidateOfficer;
        string armyName="",commandFeedback="";
        Battalion selectedBattalion;
        Vector2 commandScroll,companyScroll;
        RosterRole rosterRole;
        int companyType;
        Host portraitHost;
        int commanderKit;
        bool namingArmy;
        readonly List<RosterPortrait> rosterPortraits=new List<RosterPortrait>();
        readonly List<int> visibleCompanies=new List<int>();
        GUIStyle cardName,cardMeta,rightMeta;

        void OpenCompanies(ArmySheet next=ArmySheet.Groups){
            logisticsOpen=false;
            if(!campaign.Controls(selectedHost))return;
            CancelFieldGesture();
            SyncBattalions(selectedHost);
            showCompanies=true;
            sheet=next;
            diplomacyOpen=atlasOpen=help=false;
            commandScroll=companyScroll=Vector2.zero;
            commandFeedback=armyName="";
            candidateOfficer=null;
            officerGroup=null;
            choosingOfficer=namingArmy=false;
            rosterRole=RosterRole.All;
            companyType=selectedBattalion?.Kit??0;
            orbitDragging=dragging=false;
        }

        void PrepareRoster(Host host){
            if(cardName==null){
                cardName=new GUIStyle(body){fontSize=11,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,padding=new RectOffset()};
                cardMeta=new GUIStyle(small){alignment=TextAnchor.MiddleCenter};
                rightMeta=new GUIStyle(small){alignment=TextAnchor.MiddleRight};
            }
            BuildRosterPortraits(host);
        }

        void BuildRosterPortraits(Host host){
            if(portraitHost==host)return;
            ClearRosterPortraits();
            portraitHost=host;
            commanderKit=0;
            for(int i=0;i<host.Units.Kits.Count;i++){
                TroopKit kit=host.Units.Kits[i];
                if(kit.Role==TroopRole.Standard)commanderKit=i;
                rosterPortraits.Add(new RosterPortrait(FieldArmies.AppearanceFor(host,LoadUniform(host.Realm,kit),kit,i*19)));
            }
        }

        void ClearRosterPortraits(){
            foreach(RosterPortrait portrait in rosterPortraits)Destroy(portrait.Texture);
            rosterPortraits.Clear();
            portraitHost=null;
        }

        static RosterRole RoleGroup(TroopRole role)=>role switch{
            TroopRole.Mounted=>RosterRole.Mounted,
            TroopRole.Archer or TroopRole.Crossbow or TroopRole.Skirmisher=>RosterRole.Ranged,
            TroopRole.Standard=>RosterRole.Support,
            _=>RosterRole.Infantry
        };

        static Color RoleColor(RosterRole role)=>role switch{
            RosterRole.Infantry=>new Color32(217,172,99,255),
            RosterRole.Ranged=>new Color32(153,187,127,255),
            RosterRole.Mounted=>new Color32(124,175,199,255),
            RosterRole.Support=>new Color32(191,152,192,255),
            _=>Gold
        };

        Rect ArmySheetRect(){
            float top=battalionRect.width>0?battalionRect.y:armyRect.y;
            float width=Mathf.Min(Screen.width-32,sheet==ArmySheet.Recruit?680:388);
            float height=Mathf.Min(sheet==ArmySheet.Recruit?324:258,Mathf.Max(150,top-12));
            return new Rect(armyRect.center.x-width*.5f,top-height-4,width,height);
        }

        void DrawCompanies(){
            Host host=selectedHost;
            if(!campaign.Controls(host)){showCompanies=false;return;}
            PrepareRoster(host);
            Rect box=ArmySheetRect();
            Tinted(box,Steel);
            Tinted(new Rect(box.x+1,box.y+1,box.width-2,box.height-2),Ink);
            GUI.Label(new Rect(box.x+12,box.y+5,box.width-112,22),
                sheet==ArmySheet.Raise?"Raise an army":sheet==ArmySheet.Groups?"Captain groups":sheet.ToString(),section);
            if(Button(new Rect(box.xMax-64,box.y+5,54,23),"Close")){showCompanies=false;return;}
            var content=new Rect(box.x+10,box.y+35,box.width-20,box.height-42);
            if(sheet==ArmySheet.Recruit){DrawRecruitSheet(content,host);return;}
            GUILayout.BeginArea(content);
            commandScroll=GUILayout.BeginScrollView(commandScroll);
            switch(sheet){
                case ArmySheet.Groups: DrawGroupChoices(host);break;
                case ArmySheet.Officers: DrawOfficerChoices(host);break;
                case ArmySheet.Transfer: DrawTransferChoices(host);break;
                case ArmySheet.Raise: DrawRaiseChoices(host);break;
            }
            if(commandFeedback.Length>0)GUILayout.Label(commandFeedback,body);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        bool SheetAction(string label,bool enabled=true){
            bool previous=GUI.enabled;
            GUI.enabled=previous&&enabled;
            bool clicked=GUILayout.Button(label,flat,GUILayout.Height(26));
            GUI.enabled=previous;
            return clicked;
        }

        void AssignSelection(Host target,CommandGroup group){
            Host source=selectedHost;
            if(!campaign.MoveBattalions(source,target,group,pickedBattalions))return;
            if(target!=source){
                var moved=new List<Battalion>(pickedBattalions);
                SelectArmy(target);
                pickedBattalions.UnionWith(moved);
                selectedBattalion=moved[0];
            }
            RefreshRoute();
            status=campaign.Dispatches[0];
            showCompanies=false;
        }

        void GroupSelected(){
            Host host=selectedHost;
            if(!campaign.Controls(host)||pickedBattalions.Count==0)return;
            int number=host.Units.Groups.Count+1;
            string name;
            do{name="Group "+number++;}while(host.Units.Groups.Exists(g=>g.Name==name));
            CommandGroup group=campaign.CreateGroup(host,name);
            if(group!=null)AssignSelection(host,group);
        }

        void DrawGroupChoices(Host host){
            bool picked=pickedBattalions.Count>0;
            GUILayout.Label(picked?"Assign selected brigades to":"Select a captain group or pick unit cards below.",body);
            if(SheetAction("Create group from selection",picked))GroupSelected();
            foreach(CommandGroup group in host.Units.Groups){
                if(SheetAction(group.Name+"   /   "+(group.Captain?.Name??"No captain"))){
                    if(picked)AssignSelection(host,group);
                    else{PickGroup(host,group);showCompanies=false;}
                }
            }
            if(SheetAction("Return to reserve",picked))AssignSelection(host,null);
            if(SheetAction("Transfer to another army",picked))OpenCompanies(ArmySheet.Transfer);
        }

        void DrawTransferChoices(Host host){
            foreach(Host army in campaign.Hosts){
                if(army==host||!campaign.Controls(army))continue;
                string reason=campaign.BattalionMoveBlock(host,army,null,pickedBattalions);
                if(SheetAction(army.Name,reason==null))AssignSelection(army,null);
                if(reason!=null)GUILayout.Label(reason,small);
            }
            if(SheetAction("Back to groups"))OpenCompanies();
        }

        void DrawOfficerChoices(Host host){
            if(choosingOfficer){
                GUILayout.Label(officerGroup==null?"Choose the army commander":"Choose a captain for "+officerGroup.Name,body);
                bool any=false;
                foreach(Officer officer in campaign.Officers){
                    if(!campaign.Available(officer))continue;
                    any=true;
                    if(SheetAction(officer.Name)&&campaign.Appoint(host,officerGroup,officer)){
                        choosingOfficer=false;
                        status=campaign.Dispatches[0];
                    }
                }
                if(!any)GUILayout.Label("All officers are assigned.",body);
                if(SheetAction("Back"))choosingOfficer=false;
                return;
            }
            if(SheetAction("Commander   /   "+(host.Commander?.Name??"Choose officer"))){
                officerGroup=null;choosingOfficer=true;
            }
            foreach(CommandGroup group in host.Units.Groups){
                if(SheetAction(group.Name+"   /   "+(group.Captain?.Name??"Choose captain"))){
                    officerGroup=group;choosingOfficer=true;
                }
            }
            if(SheetAction("Raise another army"))OpenCompanies(ArmySheet.Raise);
        }

        void DrawRaiseChoices(Host host){
            if(!campaign.Available(candidateOfficer)){
                GUILayout.Label("Choose a commander",body);
                foreach(var officer in campaign.Officers)
                    if(campaign.Available(officer)&&SheetAction(officer.Name))candidateOfficer=officer;
                if(candidateOfficer==null&&campaign.Officers.Find(campaign.Available)==null)GUILayout.Label("All officers are assigned.",body);
            }else{
                GUILayout.Label("Commander   /   "+candidateOfficer.Name,body);
                int site=campaign.Station(host);
                Host formed=null;
                if(SheetAction("Muster a reserve   /   "+Campaign.MusterCost+" silver",campaign.CanMuster(site,candidateOfficer)))
                    formed=campaign.Muster(site,candidateOfficer);
                GUILayout.Label("Or detach a captain group",small);
                GUILayout.Label("Army name (optional)",small);
                GUI.SetNextControlName("NewArmyName");
                armyName=GUILayout.TextField(armyName,38);
                namingArmy=GUI.GetNameOfFocusedControl()=="NewArmyName";
                foreach(var group in host.Units.Groups){
                    if(SheetAction("Detach "+group.Name,campaign.CanFormArmy(host,group,candidateOfficer))){
                        formed=campaign.FormArmy(host,group,candidateOfficer,string.IsNullOrWhiteSpace(armyName)?group.Name+" Column":armyName);
                        if(formed==null)commandFeedback="Choose a unique army name.";
                        break;
                    }
                }
                if(formed!=null){SelectArmy(formed);showCompanies=false;}
            }
            if(SheetAction("Back to officers"))OpenCompanies(ArmySheet.Officers);
        }

        void UpdateRecruitChoices(Host host){
            visibleCompanies.Clear();
            for(int i=0;i<host.Units.Kits.Count;i++)
                if(rosterRole==RosterRole.All||RoleGroup(host.Units.Kits[i].Role)==rosterRole)visibleCompanies.Add(i);
            if(!visibleCompanies.Contains(companyType))companyType=visibleCompanies.Count>0?visibleCompanies[0]:-1;
        }

        void DrawRecruitSheet(Rect content,Host host){
            float item=content.width/RosterRoles.Length;
            for(int i=0;i<RosterRoles.Length;i++){
                if(Button(new Rect(content.x+i*item,content.y,item-3,23),RosterRoles[i],(int)rosterRole==i)){
                    rosterRole=(RosterRole)i;companyScroll=Vector2.zero;
                }
            }
            UpdateRecruitChoices(host);
            var grid=new Rect(content.x,content.y+28,content.width,Mathf.Max(28,content.height-99));
            DrawRecruitGrid(grid,host);
            if(companyType<0)return;
            TroopKit kit=host.Units.Kits[companyType];
            float y=grid.yMax+4;
            int amount=Mathf.Min(kit.Batch,150-host.Strength);
            bool ready=campaign.CanRecruit(host,companyType);
            GUI.Label(new Rect(content.x,y,content.width-241,24),kit.Name,section);
            if(Button(new Rect(content.xMax-238,y,68,25),"Uniform"))OpenUniformEditor(companyType);
            GUI.Label(new Rect(content.x,y+24,content.width,22),ready?kit.FieldUse:
                host.Marching?"Halt to recruit":host.Strength>=150?"Army is full":
                campaign.Treasury<kit.Cost?"Insufficient silver":"Recruit at a held settlement",small);
            bool previous=GUI.enabled;
            GUI.enabled=previous&&ready;
            if(Button(new Rect(content.xMax-166,y,166,25),"Recruit "+amount+"   /   "+kit.Cost+" silver")&&
                campaign.Recruit(host,companyType,selectedBattalion?.Group))status=campaign.Dispatches[0];
            GUI.enabled=previous;
        }

        void DrawRecruitGrid(Rect grid,Host host){
            if(visibleCompanies.Count==0){
                GUI.Label(new Rect(grid.x+5,grid.y+5,grid.width-10,24),"No recruits in this role.",body);
                return;
            }
            const float gap=6,height=120;
            float width=grid.width-17;
            int cols=Mathf.Max(1,Mathf.FloorToInt((width+gap)/101));
            float wide=Mathf.Min(142,(width-(cols-1)*gap)/cols);
            float total=((visibleCompanies.Count+cols-1)/cols)*(height+gap);
            bool interact=grid.Contains(Event.current.mousePosition);
            companyScroll=GUI.BeginScrollView(grid,companyScroll,new Rect(0,0,width,total));
            for(int i=0;i<visibleCompanies.Count;i++){
                int index=visibleCompanies[i];
                TroopKit kit=host.Units.Kits[index];
                var card=new Rect(i%cols*(wide+gap),i/cols*(height+gap),wide,height);
                Tinted(card,companyType==index?OrderBlue:CardEdge);
                Tinted(new Rect(card.x+1,card.y+1,wide-2,height-2),CardSurface);
                Tinted(new Rect(card.x+4,card.y+4,wide-8,56),CardWell);
                Tinted(new Rect(card.x+4,card.y+4,wide-8,2),RoleColor(RoleGroup(kit.Role)));
                rosterPortraits[index].Draw(new Rect(card.x+4,card.y+8,wide-8,50));
                GUI.Label(new Rect(card.x+4,card.y+64,wide-8,31),kit.Name,cardName);
                GUI.Label(new Rect(card.x+4,card.y+98,wide-8,18),$"+{Mathf.Min(kit.Batch,150-host.Strength)}  /  {kit.Cost} silver",cardMeta);
                if(interact&&Clicked(card,0)){companyType=index;Event.current.Use();}
            }
            GUI.EndScrollView();
        }

        bool CheckRosterCards(){
            Host host=selectedHost;
            var units=host.Units.Battalions;
            PickBattalion(host,units[0],false,false);
            PickBattalion(host,units[1],true,false);
            OpenCompanies();
            BuildRosterPortraits(host);
            bool good=showCompanies&&sheet==ArmySheet.Groups&&pickedBattalions.Count==2&&rosterPortraits.Count==host.Units.Kits.Count;
            var original=units[0].Group;
            GroupSelected();
            var group=units[0].Group;
            good&=!showCompanies&&group!=null&&group!=original&&units[1].Group==group&&pickedBattalions.Count==2;
            AssignSelection(host,original);
            ClearFieldSelection();
            OpenCompanies(ArmySheet.Recruit);
            rosterRole=RosterRole.Ranged;
            UpdateRecruitChoices(host);
            good&=companyType>=0&&visibleCompanies.Count>=2;
            foreach(int index in visibleCompanies)good&=RoleGroup(host.Units.Kits[index].Role)==RosterRole.Ranged;
            if(companyType>=0){
                OpenUniformEditor(companyType);
                CloseUniformEditor(false);
                good&=showCompanies&&sheet==ArmySheet.Recruit&&rosterRole==RosterRole.Ranged;
            }
            showCompanies=false;
            ClearRosterPortraits();
            Debug.Log($"MIDDLE_EARTH_ROSTER_CARDS: portraits, role filters and uniform return {good}");
            return good;
        }
    }
}
