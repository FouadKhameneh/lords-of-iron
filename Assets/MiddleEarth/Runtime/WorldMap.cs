using System;
using System.Collections.Generic;
using MiddleEarth.Settlements;

namespace MiddleEarth {
    public enum Biome { Sea, River, Plains, Woodland, Marsh, Hills, Mountain, Snow, Ash }
    public enum Sky { Clear, Overcast, Rain, Fog, Snow, Ashfall }

    public sealed class Site {
        public readonly string Name, Region;
        public readonly double East, North;
        public readonly Realm Allegiance;
        public readonly int Stores, Fort;
        public readonly BuildingStyle Style;
        public readonly PlaceSize Size;

        public Site(string name,string region,double east,double north,Realm allegiance,int stores,int fort,
                    BuildingStyle style=BuildingStyle.Stone,PlaceSize size=PlaceSize.Town){
            Name=name;Region=region;East=east;North=north;Allegiance=allegiance;Stores=stores;Fort=fort;
            Style=style;Size=size;
        }
    }

    public struct MapPoint {
        public readonly double East, North;
        public MapPoint(double east,double north){East=east;North=north;}
        public double Distance(MapPoint other){
            double x=East-other.East,z=North-other.North;
            return Math.Sqrt(x*x+z*z);
        }
        public MapPoint Towards(MapPoint end,double fraction){
            return new MapPoint(East+(end.East-East)*fraction,North+(end.North-North)*fraction);
        }
    }

    public struct Land {
        public double Altitude, Moisture, Relief, Water;
        public Biome Biome;
    }

    public struct Conditions {
        public Sky Sky;
        public double Temperature, Travel;
    }

    public static class WorldMap {
        sealed class MapLine {
            readonly MapPoint[] points;
            readonly double minEast,maxEast,minNorth,maxNorth;

            public MapLine(params MapPoint[] points){
                this.points=points;
                minEast=maxEast=points[0].East;
                minNorth=maxNorth=points[0].North;
                foreach(MapPoint p in points){
                    minEast=Math.Min(minEast,p.East);maxEast=Math.Max(maxEast,p.East);
                    minNorth=Math.Min(minNorth,p.North);maxNorth=Math.Max(maxNorth,p.North);
                }
            }

            public double DistanceWithin(double x,double z,double radius){
                if(x<minEast-radius||x>maxEast+radius||z<minNorth-radius||z>maxNorth+radius)return radius;
                double nearest=radius*radius;
                for(int i=1;i<points.Length;i++){
                    MapPoint a=points[i-1],b=points[i];
                    double east=b.East-a.East,north=b.North-a.North;
                    double offsetX=x-a.East,offsetZ=z-a.North;
                    double t=Clamp((offsetX*east+offsetZ*north)/(east*east+north*north),0,1);
                    double dx=offsetX-east*t,dz=offsetZ-north*t;
                    nearest=Math.Min(nearest,dx*dx+dz*dz);
                }
                return Math.Sqrt(nearest);
            }
        }

