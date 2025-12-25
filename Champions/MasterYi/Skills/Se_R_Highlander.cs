using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LeagueMod.Champions.MasterYi
{
    public class Se_R_Highlander : StatusEffect
    {
        public float duration = 7f;

        protected override void OnCreate()
        {
            base.OnCreate();
            
            // Check for Star
            if (this.victim is Hero hero && hero.loadout != null && hero.loadout.cFlexible != null)
            {
                foreach (var star in hero.loadout.cFlexible)
                {
                    if (star.name == "Star_MasterYi_Highlander")
                    {
                        duration += 3f;
                        break;
                    }
                }
            }
            
            SetTimer(duration, duration);
            
            // Apply stats
            DoStatBonus(new StatBonus { 
                movementSpeedPercentage = 0.35f,
                attackSpeedPercentage = 0.25f
            });
        }
    }
}
