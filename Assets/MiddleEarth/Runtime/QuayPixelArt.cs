using System;
using UnityEngine;

namespace MiddleEarth {
    static class QuayPixelArt {
        internal const int Tile=32,Width=128,SheetHeight=224;
        const int BaseHeight=192;

        internal static Texture2D LoadAtlas(){
            Texture2D original=PixelWorldPack.Load("scenery.png",Width,BaseHeight,true);
            var atlas=new Texture2D(Width,SheetHeight,TextureFormat.RGBA32,false){
                name="Pixel scenery with Osgiliath masonry",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            atlas.SetPixels32(0,Tile,Width,BaseHeight,original.GetPixels32());
            UnityEngine.Object.Destroy(original);
            Paint(atlas,0,Arcade,false);
            Paint(atlas,1,Wall,true);
            Paint(atlas,2,Tower,false);
            Paint(atlas,3,Rubble,true);
            atlas.Apply(false,true);
            return atlas;
        }

        static bool Arch(int x,int y,int centre,int spring,int radius){
            int dx=x-centre,dy=Math.Max(0,spring-y);
            return dx*dx+dy*dy<radius*radius;
        }
        static bool Arcade(int x,int y){
            if(x<1||x>30||y>30)return false;
            int crest=x<5?9:x<12?5:x<23?4:x<27?8:13;
            if(y<crest)return false;
            return !Arch(x,y,9,20,5)&&!Arch(x,y,22,20,5);
        }
        static bool Wall(int x,int y){
            int crest=x<2||x>29?27:x<7?18:x<13?13:x<18?16:x<23?9:15;
            return y>=crest&&y<31;
        }
        static bool Tower(int x,int y){
            if(x<4||x>27||y>30)return false;
            int crest=x<8?10:x<10?5:x<14?8:x<18?3:x<22?6:x<25?11:13;
            if(y<crest||x>=16&&x<=18&&y>=10&&y<=16)return false;
            return !Arch(x,y,15,27,4);
        }
        static bool Rubble(int x,int y){
            if(y<17||y>30||x<1||x>30)return false;
            bool stones=(y>=27&&x<28)||(x>=2&&x<10&&y>=23)||(x>=9&&x<16&&y>=20)||
                (x>=15&&x<24&&y>=24)||(x>=23&&x<=27&&y>=21);
            return stones||x>=10&&x<=13&&y>=18&&y<=22;
        }

        static void Paint(Texture2D atlas,int slot,Func<int,int,bool> solid,bool ivy){
            var pixels=new Color32[Tile*Tile];
            for(int y=0;y<Tile;y++)for(int x=0;x<Tile;x++){
                if(!solid(x,y))continue;
                uint grain=PixelWorldPack.Hash(x+slot*39,y);
                int tone=(int)(grain>>6&15)-7;
                int course=y/4;
                int joint=(x+(course%2)*4)%8;
                if(y%4==3||joint==0)tone-=19;
                else if(y%4==0&&!solid(x,y-1))tone+=25;
                else if(y%4==0)tone+=11;
                if(!solid(x,y+1)||!solid(x+1,y))tone-=19;
                if(!solid(x-1,y)&&!solid(x,y-1))tone-=17;
                bool moss=ivy&&y>12&&((x+y/3)%16)<5&&(grain&7)<5;
                Color32 ink=moss?
                    new Color32((byte)(76+tone),(byte)(91+tone),(byte)Math.Max(0,58+tone),255):
                    new Color32((byte)(144+tone),(byte)(143+tone),(byte)(124+tone),255);
                pixels[(Tile-1-y)*Tile+x]=ink;
            }
            atlas.SetPixels32(slot*Tile,0,Tile,Tile,pixels);
        }
    }
}