        public const int Width=1200, Depth=800;
        public const double MetresPerMapUnit=2500;
        public const double HeightScale=1/MetresPerMapUnit;
        public const int MinasTirith=15, Osgiliath=16, BlackGate=17, BaradDur=19, Edoras=13;
        static readonly Site[] CentralSites={
            new Site("Grey Havens","Lindon",174,471,Realm.Lindon,4,2,BuildingStyle.Harbour,PlaceSize.City),
            new Site("Hobbiton","The Shire",266,477,Realm.Shire,5,0,BuildingStyle.Hobbit,PlaceSize.Village),
            new Site("Bree","Eriador",331,482,Realm.Bree,3,1,BuildingStyle.Timber),
            new Site("Fornost","Eriador",332,586,Realm.Wild,1,1,BuildingStyle.Ruin,PlaceSize.City),
            new Site("Rivendell","Eriador",481,523,Realm.Rivendell,3,2,BuildingStyle.Elven),
            new Site("Moria","Misty Mountains",536,407,Realm.Moria,4,3,BuildingStyle.Dwarven,PlaceSize.City),
            new Site("Caras Galadhon","Lothlórien",607,390,Realm.Lorien,4,2,BuildingStyle.Elven,PlaceSize.City),
            new Site("Woodland Realm","Mirkwood",763,572,Realm.Woodland,4,2,BuildingStyle.Elven),
            new Site("Erebor","Rhovanion",877,606,Realm.Erebor,5,3,BuildingStyle.Dwarven,PlaceSize.Fort),
            new Site("Dale","Rhovanion",878,573,Realm.Dale,4,1),
            new Site("Dol Guldur","Mirkwood",747,387,Realm.DolGuldur,4,2,BuildingStyle.Mordor,PlaceSize.Fort),
            new Site("Isengard","Gap of Rohan",488,294,Realm.Isengard,4,3,BuildingStyle.Stone,PlaceSize.Fort),
            new Site("Helm's Deep","Westfold",505,242,Realm.Westfold,4,3,BuildingStyle.Stone,PlaceSize.Fort),
            new Site("Edoras","Rohan",576,231,Realm.Rohan,6,1,BuildingStyle.Timber,PlaceSize.City),
            new Site("Pelargir","Gondor",691,108,Realm.Gondor,6,1,BuildingStyle.Harbour,PlaceSize.City),
            new Site("Minas Tirith","Gondor",738,175,Realm.Gondor,8,4,BuildingStyle.Stone,PlaceSize.City),
            new Site("Osgiliath","Anduin crossing",773.91,181,Realm.Gondor,3,1,BuildingStyle.Ruin,PlaceSize.City),
            new Site("Black Gate","Udûn",851,274,Realm.Mordor,2,3,BuildingStyle.Mordor,PlaceSize.Fort),
            new Site("Minas Morgul","Ithilien",816,165,Realm.Morgul,4,3,BuildingStyle.Mordor,PlaceSize.Fort),
            new Site("Barad-dûr","Gorgoroth",944,210,Realm.Mordor,5,4,BuildingStyle.Mordor,PlaceSize.Fort),
            new Site("Núrnen","Nurn",982,120,Realm.Mordor,6,1),
            new Site("Dol Amroth","Belfalas",599,91,Realm.DolAmroth,5,2,BuildingStyle.Harbour,PlaceSize.City),
            new Site("Tharbad","Enedwaith",395,335,Realm.Wild,2,0,BuildingStyle.Ruin)
        };

