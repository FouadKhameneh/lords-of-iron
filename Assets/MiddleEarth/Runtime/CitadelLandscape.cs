using System;
using System.Linq;
using MiddleEarth.Settlements;
using UnityEngine;
using static MiddleEarth.CitadelMesh.Finish;

namespace MiddleEarth {
    static class CitadelLandscape {
        public const float WhiteCentre=685,OuterRadius=600,RingWidth=84,LevelHeight=43;
        public const float GateHalfSpan=480;
        public const int RingCount=7;
        public static readonly int[] Landmarks=Enumerable.Range(0,WorldMap.Sites.Length).Where(IsLandmark).ToArray();
        public static bool IsLandmark(int site)=>site==WorldMap.MinasTirith||site==WorldMap.BlackGate||
            site>=0&&WorldMap.Sites[site].Style==BuildingStyle.Dwarven;

        public static float Radius(int level)=>OuterRadius-level*RingWidth;
        public static float TerraceHeight(int level)=>4+LevelHeight*level;
        public static float Floor(MapPoint point){
            Site city=WorldMap.Sites[WorldMap.MinasTirith];
            if(Math.Abs(point.East-city.East)>.25||Math.Abs(point.North-city.North)>.52)return 0;
            double north=(point.North-city.North)*WorldMap.MetresPerMapUnit-WhiteCentre;
            double east=(point.East-city.East)*WorldMap.MetresPerMapUnit;
            double radius=Math.Sqrt(east*east+north*north);
            if(radius>OuterRadius)return 0;
            int level=Math.Min(RingCount-1,(int)((OuterRadius-radius)/RingWidth));
            return TerraceHeight(level);
        }

        public static bool ClearOfPlants(MapPoint point,int[] sites){
            foreach(int site in sites){
                if(!IsLandmark(site))continue;
                var place=WorldMap.Sites[site];
                double x=(point.East-place.East)*WorldMap.MetresPerMapUnit;
                double z=(point.North-place.North)*WorldMap.MetresPerMapUnit;
                if(Math.Abs(x)<22&&Math.Abs(z)<650)return true;
                if(site==WorldMap.BlackGate){
                    if(Math.Abs(x)<590&&Math.Abs(z-85)<690)return true;
                }else if(site==WorldMap.MinasTirith){
                    if(x*x+(z-WhiteCentre)*(z-WhiteCentre)<630*630)return true;
                }else if(Math.Abs(x)<310&&z>-25&&z<690)return true;
            }
            return false;
        }

        static float Peak(float x,float z,float cx,float cz,float width,float depth,float height){
            float a=(x-cx)/width,b=(z-cz)/depth;
            return Mathf.Max(0,1-Mathf.Sqrt(a*a+b*b))*height;
        }

        static float Ridge(int site,float x,float z){
            float side=Mathf.Abs(x);
            float height;
            if(site==WorldMap.BlackGate){
                float spine=750+Mathf.Abs(z-90)*.28f;
                height=Mathf.Max(Peak(side,z,spine,100,445,1240,630),
                    Peak(side,z,1170,420,720,1060,1050));
                height=Mathf.Max(height,Peak(side,z,575,110,208,460,302));
                height*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(364,495,side));
            }else if(site==WorldMap.MinasTirith){
                height=Mathf.Max(Peak(x,z,-320,1320,1100,810,1430),Peak(x,z,499,1370,1030,860,1150));
                height=Mathf.Max(height,Peak(side,z,890,993,690,1000,860));
                height=Mathf.Max(height,Peak(side,z,1250,610,586,970,565));
                float radius=Mathf.Sqrt(x*x+(z-WhiteCentre)*(z-WhiteCentre));
                float limit=Mathf.Lerp(595,185,Mathf.SmoothStep(0,1,Mathf.InverseLerp(620,980,z)));
                height*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(limit-40,limit+140,radius));
            }else{
                float peak=WorldMap.Sites[site].Name switch {"Erebor"=>1550,"Moria"=>1340,_=>920+(site%4)*102};
                height=Mathf.Max(Peak(x,z,0,795,1070,920,peak),Peak(side,z,690,570,900,990,peak*.61f));
                height=Mathf.Max(height,Peak(side,z,310,290,400,465,peak*.46f));
                float entrance=Mathf.Max(side-60,z-110);
                height*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-15,75,entrance));
            }
            return height;
        }

        public static void BuildMountains(CitadelMesh rock,CitadelMesh roof,int site){
            const int columns=112,rows=92;
            const float step=36;
            var points=new Vector3[columns+1,rows+1];
            int seed=site*61;
            for(int iz=0;iz<=rows;iz++)for(int ix=0;ix<=columns;ix++){
                float x=(ix-columns/2)*step,z=(iz-36)*step;
                uint variation=PixelWorldPack.Hash(ix+seed,iz);
                x+=((variation&255)/255f-.5f)*19;
                z+=((variation>>8&255)/255f-.5f)*19;
                float ridge=Ridge(site,x,z);
                float fold=(float)WorldMap.Noise(x/176,z/234,seed);
                float strata=(float)WorldMap.Noise(x/61+fold,z/143,seed+27);
                float rough=(float)WorldMap.Noise(x/38,z/54,seed+10);
                float height=ridge*(.78f+fold*.38f+strata*.13f+rough*.034f);
                height+=Mathf.Min(1,ridge/110)*(rough-.5f)*28;
                float border=Mathf.Min(Mathf.Min(ix,columns-ix),Mathf.Min(iz,rows-iz));
                height*=Mathf.SmoothStep(0,1,border/6);
                points[ix,iz]=new Vector3(x,height-3,z);
            }
            for(int iz=0;iz<rows;iz++)for(int ix=0;ix<columns;ix++){
                Vector3 a=points[ix,iz],b=points[ix,iz+1],c=points[ix+1,iz+1],d=points[ix+1,iz];
                if(a.y<0&&b.y<0&&c.y<0&&d.y<0)continue;
                Vector3 middle=(a+b+c+d)*.25f;
                bool chamber=roof!=null&&ix>=47&&ix<65&&iz>=38&&iz<57;
                // Close each exposed cut face down to bedrock along the exact roof seam.
                if(chamber){
                    void Lining(Vector3 p,Vector3 q){
                        rock.Face(new Vector3(p.x,-3,p.z),p,q,new Vector3(q.x,-3,q.z),Basalt,-.6f);
                    }
                    if(ix==47)Lining(a,b);
                    if(ix==64)Lining(c,d);
                    if(iz==56)Lining(b,c);
                }
                var mesh=chamber?roof:rock;
                void Triangle(Vector3 p,Vector3 q,Vector3 r){
                    float slope=Vector3.Cross(q-p,r-p).normalized.y;
                    bool snow=site!=WorldMap.BlackGate&&middle.y>760+140*Mathf.Sin(middle.x/67)&&slope>.31f;
                    var stone=snow?Snow:site==WorldMap.BlackGate?Basalt:
                        slope>.58f&&middle.y<65?Moss:Rock;
                    float light=Mathf.Lerp(-1.4f,.65f,Mathf.Clamp01(middle.y/550));
                    mesh.Face(p,q,q,r,stone,light);
                }
                Triangle(a,b,c);
                Triangle(a,c,d);
            }
        }
    }
}
