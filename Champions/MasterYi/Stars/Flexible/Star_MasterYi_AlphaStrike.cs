using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    // Q Memory: Alpha Strike
    public class Star_MasterYi_AlphaStrike : MasterYiStar
    {
        public override Type skillType => typeof(St_Q_AlphaStrike);

        protected override void Awake()
        {
            base.Awake();
            type = StarType.Flexible;
        }

        protected override void ApplyStats()
        {
            // Logic to apply stats or modify skill
        }
    }
}
