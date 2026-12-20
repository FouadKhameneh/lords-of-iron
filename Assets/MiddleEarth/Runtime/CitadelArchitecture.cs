using System;
using UnityEngine;
using static MiddleEarth.CitadelMesh.Finish;
using static MiddleEarth.CitadelLandscape;

namespace MiddleEarth {
    static class CitadelArchitecture {
        static Vector3 Point(float x,float y,float z)=>new Vector3(x,y,z);
        static Vector3 Ring(float angle,float radius,float y)=>Point(Mathf.Sin(angle)*radius,y,WhiteCentre-Mathf.Cos(angle)*radius);

        static void Spire(CitadelMesh mesh,Vector3 basePoint,float radius,float height,bool royal=false){
            mesh.Round(basePoint,radius*1.2f,height*.16f,radius,Limestone);
            mesh.Round(basePoint+Vector3.up*(height*.16f),radius,height*.62f,radius*.93f,Windows);
            mesh.Round(basePoint+Vector3.up*(height*.78f),radius*.92f,height*.04f,radius*1.13f,Brass);
            mesh.Round(basePoint+Vector3.up*(height*.82f),radius*1.13f,height*.18f,radius*1.13f,Limestone);
            mesh.Round(basePoint+Vector3.up*height,radius*1.24f,radius*(royal?3.2f:1.75f),0,royal?Copper:Slate);
            if(royal)mesh.Round(basePoint+Vector3.up*(height+radius*2.55f),radius*.27f,radius*1.3f,0,Brass);
        }

        static void DistrictHouse(CitadelMesh mesh,Vector3 foot,float angle,float width,float depth,float height,bool green){
            mesh.Box(foot,width,height,depth,Windows,angle);
            mesh.Box(foot+Vector3.up*height,width+1.4f,1.2f,depth+1.4f,Limestone,angle);
            mesh.Box(foot+Vector3.up*(height+1),width+2,depth*.47f,depth+2,green?Copper:Slate,angle,.18f);
        }

