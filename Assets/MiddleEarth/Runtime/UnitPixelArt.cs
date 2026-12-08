using System;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    // Coordinates are authored directly on a 64-pixel grid, with a shared foot line for all frames.
    static partial class UnitPixelArt {
        public const int Cell=64, Floor=58;
        public const int Frames=3;
        static readonly Color32 Ink=new Color32(24,22,32,255);
        static readonly Color32 Wood=new Color32(122,77,53,255);
        static readonly Color32 Boot=new Color32(94,59,48,255);
        static readonly Color32 Ivory=new Color32(235,215,163,255);
        static readonly Color32 Leaf=new Color32(101,143,69,255);

        public static Sprite[] Create(SoldierAppearance look,out Texture2D texture,bool combat=false){
            int count=combat?(int)UnitPose.Hit+1:Frames;
            var pixels=new Color32[Cell*Cell*count];
            int roof=Floor,idleRoof=Floor;
            for(int frame=0;frame<count;frame++){
                var art=new Canvas(pixels,frame);
                UnitPose pose=(UnitPose)frame;
                int stride=pose==UnitPose.StepRight?1:pose==UnitPose.StepLeft?-1:0;
                if(look.Culture==InfantryStyle.Treefolk)Tree(art,look,stride,pose);
                else Person(art,look,stride,pose);
                roof=Math.Min(roof,art.Top);
                if(frame<Frames)idleRoof=Math.Min(idleRoof,art.Top);
            }
            texture=new Texture2D(Cell,Cell*count,TextureFormat.RGBA32,false){
                name="Pixel unit frames",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            int bottom=Cell-1-Floor;
            int height=Floor-roof+1;
            var sprites=new Sprite[count];
            for(int frame=0;frame<count;frame++){
                var rect=new Rect(0,frame*Cell+bottom,Cell,height);
                sprites[frame]=Sprite.Create(texture,rect,new Vector2(.5f,0),Floor-idleRoof+1,0,SpriteMeshType.FullRect,Vector4.zero,false);
            }
            return sprites;
        }

        static void Person(Canvas c,SoldierAppearance a,int stride,UnitPose pose){
            var shape=a.Culture switch {
                InfantryStyle.Elven=>(23,7),InfantryStyle.Dwarven=>(31,10),InfantryStyle.Hobbit=>(36,7),
                InfantryStyle.Orc=>(27,9),InfantryStyle.Uruk=>(21,10),InfantryStyle.Goblin=>(34,7),_=>(25,8)
            };
            int x=30,head=shape.Item1,wide=shape.Item2,bottom=Floor;
            bool fighting=pose>=UnitPose.Ready;
            if(a.Mount!=MountKind.None&&pose!=UnitPose.FallKnee){
                Animal(c,a.Mount,a,pose==UnitPose.Strike?2:stride);
                x=27;
                head=a.Mount==MountKind.Horse?12:19;
                bottom=a.Mount==MountKind.Horse?47:49;
                stride=0;
            }
            if(fighting){
                x+=pose==UnitPose.Windup?-2:pose==UnitPose.Strike?3:pose==UnitPose.Hit||pose==UnitPose.FallKnee?-3:0;
                head+=pose==UnitPose.Ready?1:pose==UnitPose.Strike?2:pose==UnitPose.Hit?4:pose==UnitPose.FallKnee?10:0;
            }
            int shoulder=head+9,waist=shoulder+Math.Min(13,(bottom-shoulder)*2/3);
            Color32 cloth=a.Cloth,trim=a.Accent,skin=a.Skin,steel=a.Metal,hair=a.Hair;
            if(a.Cloak>1)Cape(c,a,x,shoulder,waist,bottom);

            Color32 trousers=Shade(cloth,.52f);
            bool barefoot=a.Culture==InfantryStyle.Hobbit;
            for(int leg=-1;leg<=1;leg+=2){
                int hip=x+leg*4,ankle=hip+leg*stride*3;
                if(fighting)ankle=30+leg*(pose==UnitPose.Strike?7:5);
                if(a.Mount!=MountKind.None&&pose!=UnitPose.FallKnee)ankle=x+leg*6-1;
                if(pose==UnitPose.FallKnee)ankle=leg<0?x-8:x+9;
                int heel=bottom-(stride==leg?2:0)-(a.Mount!=MountKind.None&&leg<0?4:0);
                c.Shape(Shade(trousers,leg<0?.77f:1.04f),hip-3,waist-2,hip+3,waist-1,
                    ankle+2,heel-3,ankle+4,heel-1,ankle+4,heel,ankle-3,heel,ankle-4,heel-3);
                if(barefoot){
                    c.Box(ankle-2,heel-3,5,3,skin);
                    c.Line(ankle,heel-1,ankle+3,heel-1,Shade(skin,1.26f));
                }else{
                    c.Box(ankle-2,heel-5,4,4,Boot);
                    c.Line(ankle-2,heel-1,ankle+3,heel-1,Shade(Boot,.81f));
                    c.Pixel(ankle-1,heel-4,Shade(Boot,1.36f));
                }
            }

            if(a.Weapon==Weapon.Standard)Arms(c,a,x+wide+3,shoulder+9);
            c.Shape(Shade(cloth,.74f),x-wide,shoulder+3,x-wide+3,shoulder,x+wide-3,shoulder,
                x+wide+2,shoulder+4,x+wide-1,waist,x-wide+1,waist+1);
            c.Shape(cloth,x-wide+2,shoulder+2,x+wide-2,shoulder+1,x+wide-1,waist-2,x-wide+2,waist-1);
            c.Box(x-wide+3,shoulder+4,2,Math.Max(2,waist-shoulder-5),Shade(cloth,1.38f));
            c.Line(x-wide+2,waist-2,x+wide-2,waist-2,Shade(trim,.80f));
            ArmourPlate(c,a,x,shoulder,waist,wide);
            c.Box(x-wide+1,waist-1,wide*2-1,2,Shade(Boot,.70f));
            c.Box(x-1,waist-1,3,2,trim);
            c.Pixel(x,waist-1,Shade(trim,1.35f));

            int handY=shoulder+Math.Min(9,waist-shoulder);
            c.Shape(Shade(cloth,.60f),x-wide,shoulder+1,x-wide+2,shoulder+3,x-wide+1,handY,
                x-wide-3,handY+2,x-wide-5,handY-1,x-wide-4,shoulder+5);
            if(!fighting||a.Weapon==Weapon.Standard)
                c.Shape(Shade(cloth,1.06f),x+wide-2,shoulder+1,x+wide+1,shoulder+1,
                    x+wide+3,handY-1,x+wide+1,handY+2,x+wide-2,handY);
            if(a.Body==Armour.Plate||a.Body==Armour.Brigandine){
                c.Shape(Shade(steel,.78f),x- wide-3,shoulder+2,x-wide+2,shoulder,x-wide+3,shoulder+3,x-wide-2,shoulder+5);
                c.Shape(steel,x+wide-3,shoulder+1,x+wide+2,shoulder+1,x+wide+4,shoulder+4,x+wide,shoulder+5);
                c.Line(x+wide-2,shoulder+2,x+wide+1,shoulder+2,Shade(steel,1.45f));
            }
            if(!fighting||a.Weapon==Weapon.Standard){
                c.Box(x+wide-1,handY-1,4,3,skin);
                c.Pixel(x+wide,handY-1,Shade(skin,1.20f));
            }
            Head(c,a,x+1,head,hair,skin,steel,trim);
            if(a.Weapon!=Weapon.Standard){
                if(fighting)AttackArms(c,a,pose,x,shoulder,handY,wide);
                else Arms(c,a,x+wide+1,handY);
            }
            if(a.Shield!=Shield.None){
                int forward=pose==UnitPose.Ready||pose==UnitPose.Hit?3:0;
                DrawShield(c,a,x-wide-1+forward,handY-1-forward);
            }
        }

        static void Cape(Canvas c,SoldierAppearance a,int x,int shoulder,int waist,int bottom){
            Color32 cloth=Shade(a.Cloth,.65f);
            int hem=a.Cloak==2?waist:a.Cloak==4?bottom-4:bottom-1;
            c.Shape(cloth,x-4,shoulder-1,x+4,shoulder+2,x+1,hem-2,x-9,hem,
                x-15,hem-3,x-11,waist-4,x-8,shoulder+2);
            c.Line(x-8,shoulder+3,x-12,hem-3,Shade(cloth,1.46f));
            c.Line(x-12,hem-2,x-5,hem-1,Shade(a.Accent,.73f));
            if(a.Cloak!=4)c.Line(x-5,shoulder+5,x-6,hem-4,Shade(cloth,.78f));
        }

        static void ArmourPlate(Canvas c,SoldierAppearance a,int x,int top,int bottom,int w){
            Color32 steel=a.Metal,cloth=a.Cloth;
            int y=top+3,h=Math.Max(4,bottom-y-1);
            switch(a.Body){
                case Armour.Plate:
                    c.Shape(steel,x-w+3,y,x+w-2,y,x+w-1,y+3,x+3,y+h,x-3,y+h,x-w+2,y+4);
                    c.Line(x-w+4,y+1,x+w-3,y+1,Shade(steel,1.41f));
                    c.Line(x+1,y+3,x+1,y+h-1,Shade(steel,.63f));
                    c.Line(x+2,y+3,x+2,y+h-2,Shade(steel,1.22f));
                    break;
                case Armour.Mail:
                    c.Box(x-w+2,y,w*2-4,h,Shade(steel,.66f));
                    for(int row=0;row<h;row+=2)for(int col=0;col<w*2-5;col+=3)
                        c.Pixel(x-w+2+col+(row%4)/2,y+row,Shade(steel,1.17f));
                    c.Box(x-2,y+1,5,h,cloth);
                    Mark(c,x,y+h/2,a.Heraldry,Shade(a.Accent,1.15f));
                    break;
                case Armour.Brigandine:
                case Armour.Leather:
                    c.Box(x-w+3,y,w*2-6,h,Shade(a.Body==Armour.Leather?Wood:cloth,.76f));
                    c.Line(x-w+3,y,x+w-4,y,Shade(a.Accent,.91f));
                    for(int row=2;row<h;row+=3)for(int col=0;col<w*2-6;col+=4)
                        c.Pixel(x-w+3+col,y+row,a.Body==Armour.Leather?Shade(Wood,1.13f):Shade(a.Accent,1.08f));
                    break;
                default:
                    for(int col=-w+3;col<w-2;col+=3)c.Line(x+col,y,x+col-1,y+h-1,Shade(cloth,.67f));
                    c.Line(x-w+2,y,x+w-2,y,Shade(cloth,1.31f));
                    break;
            }
        }

        static void Head(Canvas c,SoldierAppearance a,int x,int y,Color32 hair,Color32 skin,Color32 steel,Color32 trim){
            bool elf=a.Culture==InfantryStyle.Elven;
            bool green=a.Culture==InfantryStyle.Orc||a.Culture==InfantryStyle.Goblin||a.Culture==InfantryStyle.Uruk;
            bool broad=green||a.Culture==InfantryStyle.Dwarven;
            int left=x-(broad?6:5);
            if(a.Hairstyle==2||a.Hairstyle==4){
                c.Shape(Shade(hair,.70f),left-1,y+1,left+5,y-2,x+3,y,x+1,y+12,left-2,y+12,left-3,y+7);
                c.Line(left,y+4,left-1,y+11,Shade(hair,1.36f));
            }
            c.Shape(Shade(skin,.81f),left,y+2,left+2,y,x+3,y,x+5,y+3,x+6,y+5,x+4,y+8,x-2,y+9,left,y+7);
            c.Box(x-1,y+3,5,4,skin);
            c.Pixel(x+4,y+4,Shade(skin,1.37f));
            c.Box(x+1,y+3,3,1,Ink);
            c.Pixel(x+3,y+4,green?Ivory:Shade(skin,1.21f));
            c.Pixel(x+4,y+6,Shade(skin,.61f));
            if(elf||green){
                int extent=elf?3:a.Culture==InfantryStyle.Goblin?6:3;
                c.Shape(skin,left-extent,y+1,left+1,y+4,left+1,y+6,left-2,y+5);
                c.Pixel(left-1,y+3,Shade(skin,1.30f));
            }
            if(green)c.Pixel(x+4,y+6,Ivory);
            if(a.Hairstyle==3||a.Hairstyle==4){
                int tip=a.Hairstyle==4?13:10;
                c.Shape(hair,x-4,y+6,x+1,y+7,x+4,y+5,x+4,y+10,x+1,y+tip,x-2,y+tip);
                c.Line(x-2,y+8,x-1,y+tip-1,Shade(hair,1.50f));
                if(a.Hairstyle==4){c.Pixel(x-1,y+11,trim);c.Pixel(x+2,y+10,trim);}
            }
            switch(a.Head){
                case Headwear.Open:
                    c.Shape(hair,left-1,y+4,left,y-1,x-2,y-2,x+2,y-2,x+5,y,x+5,y+1,x-2,y+2,left+2,y+5);
                    c.Line(left+2,y,left+5,y-1,Shade(hair,1.55f));
                    if(a.Hairstyle==5){
                        c.Pixel(left,y-2,Shade(hair,1.38f));c.Pixel(x+1,y-3,Shade(hair,1.33f));
                        c.Pixel(x+4,y-1,Shade(hair,1.36f));
                    }
                    return;
                case Headwear.Hood:
                    c.Shape(a.Cloth,left-2,y+6,left-1,y,x,y-4,x+4,y,x+5,y+2,x-2,y+3,left,y+7);
                    c.Line(left,y+1,x,y-2,Shade(a.Cloth,1.54f));
                    return;
                case Headwear.Coif:
                    c.Shape(Shade(steel,.83f),left-1,y+8,left-2,y+1,left+2,y-2,x+3,y-2,x+5,y+2,
                        x-1,y+2,left+1,y+7);
                    c.Pixel(left,y+1,steel);c.Pixel(left,y+4,steel);
                    return;
            }
            c.Shape(Shade(steel,.82f),left-1,y+3,left,y-1,x-1,y-4,x+3,y-3,x+6,y,
                x+7,y+2,left+2,y+3);
            c.Line(left+1,y,left+3,y-2,Shade(steel,1.42f));
            c.Line(left+2,y+1,x+4,y+1,steel);
            if(a.Head==Headwear.Kettle)c.Line(left-2,y+2,x+8,y+2,Shade(steel,1.26f));
            if(a.Head==Headwear.Nasal)c.Line(x+3,y+2,x+3,y+6,Shade(steel,1.36f));
            if(a.Head==Headwear.Leaf)c.Shape(trim,x-2,y-2,x+2,y-7,x+3,y-3,x,y+1);
            if(a.Head==Headwear.Crest)c.Shape(trim,x-5,y-3,x-3,y-7,x+1,y-7,x+4,y-3);
        }

        static void DrawShield(Canvas c,SoldierAppearance a,int x,int y){
            Color32 trim=a.Accent,cloth=a.Cloth;
            int w=a.Shield==Shield.Buckler?4:6;
            int h=a.Shield==Shield.Kite||a.Shield==Shield.Leaf?8:w;
            if(a.Shield==Shield.Round||a.Shield==Shield.Buckler){
                c.Shape(trim,x-w,y-h/2,x-w+3,y-h,x+w-3,y-h,x+w,y-h/2,x+w,y+h/2,
                    x+w-3,y+h,x-w+3,y+h,x-w,y+h/2);
                c.Shape(cloth,x-w+2,y-h/2,x-w+3,y-h+2,x+w-3,y-h+2,x+w-1,y-h/2,
                    x+w-1,y+h/2,x+w-3,y+h-2,x-w+3,y+h-2,x-w+2,y+h/2);
            }else if(a.Shield==Shield.Rune){
                c.Shape(trim,x-w,y-h+3,x-w+3,y-h,x+w-3,y-h,x+w,y-h+3,x+w,y+h-2,
                    x+w-3,y+h,x-w+3,y+h,x-w,y+h-2);
                c.Box(x-w+2,y-h+2,w*2-3,h*2-3,cloth);
            }else if(a.Shield==Shield.Leaf){
                c.Shape(trim,x,y-h,x+w-1,y-h+4,x+w,y+1,x,y+h,x-w,y+1,x-w+1,y-h+4);
                c.Shape(cloth,x,y-h+2,x+w-3,y-h+5,x+w-2,y+1,x,y+h-2,x-w+2,y+1,x-w+3,y-h+5);
            }else if(a.Shield==Shield.Scrap){
                c.Shape(Shade(trim,.79f),x-w,y-h+1,x-2,y-h-1,x+1,y-h+1,x+4,y-h-1,x+w,y-2,
                    x+4,y+h-1,x-3,y+h,x-w,y+3);
                c.Shape(cloth,x-w+2,y-h+3,x,y-h+2,x+4,y-h+2,x+w-2,y-2,x+3,y+h-2,x-w+2,y+2);
                c.Pixel(x+4,y-4,Ivory);
            }else{
                c.Shape(trim,x-w,y-h,x+w,y-h,x+w-1,y+2,x,y+h,x-w+1,y+2);
                c.Shape(cloth,x-w+2,y-h+2,x+w-2,y-h+2,x+w-2,y+1,x,y+h-2,x-w+2,y+1);
                c.Pixel(x+3,y+2,Shade(cloth,.70f));
            }
            Mark(c,x,y,a.Heraldry,Shade(trim,1.32f));
            c.Pixel(x-w+1,y-h+2,Shade(trim,1.34f));
        }

        static void Mark(Canvas c,int x,int y,int emblem,Color32 color){
            switch(emblem){
                case 2:c.Box(x-1,y-3,2,7,color);break;
                case 3:c.Line(x-3,y+1,x,y-2,color);c.Line(x,y-2,x+3,y+1,color);break;
                case 4:c.Line(x-3,y,x+3,y,color);c.Line(x,y-3,x,y+3,color);
                    c.Pixel(x-2,y-2,color);c.Pixel(x+2,y+2,color);break;
                case 5:c.Line(x-3,y+3,x+3,y-3,color);c.Line(x-3,y+2,x+3,y-4,color);break;
                case 6:c.Line(x-3,y,x+3,y,color);c.Line(x,y-4,x,y+4,color);
                    c.Line(x-2,y-2,x+2,y+2,color);c.Line(x+2,y-2,x-2,y+2,color);break;
            }
        }

        static void Arms(Canvas c,SoldierAppearance a,int x,int y){
            Color32 metal=a.Metal,trim=a.Accent;
            switch(a.Weapon){
                case Weapon.Spear:case Weapon.Pike:case Weapon.Halberd:case Weapon.Staff:case Weapon.Branch:
                    int reach=a.Weapon==Weapon.Pike?28:a.Weapon==Weapon.Spear||a.Weapon==Weapon.Halberd?22:14;
                    int top=Math.Max(4,y-reach),tip=Math.Min(57,x+13);
                    c.Stroke(Ink,Wood,x-9,Math.Min(Floor-1,y+11),tip,top);
                    if(a.Weapon==Weapon.Staff||a.Weapon==Weapon.Branch){
                        c.Stroke(Ink,Wood,tip-6,top+7,tip-11,top+1);
                    }else{
                        c.Shape(Shade(metal,1.16f),tip-3,top+6,tip+1,top-5,tip+3,top,tip,top+6);
                        c.Line(tip,top+2,tip+1,top-2,Ivory);
                        if(a.Weapon==Weapon.Halberd)c.Shape(metal,tip-1,top+2,tip+7,top+5,tip+5,top+11,tip+1,top+8,tip-3,top+7);
                    }
                    break;
                case Weapon.Bow:
                    int bowBottom=Math.Min(Floor-1,y+12);
                    c.Line(x+4,y-13,x+6,bowBottom,Ivory);
                    c.Stroke(Ink,Wood,x+4,y-13,x+11,y-6);
                    c.Stroke(Ink,Shade(Wood,1.40f),x+11,y-6,x+12,y+4);
                    c.Stroke(Ink,Wood,x+12,Math.Min(y+4,bowBottom-2),x+6,bowBottom);
                    c.Line(x-5,y,x+16,y-1,Shade(Wood,1.47f));
                    c.Pixel(x+16,y-1,Ivory);
                    break;
                case Weapon.Crossbow:
                    c.Shape(Wood,x-7,y+1,x+15,y-4,x+16,y-2,x+6,y+1,x+2,y+3,x-5,y+4);
                    c.Stroke(Ink,Shade(Wood,1.30f),x+4,y-6,x+10,y-4);
                    c.Stroke(Ink,Shade(Wood,1.30f),x+10,y-4,x+14,y+3);
                    c.Line(x-1,y,x+15,y-3,Shade(metal,1.24f));
                    break;
                case Weapon.Axe:case Weapon.Hammer:case Weapon.Mace:
                    c.Stroke(Ink,Wood,x-9,Math.Min(Floor-2,y+12),x+10,y-12);
                    if(a.Weapon==Weapon.Axe)c.Shape(metal,x+9,y-14,x+17,y-14,x+19,y-9,
                        x+17,y-5,x+13,y-8,x+6,y-9);
                    else if(a.Weapon==Weapon.Hammer)c.Shape(metal,x+4,y-16,x+15,y-17,x+17,y-11,x+7,y-9);
                    else c.Shape(metal,x+6,y-14,x+10,y-17,x+15,y-15,x+16,y-10,x+11,y-8,x+6,y-11);
                    c.Line(x+9,y-14,x+14,y-14,Shade(metal,1.42f));
                    break;
                case Weapon.Standard:
                    int topFlag=Math.Max(4,y-30);
                    c.Stroke(Ink,Wood,x,topFlag,x,Floor-1);
                    c.Shape(a.Cloth,x+1,topFlag+2,x+17,topFlag+2,x+21,topFlag+1,x+18,topFlag+8,
                        x+21,topFlag+14,x+15,topFlag+13,x+1,topFlag+12);
                    c.Line(x+2,topFlag+3,x+18,topFlag+3,Shade(trim,1.10f));
                    c.Line(x+2,topFlag+11,x+18,topFlag+12,Shade(trim,.80f));
                    c.Pixel(x,topFlag-1,trim);
                    Mark(c,x+10,topFlag+7,a.Heraldry,trim);
                    break;
                case Weapon.Sling:
                    int pouch=Math.Min(Floor-4,y+10);
                    c.Stroke(Ink,Shade(Wood,1.15f),x,y,x+6,pouch);
                    c.Shape(Wood,x+4,pouch-1,x+9,pouch,x+8,pouch+4,x+5,pouch+3);
                    c.Pixel(x+7,pouch+1,Shade(Wood,1.39f));
                    break;
                case Weapon.Boulder:
                    c.Shape(metal,x-5,y-5,x,y-9,x+7,y-8,x+11,y-4,x+10,y+2,x+4,y+5,x-3,y+3);
                    c.Line(x-1,y-6,x+6,y-6,Shade(metal,1.28f));
                    c.Line(x+2,y-4,x+4,y,Shade(metal,.72f));
                    break;
                default:
                    int length=a.Weapon==Weapon.Greatsword?19:a.Weapon==Weapon.Dagger?7:13;
                    int end=Math.Min(Floor-1,y+length-2);
                    int edge=a.Weapon==Weapon.Cleaver?5:3;
                    c.Shape(metal,x+1,y-1,x+edge,y+1,x+length,end,x+length-4,end-1,x-1,y+2);
                    c.Line(x+3,y+1,x+length-1,end-1,Shade(metal,1.42f));
                    c.Line(x-4,y-3,x+2,y+2,trim);
                    break;
            }
        }

        static void Animal(Canvas c,MountKind kind,SoldierAppearance a,int stride){
            bool wolf=kind==MountKind.Wolf;
            int spine=wolf?42:36,head=wolf?38:29;
            Color32 coat=wolf?new Color32(132,137,140,255):new Color32(133,86,58,255);
            Color32 dark=Shade(coat,.51f);
            for(int i=0;i<4;i++){
                int x=i<2?17+i*4:38+(i-2)*4;
                int foot=x+(i%2==0?stride*3:-stride*3),y=Floor-(stride==0||i%2==0?0:2);
                c.Shape(i%2==0?dark:coat,x-3,spine+3,x+3,spine+5,foot+1,y-4,foot+3,y,
                    foot-3,y,foot-4,y-3);
                c.Line(foot-2,y-1,foot+1,y-1,Ink);
            }
            c.Stroke(Ink,dark,15,spine+1,9,spine+7);
            c.Stroke(Ink,dark,9,spine+7,7,spine+14);
            c.Shape(coat,12,spine-1,20,spine-6,36,spine-5,46,spine+1,44,spine+9,30,spine+11,
                16,spine+7,12,spine+4);
            c.Line(18,spine-3,32,spine-4,Shade(coat,1.36f));
            c.Line(19,spine+8,34,spine+9,dark);
            c.Shape(Shade(a.Cloth,.75f),20,spine-6,35,spine-5,36,spine+2,32,spine+4,19,spine+2);
            c.Line(20,spine+2,33,spine+2,a.Accent);
            c.Shape(dark,39,spine+3,38,head-3,43,head-8,49,head-8,54,head-2,58,head+2,
                58,head+6,51,head+7,45,head+3,44,spine+6);
            c.Shape(coat,39,head-3,44,head-7,50,head-6,54,head-1,57,head+1,57,head+4,
                52,head+4,45,head+1,43,spine+3,39,spine+4);
            c.Shape(coat,44,head-7,44,head-12,47,head-10,49,head-6);
            c.Shape(dark,49,head-7,51,head-11,53,head-8,52,head-5);
            c.Line(43,head-4,48,head-6,Shade(coat,1.39f));
            c.Pixel(50,head-3,Ink);
            c.Pixel(51,head-3,wolf?Ivory:Shade(coat,1.49f));
            c.Box(55,head+1,3,2,Ink);
            if(wolf){c.Line(52,head+4,57,head+4,Ink);c.Pixel(54,head+4,Ivory);}
            else c.Line(47,head-2,49,head+4,Shade(Boot,.60f));
        }

        static void Tree(Canvas c,SoldierAppearance a,int stride,UnitPose pose){
            Color32 bark=a.Skin,trim=a.Accent;
            if(a.Cloak>1)Cape(c,a,30,22,44,Floor-3);
            c.Shape(Shade(bark,.83f),24,37,31,37,28+stride,53,31+stride,Floor,
                19+stride,Floor,20+stride,55,23,48);
            c.Shape(bark,32,36,39,36,41-stride,53,46-stride,57,34-stride,Floor,34,51);
            c.Shape(bark,23,23,28,17,31,18,35,15,41,20,42,33,37,43,30,44,24,39);
            c.Shape(Shade(bark,1.33f),26,22,30,19,31,32,30,41,27,42,27,32);
            c.Line(35,21,34,32,Shade(bark,.54f));c.Line(34,32,36,40,Shade(bark,.64f));
            c.Stroke(Ink,Shade(bark,.85f),26,24,20,15);
            c.Stroke(Ink,bark,37,21,42,12);
            c.Stroke(Ink,bark,42,12,48,8);
            c.Stroke(Ink,bark,29,18,26,10);
            c.Shape(Leaf,15,17,16,13,22,12,26,16,24,20,18,21);
            c.Shape(Shade(Leaf,1.15f),21,13,22,8,27,6,32,9,31,14,26,16);
            c.Shape(Leaf,38,11,40,6,47,5,51,9,50,13,44,15);
            c.Pixel(27,8,Shade(Leaf,1.55f));c.Pixel(46,7,Shade(Leaf,1.55f));
            c.Shape(Shade(bark,.76f),22,25,26,29,22,39,18,44,14,42,16,35);
            c.Shape(Shade(bark,1.10f),38,24,43,29,45,35,42,40,39,38,39,33);
            c.Box(31,26,2,2,Shade(trim,1.54f));c.Box(36,25,2,2,Shade(trim,1.54f));
            c.Line(32,32,37,31,Ink);
            c.Box(26,35,12,2,Shade(a.Cloth,.81f));
            if(pose>=UnitPose.Ready)AttackArms(c,a,pose,31,24,37,11);
            else Arms(c,a,43,37);
            if(a.Shield!=Shield.None)DrawShield(c,a,18,38);
        }

        static Color32 Shade(Color color,float amount){
            // Explicit light steps preserve pixel clusters and keep saturation in the highlights.
            return (Color32)new Color(Mathf.Min(1,color.r*amount),Mathf.Min(1,color.g*amount),Mathf.Min(1,color.b*amount),1);
        }

        sealed class Canvas {
            readonly Color32[] pixels;
            readonly int offset;
            public int Top {get;private set;}=Floor;
            public Canvas(Color32[] pixels,int frame){this.pixels=pixels;offset=frame*Cell*Cell;}

            public void Pixel(int x,int y,Color32 fill){
                if((uint)x>=Cell||y<0||y>Floor)return;
                pixels[offset+(Cell-1-y)*Cell+x]=fill;
                Top=Math.Min(Top,y);
            }
            public void Box(int x,int y,int w,int h,Color32 fill){
                for(int row=0;row<h;row++)for(int col=0;col<w;col++)Pixel(x+col,y+row,fill);
            }
            public void Line(int ax,int ay,int bx,int by,Color32 fill){
                int dx=Math.Abs(bx-ax),sx=ax<bx?1:-1,dy=-Math.Abs(by-ay),sy=ay<by?1:-1;
                int error=dx+dy;
                while(true){
                    Pixel(ax,ay,fill);
                    if(ax==bx&&ay==by)break;
                    int twice=error*2;
                    if(twice>=dy){error+=dy;ax+=sx;}
                    if(twice<=dx){error+=dx;ay+=sy;}
                }
            }
            public void Stroke(Color32 outline,Color32 fill,int ax,int ay,int bx,int by){
                Line(ax-1,ay,bx-1,by,outline);Line(ax+1,ay,bx+1,by,outline);
                Line(ax,ay-1,bx,by-1,outline);Line(ax,ay+1,bx,by+1,outline);
                Line(ax,ay,bx,by,fill);
            }
            public void Shape(Color32 fill,params int[] points){
                int minX=Cell,maxX=0,minY=Cell,maxY=0;
                for(int i=0;i<points.Length;i+=2){
                    minX=Math.Min(minX,points[i]);maxX=Math.Max(maxX,points[i]);
                    minY=Math.Min(minY,points[i+1]);maxY=Math.Max(maxY,points[i+1]);
                }
                for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++){
                    bool inside=false;
                    for(int i=0,j=points.Length-2;i<points.Length;j=i,i+=2){
                        int ay=points[i+1],by=points[j+1];
                        if((ay>y)==(by>y))continue;
                        if(x<points[i]+(points[j]-points[i])*(float)(y-ay)/(by-ay))inside=!inside;
                    }
                    if(inside)Pixel(x,y,fill);
                }
                for(int i=0,j=points.Length-2;i<points.Length;j=i,i+=2)
                    Line(points[j],points[j+1],points[i],points[i+1],Ink);
            }
        }
    }
}
