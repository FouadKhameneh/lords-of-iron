using UnityEngine;

namespace MiddleEarth {
    sealed class FieldWeather {
        readonly ParticleSystem precipitation;
        readonly ParticleSystemRenderer renderer;
        Sky activeSky;
        float haze, cloud, wetness;
        bool visible;
        const float Unit=(float)WorldMap.HeightScale;

        public FieldWeather(Transform parent,Material material){
            var obj=new GameObject("Local weather");
            obj.transform.SetParent(parent,false);
            obj.transform.localScale=Vector3.one*Unit;
            obj.transform.localRotation=Quaternion.Euler(79,-24,0);
            precipitation=obj.AddComponent<ParticleSystem>();
            precipitation.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=precipitation.main;
            main.loop=true;
            main.startLifetime=2.35f;
            main.maxParticles=1600;
            main.simulationSpace=ParticleSystemSimulationSpace.Local;
            main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            var shape=precipitation.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(29,29,1.1f);
            renderer=obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=material;
            renderer.minParticleSize=.0013f;
            renderer.maxParticleSize=.075f;
        }

        public void Update(Vector3 camera,Conditions conditions,float zoom){
            bool near=zoom<.069f;
            float influence=1-Mathf.InverseLerp(.06f,.66f,zoom);
            float strength=conditions.Sky==Sky.Fog?8.7f:conditions.Sky==Sky.Rain?2.0f:
                conditions.Sky==Sky.Snow||conditions.Sky==Sky.Ashfall?3.9f:.26f;
            float blend=1-Mathf.Exp(-Time.unscaledDeltaTime*2.8f);
            haze=Mathf.Lerp(haze,strength*influence,blend);
            cloud=Mathf.Lerp(cloud,conditions.Sky==Sky.Clear?.16f:.81f,blend);
            wetness=Mathf.Lerp(wetness,conditions.Sky==Sky.Rain?influence*.75f:0,blend);
            Shader.SetGlobalVector("_CampaignWeather",new Vector4(haze,cloud,wetness,0));
            bool falling=near&&(conditions.Sky==Sky.Rain||conditions.Sky==Sky.Snow||conditions.Sky==Sky.Ashfall);
            if(falling){
                precipitation.transform.localPosition=camera+Vector3.up*(10*Unit);
                if(!visible||activeSky!=conditions.Sky)Configure(conditions.Sky);
            }else if(visible)precipitation.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            visible=falling;
            activeSky=conditions.Sky;
        }

        void Configure(Sky sky){
            bool rain=sky==Sky.Rain;
            precipitation.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=precipitation.main;
            main.startSpeed=rain?13:sky==Sky.Snow?3.3f:2.8f;
            main.startSize=rain?.069f:sky==Sky.Snow?.098f:.044f;
            main.startLifetime=rain?2.1f:4.2f;
            main.startColor=rain?new Color(.69f,.80f,.90f,.48f):
                sky==Sky.Snow?new Color(.88f,.94f,.97f,.74f):new Color(.69f,.60f,.45f,.54f);
            var emission=precipitation.emission;
            emission.rateOverTime=rain?655:250;
            renderer.renderMode=rain?ParticleSystemRenderMode.Stretch:ParticleSystemRenderMode.Billboard;
            renderer.lengthScale=rain?4.4f:1;
            renderer.velocityScale=0;
            precipitation.Play();
        }
    }
}
