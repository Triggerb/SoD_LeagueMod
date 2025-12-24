using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Highlander : MasterYiStar
    {
        protected override void Awake() { base.Awake(); type = StarType.Destruction; }
        public override Type skillType => typeof(St_R_Highlander);
        protected override void ApplyStats() { }
    }
}
