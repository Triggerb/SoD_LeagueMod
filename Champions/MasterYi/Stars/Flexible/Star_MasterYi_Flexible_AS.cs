using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Flexible_AS : MasterYiStar
    {
        protected override void Awake() { type = StarType.Flexible; base.Awake(); }
        protected override void ApplyStats() { GetStatBonus().attackSpeedPercentage = 0.10f; }
    }
}
