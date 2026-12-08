using System;
using System.Collections.Generic;
using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    public sealed partial class CampaignView {
        enum BattleSound { Bow, Crossbow, Sling, Pike, Blade, Heavy }
        readonly Dictionary<BattleSound,AudioClip> battleAudio=new Dictionary<BattleSound,AudioClip>();
        AudioSource clashSource;
        float nextClash;

        static BattleSound SoundFor(Weapon weapon)=>weapon switch {
            Weapon.Bow=>BattleSound.Bow,Weapon.Crossbow=>BattleSound.Crossbow,
            Weapon.Sling or Weapon.Boulder=>BattleSound.Sling,
            Weapon.Pike or Weapon.Spear or Weapon.Halberd=>BattleSound.Pike,
            Weapon.Axe or Weapon.Hammer or Weapon.Mace or Weapon.Branch=>BattleSound.Heavy,_=>BattleSound.Blade
        };

        void PlayBattleCue(Weapon weapon,MapPoint at){
            if(clockPaused||!Application.isFocused||zoom>.085f||Time.unscaledTime<nextClash)return;
            double distance=focus.Distance(at);
            if(distance>.065)return;
            nextClash=Time.unscaledTime+.092f;
            if(clashSource==null){
                if(FindAnyObjectByType<AudioListener>()==null)view.gameObject.AddComponent<AudioListener>();
                clashSource=view.gameObject.AddComponent<AudioSource>();
                clashSource.playOnAwake=false;
            }
            BattleSound sound=SoundFor(weapon);
            if(!battleAudio.TryGetValue(sound,out AudioClip clip))battleAudio[sound]=clip=MakeBattleCue(sound);
            Vector3 screen=view.WorldToViewportPoint(Relative(at));
            clashSource.panStereo=screen.z>0?Mathf.Clamp((screen.x-.5f)*1.3f,-.7f,.7f):0;
            clashSource.pitch=.90f+Mathf.Repeat(Time.unscaledTime*.73f,.22f);
            clashSource.PlayOneShot(clip,.27f*(1-(float)(distance/.077)));
        }

        static AudioClip MakeBattleCue(BattleSound sound){
            const int rate=24000;
            var samples=new float[(int)(rate*.20)];
            var random=new System.Random(660+(int)sound*39);
            for(int i=0;i<samples.Length;i++){
                double time=(double)i/rate;
                double noise=random.NextDouble()*2-1;
                double pulse=Math.Min(1,time*1550);
                double Osc(double hz)=>Math.Sin(time*hz*Math.PI*2);
                double Wave(double tone,double decay,double grit)=>pulse*Math.Exp(-time*decay)*(Osc(tone)*.63+noise*grit);
                double cue=sound switch{
                    BattleSound.Bow=>Wave(161,23,.18)+Wave(323,38,.22)*.42,
                    BattleSound.Crossbow=>Wave(219,45,.68)+Wave(790,65,.21)*.35,
                    BattleSound.Sling=>Wave(143,43,.66),
                    BattleSound.Pike=>Wave(287,51,.40)+Wave(1457,42,.16)*.32,
                    BattleSound.Heavy=>Wave(108,40,.56)+Wave(507,48,.09)*.37,
                    _=>Wave(1850,24,.24)*.56+Wave(2631,34,.21)*.43
                };
                samples[i]=(float)Math.Max(-1,Math.Min(1,cue));
            }
            var clip=AudioClip.Create(sound.ToString(),samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        void DisposeCombatAudio(){
            foreach(AudioClip clip in battleAudio.Values)Destroy(clip);
            battleAudio.Clear();
        }
    }
}
