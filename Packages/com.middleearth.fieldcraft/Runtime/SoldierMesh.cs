using System.Collections.Generic;
using UnityEngine;

namespace MiddleEarth.Fieldcraft {
    enum SurfaceKind { Skin, Cloth, Leather, Metal, Mail, Bark, Auto }

    sealed class SoldierMesh {
        public sealed class Shape {
            public readonly Vector3[] Vertices,Normals;
            public readonly int[] Faces;
            public Shape(List<Vector3> vertices,List<Vector3> normals,List<int> faces){
                Vertices=vertices.ToArray();Normals=normals.ToArray();Faces=faces.ToArray();
            }
        }

        static readonly Shape Sphere=Lathe(8,new Vector2(0,-.5f),new Vector2(.354f,-.354f),new Vector2(.5f,0),
            new Vector2(.354f,.354f),new Vector2(0,.5f));
        public static readonly Shape Capsule=Lathe(8,new Vector2(0,-1),new Vector2(.35f,-.88f),new Vector2(.5f,-.59f),
            new Vector2(.47f,.57f),new Vector2(.32f,.88f),new Vector2(0,1));
        public static readonly Shape Torso=Lathe(10,new Vector2(0,-.5f),new Vector2(.44f,-.49f),new Vector2(.45f,-.24f),
            new Vector2(.51f,.26f),new Vector2(.41f,.44f),new Vector2(0,.5f));
        public static readonly Shape Helmet=Lathe(12,new Vector2(0,-.44f),new Vector2(.49f,-.44f),new Vector2(.5f,-.20f),
            new Vector2(.38f,.17f),new Vector2(.22f,.38f),new Vector2(0,.50f));
        public static readonly Shape Brim=Lathe(12,new Vector2(0,-.25f),new Vector2(.50f,-.49f),new Vector2(.50f,-.27f),
            new Vector2(.27f,.5f),new Vector2(0,.50f));
        static readonly Shape BoxShape=Prism(new Vector2(-.5f,-.5f),new Vector2(.5f,-.5f),new Vector2(.5f,.5f),new Vector2(-.5f,.5f));
        public static readonly Shape Ridge=Prism(new Vector2(0,-.5f),new Vector2(.5f,.08f),new Vector2(0,.5f),new Vector2(-.5f,.08f));
        public static readonly Shape Blade=Prism(new Vector2(0,-.5f),new Vector2(.44f,-.33f),new Vector2(.5f,.5f),
            new Vector2(-.5f,.5f),new Vector2(-.44f,-.33f));
        public static readonly Shape Axe=Prism(new Vector2(-.50f,-.20f),new Vector2(0,-.18f),new Vector2(.33f,-.5f),
            new Vector2(.50f,-.21f),new Vector2(.49f,.29f),new Vector2(.31f,.49f),new Vector2(-.13f,.24f),new Vector2(-.5f,.21f));
        public static readonly Shape Pennant=Prism(new Vector2(-.50f,-.40f),new Vector2(0,-.15f),new Vector2(.50f,-.40f),
            new Vector2(.50f,.5f),new Vector2(-.50f,.50f));
        public static readonly Shape Cape=Prism(new Vector2(-.50f,-.50f),new Vector2(.50f,-.50f),new Vector2(.34f,.50f),
            new Vector2(-.34f,.50f));
        public static readonly Shape Ear=Prism(new Vector2(-.50f,-.50f),new Vector2(.38f,-.31f),new Vector2(.50f,.50f),
            new Vector2(-.50f,.12f));
        static readonly Shape Round=Prism(Circle());
        public static readonly Shape[] Shields={Round,
            Prism(new Vector2(0,-.5f),new Vector2(.35f,-.21f),new Vector2(.50f,.17f),new Vector2(.43f,.37f),new Vector2(.29f,.49f),
                new Vector2(-.29f,.49f),new Vector2(-.43f,.37f),new Vector2(-.50f,.17f),new Vector2(-.35f,-.21f)),
            Prism(new Vector2(0,-.5f),new Vector2(.34f,-.27f),new Vector2(.48f,.04f),new Vector2(.50f,.50f),
                new Vector2(-.50f,.50f),new Vector2(-.48f,.04f),new Vector2(-.34f,-.27f)),Round,
            Prism(new Vector2(0,-.5f),new Vector2(.46f,-.09f),new Vector2(.30f,.29f),new Vector2(0,.5f),
                new Vector2(-.30f,.29f),new Vector2(-.46f,-.09f)),
            Prism(new Vector2(-.28f,-.5f),new Vector2(.28f,-.5f),new Vector2(.50f,-.24f),new Vector2(.50f,.24f),
                new Vector2(.28f,.5f),new Vector2(-.28f,.5f),new Vector2(-.50f,.24f),new Vector2(-.50f,-.24f)),
            Prism(new Vector2(-.36f,-.5f),new Vector2(.36f,-.45f),new Vector2(.50f,.02f),new Vector2(.38f,.46f),
                new Vector2(.12f,.29f),new Vector2(-.15f,.5f),new Vector2(-.50f,.30f))};

        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector3> normals=new List<Vector3>();
        readonly List<Color32> colours=new List<Color32>();
        readonly List<Vector2> surfaces=new List<Vector2>();
        readonly List<int> faces=new List<int>();

