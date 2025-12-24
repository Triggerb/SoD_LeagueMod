using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Destruction_Crit : MasterYiStar
    {
        protected override void Awake() { type = StarType.Destruction; base.Awake(); }
        protected override void ApplyStats() { GetStatBonus().critChanceFlat = 0.10f; }
    }
}
