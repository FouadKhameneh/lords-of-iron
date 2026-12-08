using System;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    enum UnitPose { Idle, StepRight, StepLeft, Ready, Windup, Strike, Recover, Hit, FallKnee }

    static partial class UnitPixelArt {
        internal static bool RangedWeapon(Weapon weapon)=>weapon==Weapon.Bow||weapon==Weapon.Crossbow||
            weapon==Weapon.Sling||weapon==Weapon.Boulder;

        static void AttackArms(Canvas c,SoldierAppearance a,UnitPose pose,int x,int shoulder,int hand,int width){
            bool windup=pose==UnitPose.Windup,strike=pose==UnitPose.Strike,after=pose==UnitPose.Recover;
            int near=x+width,far=x-width+2;
            if(pose==UnitPose.FallKnee){
                Forearm(c,a,near-2,shoulder+3,near+5,Math.Min(Floor-1,hand+8),.83f);
                return;
            }
            if(a.Weapon==Weapon.Bow){
                int grip=Math.Min(49,near+(strike||windup?9:5));
                int y=hand-(strike||windup?4:0);
                int draw=windup?x-1:strike?near+6:near;
                int top=Math.Max(4,y-13),bottom=Math.Min(Floor-1,y+13);
                c.Stroke(Ink,Wood,grip-4,top,grip+1,top+5);
                c.Stroke(Ink,Shade(Wood,1.42f),grip+1,top+5,grip+3,y);
                c.Stroke(Ink,Wood,grip+3,y,grip+1,bottom-5);
                c.Stroke(Ink,Wood,grip+1,bottom-5,grip-4,bottom);
                c.Line(grip-4,top,draw,y,Ivory);
                c.Line(draw,y,grip-4,bottom,Ivory);
                Forearm(c,a,near-2,shoulder+3,grip+2,y,1);
                Forearm(c,a,far+3,shoulder+4,draw,y,.82f);
                if(windup){
                    c.Line(draw+1,y-1,Math.Min(61,grip+12),y-1,Shade(Wood,1.5f));
                    c.Pixel(Math.Min(62,grip+13),y-1,Ivory);
                }
                return;
            }
            if(a.Weapon==Weapon.Crossbow){
                int stock=near-(after?5:3),tip=Math.Min(61,stock+(windup||strike?19:14));
                int y=hand-(windup||strike?6:1);
                c.Stroke(Ink,Wood,stock-4,y+1,tip,y);
                c.Stroke(Ink,Shade(Wood,1.35f),tip-14,y-6,tip-6,y-2);
                c.Stroke(Ink,Shade(Wood,1.35f),tip-6,y-2,tip-6,y+6);
                c.Line(tip-14,y-6,stock+1,y-1,Ivory);
                c.Line(stock+1,y-1,tip-6,y+6,Ivory);
                if(windup)c.Line(stock+2,y-2,tip,y-2,Shade(a.Metal,1.44f));
                Forearm(c,a,near-1,shoulder+3,stock,y+1,1);
                Forearm(c,a,far+2,shoulder+4,stock+6,y+3,.83f);
                return;
            }
            if(a.Weapon==Weapon.Sling||a.Weapon==Weapon.Boulder){
                int wrist=windup?near-6:strike?near+10:near+3;
                int y=windup?shoulder-8:strike?shoulder:hand+2;
                Forearm(c,a,near-1,shoulder+4,wrist,y,1);
                if(a.Weapon==Weapon.Boulder){
                    if(!strike)Arms(c,a,wrist+4,y-2);
                    return;
                }
                int cord=windup?wrist-11:strike?wrist+10:wrist+3;
                int end=windup?y-3:strike?y-1:Math.Min(Floor-2,y+7);
                c.Line(wrist,y,cord,end,Shade(Wood,1.45f));
                c.Box(cord-1,end-1,3,2,windup?Shade(a.Metal,1.23f):Wood);
                return;
            }

            bool pole=a.Weapon==Weapon.Pike||a.Weapon==Weapon.Spear||a.Weapon==Weapon.Halberd||
                a.Weapon==Weapon.Branch||a.Weapon==Weapon.Staff;
            int wristX=windup?near-6:strike?near+7:after?near+2:near+1;
            int wristY=windup?(pole?hand+2:shoulder-6):strike?hand-5:after?hand+3:hand-1;
            Forearm(c,a,near-2,shoulder+2,wristX,wristY,1);
            if(pole){
                int tip=Math.Min(60,wristX+(a.Weapon==Weapon.Pike?23:17));
                int top=wristY-(windup?8:strike?2:after?5:14);
                c.Stroke(Ink,Wood,wristX-15,Math.Min(Floor,wristY+5),tip,top);
                Forearm(c,a,far+3,shoulder+4,wristX-8,wristY+2,.85f);
                if(a.Weapon==Weapon.Branch||a.Weapon==Weapon.Staff){
                    c.Stroke(Ink,Shade(Wood,.82f),tip-5,top+2,tip-8,top-5);
                    return;
                }
                c.Shape(Shade(a.Metal,1.28f),tip-7,top+3,tip-6,top-2,tip+3,top-1,tip-2,top+3);
                c.Line(tip-5,top,tip+1,top-1,Ivory);
                if(a.Weapon==Weapon.Halberd)c.Shape(a.Metal,tip-8,top+1,tip-1,top+1,tip-2,top+8,tip-8,top+6);
                return;
            }
            bool heavy=a.Weapon==Weapon.Axe||a.Weapon==Weapon.Hammer||a.Weapon==Weapon.Mace;
            int reach=a.Weapon==Weapon.Greatsword?19:a.Weapon==Weapon.Dagger?8:14;
            int bladeX=Math.Min(62,wristX+(windup?-8:strike?reach:after?9:10));
            int bladeY=Math.Clamp(wristY+(windup?-14:strike?-4:after?10:-7),4,Floor-1);
            c.Stroke(Ink,heavy?Wood:Shade(a.Metal,1.17f),wristX,wristY,bladeX,bladeY);
            if(heavy){
                c.Shape(a.Metal,bladeX-4,bladeY-4,bladeX+4,bladeY-3,bladeX+5,bladeY+2,bladeX-4,bladeY+4);
                c.Line(bladeX-3,bladeY-3,bladeX+2,bladeY-2,Shade(a.Metal,1.48f));
            }else{
                c.Line(wristX+2,wristY-1,bladeX,bladeY-1,Shade(a.Metal,1.51f));
                c.Line(wristX-3,wristY-2,wristX+2,wristY+2,a.Accent);
            }
        }

        static void Forearm(Canvas c,SoldierAppearance a,int sx,int sy,int hand,int wrist,float light){
            int elbow=(sx+hand)/2,lower=(sy+wrist)/2+1;
            Color32 sleeve=Shade(a.Cloth,light);
            c.Stroke(Ink,sleeve,sx,sy,elbow,lower);
            c.Stroke(Ink,Shade(sleeve,.85f),elbow,lower,hand,wrist);
            c.Box(hand-1,wrist-1,3,3,Shade(a.Skin,.87f));
            c.Pixel(hand,wrist-1,Shade(a.Skin,1.22f));
        }

        internal static Sprite[] CreateCollapse(SoldierAppearance look,out Texture2D texture){
            var pixels=new Color32[Cell*Cell*3];
            var rest=new Canvas(pixels,0);
            var impact=new Canvas(pixels,1);
            var kneel=new Canvas(pixels,2);
            if(look.Culture==InfantryStyle.Treefolk){
                Tree(rest,look,0,UnitPose.Idle);
                Tree(impact,look,0,UnitPose.Hit);
                Tree(kneel,look,-2,UnitPose.FallKnee);
            }else{
                Person(rest,look,0,UnitPose.Idle);
                Person(impact,look,0,UnitPose.Hit);
                Person(kneel,look,0,UnitPose.FallKnee);
            }
            texture=new Texture2D(Cell,Cell*3,TextureFormat.RGBA32,false){
                name="Casualty transition",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);texture.Apply(false,true);
            var images=new Sprite[3];
            for(int i=0;i<images.Length;i++)
                images[i]=Sprite.Create(texture,new Rect(0,i*Cell+Cell-1-Floor,Cell,Floor+1),
                    new Vector2(.5f,0),Floor-rest.Top+1,0,SpriteMeshType.FullRect);
            return images;
        }

        internal static Sprite CreateFallen(SoldierAppearance a,int variant,out Texture2D texture){
            var pixels=new Color32[Cell*Cell];
            var c=new Canvas(pixels,0);
            int bend=variant==0?-5:variant==1?4:8;
            int y=31;
            Color32 cloth=Shade(a.Cloth,.81f),metal=Shade(a.Metal,.79f),skin=Shade(a.Skin,.76f);
            Color32 clothShadow=Shade(cloth,.67f),trim=Shade(a.Accent,.94f);
            if(a.Culture==InfantryStyle.Treefolk){
                c.Shape(Shade(skin,1.15f),9,30,17,26,34,27,43,23,52,29,53,35,43,41,23,37,11,39);
                c.Stroke(Ink,skin,22,32,12,17);
                c.Stroke(Ink,skin,35,32,50,45);
                c.Stroke(Ink,Shade(skin,.62f),28,32,49,32);
                c.Shape(Shade(Leaf,.82f),7,15,12,11,20,13,22,18,16,24,8,22);
                c.Line(18,30,41,29,Shade(skin,1.62f));
            }else{
                bool dwarf=a.Culture==InfantryStyle.Dwarven,small=a.Culture==InfantryStyle.Hobbit||a.Culture==InfantryStyle.Goblin;
                int hip=small?30:34,foot=small?45:dwarf?48:53;
                if(a.Cloak>1)c.Shape(clothShadow,16,y-5,27,y-9,38,y-4,42,y+10,29,y+14,16,y+7);
                c.Shape(clothShadow,hip-7,y-4,hip,y-7,hip+9,y-7,foot-1,y-5+bend,
                    foot+1,y+bend,foot-2,y+2+bend,hip+7,y-1,hip-6,y+1);
                c.Shape(cloth,hip-4,y-1,hip+5,y-1,foot-2,y+8,foot,y+12,foot-5,y+13,hip+4,y+7,hip-4,y+6);
                c.Shape(Shade(Boot,.82f),foot-4,y+7,foot+1,y+7,foot+4,y+11,foot+2,y+14,foot-5,y+13);
                c.Shape(Boot,foot-3,y-5+bend,foot+2,y-5+bend,foot+4,y-1+bend,foot+2,y+2+bend,foot-3,y+1+bend);
                c.Shape(cloth,16,y-6,24,y-8,hip+1,y-6,hip+3,y+1,hip-2,y+7,19,y+6,15,y+2);
                if(a.Body==Armour.Plate||a.Body==Armour.Mail||a.Body==Armour.Brigandine){
                    c.Shape(metal,18,y-5,24,y-7,hip-1,y-5,hip+1,y+2,hip-4,y+5,18,y+4);
                    c.Line(20,y-5,hip-1,y-4,Shade(metal,1.51f));
                    c.Line(18,y+4,hip-5,y+4,Shade(metal,.61f));
                    if(a.Body==Armour.Mail)
                        for(int i=20;i<hip-2;i+=3){c.Pixel(i,y-1,Shade(metal,1.25f));c.Pixel(i+1,y+1,Shade(metal,.63f));}
                }
                c.Line(hip-3,y-5,hip-4,y+5,Shade(Boot,.75f));
                c.Box(hip-4,y-1,2,3,trim);
                c.Stroke(Ink,clothShadow,21,y-5,23,y-13);
                c.Stroke(Ink,cloth,21,y+2,variant==1?26:19,y+8);
                c.Stroke(Ink,cloth,variant==1?26:19,y+8,variant==1?28:12,y+10);
                c.Box((variant==1?28:12)-1,y+9,3,3,skin);
                c.Box(22,y-14,3,3,skin);
                c.Shape(skin,8,y-5,13,y-6,17,y-2,16,y+4,12,y+7,8,y+5,6,y+2);
                if(a.Head!=Headwear.Open){
                    Color32 helmet=a.Head==Headwear.Hood?cloth:metal;
                    c.Shape(helmet,7,y-5,11,y-7,15,y-4,15,y+4,11,y+6,6,y+3,5,y-1);
                    c.Line(7,y-4,10,y-5,Shade(helmet,1.44f));
                    c.Line(14,y-3,14,y+3,Shade(helmet,.62f));
                }else c.Shape(Shade(a.Hair,.87f),6,y-5,10,y-6,12,y-3,10,y+5,7,y+6,5,y+2);
                if(dwarf)c.Line(14,y+2,16,y+6,Shade(a.Hair,1.24f));
                if(a.Shield!=Shield.None)DrawShield(c,a,32,variant==1?18:47);
                if(a.Weapon==Weapon.Bow||a.Weapon==Weapon.Crossbow){
                    c.Stroke(Ink,Wood,35,17,43,14);
                    c.Stroke(Ink,Wood,43,14,53,17);
                    c.Line(35,17,53,17,Ivory);
                }else{
                    c.Stroke(Ink,Wood,37,45,57,51);
                    c.Line(51,49,59,51,Shade(a.Metal,1.35f));
                }
            }
            texture=new Texture2D(Cell,Cell,TextureFormat.RGBA32,false){
                name="Fallen troop",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,Cell,Cell),new Vector2(.5f,.5f),43,0,SpriteMeshType.FullRect);
        }
    }
}