using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_DoubleStrike : MasterYiStar
    {
        protected override void Awake() { base.Awake(); type = StarType.Destruction; }
        public override Type skillType => typeof(St_P_DoubleStrike);
        protected override void ApplyStats() { }
    }
}
