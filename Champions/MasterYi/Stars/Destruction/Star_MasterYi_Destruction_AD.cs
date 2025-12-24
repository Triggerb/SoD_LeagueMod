using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Destruction_AD : MasterYiStar
    {
        protected override void Awake() { type = StarType.Destruction; base.Awake(); }
        protected override void ApplyStats() { GetStatBonus().attackDamageFlat = 10f; }
    }
}
