using System;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

namespace LeagueMod.Champions.MasterYi
{
    public abstract class MasterYiStar : StarEffect
    {
        public override Type heroType => typeof(Hero_MasterYi);

        // Helper to manage stat bonus
        private StatBonus _genericBonus;

        public override void OnStartServer()
        {
            base.OnStartServer();
            ApplyStats();
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            if (_genericBonus != null && hero != null)
            {
                hero.Status.RemoveStatBonus(_genericBonus);
            }
            _genericBonus = null;
        }

        protected StatBonus GetStatBonus()
        {
            if (_genericBonus == null)
            {
                _genericBonus = new StatBonus();
                if (hero != null) hero.Status.AddStatBonus(_genericBonus);
            }
            return _genericBonus;
        }

        protected abstract void ApplyStats();
    }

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

    // Passive Memory: Double Strike
    public class Star_MasterYi_DoubleStrike : MasterYiStar
    {
        public override Type skillType => typeof(St_P_DoubleStrike);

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
