using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

namespace LeagueMod.Champions.MasterYi
{
    public class Ai_Q_AlphaStrike : AbilityInstance
    {
        public int bounceCount = 4;
        public float bounceInterval = 0.2f;
        public float damageScale = 1.0f; // 100% AD

        protected override IEnumerator OnCreateSequenced()
        {
            Debug.Log("Alpha Strike Started");

            var owner = this.info.caster;
            if (owner == null) yield break;

            // 1. Find targets
            // Check for Star_MasterYi_AlphaStrike
            if (owner is Hero hero && hero.loadout != null && hero.loadout.cFlexible != null)
            {
                foreach (var star in hero.loadout.cFlexible)
                {
                    if (star.name == "Star_MasterYi_AlphaStrike")
                    {
                        bounceCount += 2;
                        break;
                    }
                }
            }

            List<Entity> targets = new List<Entity>();
            Collider[] colliders = Physics.OverlapSphere(owner.transform.position, 6f); // 6 range
            foreach (var col in colliders)
            {
                var entity = col.GetComponent<Entity>();
                if (entity != null && entity != owner && owner.GetRelation(entity).HasFlag(EntityRelation.Enemy))
                {
                    targets.Add(entity);
                    if (targets.Count >= bounceCount) break;
                }
            }

            if (targets.Count == 0)
            {
                Debug.Log("No targets found for Alpha Strike");
                yield break;
            }

            // 2. Disappear
            SetVisibility(owner, false);
            // Make untargetable/invulnerable?
            // owner.status.AddStatusEffect...

            Vector3 originalPos = owner.transform.position;

            // 3. Bounce
            foreach (var target in targets)
            {
                if (target == null) continue;

                // Teleport to target
                owner.transform.position = target.transform.position;

                // Deal damage
                float damageAmount = owner.Status.finalStats.attackDamage * damageScale;
                DamageData dmg = new DamageData(DamageData.SourceType.Physical, damageAmount, 1f);
                dmg.SetActor(owner);
                dmg.Dispatch(target);

                // For now just log
                Debug.Log($"Alpha Strike hit {target.name}");

                yield return new WaitForSeconds(bounceInterval);
            }

            // 4. Reappear
            // Teleport to last target or original? 
            // LoL: Reappears at the primary target.
            if (targets.Count > 0 && targets[0] != null)
            {
                owner.transform.position = targets[0].transform.position;
            }
            else
            {
                owner.transform.position = originalPos;
            }

            SetVisibility(owner, true);
        }

        private void SetVisibility(Entity entity, bool visible)
        {
            if (entity == null) return;
            var visual = entity.GetComponent<EntityVisual>();
            if (visual != null && visual.bodyRenderers != null)
            {
                foreach (var r in visual.bodyRenderers)
                {
                    if (r != null) r.enabled = visible;
                }
            }
        }
    }
}
