using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LeagueMod.Champions.MasterYi
{
    public class Se_P_DoubleStrike : StatusEffect
    {
        public int stackCount = 0;
        public int requiredStacks = 3; // 0, 1, 2, 3 (4th attack)

        protected override void OnCreate()
        {
            base.OnCreate();
            
            // Check for Star
            if (this.victim is Hero hero && hero.loadout != null && hero.loadout.cFlexible != null)
            {
                foreach (var star in hero.loadout.cFlexible)
                {
                    if (star.name == "Star_MasterYi_DoubleStrike")
                    {
                        requiredStacks = 2; // Every 3 attacks
                        break;
                    }
                }
            }
        }

        // Placeholder for the event handler
        public void OnAttack(Entity target)
        {
            stackCount++;
            if (stackCount > requiredStacks)
            {
                // Trigger Double Strike
                PerformDoubleStrike(target);
                stackCount = 0;
            }
        }

        private void PerformDoubleStrike(Entity target)
        {
            // Logic to deal 50% AD damage instantly
            float damageAmount = this.victim.Status.finalStats.attackDamage * 0.5f;
            DamageData dmg = new DamageData(DamageData.SourceType.Physical, damageAmount, 1f);
            dmg.SetActor(this.victim);
            dmg.Dispatch(target);
        }
    }
}