        public void Box(float x,float y,float z,float w,float h,float d,Color color,float angleZ=0,float angleX=0,
                        SurfaceKind surface=SurfaceKind.Auto){
            Add(BoxShape,x,y,z,w,h,d,color,angleZ,angleX,surface);
        }

        public void Ball(float x,float y,float z,float w,float h,float d,Color color,SurfaceKind surface=SurfaceKind.Auto){
            Add(Sphere,x,y,z,w,h,d,color,surface:surface);
        }

        public void Add(Shape shape,float x,float y,float z,float w,float h,float d,Color color,float angleZ=0,float angleX=0,
                        SurfaceKind surface=SurfaceKind.Auto,float angleY=0){
            AddAt(shape,new Vector3(x,y,z),new Vector3(w,h,d),color,Quaternion.Euler(angleX,angleY,angleZ),surface);
        }

        public void Beam(Vector3 a,Vector3 b,float width,Color color,SurfaceKind surface=SurfaceKind.Auto){
            AddAt(BoxShape,(a+b)*.5f,new Vector3(width,(b-a).magnitude,width),color,
                Quaternion.FromToRotation(Vector3.up,b-a),surface);
        }

        void AddAt(Shape shape,Vector3 at,Vector3 size,Color color,Quaternion rotation,SurfaceKind surface){
            int first=vertices.Count;
            var inverse=new Vector3(1/size.x,1/size.y,1/size.z);
            if(surface==SurfaceKind.Auto)surface=color.a>.35f?SurfaceKind.Metal:SurfaceKind.Skin;
            for(int i=0;i<shape.Vertices.Length;i++){
                vertices.Add(at+rotation*Vector3.Scale(shape.Vertices[i],size));
                normals.Add(rotation*Vector3.Scale(shape.Normals[i],inverse).normalized);
                colours.Add(color);
                surfaces.Add(new Vector2((int)surface,0));
            }
            foreach(int index in shape.Faces)faces.Add(first+index);
        }

        public Mesh Bake(string name){
            var mesh=new Mesh{name=name};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colours);mesh.SetTriangles(faces,0);
            mesh.SetUVs(0,surfaces);
            mesh.UploadMeshData(true);
            return mesh;
        }

        static Vector2[] Circle(){
            var points=new Vector2[14];
            for(int i=0;i<points.Length;i++){
                float a=i*2*Mathf.PI/points.Length;
                points[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.5f;
            }
            return points;
        }

        static Shape Lathe(int sides,params Vector2[] profile){
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var faces=new List<int>();
            for(int ring=0;ring<profile.Length;ring++){
                Vector2 tangent=(profile[Mathf.Min(ring+1,profile.Length-1)]-profile[Mathf.Max(ring-1,0)]).normalized;
                for(int side=0;side<sides;side++){
                    float a=side*2*Mathf.PI/sides,x=Mathf.Cos(a),z=Mathf.Sin(a);
                    vertices.Add(new Vector3(x*profile[ring].x,profile[ring].y,z*profile[ring].x));
                    normals.Add(new Vector3(x*tangent.y,-tangent.x,z*tangent.y));
                    if(ring==0)continue;
                    int p=(ring-1)*sides+side,n=(ring-1)*sides+(side+1)%sides;
                    faces.Add(p);faces.Add(p+sides);faces.Add(n);
                    faces.Add(n);faces.Add(p+sides);faces.Add(n+sides);
                }
            }
            return new Shape(vertices,normals,faces);
        }

        static Shape Prism(params Vector2[] outline){
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var faces=new List<int>();
            // A centre fan handles shallow concavities in equipment silhouettes.
            foreach(int direction in new[]{1,-1}){
                int centre=vertices.Count;
                vertices.Add(new Vector3(0,0,direction*.5f));
                normals.Add(Vector3.forward*direction);
                for(int i=0;i<outline.Length;i++){
                    Vector2 p=outline[i];
                    vertices.Add(new Vector3(p.x,p.y,direction*.5f));
                    normals.Add(Vector3.forward*direction);
                    int a=centre+1+i,b=centre+1+(i+1)%outline.Length;
                    faces.Add(centre);faces.Add(direction>0?a:b);faces.Add(direction>0?b:a);
                }
            }
            for(int i=0;i<outline.Length;i++){
                int first=vertices.Count;
                Vector2 a=outline[i],b=outline[(i+1)%outline.Length];
                var normal=new Vector3(b.y-a.y,a.x-b.x,0).normalized;
                vertices.Add(new Vector3(a.x,a.y,-.5f));vertices.Add(new Vector3(b.x,b.y,-.5f));
                vertices.Add(new Vector3(b.x,b.y,.5f));vertices.Add(new Vector3(a.x,a.y,.5f));
                for(int j=0;j<4;j++)normals.Add(normal);
                faces.Add(first);faces.Add(first+1);faces.Add(first+2);
                faces.Add(first);faces.Add(first+2);faces.Add(first+3);
            }
            return new Shape(vertices,normals,faces);
        }
    }
}
