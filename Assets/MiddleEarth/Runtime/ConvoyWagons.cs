using System.Collections.Generic;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class CampaignView {
        Texture2D wagonTexture;
        Sprite wagonSprite;
        readonly List<SpriteRenderer> wagons=new List<SpriteRenderer>();
        readonly List<Transform> wagonShadows=new List<Transform>();
        readonly MaterialPropertyBlock wagonProperties=new MaterialPropertyBlock();

        void BuildWagonArt(){
            string[] carriage={
                "........................","........cccccccccc......",".......cCCCCCccCCCc.....",
                "......cCCCCCCccCCCCc....",".....cccccccccccccccc...",".....cCcbcCCCbcCCCcc....",
                ".....cccbcCCCbcCCCcc....","...obbbbbbbbbbbbbbbbbo..","..oowwwwwwwwwwwwwwwwwo..",
                "......oooo......oooo....",".....owsswo....owsswo...",".....owsswo....owsswo...",
                "......oooo......oooo...."
            };
            string[] horse={
                "................",".......m.m......","......mHmmmm....",
                ".....mHHHHhmmo..","....mHHHHhhhho..","...mHHHHhmmmo...",
                ".mmmHHHHHHm.....","mHHHHHHHHHm.....","mhhhhhhhhhmm....",
                "mmhhmm..mHmm....","mm.mm....mm.....","mm..m....m.m....",
                "oo..oo...o.oo..."
            };
            var palette=new Dictionary<char,Color32>{
                {'o',new Color32(45,34,32,255)},{'b',new Color32(105,65,41,255)},
                {'w',new Color32(160,111,61,255)},{'s',new Color32(217,171,105,255)},
                {'c',new Color32(197,171,119,255)},{'C',new Color32(230,213,167,255)},
                {'h',new Color32(112,77,57,255)},{'H',new Color32(153,109,77,255)},{'m',new Color32(66,47,38,255)}
            };
            string[] rows=new string[carriage.Length];
            for(int y=0;y<rows.Length;y++)
                rows[y]=carriage[y]+(y==8?"bb":"..")+horse[y];
            int width=rows[0].Length,height=rows.Length;
            wagonTexture=new Texture2D(width,height,TextureFormat.RGBA32,false){
                name="Canvas supply wagon",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                if(palette.TryGetValue(rows[y][x],out var ink))pixels[(height-y-1)*width+x]=ink;
            wagonTexture.SetPixels32(pixels);wagonTexture.Apply(false,true);
            wagonSprite=Sprite.Create(wagonTexture,new Rect(0,0,width,height),new Vector2(.5f,0),height,0,SpriteMeshType.FullRect);
            wagonProperties.SetTexture("_MainTex",wagonTexture);
        }

        void UpdateConvoyWagons(){
            int drawn=0;
            if(campaign!=null&&zoom<.26f)foreach(SupplyConvoy convoy in campaign.Convoys){
                if(!convoy.Active||focus.Distance(convoy.Travel.Position)>zoom*2+.035)continue;
                if(wagonSprite==null)BuildWagonArt();
                Quaternion direction=Quaternion.Euler(0,(float)convoy.Travel.Heading,0);
                bool flip=Vector3.Dot(direction*Vector3.forward,view.transform.right)<0;
                for(int i=0;i<3;i++){
                    if(drawn==wagons.Count){
                        var go=new GameObject("Supply wagon",typeof(SpriteRenderer));
                        go.transform.SetParent(transform,false);
                        var sprite=go.GetComponent<SpriteRenderer>();
                        sprite.sharedMaterial=unitMaterial;
                        sprite.sprite=wagonSprite;
                        sprite.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                        go.transform.localScale=Vector3.one*(2.5f*Metre);
                        wagons.Add(sprite);
                        GameObject shade=GameObject.CreatePrimitive(PrimitiveType.Quad);
                        shade.name="Wagon contact shadow";
                        shade.transform.SetParent(transform,false);
                        shade.transform.localScale=new Vector3(6.7f,3.8f,1)*Metre;
                        var collider=shade.GetComponent<Collider>();
                        collider.enabled=false;
                        Destroy(collider);
                        shade.GetComponent<MeshRenderer>().sharedMaterial=shadowMaterial;
                        wagonShadows.Add(shade.transform);
                    }
                    var wagon=wagons[drawn++];
                    Vector3 offset=direction*new Vector3(convoy.Joined?4:0,0,-i*9.0f)*Metre;
                    MapPoint at=convoy.Travel.Position;
                    MapPoint slot=new MapPoint(at.East+offset.x,at.North+offset.z);
                    if(!WorldMap.Contains(slot)||!WorldMap.Passable(slot,WorldMap.Sample(slot))){
                        Vector3 row=direction*new Vector3(0,0,-i*7.0f)*Metre;
                        slot=new MapPoint(at.East+row.x,at.North+row.z);
                        if(!WorldMap.Passable(slot,WorldMap.Sample(slot)))slot=at;
                    }
                    wagon.gameObject.SetActive(true);
                    wagon.flipX=flip;
                    float lift=WorldMap.OnBoatBridge(slot)?.78f:.033f;
                    Vector3 feet=Relative(slot)+Vector3.up*(lift*Metre);
                    wagon.transform.SetPositionAndRotation(feet,view.transform.rotation);
                    Transform shadow=wagonShadows[drawn-1];
                    shadow.gameObject.SetActive(true);
                    shadow.SetPositionAndRotation(feet,Quaternion.Euler(90,0,90-(float)convoy.Travel.Heading));
                    wagonProperties.SetFloat("_Visibility",1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.26f,zoom)));
                    wagon.SetPropertyBlock(wagonProperties);
                    shadow.GetComponent<MeshRenderer>().SetPropertyBlock(wagonProperties);
                }
            }
            for(int i=drawn;i<wagons.Count&&wagons[i].gameObject.activeSelf;i++){
                wagons[i].gameObject.SetActive(false);
                wagonShadows[i].gameObject.SetActive(false);
            }
        }

        void DisposeConvoyWagons(){
            foreach(var wagon in wagons)Destroy(wagon.gameObject);
            foreach(var shade in wagonShadows)Destroy(shade.gameObject);
            Destroy(wagonSprite);Destroy(wagonTexture);
        }
    }
}