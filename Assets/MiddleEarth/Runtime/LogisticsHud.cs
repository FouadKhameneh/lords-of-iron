using System.Collections.Generic;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class CampaignView {
        bool logisticsOpen;
        int supplyDepot=-1;
        SupplyConvoy selectedConvoy;
        readonly List<int> supplyDepots=new List<int>();
        readonly List<Vector3> convoyRoute=new List<Vector3>();
        Vector2 convoyScroll;

        Rect LogisticsRect(){
            float width=Mathf.Min(412,Screen.width-32);
            return new Rect(Screen.width-width-16,ShowLegend?121:95,width,
                Mathf.Min(463,Mathf.Max(292,Screen.height-228)));
        }

        void ResetLogistics(){
            logisticsOpen=false;selectedConvoy=null;supplyDepot=-1;convoyScroll=Vector2.zero;
            convoyRoute.Clear();
        }

        void ToggleLogistics(SupplyConvoy convoy=null){
            logisticsOpen=convoy!=null||!logisticsOpen;
            if(logisticsOpen){
                if(convoy!=null)selectedConvoy=convoy;
                diplomacyOpen=atlasOpen=help=showCompanies=false;
                CancelFieldGesture();
            }
            RefreshRoute();
        }

        void DrawLogistics(){
            Rect box=LogisticsRect();
            Panel(box);
            float x=box.x+12,y=box.y+8,w=box.width-24;
            GUI.Label(new Rect(x,y,w-86,25),"Supply convoys",section);
            if(Button(new Rect(box.xMax-64,y,52,24),"Close")){ToggleLogistics();return;}
            DrawDispatchControls(new Rect(x,y+30,w,103));
            if(selectedConvoy!=null){
                bool tracked=false;
                foreach(SupplyConvoy shipment in campaign.Convoys)if(shipment==selectedConvoy){tracked=true;break;}
                if(!tracked){selectedConvoy=null;convoyRoute.Clear();}
            }
            float footerHeight=selectedConvoy==null?0:100;
            var list=new Rect(x,y+148,w,Mathf.Max(26,box.height-160-footerHeight));
            DrawConvoyList(list);
            if(selectedConvoy!=null)DrawShipmentActions(new Rect(x,box.yMax-101,w,94));
        }

        void DrawDispatchControls(Rect rect){
            float x=rect.x,y=rect.y,w=rect.width;
            Host receiver=campaign.Controls(selectedHost)?selectedHost:null;
            GUI.Label(new Rect(x,y,w,20),receiver==null?"Select an army to supply":
                receiver.Name+"   /   "+receiver.Provisions+"/16 provisions",body);
            supplyDepots.Clear();
            if(receiver!=null)for(int i=0;i<WorldMap.Sites.Length;i++)
                if(campaign.SupplyDepot(i)&&WorldMap.Position(i).Distance(receiver.Position)>=Campaign.ConvoyTransferRange)supplyDepots.Add(i);
            if(supplyDepots.Count==0){
                GUI.Label(new Rect(x,y+28,w,40),"A convoy needs an owned depot away from the receiving army.",body);
                return;
            }
            if(!supplyDepots.Contains(supplyDepot)){
                supplyDepot=supplyDepots[0];
                double nearest=WorldMap.Position(supplyDepot).Distance(receiver.Position);
                foreach(int site in supplyDepots){
                    double range=WorldMap.Position(site).Distance(receiver.Position);
                    if(range>=nearest)continue;
                    nearest=range;supplyDepot=site;
                }
            }
            float buttonWidth=26;
            int index=supplyDepots.IndexOf(supplyDepot);
            if(Button(new Rect(x,y+23,buttonWidth,24),"<"))supplyDepot=supplyDepots[(index+supplyDepots.Count-1)%supplyDepots.Count];
            if(Button(new Rect(x+w-buttonWidth,y+23,buttonWidth,24),">"))supplyDepot=supplyDepots[(index+1)%supplyDepots.Count];
            var depotLabel=new Rect(x+buttonWidth+4,y+23,w-2*(buttonWidth+4),24);
            GUI.Label(depotLabel,"Depot   "+WorldMap.Sites[supplyDepot].Name,center);
            string block=campaign.DispatchBlock(supplyDepot,receiver);
            bool enabled=GUI.enabled;
            GUI.enabled=enabled&&block==null;
            if(Button(new Rect(x,y+52,w,26),"Dispatch 10 provisions  /  4 silver")){
                var convoy=campaign.DispatchSupply(supplyDepot,receiver);
                if(convoy!=null){
                    selectedConvoy=convoy;
                    status=campaign.Dispatches[0];
                    convoyScroll=Vector2.zero;
                    RefreshRoute();
                }else status="No wagon route to the selected army.";
            }
            GUI.enabled=enabled;
            GUI.Label(new Rect(x,y+81,w,18),block??"Deliver at the army's current position.",small);
        }

        string ShipmentStatus(SupplyConvoy convoy){
            if(convoy.Result==ConvoyResult.Delivered)return "Delivered "+convoy.Received+" provisions";
            if(convoy.Result==ConvoyResult.Captured)return "Captured";
            if(convoy.Result==ConvoyResult.Lost)return "Lost";
            if(convoy.WaitingForEscort)return "Waiting for "+convoy.Escort.Name;
            if(!convoy.Travel.Marching)return "Waiting at the rendezvous";
            double hours=convoy.RemainingMetres/(Campaign.ConvoyMapUnitsPerDay*WorldMap.MetresPerMapUnit)*24;
            string eta=hours>=24?$"~{hours/24:0.0} days":$"~{Mathf.Max(1,Mathf.CeilToInt((float)hours))} hr";
            return (convoy.Joined?"Escorted":"Unescorted")+"   /   "+eta;
        }

        void DrawConvoyList(Rect rect){
            int count=campaign.Convoys.Count;
            if(count==0){GUI.Label(rect,"No convoys on the road.",body);return;}
            const int height=45;
            float width=rect.width-16;
            convoyScroll=GUI.BeginScrollView(rect,convoyScroll,new Rect(0,0,width,count*height));
            for(int i=0;i<count;i++){
                SupplyConvoy convoy=campaign.Convoys[count-1-i];
                float y=i*height;
                var row=new Rect(0,y,width,height-4);
                if(Button(row,"",convoy==selectedConvoy)){selectedConvoy=convoy;RefreshRoute();}
                Tinted(new Rect(4,y+5,3,height-14),StandingTint(convoy.Realm));
                GUI.Label(new Rect(12,y+2,width-16,19),WorldMap.Sites[convoy.Depot].Name+"  >  "+convoy.RecipientName,body);
                GUI.Label(new Rect(12,y+21,width-16,16),convoy.Name+"   /   "+ShipmentStatus(convoy),small);
            }
            GUI.EndScrollView();
        }

        void DrawShipmentActions(Rect rect){
            var convoy=selectedConvoy;
            float x=rect.x,y=rect.y,w=rect.width,third=(w-8)/3;
            Tinted(new Rect(x,y,rect.width,1),Steel);
            GUI.Label(new Rect(x,y+6,w,20),convoy.Name+"   /   "+RelationName(convoy.Realm),section);
            if(Button(new Rect(x,y+33,third,26),"Locate"))FlyTo(convoy.Travel.Position,.055f);
            bool enabled=GUI.enabled;
            if(convoy.Escort!=null&&campaign.Controls(convoy.Escort)){
                if(Button(new Rect(x+third+4,y+33,third,26),"Release escort"))campaign.ReleaseEscort(convoy);
            }else if(campaign.CanEscort(selectedHost,convoy)){
                if(Button(new Rect(x+third+4,y+33,third,26),"Escort")){
                    status=campaign.SendEscort(selectedHost,convoy)?campaign.Dispatches[0]:"The selected army cannot reach the wagons.";
                    RefreshRoute();
                }
            }else if(campaign.CanIntercept(selectedHost,convoy)){
                if(Button(new Rect(x+third+4,y+33,third,26),"Intercept")){
                    status=campaign.Intercept(selectedHost,convoy)?campaign.Dispatches[0]:"The selected army cannot intercept here.";
                    RefreshRoute();
                }
            }
            GUI.enabled=enabled&&convoy.Active&&convoy.Realm==campaign.Player.Id;
            if(Button(new Rect(x+2*(third+4),y+33,third,26),"Redirect")){
                status=campaign.Redirect(convoy)?campaign.Dispatches[0]:"No route to the receiving army.";
                RefreshRoute();
            }
            GUI.enabled=enabled;
            GUI.Label(new Rect(x,y+65,w,18),
                convoy.Raider!=null?"Intercepting army   "+convoy.Raider.Name:
                convoy.Escort!=null?"Escort   "+convoy.Escort.Name:
                convoy.Active?"Select a nearby army for escort or interception.":ShipmentStatus(convoy),small);
        }

        void DrawConvoyCounters(){
            if(help||atlasOpen)return;
            if(zoom<CounterZoom)contactRects.Clear();
            foreach(SupplyConvoy convoy in campaign.Convoys){
                if(!convoy.Active||!Project(convoy.Travel.Position,Mathf.Clamp(zoom*.004f,2.4f*Metre,.30f),out var at))continue;
                Rect tag=PlaceCounter(at+new Vector2(0,-16),true);
                if(tag.width<=0)continue;
                Color tint=convoy==selectedConvoy?Gold:StandingTint(convoy.Realm);
                if(Event.current.type==EventType.Repaint)
                    DrawHudEdge(at,new Vector2(Mathf.Clamp(at.x,tag.x,tag.xMax),tag.yMax),tint);
                Tinted(tag,tint);
                Tinted(new Rect(tag.x+1,tag.y+1,tag.width-2,tag.height-2),Ink);
                GUI.Label(tag,"W "+convoy.Number,center);
                occupied.Add(tag);
                if(!Clicked(tag,0))continue;
                ToggleLogistics(convoy);
                Event.current.Use();
                break;
            }
        }
    }
}