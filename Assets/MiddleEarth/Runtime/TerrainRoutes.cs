using System;
using System.Collections.Generic;

namespace MiddleEarth {
    public sealed class TerrainRoutes {
        const double SampleInterval=.38,MaxGrade=.12;
        // Route selection prefers gentler ground. Travel time uses the effort of the march itself.
        const double RouteClimb=155,RouteDescent=113,MarchClimb=12,MarchDescent=5;
        const int Step=4, Columns=WorldMap.Width/Step+1, Rows=WorldMap.Depth/Step+1, Count=Columns*Rows;
        static readonly int[] East={-1,0,1,-1,1,-1,0,1};
        static readonly int[] North={-1,-1,-1,0,0,1,1,1};
        readonly float[] edgeCosts=new float[Count*8];
        readonly bool[] impassable=new bool[Count];
        readonly bool[] known=new bool[Count];

        public static double TravelCost(MapPoint a,MapPoint b){return LegCost(a,b,true);}

        public static double MovementCost(MapPoint a,MapPoint b){return LegCost(a,b,false);}

        static double LegCost(MapPoint a,MapPoint b,bool checkAccess){
            double length=a.Distance(b);
            if(length<.00001)return 0;
            bool crossing=WorldMap.NearCrossing((a.East+b.East)*.5,(a.North+b.North)*.5);
            double interval=checkAccess&&crossing&&length<.5?4*WorldMap.HeightScale:SampleInterval;
            int samples=(int)Math.Ceiling(length/interval);
            double step=length/samples;
            Land previous=WorldMap.Sample(a);
            double cost=0;
            for(int i=1;i<=samples;i++){
                MapPoint point=a.Towards(b,(double)i/samples);
                Land ground=WorldMap.Sample(point);
                double rise=(ground.Altitude-previous.Altitude)*WorldMap.HeightScale;
                if(checkAccess&&(!WorldMap.Passable(point,ground)||Math.Abs(rise)>step*MaxGrade))
                    return double.PositiveInfinity;
                double distance=Math.Sqrt(step*step+rise*rise);
                double effort=rise>=0?rise*(checkAccess?RouteClimb:MarchClimb):
                    -rise*(checkAccess?RouteDescent:MarchDescent);
                cost+=(distance+effort)*(Surface(previous)+Surface(ground))*.5;
                previous=ground;
            }
            return cost;
        }

        static double Surface(Land ground){
            switch(ground.Biome){
                case Biome.Marsh:return 1.85;
                case Biome.Snow:return 1.48;
                case Biome.Mountain:return 1.26;
                case Biome.Woodland:return 1.15;
                case Biome.River:return 1.35;
                default:return 1;
            }
        }

