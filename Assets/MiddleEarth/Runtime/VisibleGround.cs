using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiddleEarth {
    // All chunks use the same world grid. Bounds include a little space outside the frustum
    // so the next row is already staged when the player starts to pan or orbit.
    sealed class VisibleGround {
        readonly Plane[] planes=new Plane[6];
        readonly List<(int x,int z)> cells=new List<(int,int)>();
        public MapPoint Origin, Eye;
        public float Elevation;
        GroundRelief relief;

        public void Update(Camera camera,MapPoint origin,GroundRelief relief){
            Origin=origin;
            this.relief=relief;
            Vector3 position=camera.transform.position;
            Eye=new MapPoint(origin.East+position.x,origin.North+position.z);
            Elevation=position.y;
            GeometryUtility.CalculateFrustumPlanes(camera,planes);
        }

        public bool Sees(Bounds bounds)=>GeometryUtility.TestPlanesAABB(planes,bounds);

        public float Distance(MapPoint point){
            double x=point.East-Eye.East,z=point.North-Eye.North;
            double y=Elevation-relief.Height(point);
            return (float)Math.Sqrt(x*x+z*z+y*y);
        }

        public static MapPoint Centre((int x,int z) cell,double width)=>new MapPoint((cell.x+.5)*width,(cell.z+.5)*width);
        public static (int x,int z) Cell(MapPoint p,double width)=>((int)Math.Floor(p.East/width),(int)Math.Floor(p.North/width));

        public IReadOnlyList<(int x,int z)> Cells(double width,float range,float tallest=0){
            cells.Clear();
            var low=Cell(new MapPoint(Math.Max(0,Eye.East-range),Math.Max(0,Eye.North-range)),width);
            var high=Cell(new MapPoint(Math.Min(WorldMap.Width,Eye.East+range),Math.Min(WorldMap.Depth,Eye.North+range)),width);
            float span=(float)width;
            double radius=width*.5,limit=(double)range*range;
            for(int z=low.z;z<=high.z;z++)for(int x=low.x;x<=high.x;x++){
                var cell=(x,z);
                MapPoint centre=Centre(cell,width);
                double dx=Math.Max(0,Math.Abs(centre.East-Eye.East)-radius);
                double dz=Math.Max(0,Math.Abs(centre.North-Eye.North)-radius);
                float height=relief.Height(centre);
                float allowance=Mathf.Min(32,span*4);
                double vertical=Math.Max(0,Math.Abs(Elevation-height)-allowance-tallest);
                if(dx*dx+dz*dz+vertical*vertical>limit)continue;
                var bounds=new Bounds(CloseWorld.Relative(centre,Origin,height+tallest*.5f),
                    new Vector3(span*1.22f,Math.Max(.0003f,tallest*1.2f+allowance*2),span*1.22f));
                if(GeometryUtility.TestPlanesAABB(planes,bounds))cells.Add(cell);
            }
            return cells;
        }
    }
}