        public static void WhiteCity(CitadelMesh mesh){
            var random=new System.Random(7241);
            for(int level=0;level<RingCount;level++){
                float radius=Radius(level),floor=TerraceHeight(level);
                float inner=level==RingCount-1?0:Radius(level+1);
                float lower=level==0?-.8f:TerraceHeight(level-1)-1;
                int sections=4*Mathf.CeilToInt(2*Mathf.PI*radius/64);
                float arc=2*Mathf.PI/sections;
                float gateAngle=level==0?0:level%2==0?.35f:-.35f;
                for(int i=0;i<sections;i++){
                    float angle=i*arc+gateAngle;
                    float left=angle-arc*.5f,right=angle+arc*.5f;
                    Vector3 a=Ring(left,radius,floor),b=Ring(right,radius,floor);
                    Vector3 c=Ring(right,inner,floor),d=Ring(left,inner,floor);
                    mesh.Face(a,d,c,b,Paving);
                    mesh.Face(Ring(left,radius,lower),a,b,Ring(right,radius,lower),Limestone);
                    float length=(a-b).magnitude;
                    Vector3 centre=(a+b)*.5f;
                    float parapet=level==0?17:8;
                    if(i>0){
                        mesh.Box(centre,length+.4f,parapet,6,Limestone,angle);
                        mesh.Box(centre+Vector3.up*parapet,length+.4f,1.4f,7,Granite,angle);
                        for(int k=0;k<3;k++)mesh.Box(Ring(angle+(k-1)*arc/3,radius-.15f,floor+parapet+1),
                            length*.18f,2.25f,5,Limestone,angle);
                    }else{
                        float rise=level==0?28:17;
                        int steps=level==0?10:86;
                        float start=level==0?0:TerraceHeight(level-1);
                        float run=level==0?12:68;
                        for(int s=0;s<steps;s++){
                            float t=(s+.5f)/steps;
                            mesh.Box(Ring(angle,radius+run*(1-t),start-.15f),10,
                                .15f+(floor-start)*(s+1)/steps,run/steps+.05f,Limestone,angle);
                        }
                        float offset=level==0?17:12;
                        mesh.Box(centre+Vector3.up*(rise-6),offset*2,8,13,Limestone,angle);
                        mesh.Box(centre+Vector3.up*(rise+2),length+6,4,15,Slate,angle,.7f);
                        if(level==0){
                            mesh.Box(centre,18,rise-6,3,Banner);
                            for(int band=0;band<4;band++)
                                mesh.Box(centre+Point(0,2+band*6,-1.6f),17,.7f,.5f,Brass);
                            mesh.Box(centre+Point(0,0,-1.8f),.8f,rise-6,.55f,Brass);
                        }
                        for(int side=-1;side<=1;side+=2){
                            Vector3 tower=Ring(angle+side*offset/radius,radius+3,lower);
                            Spire(mesh,tower,level==0?10:7,floor-lower+rise+8,true);
                        }
                    }
                    if(i%5==2)Spire(mesh,Ring(left,radius,lower),5.7f,floor-lower+parapet+8);
                    if(i%4==1)mesh.Box(Ring(angle,radius+3.4f,floor+parapet-9),3.3f,8,.45f,Banner,angle);
                }

                if(level==RingCount-1)break;
                for(int row=0;row<2;row++){
                    float avenue=radius-22-row*32;
                    int plots=Mathf.FloorToInt(2*Mathf.PI*avenue/23);
                    for(int i=0;i<plots;i++){
                        float angle=(i+.5f)*2*Mathf.PI/plots;
                        float delta=Mathf.DeltaAngle(angle*Mathf.Rad2Deg,gateAngle*Mathf.Rad2Deg)*Mathf.Deg2Rad;
                        float stairs=(level+1)%2==0?.35f:-.35f;
                        if(Mathf.Abs(Mathf.DeltaAngle(angle*Mathf.Rad2Deg,stairs*Mathf.Rad2Deg))*Mathf.Deg2Rad*avenue<18)continue;
                        if(Mathf.Abs(delta)*avenue<23||Mathf.Abs(Mathf.Sin(angle))*avenue<16||random.Next(10)==0)continue;
                        Vector3 house=Ring(angle,avenue+random.Next(-3,4),floor);
                        if(i%17==3)Spire(mesh,house,6,random.Next(26,41));
                        else DistrictHouse(mesh,house,angle,random.Next(11,20),random.Next(12,21),random.Next(7,20),i%7==0);
                    }
                }
            }
            float high=TerraceHeight(RingCount-1);
            mesh.Box(Point(0,high,WhiteCentre),91,25,83,Limestone);
            mesh.Box(Point(0,high+25,WhiteCentre),94,12,87,Slate,0,.72f);
            for(int side=-1;side<=1;side+=2){
                Spire(mesh,Point(side*43,high,WhiteCentre-34),11,49,true);
                Spire(mesh,Point(side*32,high,WhiteCentre+35),13,63,true);
            }
            Spire(mesh,Point(0,high+27,WhiteCentre),19,98,true);
            for(int side=-1;side<=1;side+=2){
                for(int i=0;i<9;i++){
                    float distance=115+i*34;
                    mesh.Box(Point(side*16,0,-distance),1.3f,8,1.3f,Brass);
                    mesh.Box(Point(side*18,3,-distance),4,5,.35f,Banner);
                }
            }
            Road(mesh,0,-500,85,24,Paving);
        }

        static void Road(CitadelMesh mesh,float x,float start,float end,float width,CitadelMesh.Finish surface){
            for(float z=start;z<end;z+=16){
                float finish=Mathf.Min(z+16,end);
                mesh.Face(Point(x-width/2,.12f,z),Point(x-width/2,.12f,finish),
                    Point(x+width/2,.12f,finish),Point(x+width/2,.12f,z),surface);
            }
        }

