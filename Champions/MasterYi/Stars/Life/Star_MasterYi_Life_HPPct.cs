using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Life_HPPct : MasterYiStar
    {
        protected override void Awake() { type = StarType.Life; base.Awake(); }
        protected override void ApplyStats() { GetStatBonus().maxHealthPercentage = 0.10f; }
    }
}