        // Camps, watches and mining outposts are scenario locations within the playable map.
        static readonly Site[] CampaignSites={
            new Site("Beorn’s House","Vales of Anduin",639,556,Realm.Beornings,4,1,BuildingStyle.Timber),
            new Site("Woodmen’s Hall","Western Mirkwood",694,481,Realm.Woodmen,4,0,BuildingStyle.Timber),
            new Site("Rangers’ Camp","North Downs",350,576,Realm.Dunedain,3,0,BuildingStyle.Timber),
            new Site("Firebeard Hold","Blue Mountains",228,551,Realm.Firebeards,4,1,BuildingStyle.Dwarven),
            new Site("Broadbeam Hold","Blue Mountains",212,607,Realm.Broadbeams,4,1,BuildingStyle.Dwarven),
            new Site("Ironfist Outpost","Eastern marches",1156,652,Realm.Ironfists,4,1,BuildingStyle.Dwarven),
            new Site("Stiffbeard Outpost","Eastern marches",1166,596,Realm.Stiffbeards,4,1,BuildingStyle.Dwarven),
            new Site("Blacklock Outpost","Eastern marches",1165,480,Realm.Blacklocks,4,1,BuildingStyle.Dwarven),
            new Site("Stonefoot Outpost","Eastern marches",1153,426,Realm.Stonefoots,4,1,BuildingStyle.Dwarven),
            new Site("Northern Mine","Eastern marches",1134,657,Realm.Wild,2,0,BuildingStyle.Dwarven),
            new Site("Highland Mine","Eastern marches",1143,602,Realm.Wild,2,0,BuildingStyle.Dwarven),
            new Site("East Ridge Mine","Eastern marches",1143,472,Realm.Wild,2,0,BuildingStyle.Dwarven),
            new Site("Southern Mine","Eastern marches",1129,419,Realm.Wild,2,0,BuildingStyle.Dwarven),
            new Site("Derndingle","Fangorn",542,315,Realm.Fangorn,4,0,BuildingStyle.Elven,PlaceSize.Hamlet),
            new Site("Drúadan Forest","Anórien",709,192,Realm.Druedain,3,0,BuildingStyle.Timber,PlaceSize.Hamlet),
            new Site("Forochel Camp","Forochel",236,708,Realm.Lossoth,3,0,BuildingStyle.Timber,PlaceSize.Village),
            new Site("Mount Gundabad","Northern Misty Mountains",533,709,Realm.Gundabad,4,2,BuildingStyle.Mordor,PlaceSize.Fort),
            new Site("Dunland Stockade","Dunland",462,273,Realm.Dunland,4,2,BuildingStyle.Timber,PlaceSize.Fort),
            new Site("Eastern Muster","Rhûn",1065,577,Realm.Rhun,5,2,BuildingStyle.Timber,PlaceSize.Town),
            new Site("East Road Muster","Rhûn",932,580,Realm.Rhun,3,1,BuildingStyle.Timber,PlaceSize.Village),
            new Site("Near Harad Camp","Near Harad",936,39,Realm.NearHarad,4,1,BuildingStyle.Timber),
            new Site("Far Harad Camp","Southern frontier",1004,13,Realm.FarHarad,4,1,BuildingStyle.Timber),
            new Site("Khand Camp","Khand",1110,42,Realm.Khand,4,1,BuildingStyle.Timber),
            new Site("South Ithilien Watch","South Ithilien",813,91,Realm.Ithilien,3,1,BuildingStyle.Stone),
            new Site("Southern Road Watch","Southern frontier",977,23,Realm.Wild,3,1,BuildingStyle.Stone),
            new Site("Eastern March Watch","Eastern marches",1080,52,Realm.Wild,3,1,BuildingStyle.Stone),
            new Site("Running River Landing","Long Lake",908,538,Realm.Wild,3,1,BuildingStyle.Harbour),
            new Site("East Bight Outpost","Eastern Mirkwood",797,434,Realm.DolGuldur,3,1,BuildingStyle.Mordor),
            new Site("Western Road Watch","Ered Luin",211,508,Realm.Wild,2,0,BuildingStyle.Ruin),
            new Site("Shire Road Camp","Eriador",253,513,Realm.Wild,2,0,BuildingStyle.Timber,PlaceSize.Hamlet),
            new Site("Old Forest Watch","Old Forest",316,466,Realm.Wild,2,0,BuildingStyle.Timber,PlaceSize.Hamlet),
            new Site("Southfarthing Road Camp","Southfarthing",265,429,Realm.Wild,2,0,BuildingStyle.Timber,PlaceSize.Hamlet),
            new Site("Forest Road Camp","Anórien",725,216,Realm.Wild,2,0,BuildingStyle.Timber,PlaceSize.Hamlet),
            new Site("Icebay Watch","Forochel",261,734,Realm.Wild,2,0,BuildingStyle.Timber,PlaceSize.Hamlet)
        };

