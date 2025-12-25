using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Life_MoveSpeed : MasterYiStar
    {
        protected override void Awake()
        {
            base.Awake();
            type = StarType.Life;
        }

        protected override void ApplyStats()
        {
            DoStatBonus(new StatBonus { movementSpeedPercentage = 0.05f });
        }
    }
}
