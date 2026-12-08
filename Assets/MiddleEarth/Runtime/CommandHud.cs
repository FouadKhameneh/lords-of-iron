using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class CampaignView {
        static readonly Color Ink=new Color32(18,28,37,248);
        static readonly Color Iron=new Color32(42,57,67,255);
        static readonly Color Steel=new Color32(86,109,119,255);
        static readonly Color OrderBlue=new Color32(127,216,224,255);
        static readonly Color RedStrength=new Color32(211,127,99,255);
        static readonly string[][] RolePixels={
            new[]{"#########","#########","#..###..#","#..###..#","#..###..#",".#######.",".#######.","..#####..","....#...."},
            new[]{"..##.....","....#....",".....#...","#.....#..","#########","#.....#..",".....#...","....#....","..##....."},
            new[]{"....###..","..#####..",".#######.","########.","####.#...","##.###...","####.....","###......","##......."},
            new[]{"#######..","#.######.","#.#######","#.######.","#.#####..","#.####...","#........","#........","#........"}
        };
        Texture2D[] roleMarks;
        readonly HashSet<Battalion> pickedBattalions=new HashSet<Battalion>();
        readonly List<Battalion> stripBattalions=new List<Battalion>();
        readonly List<(CommandGroup group,int first,int count)> stripSections=new List<(CommandGroup,int,int)>();
        Host pickedHost;
        Battalion fieldFollow;
        Vector2 stripScroll;
        Rect battalionRect;

        bool placingOrder,fieldPress,boxing,addToBox;
        Vector2 pressAt;
        MapPoint pressGround;

        void CancelFieldGesture(){
            placingOrder=placingFacing=placingFallback=fieldPress=boxing=false;
        }

        static Rect SelectionBox(Vector2 a,Vector2 b)=>Rect.MinMaxRect(
            Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));

        void SelectInBox(Rect area,bool add){
            if(!campaign.Controls(selectedHost))return;
            SyncBattalions(selectedHost);
            if(!add){pickedBattalions.Clear();selectedBattalion=null;}
            foreach(Battalion unit in selectedHost.Units.Battalions){
                if(unit.Order==null&&zoom>.12f)continue;
                if(!close.TryFootprint(selectedHost,unit,out var block,false)||
                    !Project(block.Centre,block.Height*.48f,out Vector2 centre)||OverHud(centre)||!area.Contains(centre))continue;
                pickedBattalions.Add(unit);
                selectedBattalion=unit;
            }
            RefreshRoute();
        }

        void BeginGroundGesture(Event e,MapPoint ground){
            fieldPress=true;
            boxing=false;
            pressAt=e.mousePosition;
            pressGround=ground;
            addToBox=e.shift||e.control||e.command;
        }

        bool HandleFieldGesture(Event e,EventType type){
            if(help||atlasOpen)return false;
            if(placingFallback&&!ShowCaptainOrders)placingFallback=false;
            if((placingOrder||placingFacing||placingFallback)&&pickedBattalions.Count>0){
                if(OverHud(e.mousePosition))return false;
                if(type==EventType.Repaint&&hasProbe){
                    Vector2 at=e.mousePosition;
                    if(placingFacing)DrawFacingOrder(at);
                    DrawHudEdge(at+Vector2.left*9,at+Vector2.right*9,OrderBlue);
                    DrawHudEdge(at+Vector2.up*9,at+Vector2.down*9,OrderBlue);
                }
                if(type==EventType.MouseDown&&e.button==0){
                    if(TryPick(new Vector3(e.mousePosition.x,Screen.height-e.mousePosition.y),out MapPoint target)){
                        if(placingFallback){
                            if(campaign.SetFallback(selectedHost,SelectedCaptain(),target)){
                                placingFallback=false;
                                status="Fallback position set.";
                            }else status="Choose dry ground near the captain group.";
                        }else if(placingFacing){
                            campaign.FaceBrigades(selectedHost,pickedBattalions,target,BrigadeSlot);
                            placingFacing=false;
                            RefreshRoute();
                        }else{
                            Inspect(target,-1);
                            March();
                        }
                    }
                    e.Use();
                    return true;
                }
            }
            if(!fieldPress)return false;
            if(type==EventType.MouseDrag||type==EventType.MouseUp)
                boxing|=(e.mousePosition-pressAt).sqrMagnitude>=36;
            Rect area=SelectionBox(pressAt,e.mousePosition);
            if(boxing&&type==EventType.Repaint){
                Tinted(area,new Color(.28f,.72f,.78f,.15f));
                DrawHudEdge(area.min,new Vector2(area.xMax,area.yMin),OrderBlue);
                DrawHudEdge(new Vector2(area.xMax,area.yMin),area.max,OrderBlue);
                DrawHudEdge(area.max,new Vector2(area.xMin,area.yMax),OrderBlue);
                DrawHudEdge(new Vector2(area.xMin,area.yMax),area.min,OrderBlue);
            }
            if(e.rawType==EventType.MouseUp&&e.button==0){
                if(boxing)SelectInBox(area,addToBox);
                else if(!addToBox&&!OverHud(e.mousePosition)){
                    ClearFieldSelection();
                    Inspect(pressGround,WorldMap.NearestSite(pressGround,Mathf.Clamp(zoom*.014f,.0003f,3)));
                }
                fieldPress=boxing=false;
                e.Use();
                return true;
            }
            if(type==EventType.MouseDrag){e.Use();return true;}
            return false;
        }

        void FocusSelection(){
            if(pickedBattalions.Count==0){fieldFollow=null;FocusSoldier();return;}
            foreach(var brigade in pickedBattalions){fieldFollow=brigade;break;}
            if(selectedBattalion!=null&&pickedBattalions.Contains(selectedBattalion))fieldFollow=selectedBattalion;
            if(!close.TryFootprint(selectedHost,fieldFollow,out var block,false))return;
            float distance=Mathf.Clamp(block.Half.magnitude*5,.018f,.08f);
            FlyTo(block.Centre,distance,true);
        }

        void DrawSelectionInspector(Rect rect){
            Host host=selectedHost;
            Battalion primary=selectedBattalion;
            int strength=0,marching=0,deployed=0;
            double fatigue=0;
            foreach(Battalion unit in pickedBattalions){
                if(primary==null||!pickedBattalions.Contains(primary))primary=unit;
                strength+=unit.Strength;
                fatigue+=unit.Fatigue;
                if(unit.Order!=null)deployed++;
                if((unit.Order??host.Travel).Marching)marching++;
            }
            if(primary==null)return;
            var kit=host.Units.Kits[primary.Kit];
            bool single=pickedBattalions.Count==1;
            float x=rect.x+10,y=rect.y+6,w=rect.width-20;
            Tinted(rect,Ink);
            Tinted(new Rect(rect.x,rect.y,3,rect.height),OrderBlue);
            GUI.Label(new Rect(x,y,w,17),single?"BRIGADE "+primary.Number:"FIELD SELECTION",small);
            GUI.Label(new Rect(x,y+17,w,25),single?kit.Name:pickedBattalions.Count+" brigades",section);
            string leader=primary.Group?.Captain?.Name??"Unassigned";
            GUI.Label(new Rect(x,y+43,w,18),single?strength+" troops   /   "+kit.RoleName:strength+" troops   /   "+host.Name,small);
            GUI.Label(new Rect(x,y+62,w,18),(single?"Captain  "+leader:host.Commander?.Name??"Unassigned")+"  /  "+System.Math.Round(fatigue/pickedBattalions.Count)+"% fatigue",small);
            string state=marching>0?marching+" marching":deployed==0?"In army formation":"Holding position";

            if(single&&primary.Order?.Marching==true){
                double metres=primary.Order.Position.Distance(primary.Order.Destination)*WorldMap.MetresPerMapUnit;
                state=(primary.Order.Rally?"Rallying":"Marching")+"   /   "+(metres<1000?$"{metres:0} m":$"{metres/1000:0.#} km")+" to destination";
            }
            if(single){
                if(primary.ShotBlocked)state="Shot blocked by terrain";
                else if(primary.Firing)state="Engaged  /  Morale "+primary.Morale+"%";
                else if(primary.Routing)state=(primary.Order?.Marching==true?"Falling back":"Regrouping")+"  /  Morale "+primary.Morale+"%";
                else if(primary.FacingLocked)state=primary.Wide?"Holding a wide line":"Holding a tight line";
            }
            GUI.Label(new Rect(x,y+81,w,20),placingFacing?"Click ground to set facing":
                placingOrder?"Click ground to set destination":state,small);
            if(battalionRect.width<=0)DrawOrderButtons(new Rect(x,y+105,w,26));
        }

        void DrawOrderButtons(Rect row){
            float width=(row.width-20)/6;
            if(Button(new Rect(row.x,row.y,width,row.height),"Move",placingOrder)){
                placingOrder=!placingOrder;
                placingFacing=placingFallback=false;
                showCompanies=false;
            }
            if(Button(new Rect(row.x+width+4,row.y,width,row.height),"Hold"))HoldSelection();
            bool previous=GUI.enabled;
            GUI.enabled=previous&&!selectedHost.Marching&&pickedBattalions.Count>0&&
                selectedHost.Units.Battalions.Exists(unit=>unit.Order!=null&&pickedBattalions.Contains(unit));
            if(Button(new Rect(row.x+2*(width+4),row.y,width,row.height),"Rally"))RallySelection();
            GUI.enabled=previous;
            if(Button(new Rect(row.x+3*(width+4),row.y,width,row.height),"Focus"))FocusSelection();
            if(Button(new Rect(row.x+4*(width+4),row.y,width,row.height),"Face",placingFacing)){
                placingFacing=!placingFacing;
                placingOrder=placingFallback=false;
            }
            bool wide=AllWide;
            if(Button(new Rect(row.x+5*(width+4),row.y,width,row.height),wide?"Wide":"Tight",wide))
                campaign.SetFrontage(selectedHost,pickedBattalions,!wide,BrigadeSlot);
        }

        void SelectAllBrigades(Host host){
            SyncBattalions(host);
            pickedBattalions.Clear();
            pickedBattalions.UnionWith(host.Units.Battalions);
            selectedBattalion=host.Units.Battalions.Count>0?host.Units.Battalions[0]:null;
            placingOrder=false;
            RefreshRoute();
        }

        void ClearFieldSelection(){
            CancelFieldGesture();
            if(pickedBattalions.Count==0&&fieldFollow==null)return;
            pickedBattalions.Clear();
            selectedBattalion=null;
            if(fieldFollow!=null){followArmy=false;flying=false;}
            fieldFollow=null;
            RefreshRoute();
        }

        void SyncBattalions(Host host){
            if(pickedHost!=host){
                CancelFieldGesture();
                showCompanies=false;
                pickedHost=host;
                pickedBattalions.Clear();
                selectedBattalion=null;
                fieldFollow=null;
                stripScroll=Vector2.zero;
            }
            if(host==null)return;
            pickedBattalions.RemoveWhere(unit=>!host.Units.Battalions.Contains(unit));
            if(selectedBattalion!=null&&!host.Units.Battalions.Contains(selectedBattalion))selectedBattalion=null;
            if(fieldFollow!=null&&!host.Units.Battalions.Contains(fieldFollow))fieldFollow=null;
        }

        void PickBattalion(Host host,Battalion unit,bool toggle,bool range){
            SyncBattalions(host);
            if(!host.Units.Battalions.Contains(unit))return;
            if(range&&selectedBattalion!=null){
                var ordered=new List<Battalion>(host.Units.Battalions.Count);
                foreach(var group in host.Units.Groups)
                    foreach(var brigade in host.Units.Battalions)if(brigade.Group==group)ordered.Add(brigade);
                foreach(var brigade in host.Units.Battalions)if(brigade.Group==null)ordered.Add(brigade);
                int first=ordered.IndexOf(selectedBattalion),last=ordered.IndexOf(unit);
                if(!toggle)pickedBattalions.Clear();
                for(int i=Mathf.Min(first,last);i<=Mathf.Max(first,last);i++)pickedBattalions.Add(ordered[i]);
            }else if(toggle){
                if(!pickedBattalions.Add(unit))pickedBattalions.Remove(unit);
            }else{
                pickedBattalions.Clear();
                pickedBattalions.Add(unit);
            }
            selectedBattalion=pickedBattalions.Contains(unit)?unit:null;
            if(selectedBattalion==null)foreach(var other in pickedBattalions){selectedBattalion=other;break;}
            placingOrder=false;
            RefreshRoute();
        }

        void PickGroup(Host host,CommandGroup group){
            SyncBattalions(host);
            pickedBattalions.Clear();
            selectedBattalion=null;
            CancelFieldGesture();
            foreach(Battalion unit in host.Units.Battalions){
                if(unit.Group!=group)continue;
                selectedBattalion??=unit;
                pickedBattalions.Add(unit);
            }
            RefreshRoute();
        }

        void OnBattalionCard(Rect rect,Host host,Battalion unit){
            if(!Clicked(rect,0))return;
            Event e=Event.current;
            PickBattalion(host,unit,e.control||e.command,e.shift);
            if(e.clickCount==2){showCompanies=false;FocusSelection();}
            e.Use();
        }

        void PutStripSection(Host host,CommandGroup group){
            int first=stripBattalions.Count;
            foreach(Battalion unit in host.Units.Battalions)if(unit.Group==group)stripBattalions.Add(unit);
            int added=stripBattalions.Count-first;
            if(added>0)stripSections.Add((group,first,added));
        }

        void DrawBattalionStrip(){
            Host host=selectedHost;
            if(battalionRect.width<=0||!campaign.Controls(host))return;
            SyncBattalions(host);
            PrepareRoster(host);
            stripBattalions.Clear();
            stripSections.Clear();
            foreach(CommandGroup group in host.Units.Groups)PutStripSection(host,group);
            PutStripSection(host,null);
            Rect shell=battalionRect;
            Tinted(shell,CardEdge);
            Tinted(new Rect(shell.x+1,shell.y+1,shell.width-2,shell.height-2),Ink);
            float left=shell.x+8,top=shell.y+4;
            float taskWidth=Mathf.Min(72,(shell.width-76)*.18f);
            float tasks=shell.xMax-8-3*(taskWidth+3);
            float armyWidth=tasks-left-53;
            if(Button(new Rect(left,top,23,25),"<")){CycleArmy(-1);return;}
            GUI.Label(new Rect(left+30,top+1,armyWidth-6,23),host.Name,section);
            if(Button(new Rect(left+27+armyWidth,top,23,25),">")){CycleArmy(1);return;}
            if(Button(new Rect(tasks,top,taskWidth,25),"Groups",showCompanies&&sheet==ArmySheet.Groups))ToggleSheet(ArmySheet.Groups);
            if(Button(new Rect(tasks+taskWidth+3,top,taskWidth,25),"Officers",showCompanies&&sheet==ArmySheet.Officers))ToggleSheet(ArmySheet.Officers);
            if(Button(new Rect(tasks+2*(taskWidth+3),top,taskWidth,25),"Recruit",showCompanies&&sheet==ArmySheet.Recruit))ToggleSheet(ArmySheet.Recruit);

            float crestWidth=shell.width>=620?86:0;
            if(crestWidth>0){
                Rect crest=new Rect(shell.x+8,shell.y+34,crestWidth-6,shell.height-41);
                Tinted(crest,pickedBattalions.Count==host.Units.Battalions.Count?Gold:Steel);
                Tinted(new Rect(crest.x+2,crest.y+2,crest.width-4,crest.height-4),CardWell);
                GUI.Label(new Rect(crest.x,crest.y+3,crest.width,16),"COMMANDER",cardMeta);
                rosterPortraits[commanderKit].Draw(new Rect(crest.x+5,crest.y+20,crest.width-10,crest.height-43));
                GUI.Label(new Rect(crest.x+3,crest.yMax-22,crest.width-6,19),host.Commander?.Name??"Unassigned",cardMeta);
                if(Clicked(crest,0)){SelectAllBrigades(host);Event.current.Use();}
            }
            float gap=3;
            float cardWidth=Mathf.Clamp((shell.width-crestWidth-22-stripSections.Count*7)/Mathf.Max(1,stripBattalions.Count)-gap,62,90);
            float total=stripBattalions.Count*(cardWidth+gap)+stripSections.Count*7;
            var band=new Rect(shell.x+8+crestWidth,shell.y+33,shell.width-16-crestWidth,shell.height-35);
            bool interact=band.Contains(Event.current.mousePosition);
            var view=new Rect(0,0,Mathf.Max(band.width-1,total),band.height-(total>band.width?17:1));
            stripScroll=GUI.BeginScrollView(band,stripScroll,view,false,false);
            float x=0;
            foreach(var entry in stripSections){
                float wide=entry.count*(cardWidth+gap)-gap;
                var groupBar=new Rect(x,0,wide,19);
                int number=host.Units.Groups.IndexOf(entry.group)+1;
                Color tint=entry.group==null?Steel:Gold;
                Tinted(groupBar,Iron);
                Tinted(new Rect(x,0,wide,2),tint);
                GUI.Label(new Rect(x+3,2,wide-6,17),entry.group==null?"Reserve":number+"   "+entry.group.Name+(wide>=160&&entry.group.Captain!=null?"   /   "+entry.group.Captain.Name:""),cardMeta);
                if(interact&&Clicked(groupBar,0)){PickGroup(host,entry.group);Event.current.Use();}
                for(int i=entry.first;i<entry.first+entry.count;i++){
                    var card=new Rect(x+(i-entry.first)*(cardWidth+gap),23,cardWidth,Mathf.Max(40,view.height-25));
                    DrawBattalionCard(card,host,stripBattalions[i]);
                    if(interact)OnBattalionCard(card,host,stripBattalions[i]);
                }
                x+=wide+11;
            }
            GUI.EndScrollView();
        }

        void ToggleSheet(ArmySheet next){
            if(showCompanies&&sheet==next)showCompanies=false;
            else OpenCompanies(next);
        }

        void DrawBattalionCard(Rect card,Host host,Battalion unit){
            TroopKit kit=host.Units.Kits[unit.Kit];
            RosterRole role=RoleGroup(kit.Role);
            Color tint=RoleColor(role);
            bool picked=pickedBattalions.Contains(unit);
            Tinted(card,picked?Gold:card.Contains(Event.current.mousePosition)?Steel:CardEdge);
            Tinted(new Rect(card.x+2,card.y+2,card.width-4,card.height-4),picked?Iron:CardWell);
            DrawRoleMark(new Rect(card.x+5,card.y+5,10,10),role,tint);
            GUI.Label(new Rect(card.x+18,card.y+1,card.width-23,17),unit.Strength.ToString(),rightMeta);
            bool tall=card.height>=73;
            float labelHeight=tall?Mathf.Min(42,Mathf.Ceil(cardName.CalcHeight(new GUIContent(kit.Name),card.width-6))+2):0;
            rosterPortraits[unit.Kit].Draw(new Rect(card.x+4,card.y+15,card.width-8,Mathf.Max(14,card.height-20-labelHeight)));
            if(tall)GUI.Label(new Rect(card.x+3,card.yMax-labelHeight-5,card.width-6,labelHeight),kit.Name,cardName);
            DrawStrength(new Rect(card.x+4,card.yMax-5,card.width-8,3),unit.Strength/(float)kit.Batch,tint);
            if(unit.Routing||unit.Fatigue>=65){
                var state=new Rect(card.x+4,card.y+16,card.width-8,15);
                Tinted(state,Ink);
                GUI.Label(new Rect(state.x+3,state.y,state.width-3,15),
                    unit.Routing?(unit.Order.Marching?"Falling back":"Regrouping"):"Tired",cardMeta);
            }
            if(unit.Order?.Marching==true)GUI.Label(new Rect(card.x+17,card.y+1,18,17),">",small);
        }

        void DrawRoleMark(Rect rect,RosterRole role,Color tint){
            if(roleMarks==null){
                roleMarks=new Texture2D[RolePixels.Length];
                for(int i=0;i<roleMarks.Length;i++){
                    var art=new Texture2D(9,9,TextureFormat.RGBA32,false){name="Battalion role",filterMode=FilterMode.Point};
                    var pixels=new Color32[81];
                    for(int z=0;z<9;z++)for(int x=0;x<9;x++){
                        byte alpha=RolePixels[i][8-z][x]=='#'?(byte)255:(byte)0;
                        pixels[z*9+x]=new Color32(255,255,255,alpha);
                    }
                    art.SetPixels32(pixels);
                    art.Apply(false,true);
                    roleMarks[i]=art;
                }
            }
            GUI.color=tint;
            GUI.DrawTexture(rect,roleMarks[Mathf.Clamp((int)role-1,0,roleMarks.Length-1)]);
            GUI.color=Color.white;
        }

        void DisposeCommandHud(){
            if(roleMarks==null)return;
            foreach(Texture2D mark in roleMarks)Destroy(mark);
        }

        static void DrawStrength(Rect bar,float ratio,Color color){
            float remaining=Mathf.Clamp01(ratio);
            Tinted(bar,Ink);
            Tinted(new Rect(bar.x,bar.y,bar.width*remaining,bar.height),Color.Lerp(RedStrength,color,remaining));
        }

        void DrawFieldBattalions(){
            if(zoom>65||atlasOpen||help)return;
            SyncBattalions(selectedHost);
            foreach(Host host in campaign.Hosts){
                foreach(Battalion unit in host.Units.Battalions){
                    bool deployed=unit.Order!=null;
                    if(!deployed&&zoom>.12f)continue;
                    if(!close.TryFootprint(host,unit,out FieldArmies.Footprint block,!deployed))continue;
                    bool picked=host==selectedHost&&pickedBattalions.Contains(unit);
                    if(picked&&zoom<=.12f)DrawGroundBox(block,OrderBlue);
                    if(!Project(block.Centre,block.Height+.65f*Metre,out Vector2 at)||OverHud(at))continue;
                    var tag=new Rect(at.x-19,at.y-27,38,23);
                    for(int i=0;i<3;i++){
                        if(!occupied.Exists(other=>other.Overlaps(tag)))break;
                        tag.y-=23;
                    }
                    if(OverHud(tag.center)||tag.y<5)continue;
                    if(!picked&&occupied.Exists(other=>other.Overlaps(tag)))continue;
                    occupied.Add(tag);
                    TroopKit kit=host.Units.Kits[unit.Kit];
                    Color band=StandingTint(host.Realm);
                    Tinted(tag,picked?Gold:band);
                    Tinted(new Rect(tag.x+1,tag.y+1,tag.width-2,tag.height-2),Ink);
                    Tinted(new Rect(tag.center.x-2,tag.yMax,4,5),band);
                    DrawRoleMark(new Rect(tag.x+4,tag.y+5,9,9),RoleGroup(kit.Role),band);
                    GUI.Label(new Rect(tag.x+13,tag.y,tag.width-16,17),unit.Strength.ToString(),cardMeta??center);
                    DrawStrength(new Rect(tag.x+3,tag.yMax-5,tag.width-6,3),unit.Strength/(float)kit.Batch,band);
                    if(tag.Contains(Event.current.mousePosition))DrawContactTip(tag,host.Name+"   /   "+RelationName(host.Realm));
                    if(!Clicked(tag,0))continue;
                    if(!campaign.Controls(host)){OpenDiplomacy(host.Realm);Event.current.Use();continue;}
                    if(host!=selectedHost)SelectArmy(host);
                    Event e=Event.current;
                    PickBattalion(host,unit,e.control||e.command,e.shift);
                    if(e.clickCount==2){FocusSelection();}
                    e.Use();
                }
            }
        }

        bool FindBrigadeOnField(Vector2 mouse,out Host bestArmy,out Battalion bestUnit){
            bestArmy=null;
            bestUnit=null;
            if(zoom>.12f)return false;
            float bestDistance=float.PositiveInfinity;
            foreach(Host army in campaign.Hosts){
                if(!campaign.Controls(army))continue;
                foreach(Battalion unit in army.Units.Battalions){
                    if(!close.TryFootprint(army,unit,out FieldArmies.Footprint block)||
                        !Project(block.Centre,block.Height*.48f,out Vector2 centre))continue;
                    Vector3 raised=Relative(block.Centre)+Vector3.up*(block.Height*.48f);
                    Vector3 edge=raised+view.transform.right*(block.Half.magnitude+.38f*Metre);
                    float radius=Vector2.Distance(view.WorldToScreenPoint(edge),view.WorldToScreenPoint(raised));
                    float distance=Vector2.Distance(centre,mouse);
                    if(distance>Mathf.Max(6,radius)||distance>=bestDistance)continue;
                    bestDistance=distance;
                    bestArmy=army;
                    bestUnit=unit;
                }
            }
            return bestUnit!=null;
        }

        bool PickBrigadeOnField(Vector2 mouse){
            if(!FindBrigadeOnField(mouse,out Host bestArmy,out Battalion bestUnit))return false;
            if(bestArmy!=selectedHost)SelectArmy(bestArmy);
            Event e=Event.current;
            PickBattalion(bestArmy,bestUnit,e.control||e.command,e.shift);
            if(e.clickCount==2){FocusSelection();}
            return true;
        }

        void DrawHoverUnit(){
            Event e=Event.current;
            if(e.type!=EventType.Repaint||placingOrder||fieldPress||help||atlasOpen||OverHud(e.mousePosition)||
                !FindBrigadeOnField(e.mousePosition,out Host army,out Battalion unit))return;
            if(!pickedBattalions.Contains(unit)&&close.TryFootprint(army,unit,out var block))DrawGroundBox(block,Gold);
            string caption=army.Units.Kits[unit.Kit].Name+"  /  #"+unit.Number;
            float width=small.CalcSize(new GUIContent(caption)).x+16;
            Rect label=new Rect(Mathf.Clamp(e.mousePosition.x+14,4,Screen.width-width-4),e.mousePosition.y-27,width,22);
            if(OverHud(label.center))return;
            Tinted(label,Ink);
            GUI.Label(new Rect(label.x+7,label.y+2,label.width-12,18),caption,small);
        }

        void DrawGroundBox(FieldArmies.Footprint block,Color tint){
            Vector2 previous=default;
            bool valid=false;
            for(int i=0;i<=4;i++){
                float x=(i==0||i==3||i==4)?-block.Half.x:block.Half.x;
                float z=i<2||i==4?-block.Half.y:block.Half.y;
                Vector3 corner=block.Facing*new Vector3(x,0,z);
                var location=new MapPoint(block.Centre.East+corner.x,block.Centre.North+corner.z);
                Vector3 world=Relative(location)+Vector3.up*(Metre*.05f);
                Vector3 screen=view.WorldToScreenPoint(world);
                Vector2 next=new Vector2(screen.x,Screen.height-screen.y);
                if(valid&&screen.z>view.nearClipPlane)DrawHudEdge(previous,next,tint);
                previous=next;
                valid=screen.z>view.nearClipPlane;
            }
        }

        static void DrawHudEdge(Vector2 a,Vector2 b,Color color){
            Matrix4x4 old=GUI.matrix;
            Vector2 delta=b-a;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);
            Tinted(new Rect(a.x,a.y,delta.magnitude,2),color);
            GUI.matrix=old;
        }
    }
}
