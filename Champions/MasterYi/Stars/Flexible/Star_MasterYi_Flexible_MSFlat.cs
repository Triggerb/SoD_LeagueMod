using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Flexible_MSFlat : MasterYiStar
    {
        protected override void Awake() { type = StarType.Flexible; base.Awake(); }
        protected override void ApplyStats() { GetStatBonus().movementSpeedPercentage = 0.08f; }
    }
}
