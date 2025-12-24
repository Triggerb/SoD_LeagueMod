using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Destruction_AS : MasterYiStar
    {
        protected override void Awake() { type = StarType.Destruction; base.Awake(); }
        protected override void ApplyStats() { GetStatBonus().attackSpeedPercentage = 0.15f; }
    }
}
