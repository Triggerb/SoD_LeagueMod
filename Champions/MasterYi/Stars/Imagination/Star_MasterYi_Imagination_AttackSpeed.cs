using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Imagination_AttackSpeed : MasterYiStar
    {
        protected override void Awake()
        {
            base.Awake();
            type = StarType.Imagination;
        }

        protected override void ApplyStats()
        {
            DoStatBonus(new StatBonus { attackSpeedPercentage = 0.10f });
        }
    }
}