        static void IronTower(CitadelMesh mesh,float x,float z,float height,float width){
            Vector3 foot=Point(x,-2,z);
            mesh.Box(foot,width*1.25f,height*.75f,width*1.25f,Iron,0,.7f);
            mesh.Box(foot+Vector3.up*(height*.74f),width,height*.24f,width,Basalt);
            mesh.Box(foot+Vector3.up*(height*.91f),width*1.08f,4,width*1.08f,Iron);
            for(int side=-1;side<=1;side+=2){
                mesh.Box(Point(x+side*width*.37f,height*.96f,z),width*.22f,height*.32f,width*.85f,Iron,0,.025f);
                for(int i=0;i<3;i++){
                    mesh.Box(Point(x+side*width*.23f,height*(.77f+i*.044f),z-width*.506f),width*.18f,1.35f,.65f,Ember);
                }
            }
            mesh.Box(Point(x,height*.96f,z),width*.51f,height*.12f,width*.51f,Iron,0,.3f);
        }

        public static void BlackGate(CitadelMesh mesh){
            const float line=85;
            var random=new System.Random(91);
            for(int side=-1;side<=1;side+=2){
                for(int i=0;i<440;i++){
                    float x=side*random.Next(45,480),z=random.Next(-351,450);
                    if(x*x+(z-line)*(z-line)>490*490)continue;
                    float size=random.Next(2,14);
                    mesh.Box(Point(x,0,z),size,size*.36f,size*.67f,Iron,i,.31f);
                }
                for(int i=0;i<11;i++){
                    float x=side*(60+i*40);
                    mesh.Box(Point(x,-3,line),40.3f,65,26,Basalt);
                    mesh.Box(Point(x,51,line),40.3f,7,30,Iron);
                    mesh.Box(Point(x,61,line),40.3f,4,29,Granite);
                    for(int j=-1;j<=1;j++){
                        mesh.Box(Point(x+j*12,-2,line-15),6,69,10,Iron,0,.5f);
                        mesh.Box(Point(x+j*12,64,line-11),6,14,7,Iron,0,.02f);
                    }
                    if(i%3==2)IronTower(mesh,x,line,95+i*3,25);
                }
                IronTower(mesh,side*51,line-4,130,42);
                IronTower(mesh,side*(GateHalfSpan-14),line,161,62);
                mesh.Box(Point(side*17,-1,line),33,59,10,Iron);
                for(int j=0;j<5;j++){
                    mesh.Box(Point(side*(3+j*6),0,line-6),2,57,3,Granite);
                    mesh.Box(Point(side*17,j*12+4,line-8),33,2.8f,2,Iron);
                }
                for(int i=0;i<7;i++){
                    float z=-32-i*27;
                    mesh.Box(Point(side*26,0,z),4,6,4,Iron);
                    mesh.Round(Point(side*26,6,z),2,5,0,Ember);
                }
            }
            mesh.Box(Point(0,58,line),82,8,17,Iron);
            for(int i=-4;i<=4;i++)mesh.Box(Point(i*7,66,line),6,13,9,Iron,0,0);
            Road(mesh,0,-480,510,42,Granite);
        }

