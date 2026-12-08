using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiddleEarth.Settlements {
    public static class SettlementKit {
        public readonly struct Part {
            public readonly int Start,Count;
            public readonly Bounds Bounds;
            internal Part(int start,int count,Bounds bounds){Start=start;Count=count;Bounds=bounds;}
        }

        public static Mesh Build(string name,BuildingStyle style,PlaceSize size,int seed,Func<float,float,float> ground)
            =>Build(name,style,size,seed,ground,null);

        public static Mesh Build(string name,BuildingStyle style,PlaceSize size,int seed,Func<float,float,float> ground,
                                 List<Part> parts){
            var kit=new Builder(parts);
            var random=new System.Random(seed);
            int count=size==PlaceSize.City?75:size==PlaceSize.Town?32:size==PlaceSize.Hamlet?5:14;
            float radius=Radius(size);
            Palette(style,out Color wall,out Color roof);

            if(size==PlaceSize.Fort){
                Fort(kit,style,ground,name);
            }else if(name=="Minas Tirith"){
                for(int i=0;i<7;i++){
                    float ring=145-i*17,z=15+i*5;
                    Wall(kit,ring,12+i*3,14,ground,new Color(.76f,.75f,.69f));
                    PointedTower(kit,new Vector3(0,ground(0,z),z),8+i*.2f,28+i*6,wall,roof,ground);
                }
                PointedTower(kit,new Vector3(0,ground(0,35),35),14,77,Color.white,roof,ground);
            }else if(size==PlaceSize.City||style==BuildingStyle.Ruin){
                Wall(kit,radius*.83f,style==BuildingStyle.Ruin?2.6f:7.0f,12,ground,wall);
            }

            for(int i=0;i<count;i++){
                float angle=i*2.399963f+Next(random,-.19f,.19f);
                float distance=18+radius*Mathf.Sqrt((i+.5f)/count)*.82f;
                float x=Mathf.Cos(angle)*distance+(i%2==0?4:-4),z=Mathf.Sin(angle)*distance;
                if(size==PlaceSize.Fort&&i>5)break;
                if(style==BuildingStyle.Hobbit)HobbitDoor(kit,new Vector3(x,ground(x,z-4.3f),z),random,ground);
                else if(style==BuildingStyle.Ruin){
                    float height=Next(random,.9f,4.6f);
                    kit.GroundedBox(new Vector3(x,ground(x,z)+height*.35f,z),new Vector3(8,height,2),wall*.74f,ground);
                    if(i%3==0)kit.GroundedBox(new Vector3(x+4,ground(x+4,z+3)+height*.5f,z+3),
                        new Vector3(2,height,8),wall*.81f,ground);
                }else{
                    float width=Next(random,5.5f,10.2f),depth=Next(random,7.5f,14),height=Next(random,3.0f,5.6f);
                    var at=new Vector3(x,ground(x,z),z);
                    House(kit,at,width,depth,height,wall*Next(random,.81f,1.08f),roof*Next(random,.8f,1.10f),ground);
                }
                kit.EndPart();
            }
            if(style==BuildingStyle.Harbour){
                for(int i=0;i<4;i++){
                    float x=-45+i*24;
                    float deck=ground(x,-90)+1;
                    Color wood=new Color(.37f,.30f,.23f);
                    kit.Box(new Vector3(x,deck,-101),new Vector3(7,1,35),wood);
                    foreach(float east in new[]{x-2.8f,x+2.8f}){
                        foreach(float north in new[]{-88f,-101f,-114f}){
                            float foot=ground(east,north)-.4f,top=deck-.25f;
                            if(foot<top)kit.Box(new Vector3(east,(foot+top)*.5f,north),
                                new Vector3(.8f,top-foot,.8f),wood*.8f);
                        }
                    }
                    kit.EndPart();
                }
            }
            return kit.ToMesh(name);
        }

        public static float Radius(PlaceSize size){
            return size==PlaceSize.City?225:size==PlaceSize.Town?116:size==PlaceSize.Hamlet?36:72;
        }

        static void Palette(BuildingStyle style,out Color wall,out Color roof){
            wall=style==BuildingStyle.Mordor?new Color(.24f,.225f,.22f):
                style==BuildingStyle.Timber?new Color(.56f,.43f,.29f):new Color(.72f,.68f,.58f);
            roof=style==BuildingStyle.Elven?new Color(.285f,.41f,.40f):
                style==BuildingStyle.Timber?new Color(.52f,.36f,.20f):new Color(.43f,.285f,.23f);
        }

        public static Mesh BuildDistant(string name,BuildingStyle style,PlaceSize size,int seed){
            var kit=new Builder();
            var random=new System.Random(seed);
            float radius=Radius(size);
            Palette(style,out Color wall,out Color roof);
            bool fortified=size==PlaceSize.City||size==PlaceSize.Fort||style==BuildingStyle.Ruin;
            if(fortified){
                float ring=size==PlaceSize.Fort?45:radius*.74f;
                for(int side=0;side<7;side++){
                    float angle=side*Mathf.PI/4,next=(side+1)*Mathf.PI/4;
                    var a=new Vector3(Mathf.Cos(angle)*ring,0,Mathf.Sin(angle)*ring);
                    var b=new Vector3(Mathf.Cos(next)*ring,0,Mathf.Sin(next)*ring);
                    kit.Box((a+b)*.5f+Vector3.up*2,new Vector3(5,9,(b-a).magnitude+1),wall,
                        Quaternion.LookRotation(b-a));
                }
                if(style!=BuildingStyle.Ruin){
                    float tower=name=="Barad-dûr"?85:name=="Minas Tirith"?70:size==PlaceSize.Fort?24:18;
                    kit.Box(Vector3.up*(tower*.5f-2),new Vector3(18,tower+4,18),wall);
                    kit.Roof(Vector3.up*tower,19,19,11,roof);
                }
            }
            int count=size==PlaceSize.City?12:size==PlaceSize.Town?9:size==PlaceSize.Hamlet?3:6;
            for(int i=0;i<count;i++){
                float angle=i*2.399963f+Next(random,-.18f,.18f);
                float spread=14+radius*Mathf.Sqrt((i+.5f)/count)*.73f;
                var at=new Vector3(Mathf.Cos(angle)*spread,0,Mathf.Sin(angle)*spread);
                if(style==BuildingStyle.Hobbit){
                    kit.Dome(at-Vector3.up*.35f,13,10,3.7f,new Color(.73f,.61f,.36f),null,8,2);
                    continue;
                }
                float width=Next(random,10,17),depth=Next(random,12,19),eaves=Next(random,4,7);
                kit.Box(at+Vector3.up*(eaves*.5f-1),new Vector3(width,eaves+2,depth),wall);
                if(style!=BuildingStyle.Ruin)kit.Roof(at+Vector3.up*eaves,width+1,depth+1,width*.43f,roof);
            }
            return kit.ToMesh(name+" distant");
        }

        static float Next(System.Random random,float low,float high){return low+(float)random.NextDouble()*(high-low);}

        static void House(Builder kit,Vector3 at,float width,float depth,float height,Color wall,Color roof,
                          Func<float,float,float> ground){
            kit.GroundedBox(at+Vector3.up*(height*.5f-1),new Vector3(width,height+2,depth),wall,ground);
            kit.Roof(at+Vector3.up*height,width+.8f,depth+.8f,width*.44f,roof);
            Color timber=new Color(.25f,.18f,.12f);
            kit.Box(at+new Vector3(0,1.05f,-depth*.5f-.03f),new Vector3(1.15f,2.1f,.16f),timber);
            kit.Box(at+new Vector3(width*.31f,height*.62f,-depth*.5f-.03f),new Vector3(.85f,.88f,.12f),timber*.78f);
            kit.Box(at+new Vector3(-width*.3f,height+.65f,depth*.20f),new Vector3(.84f,2.7f,.84f),wall*.76f);
        }

        static void HobbitDoor(Builder kit,Vector3 at,System.Random random,Func<float,float,float> ground){
            float width=Next(random,4.5f,7.1f);
            Color sod=new Color(.32f,.40f,.20f)*Next(random,.79f,1.15f);
            kit.Dome(at,width,4.3f,2.4f,sod,ground);
            kit.Disc(at+new Vector3(0,1.15f,-4.15f),1.19f,new Color(.58f,.50f,.37f));
            kit.Disc(at+new Vector3(0,1.15f,-4.22f),.96f,new Color(.29f,.43f,.30f)*Next(random,.70f,1.2f));
            kit.Box(at+new Vector3(0,1.18f,-4.28f),Vector3.one*.12f,new Color(.77f,.61f,.31f));
            kit.Box(at+new Vector3(1.94f,1.21f,-3.82f),new Vector3(.72f,.65f,.20f),new Color(.50f,.39f,.23f));
            kit.Box(at+new Vector3(-1,2.15f,-.7f),new Vector3(.6f,2,.66f),new Color(.56f,.47f,.38f));
        }

        static void Fort(Builder kit,BuildingStyle style,Func<float,float,float> ground,string name){
            Color stone=style==BuildingStyle.Mordor?new Color(.27f,.24f,.22f):new Color(.60f,.58f,.50f);
            Color roof=stone*.66f;
            Wall(kit,45,8.5f,8,ground,stone);
            float tall=name=="Barad-dûr"?85:name=="Isengard"?62:22;
            PointedTower(kit,new Vector3(0,ground(0,0),0),tall>40?15:10,tall,stone,roof,ground);
            foreach(float x in new[]{-12f,12f}){
                PointedTower(kit,new Vector3(x,ground(x,-37),-37),7,16,stone,roof,ground);
            }
        }

        static void PointedTower(Builder kit,Vector3 basePoint,float width,float height,Color wall,Color roof,
                                 Func<float,float,float> ground){
            kit.GroundedBox(basePoint+Vector3.up*(height*.47f-1),new Vector3(width,height+2,width),wall,ground);
            kit.Roof(basePoint+Vector3.up*(height*.96f),width+1,width+1,width*.65f,roof);
            kit.Box(basePoint+new Vector3(0,3,-width*.5f-.05f),new Vector3(width*.16f,4,.24f),wall*.38f);
            kit.EndPart();
        }

        static void Wall(Builder kit,float radius,float height,int sides,Func<float,float,float> ground,Color stone){
            for(int i=0;i<sides;i++){
                if(i==sides/2||i==sides-1)continue;
                float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;
                var first=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
                var last=new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius);
                Vector3 center=(first+last)*.5f;
                center.y=ground(center.x,center.z)+height*.45f-2;
                kit.GroundedBox(center,new Vector3(2.4f,height+4,Vector3.Distance(first,last)+1),stone,ground,
                    Quaternion.LookRotation(last-first));
                if(height>4){
                    first.y=ground(first.x,first.z)+height*.52f;
                    kit.GroundedBox(first,new Vector3(5,height+3,5),stone*1.08f,ground);
                }
                kit.EndPart();
            }
        }

        sealed class Builder {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<int> triangles=new List<int>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<Part> parts;
            int partStart;
            static readonly Color Shadow=new Color(.77f,.78f,.77f);
            static readonly int[] BoxFaces={0,1,2,3,4,7,6,5,0,4,5,1,1,5,6,2,2,6,7,3,3,7,4,0};

            public Builder(List<Part> parts=null){this.parts=parts;}

            public void EndPart(){
                if(parts==null||vertices.Count==partStart)return;
                var bounds=new Bounds(vertices[partStart],Vector3.zero);
                for(int i=partStart+1;i<vertices.Count;i++)bounds.Encapsulate(vertices[i]);
                parts.Add(new Part(partStart,vertices.Count-partStart,bounds));
                partStart=vertices.Count;
            }
            public void GroundedBox(Vector3 center,Vector3 size,Color tint,Func<float,float,float> ground,Quaternion? rotation=null){
                Box(center,size,tint,rotation);
                Quaternion q=rotation??Quaternion.identity;
                Vector3 h=size*.5f;
                Vector3 a=center+q*new Vector3(-h.x,-h.y,-h.z),b=center+q*new Vector3(h.x,-h.y,-h.z);
                Vector3 c=center+q*new Vector3(h.x,-h.y,h.z),d=center+q*new Vector3(-h.x,-h.y,h.z);
                Color foundation=tint*.83f;
                GroundEdge(a,b,foundation,ground);
                GroundEdge(b,c,foundation,ground);
                GroundEdge(c,d,foundation,ground);
                GroundEdge(d,a,foundation,ground);
            }

            void GroundEdge(Vector3 first,Vector3 last,Color tint,Func<float,float,float> ground){
                Vector3 Foot(Vector3 p){
                    p.y=Mathf.Min(p.y,ground(p.x,p.z)-.35f);
                    return p;
                }
                int segments=Mathf.CeilToInt(Vector3.Distance(first,last)/2);
                Vector3 a=first,footA=Foot(first);
                for(int i=1;i<=segments;i++){
                    Vector3 b=Vector3.Lerp(first,last,(float)i/segments),footB=Foot(b);
                    if(footA.y<a.y||footB.y<b.y)Quad(footA,footB,b,a,tint);
                    a=b;
                    footA=footB;
                }
            }

            public void Box(Vector3 center,Vector3 size,Color tint,Quaternion? rotation=null){
                Quaternion q=rotation??Quaternion.identity;
                Vector3 h=size*.5f;
                var p=new[]{
                    new Vector3(-h.x,-h.y,-h.z),new Vector3(h.x,-h.y,-h.z),new Vector3(h.x,-h.y,h.z),new Vector3(-h.x,-h.y,h.z),
                    new Vector3(-h.x,h.y,-h.z),new Vector3(h.x,h.y,-h.z),new Vector3(h.x,h.y,h.z),new Vector3(-h.x,h.y,h.z)
                };
                for(int i=0;i<BoxFaces.Length;i+=4){
                    Quad(center+q*p[BoxFaces[i]],center+q*p[BoxFaces[i+1]],center+q*p[BoxFaces[i+2]],
                        center+q*p[BoxFaces[i+3]],i%12==0?tint*Shadow:tint);
                }
            }
            public void Roof(Vector3 origin,float width,float depth,float height,Color tint){
                var a=origin+new Vector3(-width*.5f,0,-depth*.5f);
                var b=origin+new Vector3(width*.5f,0,-depth*.5f);
                var c=origin+new Vector3(width*.5f,0,depth*.5f);
                var d=origin+new Vector3(-width*.5f,0,depth*.5f);
                var e=origin+new Vector3(0,height,-depth*.5f);
                var f=origin+new Vector3(0,height,depth*.5f);
                Quad(a,d,f,e,tint*.87f);Quad(b,e,f,c,tint);
                Tri(a,e,b,tint*.78f);Tri(d,c,f,tint*.89f);
            }
            public void Disc(Vector3 origin,float radius,Color tint){
                for(int i=0;i<18;i++){
                    float a=i*Mathf.PI/9,b=(i+1)*Mathf.PI/9;
                    Tri(origin,origin+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius,
                        origin+new Vector3(Mathf.Cos(b),Mathf.Sin(b),0)*radius,tint);
                }
            }
            public void Dome(Vector3 origin,float width,float depth,float height,Color tint,Func<float,float,float> ground,
                             int sides=16,int levels=4){
                float uprights=Mathf.PI*.5f/levels,round=Mathf.PI*2/sides;
                for(int level=0;level<levels;level++)for(int side=0;side<sides;side++){
                    float a=side*round,b=(side+1)*round;
                    float low=level*uprights,high=(level+1)*uprights;
                    Vector3 Ring(float p,float r){return origin+new Vector3(Mathf.Cos(p)*Mathf.Cos(r)*width,
                        Mathf.Sin(r)*height,Mathf.Sin(p)*Mathf.Cos(r)*depth);}
                    Vector3 first=Ring(a,low),last=Ring(b,low);
                    Quad(first,last,Ring(b,high),Ring(a,high),tint);
                    if(level==0&&ground!=null)GroundEdge(first,last,tint*.88f,ground);
                }
            }
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){Tri(a,b,c,tint);Tri(a,c,d,tint);}
            void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint){
                int start=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);
                for(int i=0;i<3;i++){triangles.Add(start+i);colors.Add(tint);}
            }
            public Mesh ToMesh(string name){
                EndPart();
                var mesh=new Mesh{name=name+" architecture",indexFormat=IndexFormat.UInt32};
                if(parts!=null)mesh.MarkDynamic();
                mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
