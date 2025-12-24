using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LeagueMod.Champions.MasterYi
{
    public class St_Q_AlphaStrike : SkillTrigger
    {
        // Configuration
        public float range = 6f; // 600 units in LoL, scaled down
        public int maxTargets = 4;

        public override AbilityInstance OnCastComplete(int configIndex, CastInfo info)
        {
            return Dew.CreateAbilityInstance<Ai_Q_AlphaStrike>(info.point, Quaternion.identity, this.handOwner, info);
        }
    }
}
