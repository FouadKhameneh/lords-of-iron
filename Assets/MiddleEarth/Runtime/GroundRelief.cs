using System;
using System.Threading.Tasks;
using UnityEngine;


namespace MiddleEarth {
    // All render layers, picking and sprite anchors use this same triangulation.
    sealed class GroundRelief {
        const int SectorWidth=32, CoarseStep=2;
        const float FineStep=.5f;
        const int Across=(WorldMap.Width+SectorWidth-1)/SectorWidth, Down=WorldMap.Depth/SectorWidth;
        static readonly Lazy<GroundRelief> World=new Lazy<GroundRelief>(()=>new GroundRelief());
        internal static GroundRelief Shared=>World.Value;
        readonly Sector[] sectors=new Sector[Across*Down];

        sealed class Sector {
            public int X,Z,Width,StepCount,Columns;
            public float Step;
            public float[] Vertices;
        }

        public GroundRelief(){
            const int cols=WorldMap.Width/CoarseStep+1,rows=WorldMap.Depth/CoarseStep+1;
            var metres=new float[cols*rows];
            var workers=new ParallelOptions{MaxDegreeOfParallelism=Math.Min(4,Environment.ProcessorCount)};
            Parallel.For(0,rows,workers,z=>{
                for(int x=0;x<cols;x++)
                    metres[z*cols+x]=(float)WorldMap.Sample(x*CoarseStep,z*CoarseStep).Altitude;
            });
            Parallel.For(0,sectors.Length,workers,index=>{
                int left=index%Across*SectorWidth,bottom=index/Across*SectorWidth;
                int width=Math.Min(SectorWidth,WorldMap.Width-left);
                bool mountain=false;
                for(int z=bottom;z<=bottom+SectorWidth&&!mountain;z+=CoarseStep)
                    for(int x=left;x<=left+width;x+=CoarseStep)
                        if(metres[z/CoarseStep*cols+x/CoarseStep]>500){mountain=true;break;}
                float step=mountain?FineStep:CoarseStep;
                var tile=new Sector{X=left,Z=bottom,Width=width,Step=step,Columns=(int)(width/step)+1,StepCount=(int)(SectorWidth/step)};
                tile.Vertices=new float[tile.Columns*(tile.StepCount+1)];
                for(int row=0;row<=tile.StepCount;row++)for(int col=0;col<tile.Columns;col++){
                    double x=left+col*step,z=bottom+row*step;
                    int cx=Math.Min(cols-2,(int)(x/CoarseStep)),cz=Math.Min(rows-2,(int)(z/CoarseStep));
                    int i=cz*cols+cx;
                    float u=(float)(x/CoarseStep-cx),v=(float)(z/CoarseStep-cz);
                    float a=metres[i],b=metres[i+1],c=metres[i+cols],d=metres[i+cols+1];
                    float baseY=DetailTerrain.TriangleHeight(Profile(a),Profile(b),Profile(c),Profile(d),u,v);
                    float elevation=DetailTerrain.TriangleHeight(a,b,c,d,u,v);
                    if(elevation>500){
                        double warp=WorldMap.Noise(x/5,z/5,73)*2;
                        double spine=1-Math.Abs(2*WorldMap.Noise(x/2.7+warp,z/4.5,91)-1);
                        double ledge=WorldMap.Noise(x/.95,z/1.45,119);
                        baseY+=(float)((spine*spine-.4+(ledge-.5)*.45)*Math.Min(1,(elevation-500)/1250)*1.45);
                    }
                    tile.Vertices[row*tile.Columns+col]=baseY;
                }
                sectors[index]=tile;
            });
            foreach(int site in CitadelLandscape.Landmarks)ShapeValley(WorldMap.Position(site));
        }

        void ShapeValley(MapPoint centre){
            float floor=BaseHeight(centre);
            foreach(Sector sector in sectors){
                if(centre.East<sector.X-6||centre.East>sector.X+sector.Width+6||
                    centre.North<sector.Z-6||centre.North>sector.Z+SectorWidth+6)continue;
                for(int z=0;z<=sector.StepCount;z++)for(int x=0;x<sector.Columns;x++){
                    double dx=sector.X+x*sector.Step-centre.East,dz=sector.Z+z*sector.Step-centre.North;
                    float distance=(float)Math.Max(Math.Abs(dx),Math.Abs(dz));
                    if(distance>=6)continue;
                    int i=z*sector.Columns+x;
                    sector.Vertices[i]=Mathf.SmoothStep(floor,sector.Vertices[i],Mathf.InverseLerp(2.15f,6,distance));
                }
            }
        }

        // Preserve the lowlands at their map elevation and give the ranges a permanent profile.
        static float Profile(float metres)=>(float)((metres+Math.Max(0,metres-300)*17)*WorldMap.HeightScale);

        Sector SectorAt(double x,double z)=>sectors[Math.Max(0,Math.Min(Down-1,(int)(z/SectorWidth)))*Across+
            Math.Max(0,Math.Min(Across-1,(int)(x/SectorWidth)))];

        public float MeshSpacing(MapPoint centre,double width){
            for(double z=centre.North-width*.5;z<centre.North+width*.5;z=(Math.Floor(z/SectorWidth)+1)*SectorWidth)
                for(double x=centre.East-width*.5;x<centre.East+width*.5;x=(Math.Floor(x/SectorWidth)+1)*SectorWidth)
                    if(SectorAt(x,z).Step==FineStep)return FineStep;
            return CoarseStep;
        }

