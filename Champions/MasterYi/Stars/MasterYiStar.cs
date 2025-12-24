using System;
using Mirror;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod.Champions.MasterYi
{
    public abstract class MasterYiStar : StarEffect
    {
        public override Type heroType => typeof(Hero_MasterYi);

        // Helper to manage stat bonus
        private StatBonus _genericBonus;

        protected override void Awake()
        {
            base.Awake();
            // Ensure type is set correctly in Awake for prefabs
            // Subclasses should override this and set 'type'
        }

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
}
