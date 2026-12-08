using System;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    sealed class Officer {
        public readonly string Name;
        public Officer(string name){Name=name;}
    }

    sealed class CommandGroup {
        public readonly string Name;
        public Officer Captain;
        public CaptainStance Stance;
        public MapPoint? Fallback;
        public CommandGroup(string name){Name=name;}
    }

    sealed class Battalion {
        public readonly int Kit;
        public int Number {get;internal set;}
        public int Strength;
        public CommandGroup Group;
        public MarchPath Order;
        public Host AttackTarget;
        public int Morale=100;
        public double Wounds,Fatigue;
        public bool Routing,CaptainAdvance;
        public bool Firing,FacingLocked;
        public bool Wide;
        public bool ShotBlocked;
        public int AttackBeat,ImpactBeat;
        public float ImpactDelay;
        public MapPoint Aim;
        public Battalion(int number,int kit,int strength,CommandGroup group){
            Number=number;Kit=kit;Strength=strength;Group=group;
        }
    }

    static class FormationRanks {
        internal static float Scale(InfantryStyle people)=>people switch {
            InfantryStyle.Hobbit=>.69f,InfantryStyle.Goblin=>.79f,InfantryStyle.Treefolk=>2.30f,_=>1
        };
        internal static int Columns(int count,InfantryStyle people)=>
            Math.Min(count,people==InfantryStyle.Dwarven||count>9?4:3);

        internal static Vector3 Offset(int index,int count,int columns,bool mounted){
            int rows=(count+columns-1)/columns;
            float lateral=(index%columns-(columns-1)*.5f)*(mounted?2.15f:1.75f);
            float depth=((rows-1)*.5f-index/columns)*(mounted?2.75f:2.1f);
            return new Vector3(lateral,0,depth);
        }
    }

    sealed class MarchPath {
        public MapPoint Position,SegmentEnd;
        public MapPoint[] Route=Array.Empty<MapPoint>();
        public int Waypoint,SegmentDay;
        public double SegmentCost,MetresMarched,Heading=204;
        public bool SegmentEndsLeg,Rally;
        public bool Marching=>Waypoint<Route.Length;
        public MapPoint Destination=>Marching?Route[Route.Length-1]:Position;

        public MarchPath(MapPoint position){Position=position;}

        public void SetRoute(MapPoint[] path){
            Route=path;
            Waypoint=0;
            SegmentCost=0;
        }
    }
}
