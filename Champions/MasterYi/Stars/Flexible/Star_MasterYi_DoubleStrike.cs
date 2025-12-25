using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    // Passive Memory: Double Strike
    public class Star_MasterYi_DoubleStrike : MasterYiStar
    {
        public override Type skillType => typeof(St_P_DoubleStrike);

        protected override void Awake()
        {
            base.Awake();
            type = StarType.Flexible;
        }

        protected override void ApplyStats()
        {
        }
    }
}
