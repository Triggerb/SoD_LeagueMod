using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LeagueMod.Champions.MasterYi
{
    public class Se_P_DoubleStrike : StatusEffect
    {
        public int stackCount = 0;
        public const int MaxStacks = 3;

        protected override void OnCreate()
        {
            base.OnCreate();
            // Subscribe to attack events
            // Note: We need to find the exact event name in Entity or Hero
            // For now, we assume a method like OnAttackSuccess exists or we hook into an event
        }

        protected override void OnDestroyActor()
        {
            base.OnDestroyActor();
            // Unsubscribe
        }

        // Placeholder for the event handler
        public void OnAttack(Entity target)
        {
            stackCount++;
            if (stackCount > MaxStacks)
            {
                // Trigger Double Strike
                PerformDoubleStrike(target);
                stackCount = 0;
            }
        }

        private void PerformDoubleStrike(Entity target)
        {
            // Logic to deal 50% AD damage instantly
            // owner.DealDamage(target, owner.stats.attackDamage * 0.5f, ...);
        }
    }
}
