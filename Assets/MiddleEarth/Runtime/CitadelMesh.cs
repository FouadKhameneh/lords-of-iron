using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiddleEarth {
    // Coordinates in this builder are metres relative to the muster ground at the entrance.
    sealed class CitadelMesh {
        public enum Finish {
            Limestone, Slate, Brass, Granite, Iron, Brick, Basalt, Snow,
            Paving, Copper, Banner, Ember, Shadow, Windows, Rock, Moss
        }

        const int Tile=64, Shades=8;
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uv=new();
        readonly List<int> indices=new();
        static readonly Vector3 Sun=new Vector3(-.65f,.8f,-.46f).normalized;

        public static Texture2D Stonework(){
            Color32[] colors={
                new(231,222,196,255),new(76,105,127,255),new(232,176,76,255),new(106,122,129,255),
                new(53,51,58,255),new(99,78,72,255),new(72,67,69,255),new(225,235,244,255),
                new(167,158,136,255),new(60,132,132,255),new(30,67,104,255),new(255,159,52,255),
                new(28,30,39,255),new(199,199,181,255),new(119,126,130,255),new(85,105,75,255)
            };
            int width=Tile*Shades,height=Tile*colors.Length;
            var pixels=new Color32[width*height];
            for(int material=0;material<colors.Length;material++){
                var finish=(Finish)material;
                for(int y=0;y<Tile;y++)for(int x=0;x<Tile;x++){
                    uint hash=PixelWorldPack.Hash(x,y+material*97);
                    float grain=((int)(hash&31)-15)*.004f;
                    float value=1+grain;
                    Color color=colors[material];
                    int course=y/8,brick=(x+course%2*8)%16;
                    switch(finish){
                        case Finish.Granite: case Finish.Brick: case Finish.Limestone: case Finish.Paving:
                        case Finish.Windows:
                            value+=((int)(PixelWorldPack.Hash((x+course%2*8)/16,course)&15)-7)*.012f;
                            if(y%8==0||brick==0)value*=.73f;
                            else if(y%8==7||brick==1)value+=.06f;
                            if(finish==Finish.Windows){
                                int dx=Math.Abs(x%16-8),dy=y%32;
                                if(dx<4&&dy>6&&dy<24-dx){
                                    color=dx<3&&dy>8&&dy<22-dx&&dx!=0&&dy!=16?
                                        new Color32(241,175,79,255):new Color32(38,43,50,255);
                                    value=1;
                                }
                            }
                            break;
                        case Finish.Slate: case Finish.Copper:
                            if(y%5==0||brick%8==0)value*=.69f;
                            if(y%5==1)value+=.12f;
                            break;
                        case Finish.Iron: case Finish.Brass:
                            if(x%16==0||y%32==0)value*=.5f;
                            if(x%16==2&&y%16==3)value+=.55f;
                            value+=.08f*Mathf.Sin(x*.4f);
                            break;
                        case Finish.Basalt: case Finish.Rock: case Finish.Snow: case Finish.Moss:
                            value+=.065f*(Mathf.PerlinNoise(x*.14f,y*.19f)-.5f);
                            if(finish==Finish.Basalt&&y%12==0)value*=.89f;
                            break;
                    }
                    for(int shade=0;shade<Shades;shade++){
                        float light=finish==Finish.Ember?1:.48f+.087f*shade;
                        Color ink=color*(value*light);
                        ink.a=1;
                        pixels[(material*Tile+y)*width+shade*Tile+x]=ink;
                    }
                }
            }
            var atlas=new Texture2D(width,height,TextureFormat.RGBA32,true){
                name="Masonry, roof tiles and mountain strata",filterMode=FilterMode.Bilinear,
                wrapMode=TextureWrapMode.Clamp,anisoLevel=4
            };
            atlas.SetPixels32(pixels);
            atlas.Apply(true,true);
            return atlas;
        }

        // The cutout material is two-sided. A consistent winding sets the baked sunlight.
        public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Finish finish,float shadeBias=0){
            int first=vertices.Count;
            Vector3 normal=Vector3.Cross(b-a,d-a).normalized;
            int shade=Mathf.Clamp(Mathf.RoundToInt(3.2f+4*Vector3.Dot(Sun,normal)+shadeBias),0,Shades-1);
            float left=(shade+.035f)/Shades,right=(shade+.965f)/Shades;
            float bottom=((int)finish+.035f)/16,top=((int)finish+.965f)/16;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            uv.Add(new Vector2(left,bottom));uv.Add(new Vector2(left,top));
            uv.Add(new Vector2(right,top));uv.Add(new Vector2(right,bottom));
            indices.Add(first);indices.Add(first+1);indices.Add(first+2);
            indices.Add(first);indices.Add(first+2);indices.Add(first+3);
        }

        public void Box(Vector3 foot,float width,float height,float depth,Finish finish,float angle=0,float taper=1){
            Vector3 side=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(width*.5f);
            Vector3 back=new Vector3(-Mathf.Sin(angle),0,Mathf.Cos(angle))*(depth*.5f);
            Vector3 cap=foot+Vector3.up*height;
            Vector3 a=foot-side-back,b=foot+side-back,c=foot+side+back,d=foot-side+back;
            Vector3 e=cap-(side+back)*taper,f=cap+(side-back)*taper;
            Vector3 g=cap+(side+back)*taper,h=cap+(-side+back)*taper;
            Face(a,e,f,b,finish);
            Face(b,f,g,c,finish);
            Face(c,g,h,d,finish);
            Face(d,h,e,a,finish);
            if(taper>0)Face(e,h,g,f,finish);
        }

        public void Round(Vector3 foot,float radius,float height,float capRadius,Finish stone,int sides=10){
            Vector3 top=foot+Vector3.up*height;
            Vector3 previous=Vector3.right;
            for(int i=1;i<=sides;i++){
                float angle=2*Mathf.PI*i/sides;
                Vector3 next=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                Vector3 a=top+previous*capRadius,b=top+next*capRadius;
                Face(foot+previous*radius,a,b,foot+next*radius,stone);
                if(capRadius>0)Face(a,top,top,b,stone);
                previous=next;
            }
        }

        public Mesh Build(string name){
            var mesh=new Mesh{name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
