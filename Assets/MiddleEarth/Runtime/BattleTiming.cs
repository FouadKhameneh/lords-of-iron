using MiddleEarth.Fieldcraft;
using UnityEngine;

namespace MiddleEarth {
    static class BattleTiming {
        internal static float Release(Weapon weapon)=>weapon switch {
            Weapon.Bow=>.37f,Weapon.Crossbow=>.44f,Weapon.Sling=>.34f,Weapon.Boulder=>.41f,
            Weapon.Pike or Weapon.Spear or Weapon.Halberd=>.25f,Weapon.Hammer or Weapon.Axe=>.33f,_=>.26f
        };

        internal static float Recovery(Weapon weapon)=>weapon switch {
            Weapon.Crossbow=>.72f,Weapon.Hammer or Weapon.Axe or Weapon.Boulder=>.59f,
            Weapon.Pike or Weapon.Spear or Weapon.Halberd=>.37f,Weapon.Dagger=>.31f,_=>.45f
        };

        internal static float Flight(Weapon weapon,double metres){
            if(!UnitPixelArt.RangedWeapon(weapon))return 0;
            float speed=weapon==Weapon.Crossbow?110:weapon==Weapon.Boulder?51:74;
            return Mathf.Clamp((float)metres/speed,.17f,.96f);
        }

        internal static float Impact(Weapon weapon,MapPoint from,MapPoint to)=>
            Release(weapon)+Flight(weapon,from.Distance(to)*WorldMap.MetresPerMapUnit);
    }
}