        static readonly MapLine Misty=new MapLine(P(525,716),P(511,640),P(508,563),P(522,493),P(534,425),P(514,355),P(493,319));
        static readonly MapLine Blue=new MapLine(P(173,698),P(192,643),P(194,574),P(207,517));
        static readonly MapLine White=new MapLine(P(475,222),P(528,207),P(583,179),P(642,184),P(708,165));
        static readonly MapLine Shadow=new MapLine(P(848,270),P(829,228),P(828,190),P(816,145),P(842,103),P(921,88),P(1039,91));
        static readonly MapLine Ash=new MapLine(P(865,281),P(916,282),P(979,280),P(1061,269));
        static readonly MapLine Grey=new MapLine(P(577,692),P(640,717),P(707,693),P(793,696),P(846,677));
        static readonly MapLine Anduin=new MapLine(P(600,727),P(615,661),P(604,598),P(621,549),P(617,492),P(638,440),P(629,393),
            P(651,344),P(674,311),P(718,271),P(737,231),P(774,181),P(751,147),P(691,108),P(705,79),P(666,48),P(645,34));
        static readonly MapLine Greyflood=new MapLine(P(517,438),P(491,413),P(460,390),P(426,368),P(395,335),P(360,296),P(305,268),P(252,230));
        static readonly MapLine Running=new MapLine(P(880,597),P(887,542),P(916,494),P(951,443),P(972,377),P(1030,337),P(1087,360));
        static readonly MapPoint[] Crossings={P(774,181),P(691,108),P(629,393),P(621,549),P(395,335),P(916,494)};
        static readonly MapLine GateCut=new MapLine(P(807,316),P(831,291),P(851,274),P(871,255),P(896,239));
        static readonly MapLine MorgulVale=new MapLine(P(777,170),P(817,165),P(836,159),P(869,174));
        static readonly MapLine HighPass=new MapLine(P(466,514),P(485,527),P(510,538),P(542,533),P(561,530));
        static readonly MapLine Dimrill=new MapLine(P(506,419),P(536,407),P(561,396),P(584,390));
        public static readonly Site[] Sites=BuildSites();
        static readonly int[] AllSites=SiteIndices();

        static int[] SiteIndices(){
            var indices=new int[Sites.Length];
            for(int i=0;i<indices.Length;i++)indices[i]=i;
            return indices;
        }

        static Site[] BuildSites(){
            var sites=new List<Site>(CentralSites);
            foreach(Place place in Places.LateThirdAge){
                Realm realm=PlaceRealm(place);
                int stores=place.Size==PlaceSize.City?5:place.Size==PlaceSize.Town?3:2;
                int fort=place.Size==PlaceSize.Fort?3:place.Size==PlaceSize.City?2:0;
                sites.Add(PlaceOnLand(new Site(place.Name,place.Region,place.East,place.North,realm,
                    stores,fort,place.Style,place.Size)));
            }
            foreach(Site site in CampaignSites)sites.Add(PlaceOnLand(site));
            return sites.ToArray();
        }

        static Realm PlaceRealm(Place place){
            switch(place.Region){
                case "The Shire":
                    if(place.East>=297)return Realm.Buckland;
                    if(place.Name=="Tuckborough"||place.Name=="Tookbank"||place.Name=="Great Smials"||
                        place.Name=="Whitwell"||place.Name=="Pincup")return Realm.Tookland;
                    return Realm.Shire;
                case "Bree-land":return Realm.Bree;
                case "Lindon":return Realm.Lindon;
                case "Long Lake":return Realm.LakeTown;
                case "Iron Hills":return Realm.IronHills;
                case "Belfalas":return Realm.DolAmroth;
                case "Ithilien":return Realm.Ithilien;
                case "Westfold":return Realm.Westfold;
                case "High Pass":return Realm.GoblinTown;
                case "Havens of Umbar":return Realm.Umbar;
                default:return Enum.TryParse(place.Allegiance,out Realm realm)?realm:Realm.Wild;
            }
        }

        static Site PlaceOnLand(Site site){
            var anchor=P(site.East,site.North);
            if(Contains(anchor)&&Passable(anchor,Sample(anchor)))return site;
            for(int step=1;step<=8;step++){
                for(int direction=0;direction<12;direction++){
                    double angle=direction*Math.PI/6;
                    var candidate=P(site.East+Math.Cos(angle)*step*1.5,site.North+Math.Sin(angle)*step*1.5);
                    if(!Contains(candidate)||!Passable(candidate,Sample(candidate)))continue;
                    return new Site(site.Name,site.Region,candidate.East,candidate.North,site.Allegiance,
                        site.Stores,site.Fort,site.Style,site.Size);
                }
            }
            throw new InvalidOperationException("No passable land near "+site.Name+".");
        }