        public static void MountainHall(CitadelMesh mesh,int site){
            bool deep=WorldMap.Sites[site].Size==Settlements.PlaceSize.City||WorldMap.Sites[site].Size==Settlements.PlaceSize.Fort;
            float height=deep?91:59;
            float lintel=height*.67f;
            mesh.Box(Point(0,-2,413),713,2.07f,708,Shadow);
            mesh.Box(Point(0,0,727),716,118,58,Basalt);
            // Recessed bronze doors hide the mountain shell in the exterior view.
            mesh.Box(Point(0,0,69),42,lintel,5,Shadow);
            for(int side=-1;side<=1;side+=2){
                mesh.Box(Point(side*10,1,64),19,lintel-3,4,Iron);
                mesh.Box(Point(side*2,2,61),1,lintel-5,2,Brass);
                for(int k=0;k<4;k++){
                    float y=5+k*(lintel-9)/4;
                    mesh.Box(Point(side*11,y,61),15,1.1f,2,Brass);
                    mesh.Box(Point(side*10,y+3,61),3,4,2,Ember,0,.28f);
                }
                mesh.Box(Point(side*328,0,400),55,101,671,Basalt);
                mesh.Box(Point(side*189,0,103),240,69,54,Basalt);
                for(int bay=0;bay<11;bay++){
                    float z=126+bay*56;
                    mesh.Box(Point(side*304,0,z),33,125,25,Iron,0,.62f);
                    mesh.Box(Point(side*293,56,z),6,35,14,Brass);
                    mesh.Box(Point(side*289,63,z),4,20,6,Ember);
                }
                mesh.Box(Point(side*22,0,382),3,.32f,550,Brass);
                for(int i=0;i<4;i++){
                    float x=side*(28+16*i);
                    float top=height-i*9;
                    mesh.Box(Point(x,-2,74+i*4),17,top,44,Granite);
                    mesh.Box(Point(x,top-3,74+i*4),18,4,46,Brass);
                    mesh.Box(Point(x,7,49+i*4),5,top-15,7,Iron);
                    mesh.Box(Point(x,10,45+i*4),1.2f,top-21,1,Brass);
                    mesh.Box(Point(x,top,74+i*4),18,17,44,Copper,0,.32f);
                }
                for(int row=0;row<4;row++){
                    float x=side*(19+row*2);
                    mesh.Box(Point(x,0,49+row*2),2.6f,lintel,12,Brass);
                    mesh.Box(Point(x,lintel-row*3,49+row*2),40+row*3,2.7f,10,Brass);
                }
                // Stepped piers and blazing hearths flank a clear axial avenue.
                for(int i=0;i<8;i++){
                    float z=141+i*57;
                    float x=side*48;
                    mesh.Box(Point(x,0,z),26,8,26,Iron);
                    mesh.Box(Point(x,8,z),18,56,18,Granite,0,.75f);
                    mesh.Box(Point(x,64,z),16,9,16,Brass,0,1.55f);
                    mesh.Box(Point(x,73,z),28,5,28,Iron);
                    mesh.Box(Point(x-side*9,9,z),2,52,3,Brass);
                    mesh.Round(Point(side*31,0,z),4,6,5,Iron);
                    mesh.Round(Point(side*31,6,z),4,9,0,Ember);
                }
                for(int row=0;row<3;row++){
                    float x=side*(107+row*77),baseY=10+row*17;
                    mesh.Box(Point(x,0,371),75,baseY,466,Basalt);
                    for(int i=0;i<10;i++){
                        float z=166+i*45;
                        float top=baseY+18+(i+site)%4*5;
                        mesh.Box(Point(x,baseY,z),52,top-baseY,36,Windows);
                        mesh.Box(Point(x,top,z),55,3,39,Brass);
                        mesh.Box(Point(x,top+3,z),53,11,39,Copper,0,.48f);
                        if(i%3==1)mesh.Round(Point(x,top+14,z),8,16,3,Iron,8);
                    }
                }
                for(int i=0;i<5;i++){
                    float z=-27-i*42;
                    mesh.Box(Point(side*24,0,z),7,7,7,Granite);
                    mesh.Box(Point(side*24,7,z),8,2,8,Brass);
                    mesh.Round(Point(side*24,9,z),3,6,0,Ember);
                }
            }
            mesh.Box(Point(0,lintel,76),57,height-lintel,48,Iron);
            mesh.Box(Point(0,height,76),62,12,50,Copper,0,.54f);
            mesh.Box(Point(0,lintel+6,50),13,13,3,Brass,0,.45f);
            for(int i=0;i<6;i++)mesh.Box(Point(0,i*4,615+i*6),198-i*14,4,96-i*10,Granite);
            mesh.Box(Point(0,24,646),118,44,57,Windows);
            mesh.Box(Point(0,68,646),130,21,65,Copper,0,.64f);
            for(int i=-3;i<=3;i++)mesh.Box(Point(i*16,25,615),7,46,9,Brass);
            Road(mesh,0,-435,610,36,Paving);
        }
    }
}
