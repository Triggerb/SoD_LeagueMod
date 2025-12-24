using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Imagination_AP : MasterYiStar
    {
        protected override void Awake() { type = StarType.Imagination; base.Awake(); }
        protected override void ApplyStats() { GetStatBonus().abilityPowerFlat = 20f; }
    }
}