        static MapPoint P(double east,double north){return new MapPoint(east,north);}
        public static MapPoint Position(int site){return P(Sites[site].East,Sites[site].North);}
        public static bool Contains(MapPoint p){return p.East>=0&&p.East<=Width&&p.North>=0&&p.North<=Depth;}
        public static Land Sample(MapPoint p){return Sample(p.East,p.North);}
        public static bool Passable(MapPoint p,Land ground){
            if(ground.Biome==Biome.Sea)return false;
            if(ground.Biome!=Biome.River)return true;
            if(NearCrossing(p.East,p.North)&&Math.Abs(p.North-181)<9)return OnBoatBridge(p);
            foreach(MapPoint crossing in Crossings)if(crossing.Distance(p)<12)return true;
            return false;
        }
        internal static int[] SitesInSquare(MapPoint centre,double halfWidth){
            var indices=new List<int>();
            for(int i=0;i<Sites.Length;i++){
                Site site=Sites[i];
                if(Math.Abs(site.East-centre.East)<=halfWidth&&Math.Abs(site.North-centre.North)<=halfWidth)
                    indices.Add(i);
            }
            return indices.ToArray();
        }

        public static int NearestSite(MapPoint p,double range){return NearestSite(p,range,AllSites);}

        internal static int NearestSite(MapPoint p,double range,int[] candidates){
            int result=-1;
            double nearest=range*range;
            foreach(int i in candidates){
                double east=p.East-Sites[i].East,north=p.North-Sites[i].North;
                double distance=east*east+north*north;
                if(distance>=nearest)continue;
                nearest=distance;
                result=i;
            }
            return result;
        }
        static double Clamp(double value,double min,double max){return Math.Max(min,Math.Min(max,value));}
        static double Smooth(double value){value=Clamp(value,0,1);return value*value*(3-2*value);}
        static double Mix(double a,double b,double t){return a+(b-a)*t;}

        public static double Noise(double east,double north,int seed){
            int x=(int)Math.Floor(east),z=(int)Math.Floor(north);
            double u=Smooth(east-x),v=Smooth(north-z);
            return Mix(Mix(Hash(x,z,seed),Hash(x+1,z,seed),u),Mix(Hash(x,z+1,seed),Hash(x+1,z+1,seed),u),v);
        }

        static double Hash(int x,int z,int seed){
            unchecked {
                uint value=(uint)(x*374761393+z*668265263+seed*1274126177);
                value=(value^(value>>13))*1274126177;
                return (value^(value>>16))/4294967295d;
            }
        }

        static double Ellipse(double x,double z,double east,double north,double radiusX,double radiusZ){
            double dx=(x-east)/radiusX,dz=(z-north)/radiusZ;
            return Math.Sqrt(dx*dx+dz*dz);
        }

        static double Ridge(double x,double z,MapLine line,double width){
            return Smooth(1-line.DistanceWithin(x,z,width)/width);
        }

        static double Landform(double x,double z,double east,double north,double width,double depth){
            if(Math.Abs(x-east)>=width||Math.Abs(z-north)>=depth)return 0;
            return Smooth(1-Ellipse(x,z,east,north,width,depth));
        }

        internal const double BridgeHalfSpan=165,BridgeHalfWidth=6;
        internal static readonly MapPoint OsgiliathBridge=new MapPoint(774,181);
        internal static double CrossingRoadNorth(double eastMetres){
            double approach=Math.Max(0,Math.Abs(eastMetres)-BridgeHalfSpan);
            return Math.Sin(approach/94)*9;
        }
        internal static bool NearCrossing(double x,double z)=>Math.Abs(x-774)<20&&Math.Abs(z-181)<12;
        internal static double ChannelBank(double x,double z){
            double north=z-181;
            double metres=north*MetresPerMapUnit;
            double local=774+.24*north+(14*Math.Sin(metres/175)-7*Math.Sin(metres/91))*HeightScale;
            double bend=(north>0?-37.0/50:23.0/34);
            double broad=north*bend+774;
            double blend=Smooth((Math.Abs(north)-3)/9);
            double centre=Mix(local,broad,blend)+blend*(Noise(x/22,z/25,43)-.5)*-7
                +blend*bend*(Noise(x/26,z/23,21)-.5)*7;
            double width=Mix((145+7*Math.Sin(metres/210)+3*Math.Sin(metres/88))*HeightScale,3.5*Math.Sqrt(1+bend*bend),blend);
            return Math.Abs(x-centre)-width;
        }
        internal static bool OnBoatBridge(MapPoint point)=>
            Math.Abs(point.East-774)<=BridgeHalfSpan*HeightScale&&Math.Abs(point.North-181)<=BridgeHalfWidth*HeightScale;
        internal static MapPoint BridgeEnd(int bank)=>new MapPoint(774+bank*BridgeHalfSpan*HeightScale,181);

