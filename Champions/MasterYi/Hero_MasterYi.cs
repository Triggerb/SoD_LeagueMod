using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

namespace LeagueMod.Champions.MasterYi
{
    public class Hero_MasterYi : Hero
    {
        protected override void Awake()
        {
            base.Awake();
            // Master Yi is a Melee Attacker
            this.classType = HeroClassType.MeleeAttacker;

            // Set colors
            this.mainColor = new Color(1f, 0.84f, 0f); // Gold

            // Ensure HeroSkill is present (RequireComponent handles this, but good to be safe)
            if (GetComponent<HeroSkill>() == null)
            {
                gameObject.AddComponent<HeroSkill>();
            }
        }
    }
}