        public MapPoint[] Find(MapPoint start,MapPoint destination,bool fieldOrder=false){
            if(!WorldMap.Contains(start)||!WorldMap.Contains(destination)||start.Distance(destination)<WorldMap.HeightScale||
                !WorldMap.Passable(start,WorldMap.Sample(start))||!WorldMap.Passable(destination,WorldMap.Sample(destination)))
                return Array.Empty<MapPoint>();
            double direct=TravelCost(start,destination);
            if(direct<=start.Distance(destination)*1.12||fieldOrder&&start.Distance(destination)<.20&&!double.IsInfinity(direct))
                return new[]{destination};

            if(WorldMap.NearCrossing(start.East,start.North)&&WorldMap.NearCrossing(destination.East,destination.North)){
                int bank=start.East<774?-1:1;
                MapPoint entry=WorldMap.BridgeEnd(bank),exit=WorldMap.BridgeEnd(-bank);
                if(!double.IsInfinity(TravelCost(start,entry))&&!double.IsInfinity(TravelCost(exit,destination)))
                    return fieldOrder&&!double.IsInfinity(direct)?new[]{destination}:new[]{entry,exit,destination};
                if(fieldOrder&&start.Distance(destination)<.5)return Array.Empty<MapPoint>();
            }

            var from=Connections(start,false);
            var to=Connections(destination,true);
            if(from.Count==0||to.Count==0)return Array.Empty<MapPoint>();
            var costs=new double[Count];
            var parents=new int[Count];
            var frontier=new SortedSet<(double priority,int node)>();
            for(int i=0;i<Count;i++){costs[i]=double.PositiveInfinity;parents[i]=-1;}
            foreach(var connection in from){
                costs[connection.Key]=connection.Value;
                frontier.Add((Priority(connection.Key,connection.Value,destination),connection.Key));
            }
            int best=-1;
            double bestCost=double.PositiveInfinity;
            while(frontier.Count>0){
                var entry=frontier.Min;
                frontier.Remove(entry);
                int current=entry.node;
                if(entry.priority>=bestCost)break;
                if(to.TryGetValue(current,out double finish)&&costs[current]+finish<bestCost){
                    best=current;
                    bestCost=costs[current]+finish;
                }
                int x=current%Columns,z=current/Columns;
                for(int direction=0;direction<East.Length;direction++){
                    int nx=x+East[direction],nz=z+North[direction];
                    if(nx<0||nx>=Columns||nz<0||nz>=Rows)continue;
                    int neighbor=nz*Columns+nx;
                    if(!Passable(neighbor))continue;
                    double next=costs[current]+Edge(current,neighbor,direction);
                    if(next>=costs[neighbor])continue;
                    if(!double.IsPositiveInfinity(costs[neighbor]))frontier.Remove((Priority(neighbor,costs[neighbor],destination),neighbor));
                    costs[neighbor]=next;
                    parents[neighbor]=current;
                    frontier.Add((Priority(neighbor,next,destination),neighbor));
                }
            }
            if(direct<=bestCost&& !double.IsPositiveInfinity(direct))return new[]{destination};
            if(best<0)return Array.Empty<MapPoint>();
            var path=new List<MapPoint>{destination};
            for(int node=best;node>=0;node=parents[node])path.Add(Point(node));
            path.Add(start);
            path.Reverse();
            return Smooth(path);
        }

        static double Priority(int node,double current,MapPoint destination){return current+Point(node).Distance(destination);}
        static MapPoint Point(int node){return new MapPoint(node%Columns*Step,node/Columns*Step);}

        bool Passable(int node){
            if(!known[node]){
                MapPoint p=Point(node);
                impassable[node]=!WorldMap.Passable(p,WorldMap.Sample(p));
                known[node]=true;
            }
            return !impassable[node];
        }

        double Edge(int from,int to,int direction){
            int index=from*8+direction;
            if(edgeCosts[index]==0){
                float cost=(float)TravelCost(Point(from),Point(to));
                edgeCosts[index]=cost;
            }
            return edgeCosts[index];
        }

        Dictionary<int,double> Connections(MapPoint p,bool entering){
            int x=(int)Math.Round(p.East/Step),z=(int)Math.Round(p.North/Step);
            var nearby=new Dictionary<int,double>();
            for(int nz=Math.Max(0,z-2);nz<=Math.Min(Rows-1,z+2);nz++){
                for(int nx=Math.Max(0,x-2);nx<=Math.Min(Columns-1,x+2);nx++){
                    int node=nz*Columns+nx;
                    if(!Passable(node))continue;
                    MapPoint anchor=Point(node);
                    double cost=entering?TravelCost(anchor,p):TravelCost(p,anchor);
                    if(!double.IsPositiveInfinity(cost))nearby.Add(node,cost);
                }
            }
            return nearby;
        }

        static MapPoint[] Smooth(List<MapPoint> path){
            var result=new List<MapPoint>();
            for(int start=0;start<path.Count-1;){
                int best=start+1;
                double walking=TravelCost(path[start],path[best]);
                for(int end=best+1;end<=Math.Min(start+9,path.Count-1);end++){
                    walking+=TravelCost(path[end-1],path[end]);
                    if(TravelCost(path[start],path[end])<=walking*1.035)best=end;
                }
                if(path[start].Distance(path[best])>.0001)result.Add(path[best]);
                start=best;
            }
            return result.ToArray();
        }
    }
}
