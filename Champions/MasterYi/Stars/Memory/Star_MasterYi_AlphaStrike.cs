using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_AlphaStrike : MasterYiStar
    {
        protected override void Awake() { base.Awake(); type = StarType.Destruction; } // Memory stars usually default to Destruction or are handled specially
        public override Type skillType => typeof(St_Q_AlphaStrike);
        protected override void ApplyStats() { }
    }
}