        public static Land Sample(double x,double z){
            double broad=Noise(x/95,z/95,8),detail=Noise(x/12,z/12,32);
            double coast=z>245?Mix(246,132,Smooth((z-245)/190)):Mix(711,246,Smooth(z/245));
            coast+=36*Math.Sin(z*.025)+29*(broad-.5)+15*(detail-.5);
            double shore=x-coast;
            double lake=Math.Min(Ellipse(x,z,976,145,46,13),Ellipse(x,z,1093,361,37,55));
            if(shore<0||lake<1){
                double depth=shore<0?-shore:(1-lake)*28;
                double surface=shore<0?0:x<1030?150:82;
                return new Land{Altitude=surface,Moisture=1,Water=Smooth(depth/13),Biome=Biome.Sea};
            }

            double warpX=(Noise(x/29,z/29,54)-.5)*21,warpZ=(Noise(x/33,z/33,78)-.5)*20;
            double rx=x+warpX,rz=z+warpZ;
            double misty=Ridge(rx,rz,Misty,65)*3060*(.58+.42*Smooth((z-332)/70));
            double ridge=Math.Max(misty,Math.Max(Ridge(rx,rz,Blue,41)*1920,Ridge(rx,rz,White,56)*2640));
            ridge=Math.Max(ridge,Math.Max(Ridge(rx,rz,Shadow,38)*2190,Ridge(rx,rz,Ash,36)*1980));
            ridge=Math.Max(ridge,Ridge(rx,rz,Grey,59)*2290);
            ridge=Math.Max(ridge,Smooth(1-Ellipse(x,z,877,613,23,29))*2250);
            double westfoldPass=1-.76*Smooth(1-Ellipse(x,z,492,294,41,23));
            ridge*=westfoldPass*(1-.91*Ridge(x,z,GateCut,32))*(1-.86*Ridge(x,z,MorgulVale,21));
            ridge*=(1-.81*Ridge(x,z,HighPass,24))*(1-.78*Ridge(x,z,Dimrill,19));
            double volcano=Ellipse(x,z,909,219,27,23);
            ridge=Math.Max(ridge,Smooth(1-volcano)*1890-Smooth(1-volcano/.26)*760);
            double flutes=1-Math.Abs(Noise(rx/15,rz/20,31)*2-1);
            double cliffs=1-Math.Abs(Noise(rx/5,rz/7,56)*2-1);
            double relief=ridge*(.69+.37*flutes*flutes+.08*cliffs);
            // Cut smaller spurs and gullies into the ranges while leaving the passes low.
            double spurs=Noise(x/4.6,z/5.8,84);
            double gullies=1-Math.Abs(Noise(x/1.55,z/2.1,63)*2-1);
            relief+=ridge/3060*((spurs-.4)*420-gullies*gullies*135);
            double baseHeight=53+broad*broad*350+62*detail+22*Noise(x/3.8,z/4.6,94);
            double elevation=(baseHeight+relief)*Smooth(shore/37);
            double mordorEdge=Ellipse(x,z,966,188,133,110)+(broad-.5)*.17;
            bool mordor=mordorEdge<1;
            elevation+=230*Smooth((1.05-mordorEdge)/.39);
            if(lake<1.23)elevation=Mix(x<1030?150:82,elevation,Smooth((lake-1)/.23));
            double meanderX=x+(Noise(x/22,z/25,43)-.5)*7;
            double meanderZ=z+(Noise(x/26,z/23,21)-.5)*7;
            const double riverInfluence=50;
            double river=Math.Min(Anduin.DistanceWithin(meanderX,meanderZ,riverInfluence),
                Math.Min(Greyflood.DistanceWithin(meanderX,meanderZ,riverInfluence/1.4)*1.4,
                    Running.DistanceWithin(meanderX,meanderZ,riverInfluence/1.5)*1.5));
            double valley=(1-Smooth(river/25))*(1-Smooth(ridge/1750));
            elevation=Mix(elevation,(29+z*.19)*Smooth(shore/20),valley*.94);
            // Local elevation around the White City, Edoras and the cone of Mount Doom.
            elevation+=135*Landform(x,z,737.72,175.18,1.34,.83);
            elevation+=76*Landform(x,z,576,231,.54,.37);
            elevation+=340*Landform(x,z,909,219,1.4,1.2)-96*Landform(x,z,909,219,.26,.23);
            double riverWater=(1-Smooth((river-1.2)/3.3))*(1-Smooth((ridge-950)/250));
            double damp=Clamp(.25+.54*broad+.35*(1-Smooth(river/50))-.25*Smooth((x-800)/380),0,1);
            double forestX=x+(Noise(x/38,z/53,113)-.5)*35+(detail-.5)*12;
            double forestZ=z+(Noise(x/51,z/36,117)-.5)*32;
            double forestEdge=Math.Min(Ellipse(forestX,forestZ,735,516,76,110),Ellipse(forestX,forestZ,749,419,69,68));
            forestEdge=Math.Min(forestEdge,Math.Min(Ellipse(forestX,forestZ,601,393,33,36),
                Math.Min(Ellipse(forestX,forestZ,533,312,39,31),Ellipse(forestX,forestZ,336,444,44,31))));
            bool marsh=Ellipse(forestX,forestZ,805,255,48,32)<1&&ridge<260;
            bool woods=forestEdge<.90+(broad-.5)*.22&&detail>.18;
            Biome biome=Biome.Plains;
            if(river<3.5&&ridge<1100)biome=Biome.River;
            else if(elevation>2020||(z>697&&elevation>930))biome=Biome.Snow;
            else if(elevation>1040)biome=Biome.Mountain;
            else if(marsh)biome=Biome.Marsh;
            else if(mordor&&!(z<162&&lake<2.3))biome=Biome.Ash;
            else if(woods||damp>.67&&ridge>110&&z>265)biome=Biome.Woodland;
            else if(elevation>380)biome=Biome.Hills;
            if(NearCrossing(x,z)){
                double bank=ChannelBank(x,z);
                // Replace the broad river symbol with a single reach. Shore samples remain dry.
                if(biome==Biome.River||bank<=0)biome=bank<=0?Biome.River:Biome.Plains;
                riverWater=bank<=0?1:0;
            }
            return new Land{Altitude=elevation,Moisture=damp,Relief=ridge,Water=riverWater,Biome=biome};
        }

        public static Conditions Weather(double east,double north,int day){
            Land land=Sample(east,north);
            double front=Noise((east-day*31)/151,(north+day*9)/138,67);
            double moisture=front*.72+land.Moisture*.31;
            double temperature=18-north*.013-Math.Max(0,land.Altitude)*.0065
                +5*Math.Sin((day+2)/6.0)+(front-.5)*7;
            Sky sky=Sky.Clear;
            double travel=1;
            if(land.Biome==Biome.Ash&&front>.47){sky=Sky.Ashfall;travel=.76;}
            else if(temperature<1&&moisture>.43){sky=Sky.Snow;travel=.62;}
            else if(moisture>.69){sky=Sky.Rain;travel=.74;}
            else if(land.Moisture>.65&&moisture>.46){sky=Sky.Fog;travel=.83;}
            else if(moisture>.48){sky=Sky.Overcast;}
            return new Conditions{Sky=sky,Temperature=temperature,Travel=travel};
        }
    }

}
