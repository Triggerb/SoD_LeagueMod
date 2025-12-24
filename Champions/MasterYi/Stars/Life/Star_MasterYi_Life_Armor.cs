using System;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public class Star_MasterYi_Life_Armor : MasterYiStar
    {
        protected override void Awake() { type = StarType.Life; base.Awake(); }
        protected override void ApplyStats() { GetStatBonus().armorFlat = 10f; }
    }
}