        public float Height(MapPoint p)=>BaseHeight(p)+CitadelLandscape.Floor(p)*(float)WorldMap.HeightScale;

        public float BaseHeight(MapPoint p){
            Sector tile=SectorAt(p.East,p.North);
            double x=Math.Max(0,Math.Min(tile.Width,p.East-tile.X))/tile.Step;
            double z=Math.Max(0,Math.Min(SectorWidth,p.North-tile.Z))/tile.Step;
            int col=Math.Min(tile.Columns-2,(int)x),row=Math.Min(tile.StepCount-1,(int)z);
            int i=row*tile.Columns+col;
            var h=tile.Vertices;
            return DetailTerrain.TriangleHeight(h[i],h[i+1],h[i+tile.Columns],h[i+tile.Columns+1],(float)(x-col),(float)(z-row));
        }

        public Mesh[] BuildOverview(){
            var meshes=new Mesh[sectors.Length];
            int index=0;
            foreach(var tile in sectors){
                var vertices=new Vector3[tile.Vertices.Length];
                var uv=new Vector2[vertices.Length];
                var faces=new int[(tile.Columns-1)*tile.StepCount*6];
                int face=0;
                for(int z=0;z<=tile.StepCount;z++)for(int x=0;x<tile.Columns;x++){
                    int i=z*tile.Columns+x;
                    float east=tile.X+x*tile.Step,north=tile.Z+z*tile.Step;
                    vertices[i]=new Vector3(east-WorldMap.Width*.5f,tile.Vertices[i],north-WorldMap.Depth*.5f);
                    uv[i]=new Vector2(east/WorldMap.Width,north/WorldMap.Depth);
                    if(x>0&&z>0)DetailTerrain.Triangles(faces,ref face,i,tile.Columns);
                }
                var mesh=new Mesh{name="Relief sector",vertices=vertices,uv=uv,triangles=faces};
                mesh.UploadMeshData(true);
                meshes[index++]=mesh;
            }
            return meshes;
        }

        static bool Clip(double start,double direction,double size,ref double entry,ref double exit){
            if(Math.Abs(direction)<1e-10)return start>=0&&start<=size;
            double a=-start/direction,b=(size-start)/direction;
            entry=Math.Max(entry,Math.Min(a,b));
            exit=Math.Min(exit,Math.Max(a,b));
            return exit>=entry;
        }

        public bool Raycast(Ray ray,MapPoint origin,float range,out MapPoint hit){
            hit=default;
            double x=origin.East+ray.origin.x,z=origin.North+ray.origin.z;
            double dx=ray.direction.x,dz=ray.direction.z;
            double start=0,end=range;
            if(!Clip(x,dx,WorldMap.Width,ref start,ref end)||!Clip(z,dz,WorldMap.Depth,ref start,ref end))return false;
            MapPoint At(double t)=>new MapPoint(x+dx*t,z+dz*t);
            double Gap(double t)=>ray.origin.y+ray.direction.y*t-BaseHeight(At(t));
            double terraceHit=double.PositiveInfinity;
            if(ray.direction.y<0){
                float baseY=BaseHeight(WorldMap.Position(WorldMap.MinasTirith));
                for(int level=CitadelLandscape.RingCount-1;level>=0;level--){
                    double floor=baseY+CitadelLandscape.TerraceHeight(level)*WorldMap.HeightScale;
                    double t=(floor-ray.origin.y)/ray.direction.y;
                    if(t<start||t>end||CitadelLandscape.Floor(At(t))!=CitadelLandscape.TerraceHeight(level))continue;
                    terraceHit=t;
                    break;
                }
            }
            bool Cross(double a,double b,out MapPoint p){
                if(terraceHit>=a&&terraceHit<=b){p=At(terraceHit);return true;}
                double from=Gap(a),to=Gap(b);
                if(from>=-1e-7&&to<=1e-7){
                    double amount=Math.Abs(from-to)<1e-12?0:Math.Max(0,Math.Min(1,from/(from-to)));
                    p=At(a+(b-a)*amount);
                    return true;
                }
                p=default;
                return false;
            }
            for(int i=0;i<(WorldMap.Width+WorldMap.Depth)/FineStep+4&&start<end;i++){
                double probe=Math.Min(end,start+.000001);
                MapPoint p=At(probe);
                Sector tile=SectorAt(p.East,p.North);
                double step=tile.Step;
                int col=Math.Max(0,Math.Min(tile.Columns-2,(int)((p.East-tile.X)/step)));
                int row=Math.Max(0,Math.Min(tile.StepCount-1,(int)((p.North-tile.Z)/step)));
                double untilX=Math.Abs(dx)<1e-10?double.PositiveInfinity:(tile.X+(col+(dx>0?1:0))*step-x)/dx;
                double untilZ=Math.Abs(dz)<1e-10?double.PositiveInfinity:(tile.Z+(row+(dz>0?1:0))*step-z)/dz;
                double until=Math.Min(end,Math.Max(probe,Math.Min(untilX,untilZ)));
                double diagonal=Math.Abs(dx+dz)<1e-10?double.PositiveInfinity:(tile.X+tile.Z+(col+row+1)*step-x-z)/(dx+dz);
                if(diagonal>start&&diagonal<until){
                    if(Cross(start,diagonal,out hit))return true;
                    start=diagonal;
                }
                if(Cross(start,until,out hit))return true;
                start=until;
            }
            return false;
        }
    }
}
