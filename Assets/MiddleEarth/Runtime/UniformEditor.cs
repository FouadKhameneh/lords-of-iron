using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class CampaignView {
        const int UniformPreviewLayer=30;
        static readonly string[] WeaponOptions={"Company kit","Sword","Spear","Axe","Mace","Hammer","Dagger"};
        static readonly string[] LiveryOptions={"Faction colours","Oxblood","Moss","Slate blue","Ochre","Heather","Linen",
            "Charcoal","Petrol","Burgundy","Copper","Mist","Olive","Gold","Walnut","Indigo"};
        static readonly string[] BuildOptions={"Mixed","Lean","Medium","Broad"};
        static readonly string[] HelmetOptions={"Company kit","Nasal helm","Kettle helm","Mail coif","Hood","Bare head","Leaf helm","Crested helm"};
        static readonly string[] ArmourOptions={"Company kit","Gambeson","Mail","Brigandine","Plate","Leather"};
        static readonly string[] ShieldOptions={"Company kit","Round","Kite","Heater","Buckler","Leaf","Rune","Scrap","No shield"};
        static readonly string[] CloakOptions={"Company kit","No cloak","Mantle","Long cloak","Half cape"};
        static readonly string[] MarkOptions={"Company kit","Plain","Bar","Chevron","Star","Split","Sun"};
        static readonly string[] HairOptions={"People default","Cropped","Long hair","Beard","Braids","Curls"};

        readonly Dictionary<Realm,Uniform> uniforms=new Dictionary<Realm,Uniform>();
        readonly Dictionary<(Realm,string),Uniform?> companyUniforms=new Dictionary<(Realm,string),Uniform?>();
        Host uniformHost;
        Uniform draftUniform;
        Camera uniformCamera;
        RenderTexture uniformImage;
        Transform uniformStage;
        UnitSprite uniformModel;
        SoldierAppearance previewLook;
        int uniformSlot,uniformType;
        bool uniformWalking,uniformFacingLeft,companyScope,colourTab,returnToRoster;
        Vector2 uniformScroll;
        bool EditingUniform=>uniformHost!=null;

        static string UniformKey(Realm realm){return "rings-of-iron.uniform.v1."+realm;}
        static string UniformKey(Realm realm,TroopKit kit){return "rings-of-iron.company-uniform.v1."+realm+"."+kit.Name;}

        static void ImportLegacyUniforms(){
            const string migrated="lords-of-iron.uniforms-imported";
            if(Application.productName!="Lords of Iron"||PlayerPrefs.HasKey(migrated))return;
            bool windows=Application.platform==RuntimePlatform.WindowsPlayer||Application.platform==RuntimePlatform.WindowsEditor;
            if(!windows)return;
            string root=Application.isEditor?@"Software\Unity\UnityEditor":@"Software";
            try {
                using RegistryKey source=Registry.CurrentUser.OpenSubKey(root+@"\DefaultCompany\Middle-earth");
                if(source!=null)foreach(string entry in source.GetValueNames()){
                    string key=entry;
                    int suffix=entry.LastIndexOf("_h",StringComparison.Ordinal);
                    if(suffix>=0&&uint.TryParse(entry.Substring(suffix+2),out _))key=entry.Substring(0,suffix);
                    if(!key.StartsWith("rings-of-iron.uniform.v1.",StringComparison.Ordinal)&&
                       !key.StartsWith("rings-of-iron.company-uniform.v1.",StringComparison.Ordinal))continue;
                    if(PlayerPrefs.HasKey(key))continue;
                    object raw=source.GetValue(entry);
                    string json=raw is byte[] data?Encoding.UTF8.GetString(data).TrimEnd('\0'):raw as string;
                    if(!string.IsNullOrEmpty(json))PlayerPrefs.SetString(key,json);
                }
                PlayerPrefs.SetInt(migrated,1);
                PlayerPrefs.Save();
            }catch(Exception error) when(error is System.IO.IOException||error is UnauthorizedAccessException||
                   error is System.Security.SecurityException||error is PlatformNotSupportedException){
                Debug.LogWarning("Could not import legacy uniform preferences. "+error.Message);
            }
        }

        static Uniform? ReadUniform(string key){
            string saved=PlayerPrefs.GetString(key,"");
            if(saved.Length==0)return null;
            try {return JsonUtility.FromJson<Uniform>(saved).Validated();}
            catch(ArgumentException){return null;}
        }

        Uniform FactionUniform(Realm realm){
            if(uniforms.TryGetValue(realm,out Uniform uniform))return uniform;
            uniform=ReadUniform(UniformKey(realm))??default;
            uniforms.Add(realm,uniform);
            return uniform;
        }

        Uniform? CompanyUniform(Realm realm,TroopKit kit){
            var key=(realm,kit.Name);
            if(companyUniforms.TryGetValue(key,out Uniform? uniform))return uniform;
            uniform=ReadUniform(UniformKey(realm,kit));
            companyUniforms.Add(key,uniform);
            return uniform;
        }

        Uniform LoadUniform(Realm realm,TroopKit kit){return CompanyUniform(realm,kit)??FactionUniform(realm);}

        void OpenUniformEditor(int unit=0){
            if(!campaign.Controls(selectedHost))return;
            CancelFieldGesture();
            returnToRoster=showCompanies;
            showCompanies=false;
            uniformHost=selectedHost;
            orbitDragging=dragging=uniformWalking=uniformFacingLeft=colourTab=false;
            uniformSlot=0;
            uniformType=Mathf.Clamp(unit,0,uniformHost.Units.Kits.Count-1);
            companyScope=true;
            uniformScroll=Vector2.zero;
            if(uniformCamera==null){
                uniformStage=new GameObject("Uniform preview stage"){layer=UniformPreviewLayer}.transform;
                uniformStage.SetParent(transform,false);
                uniformImage=new RenderTexture(384,384,24){name="Pixel uniform preview",filterMode=FilterMode.Point};
                uniformCamera=new GameObject("Uniform preview camera",typeof(Camera)).GetComponent<Camera>();
                uniformCamera.transform.SetParent(uniformStage,false);
                uniformCamera.clearFlags=CameraClearFlags.SolidColor;
                uniformCamera.backgroundColor=new Color(.104f,.128f,.135f);
                uniformCamera.targetTexture=uniformImage;
                uniformCamera.cullingMask=1<<UniformPreviewLayer;
                uniformCamera.nearClipPlane=.08f;
                uniformCamera.farClipPlane=12;
                uniformCamera.orthographic=true;
            }
            uniformStage.gameObject.SetActive(true);
            LoadUniformDraft();
        }

        TroopKit PreviewKit=>uniformHost.Units.Kits[uniformType];

        void LoadUniformDraft(){
            draftUniform=companyScope?LoadUniform(uniformHost.Realm,PreviewKit):FactionUniform(uniformHost.Realm);
            RebuildUniformPreview();
        }

        void RebuildUniformPreview(){
            if(uniformModel!=null){
                uniformModel.Root.gameObject.SetActive(false);
                uniformModel.Dispose();
            }
            TroopKit kit=PreviewKit;
            previewLook=FieldArmies.AppearanceFor(uniformHost,draftUniform,kit,uniformSlot+uniformType*19);
            uniformModel=new UnitSprite(kit.Name,uniformStage,unitMaterial,previewLook,1);
            uniformCamera.orthographicSize=uniformModel.Height*.69f;
            UpdateUniformPreview();
        }

        void UpdateUniformPreview(){
            Vector3 centre=uniformStage.position+Vector3.up*(uniformModel.Height*.49f);
            uniformCamera.transform.SetPositionAndRotation(centre-Vector3.forward*6,Quaternion.identity);
            uniformModel.Face(uniformFacingLeft);
            uniformModel.Pose(uniformCamera,Time.unscaledTime*7,uniformWalking?1:0);
        }

        void RefreshCompanyUniform(Realm realm){
            PlayerPrefs.Save();
            close.RefreshUniform(realm);
            ClearRosterPortraits();
        }

        void CloseUniformEditor(bool apply){
            if(apply){
                Realm realm=uniformHost.Realm;
                Uniform saved=draftUniform.Validated();
                if(companyScope){
                    TroopKit kit=PreviewKit;
                    companyUniforms[(realm,kit.Name)]=saved;
                    PlayerPrefs.SetString(UniformKey(realm,kit),JsonUtility.ToJson(saved));
                    status="Uniform saved for "+kit.Name+".";
                }else{
                    uniforms[realm]=saved;
                    PlayerPrefs.SetString(UniformKey(realm),JsonUtility.ToJson(saved));
                    status="Faction uniform saved for "+Factions.Get(realm).Name+".";
                }
                RefreshCompanyUniform(realm);
            }
            uniformStage.gameObject.SetActive(false);
            uniformHost=null;
            showCompanies=returnToRoster;
            returnToRoster=false;
        }

        void SwitchPreview(int direction){
            int count=uniformHost.Units.Kits.Count;
            uniformType=(uniformType+direction+count)%count;
            if(companyScope)LoadUniformDraft();
            else RebuildUniformPreview();
        }

        void DrawUniformEditor(){
            Tinted(new Rect(0,0,Screen.width,Screen.height),new Color(.02f,.029f,.027f,.83f));
            float width=Mathf.Min(850,Screen.width-24),height=Mathf.Min(544,Screen.height-24);
            var box=new Rect((Screen.width-width)*.5f,(Screen.height-height)*.5f,width,height);
            Panel(box);
            float left=box.x+20,right=box.xMax-20,top=box.y+13,footer=box.yMax-41;
            GUI.Label(new Rect(left,top,width-110,34),"Uniform editor",title);
            GUI.Label(new Rect(left,top+37,width-42,20),Factions.Get(uniformHost.Realm).Name+"  /  "+uniformHost.Name,small);
            if(Button(new Rect(right-58,top+4,58,26),"Close")){CloseUniformEditor(false);return;}

            float previewSize=Mathf.Min(328,width*.40f,height-156);
            var preview=new Rect(left,top+64,previewSize,previewSize);
            GUI.DrawTexture(preview,uniformImage,ScaleMode.ScaleToFit,false);
            float below=preview.yMax+7;
            if(Button(new Rect(left,below,24,25),"<"))SwitchPreview(-1);
            if(Button(new Rect(left+28,below,24,25),">"))SwitchPreview(1);
            GUI.Label(new Rect(left+59,below+3,previewSize-120,20),PreviewKit.Name,small);
            if(Button(new Rect(preview.xMax-56,below,56,25),uniformWalking?"Stand":"Walk",uniformWalking))uniformWalking=!uniformWalking;

            float fields=preview.xMax+Mathf.Min(23,width*.04f),bodyWidth=right-fields,y=top+64;
            float scopeWidth=(bodyWidth-6)*.5f;
            if(Button(new Rect(fields,y,scopeWidth,26),"This company",companyScope)&&!companyScope){
                companyScope=true;LoadUniformDraft();
            }
            if(Button(new Rect(fields+scopeWidth+6,y,scopeWidth,26),"Faction default",!companyScope)&&companyScope){
                companyScope=false;LoadUniformDraft();
            }
            y+=35;
            if(Button(new Rect(fields,y,73,25),"Gear",!colourTab)&&colourTab){colourTab=false;uniformScroll=Vector2.zero;}
            if(Button(new Rect(fields+78,y,73,25),"Colours",colourTab)&&!colourTab){colourTab=true;uniformScroll=Vector2.zero;}
            y+=35;

            const float row=34;
            var scroll=new Rect(fields,y,bodyWidth,Mathf.Max(1,footer-y-9));
            var content=new Rect(0,0,Mathf.Max(1,bodyWidth-19),(colourTab?6:8)*row);
            uniformScroll=GUI.BeginScrollView(scroll,uniformScroll,content);
            bool changed=colourTab?DrawUniformColours(content.width,row):DrawUniformGear(content.width,row);
            GUI.EndScrollView();
            if(changed)RebuildUniformPreview();

            if(Button(new Rect(left,footer,66,26),"Variant")){uniformSlot=(uniformSlot+1)%8;RebuildUniformPreview();}
            if(Button(new Rect(left+71,footer,52,26),"Flip",uniformFacingLeft))uniformFacingLeft=!uniformFacingLeft;
            if(Button(new Rect(fields,footer,58,26),"Reset")){draftUniform=companyScope?FactionUniform(uniformHost.Realm):default;RebuildUniformPreview();}
            if(companyScope&&bodyWidth>250&&CompanyUniform(uniformHost.Realm,PreviewKit).HasValue&&
                Button(new Rect(fields+63,footer,105,26),"Use faction kit")){
                Realm realm=uniformHost.Realm;
                TroopKit kit=PreviewKit;
                companyUniforms[(realm,kit.Name)]=null;
                PlayerPrefs.DeleteKey(UniformKey(realm,kit));
                RefreshCompanyUniform(realm);
                LoadUniformDraft();
            }
            if(Button(new Rect(right-99,footer,99,26),"Save uniform",true))CloseUniformEditor(true);
        }

        bool DrawUniformGear(float right,float row){
            bool changed=false;
            float y=0;
            if(previewLook.Culture!=InfantryStyle.Treefolk){
                changed|=UniformRow(0,right,y,"Headwear",HelmetOptions,ref draftUniform.headwear);y+=row;
                changed|=UniformRow(0,right,y,"Armour",ArmourOptions,ref draftUniform.armour);y+=row;
                changed|=UniformRow(0,right,y,"Hair",HairOptions,ref draftUniform.hairstyle);y+=row;
            }
            changed|=UniformRow(0,right,y,"Shield",ShieldOptions,ref draftUniform.shield);y+=row;
            changed|=UniformRow(0,right,y,"Cloak",CloakOptions,ref draftUniform.cloak);y+=row;
            changed|=UniformRow(0,right,y,"Heraldry",MarkOptions,ref draftUniform.emblem);y+=row;
            changed|=UniformRow(0,right,y,"Build",BuildOptions,ref draftUniform.build);y+=row;
            if(previewLook.Culture!=InfantryStyle.Treefolk&&(PreviewKit.Role==TroopRole.Line||PreviewKit.Role==TroopRole.Guard))
                changed|=UniformRow(0,right,y,"Line arms",WeaponOptions,ref draftUniform.weapon);
            return changed;
        }

        bool DrawUniformColours(float right,float row){
            bool changed=UniformRow(0,right,0,"Livery",LiveryOptions,ref draftUniform.livery);
            if(changed)draftUniform.clothHex="";
            changed|=ColourRow(right,row,"Cloth",previewLook.Cloth,ref draftUniform.clothHex);
            changed|=ColourRow(right,row*2,"Trim",previewLook.Accent,ref draftUniform.trimHex);
            changed|=ColourRow(right,row*3,"Metal",previewLook.Metal,ref draftUniform.metalHex);
            bool tree=previewLook.Culture==InfantryStyle.Treefolk;
            changed|=ColourRow(right,row*4,tree?"Bark":"Skin",previewLook.Skin,ref draftUniform.skinHex);
            if(!tree)changed|=ColourRow(right,row*5,"Hair",previewLook.Hair,ref draftUniform.hairHex);
            return changed;
        }

        bool ColourRow(float right,float y,string label,Color colour,ref string choice){
            float column=Mathf.Min(76,right*.27f);
            GUI.Label(new Rect(0,y+3,column,24),label,body);
            Tinted(new Rect(column,y+4,29,20),colour);
            string previous=choice??"";
            GUI.Label(new Rect(column+36,y+4,14,20),"#",small);
            choice=GUI.TextField(new Rect(column+50,y+2,Mathf.Clamp(right-column-100,1,100),24),previous,6);
            bool changed=choice!=previous;
            if(Button(new Rect(right-43,y+2,43,24),"Auto")){
                changed|=choice.Length>0;
                choice="";
            }
            return changed;
        }

        bool UniformRow(float left,float right,float top,string label,string[] options,ref int choice){
            float column=Mathf.Min(76,(right-left)*.30f);
            GUI.Label(new Rect(left,top+4,column,23),label,body);
            float x=left+column;
            bool previous=Button(new Rect(x,top,24,29),"<");
            bool next=Button(new Rect(right-24,top,24,29),">");
            if(previous||next)choice=(choice+(previous?options.Length-1:1))%options.Length;
            var value=new Rect(x+28,top,right-x-56,29);
            Tinted(value,new Color(.13f,.17f,.164f));
            GUI.Label(value,options[choice],center);
            return previous||next;
        }

        bool CheckUniformPreview(){
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return false;
            OpenUniformEditor();
            RenderTexture previous=RenderTexture.active;
            RenderTexture sample=RenderTexture.GetTemporary(48,48,0);
            var pixels=new Texture2D(48,48,TextureFormat.RGB24,false);
            try {
                uniformCamera.Render();
                Graphics.Blit(uniformImage,sample);
                RenderTexture.active=sample;
                pixels.ReadPixels(new Rect(0,0,48,48),0,0);
                Color32[] image=pixels.GetPixels32();
                Color32 background=image[0];
                int visible=0;
                foreach(Color32 pixel in image)
                    if(Math.Abs(pixel.r-background.r)+Math.Abs(pixel.g-background.g)+Math.Abs(pixel.b-background.b)>12)visible++;
                bool rendered=visible>65&&visible<image.Length/2;
                Debug.Log($"MIDDLE_EARTH_UNIFORM_PREVIEW: isolated pixel sprite render {rendered}; {visible} silhouette pixels");
                return rendered;
            }
            finally {
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(sample);
                Destroy(pixels);
                CloseUniformEditor(false);
            }
        }

        void DisposeUniformEditor(){
            uniformModel?.Dispose();
            if(uniformCamera!=null)uniformCamera.targetTexture=null;
            if(uniformImage!=null){uniformImage.Release();Destroy(uniformImage);}
        }
    }
}
