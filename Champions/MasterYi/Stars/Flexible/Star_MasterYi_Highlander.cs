using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    // R Memory: Highlander
    public class Star_MasterYi_Highlander : MasterYiStar
    {
        public override Type skillType => typeof(St_R_Highlander);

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
