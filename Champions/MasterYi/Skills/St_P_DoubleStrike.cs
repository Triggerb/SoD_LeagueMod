using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LeagueMod.Champions.MasterYi
{
    public class St_P_DoubleStrike : SkillTrigger
    {
        protected override void OnEquip(Entity newOwner)
        {
            base.OnEquip(newOwner);
            if (newOwner is Hero hero)
            {
                // Apply the passive status effect that handles the logic
                // Assuming StatusEffect.Create is the standard way to apply effects
                // We might need to check if it already exists
                if (hero.GetComponent<Se_P_DoubleStrike>() == null)
                {
                    // In a real scenario, we'd instantiate the effect or add the component
                    hero.gameObject.AddComponent<Se_P_DoubleStrike>();
                }
            }
        }

        protected override void OnUnequip(Entity formerOwner)
        {
            base.OnUnequip(formerOwner);
            if (formerOwner is Hero hero)
            {
                var effect = hero.GetComponent<Se_P_DoubleStrike>();
                if (effect != null)
                {
                    Destroy(effect);
                }
            }
        }
    }
}
