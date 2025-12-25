using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using HarmonyLib;
using DewInternal;
using Mirror;
using UnityEngine.AI;

namespace LeagueMod.Champions.MasterYi
{
    public class MasterYi_AttackTrigger : AttackTrigger { }

    public class MasterYiDefinition
    {
        public static GameObject HeroPrefab;
        public static string MasterYiGuid;

        public static void Unregister()
        {
            if (HeroPrefab != null)
            {
                GameObject.Destroy(HeroPrefab);
                HeroPrefab = null;
            }
        }

        public static void Register()
        {
            Debug.Log("Registering Master Yi...");

            // Cleanup stale references from previous loads (Live Reload support)
            Unregister();

            // 1. Create the Hero Prefab
            GameObject heroPrefab = new GameObject("Hero_MasterYi");
            HeroPrefab = heroPrefab;
            GameObject.DontDestroyOnLoad(heroPrefab);
            heroPrefab.SetActive(false);
            var heroComp = heroPrefab.AddComponent<Hero_MasterYi>();

            // Add required components for Entity/Hero
            var hSkill = heroPrefab.AddComponent<HeroSkill>();
            var hStatus = heroPrefab.AddComponent<EntityStatus>();
            var hAbility = heroPrefab.AddComponent<EntityAbility>();
            var hControl = heroPrefab.AddComponent<EntityControl>();
            var hVisual = heroPrefab.AddComponent<EntityVisual>();

            // Try to link components to Hero/Entity via Reflection (since properties are read-only)
            try
            {
                // Link Skill
                var skillField = typeof(Hero).GetField("_Skill", BindingFlags.Instance | BindingFlags.NonPublic)
                              ?? typeof(Hero).GetField("<Skill>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
                if (skillField != null) skillField.SetValue(heroComp, hSkill);

                // Link Status (Likely on Entity base class)
                var statusField = typeof(Entity).GetField("_Status", BindingFlags.Instance | BindingFlags.NonPublic)
                               ?? typeof(Entity).GetField("<Status>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
                               ?? typeof(Entity).GetField("status", BindingFlags.Instance | BindingFlags.NonPublic);
                if (statusField != null) statusField.SetValue(heroComp, hStatus);

                // Link Ability
                var abilityField = typeof(Entity).GetField("_Ability", BindingFlags.Instance | BindingFlags.NonPublic)
                                ?? typeof(Entity).GetField("<Ability>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
                if (abilityField != null) abilityField.SetValue(heroComp, hAbility);

                // Link Control
                var controlField = typeof(Entity).GetField("_Control", BindingFlags.Instance | BindingFlags.NonPublic)
                                ?? typeof(Entity).GetField("<Control>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
                if (controlField != null) controlField.SetValue(heroComp, hControl);

                // Link Visual
                var visualField = typeof(Entity).GetField("_Visual", BindingFlags.Instance | BindingFlags.NonPublic)
                               ?? typeof(Entity).GetField("<Visual>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
                if (visualField != null) visualField.SetValue(heroComp, hVisual);

                // FIX: Link components back to the entity (EntityComponent.entity is internal set)
                var entityProp = typeof(EntityComponent).GetProperty("entity", BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
                if (entityProp != null)
                {
                    entityProp.SetValue(hSkill, heroComp);
                    entityProp.SetValue(hStatus, heroComp);
                    entityProp.SetValue(hAbility, heroComp);
                    entityProp.SetValue(hControl, heroComp);
                    entityProp.SetValue(hVisual, heroComp);
                }
                else
                {
                    // Fallback to backing field if property setter is not accessible
                    var entityField = typeof(EntityComponent).GetField("<entity>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (entityField != null)
                    {
                        entityField.SetValue(hSkill, heroComp);
                        entityField.SetValue(hStatus, heroComp);
                        entityField.SetValue(hAbility, heroComp);
                        entityField.SetValue(hControl, heroComp);
                        entityField.SetValue(hVisual, heroComp);
                    }
                    else
                    {
                        Debug.LogError("[MasterYi] Could not find EntityComponent.entity property or backing field!");
                    }
                }

                // Initialize Stats on EntityStatus using Traverse (Harmony)
                try
                {
                    var scalingValueType = AccessTools.TypeByName("ScalingValue");
                    if (scalingValueType != null)
                    {
                        void InitStat(string name, float val)
                        {
                            var field = AccessTools.Field(typeof(EntityStatus), name);
                            if (field != null)
                            {
                                if (field.FieldType == typeof(float))
                                {
                                    field.SetValue(hStatus, val);
                                }
                                else if (field.FieldType == scalingValueType)
                                {
                                    var sv = Activator.CreateInstance(scalingValueType);
                                    var tSv = Traverse.Create(sv);
                                    // Try common field names for value
                                    if (tSv.Field("baseValue").FieldExists()) tSv.Field("baseValue").SetValue(val);
                                    else if (tSv.Field("value").FieldExists()) tSv.Field("value").SetValue(val);
                                    else if (tSv.Property("Value").PropertyExists()) tSv.Property("Value").SetValue(val);

                                    field.SetValue(hStatus, sv);
                                }
                            }
                        }

                        InitStat("maxHealth", 600f);
                        InitStat("health", 600f);
                        InitStat("attackDamage", 60f);
                        InitStat("abilityPower", 0f);
                        InitStat("attackSpeed", 0.679f);
                        InitStat("armor", 30f);
                        InitStat("moveSpeed", 355f);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError("Failed to initialize stats: " + e);
                }

                // Initialize EntityAbility (Fix UI_Lobby_SelectedHeroInfo_HeroStat crash)
                try
                {
                    // Add AttackTrigger directly to the hero prefab
                    // Use a subclass to ensure unique GUID registration
                    var attackTrigger = heroPrefab.AddComponent<MasterYi_AttackTrigger>();
                    RegisterObject(attackTrigger, "MasterYi_AttackTrigger");

                    // Initialize configs array
                    // AttackTrigger already has a default config in configs[0] created by its field initializer.
                    // We must use the existing one because creating a new one without setting _parent causes NRE in property setters.
                    if (attackTrigger.configs == null || attackTrigger.configs.Length == 0)
                    {
                        // Force initialize if missing
                        attackTrigger.configs = new TriggerConfig[] { new TriggerConfig() };
                    }

                    if (attackTrigger.configs != null && attackTrigger.configs.Length > 0)
                    {
                        // Use Reflection to set _cooldownTime to avoid NRE (because Awake hasn't run yet, so _parent is null)
                        // attackTrigger.configs[0].cooldownTime = 1.0f / 0.679f; 
                        var config = attackTrigger.configs[0];
                        var cooldownField = AccessTools.Field(typeof(TriggerConfig), "_cooldownTime");
                        if (cooldownField != null)
                        {
                            cooldownField.SetValue(config, 1.0f / 0.679f);
                        }
                    }
                    else
                    {
                        // Fallback if for some reason it's empty (unlikely)
                        Debug.LogWarning("MasterYi: AttackTrigger configs was empty/null");
                    }

                    // CRITICAL FIX: Do NOT set attackAbilityPreset to the component on the prefab itself!
                    // EntityAbility.OnStartServer uses this preset to SPAWN a new instance.
                    // If we point it to the prefab's component, it tries to spawn the PREFAB (Master Yi) again!
                    // We must create a SEPARATE prefab for the attack trigger.
                    
                    GameObject attackTriggerPrefab = new GameObject("MasterYi_AttackTrigger_Prefab");
                    GameObject.DontDestroyOnLoad(attackTriggerPrefab);
                    attackTriggerPrefab.SetActive(false);
                    var atComp = attackTriggerPrefab.AddComponent<MasterYi_AttackTrigger>();
                    
                    // Copy config from the one we just set up
                    atComp.configs = new TriggerConfig[] { new TriggerConfig() };
                    var atConfig = atComp.configs[0];
                    var atCooldownField = AccessTools.Field(typeof(TriggerConfig), "_cooldownTime");
                    if (atCooldownField != null)
                    {
                        atCooldownField.SetValue(atConfig, 1.0f / 0.679f);
                    }

                    RegisterObject(atComp, "MasterYi_AttackTrigger_Prefab");
                    hAbility.attackAbilityPreset = new AssetRef<AttackTrigger>(atComp);

                    // Clean up the component we added to the hero prefab earlier, as it's no longer needed there
                    // (Actually, we might need it for client-side prediction or something, but for now let's remove it to be safe)
                    GameObject.DestroyImmediate(attackTrigger);
                }
                catch (Exception e)
                {
                    Debug.LogError("Failed to initialize EntityAbility: " + e);
                }

                // Initialize HeroSkill
                try
                {
                    var skillsField = AccessTools.Field(typeof(HeroSkill), "skills");
                    if (skillsField != null)
                    {
                        var listType = skillsField.FieldType;
                        if (listType.IsGenericType && listType.GetGenericTypeDefinition() == typeof(List<>))
                        {
                            var list = Activator.CreateInstance(listType);
                            skillsField.SetValue(hSkill, list);
                        }
                    }

                    // Also initialize 'skillTriggers' if it exists (common pattern)
                    var triggersField = AccessTools.Field(typeof(HeroSkill), "skillTriggers");
                    if (triggersField != null)
                    {
                        var listType = triggersField.FieldType;
                        if (listType.IsGenericType && listType.GetGenericTypeDefinition() == typeof(List<>))
                        {
                            var list = Activator.CreateInstance(listType);
                            triggersField.SetValue(hSkill, list);
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError("Failed to initialize skills: " + e);
                }

            }
            catch (Exception e)
            {
                // Debug.LogError("Failed to link components: " + e);
            }

            // Setup Hero properties
            // Load custom icon if available
            string iconPath = System.IO.Path.Combine(Application.dataPath, "../Mods/LeagueMod/Assets/Champions/MasterYi/Icons/MasterYi_Icon.png");
            if (System.IO.File.Exists(iconPath))
            {
                byte[] fileData = System.IO.File.ReadAllBytes(iconPath);
                Texture2D tex = new Texture2D(2, 2);
                ImageConversion.LoadImage(tex, fileData);
                heroComp.icon = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            else
            {
                heroComp.icon = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero); // Placeholder icon
            }
            
            heroComp.mainColor = new Color(1f, 0.84f, 0f); // Gold
            heroComp.classType = Hero.HeroClassType.MeleeAttacker;
            heroComp.difficulty = Hero.HeroDifficulty.Easy;

            // Add NavMeshAgent and disable it immediately to prevent EntityControl from creating an enabled one
            var agent = heroPrefab.AddComponent<NavMeshAgent>();
            agent.enabled = false;

            // Placeholder Visuals (Use Hero_Mist as base)
            try
            {
                // Try to find Hero_Mist prefab
                // Note: GetByShortTypeName might return the Component (Hero), not GameObject directly.
                var mistHero = DewResources.GetByShortTypeName<Hero>("Hero_Mist");
                if (mistHero != null)
                {
                    var mistObj = mistHero.gameObject;
                    var dummy = GameObject.Instantiate(mistObj, heroPrefab.transform);
                    dummy.name = "Visuals_Placeholder";
                    dummy.transform.localPosition = Vector3.zero;
                    dummy.transform.localRotation = Quaternion.identity;
                    
                    // Strip logic components to avoid conflicts
                    // Note: DestroyImmediate is not allowed for assets, but this is an instantiated copy.
                    // However, some components might require others, so we need to be careful with order or use a different approach.
                    // The error "Can't remove NetworkIdentity because ... depends on it" suggests we are trying to remove NI while other components still need it.
                    
                    // Strategy: Disable them instead of destroying, or destroy from leaf to root.
                    // Better yet: Just disable the logic components so they don't run.
                    
                    foreach(var c in dummy.GetComponentsInChildren<NetworkIdentity>(true)) c.enabled = false;
                    foreach(var c in dummy.GetComponentsInChildren<Hero>(true)) c.enabled = false;
                    foreach(var c in dummy.GetComponentsInChildren<Entity>(true)) c.enabled = false;
                    foreach(var c in dummy.GetComponentsInChildren<Actor>(true)) c.enabled = false;
                    foreach(var c in dummy.GetComponentsInChildren<NavMeshAgent>(true)) c.enabled = false;
                    foreach(var c in dummy.GetComponentsInChildren<Collider>(true)) c.enabled = false; // Disable colliders to avoid physics conflicts

                    // If we really want to destroy, we must do it in reverse dependency order.
                    // But disabling is safer for a visual placeholder.
                    
                    Debug.Log("[MasterYi] Loaded placeholder visuals from Hero_Mist (Components disabled)");
                }
                else
                {
                    Debug.LogWarning("[MasterYi] Could not find Hero_Mist for placeholder visuals");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MasterYi] Failed to load placeholder visuals: " + e);
            }

            // Initialize Constellation Settings
            // 5 Destruction, 5 Life, 5 Imagination, 5 Flexible
            heroComp.cDestruction = new HeroConstellationSettings { defaultCount = 5, maxCount = 5 };
            heroComp.cLife = new HeroConstellationSettings { defaultCount = 5, maxCount = 5 };
            heroComp.cImagination = new HeroConstellationSettings { defaultCount = 5, maxCount = 5 };
            heroComp.cFlexible = new HeroConstellationSettings { defaultCount = 5, maxCount = 5 };

            // Create dummy constellation prefab
            // Fix NullReferenceException in UI_Common_DecoConstellation.Awake
            GameObject constellationPrefab = new GameObject("MasterYi_Constellation");
            constellationPrefab.SetActive(false); // CRITICAL: Deactivate before adding components to prevent Awake from running prematurely
            GameObject.DontDestroyOnLoad(constellationPrefab);

            // Add UILineRenderer (Required by UI_Common_DecoConstellation)
            var lineRenderer = constellationPrefab.AddComponent<UnityEngine.UI.Extensions.UILineRenderer>();
            // Assign a material to avoid NRE in Instantiate
            lineRenderer.material = new Material(Shader.Find("UI/Default"));

            // Create StarTemplate child (Required by UI_Common_DecoConstellation)
            GameObject starTemplate = new GameObject("StarTemplate");
            starTemplate.transform.SetParent(constellationPrefab.transform);
            starTemplate.AddComponent<Image>(); // Required component
            starTemplate.SetActive(false);

            // Add UI_Common_DecoConstellation and assign fields
            var deco = constellationPrefab.AddComponent<UI_Common_DecoConstellation>();
            deco.starTemplate = starTemplate;
            deco.lineRenderer = lineRenderer;

            // Define Star Positions (20 total: 5 Dest, 5 Life, 5 Imag, 5 Flex)
            deco.starPositions = new List<Vector2>
            {
                // Destruction (Red) - Top (Indices 0-4)
                new Vector2(0, 100),    // 0
                new Vector2(0, 200),    // 1
                new Vector2(-50, 250),  // 2
                new Vector2(50, 250),   // 3
                new Vector2(0, 300),    // 4

                // Life (Green) - Left (Indices 5-9)
                new Vector2(-100, 0),   // 5
                new Vector2(-200, 0),   // 6
                new Vector2(-250, 50),  // 7
                new Vector2(-250, -50), // 8
                new Vector2(-300, 0),   // 9

                // Imagination (Yellow) - Right (Indices 10-14)
                new Vector2(100, 0),    // 10
                new Vector2(200, 0),    // 11
                new Vector2(250, 50),   // 12
                new Vector2(250, -50),  // 13
                new Vector2(300, 0),    // 14

                // Flexible (Blue) - Bottom (Indices 15-19)
                new Vector2(0, -100),   // 15
                new Vector2(0, -200),   // 16
                new Vector2(-50, -250), // 17
                new Vector2(50, -250),  // 18
                new Vector2(0, -300)    // 19
            };

            // Define Edges (Connect the stars)
            deco.edges = new List<UI_Common_DecoConstellation.Edge>
            {
                // Destruction
                new UI_Common_DecoConstellation.Edge { a = 0, b = 1 },
                new UI_Common_DecoConstellation.Edge { a = 1, b = 2 },
                new UI_Common_DecoConstellation.Edge { a = 1, b = 3 },
                new UI_Common_DecoConstellation.Edge { a = 1, b = 4 },

                // Life
                new UI_Common_DecoConstellation.Edge { a = 5, b = 6 },
                new UI_Common_DecoConstellation.Edge { a = 6, b = 7 },
                new UI_Common_DecoConstellation.Edge { a = 6, b = 8 },
                new UI_Common_DecoConstellation.Edge { a = 6, b = 9 },

                // Imagination
                new UI_Common_DecoConstellation.Edge { a = 10, b = 11 },
                new UI_Common_DecoConstellation.Edge { a = 11, b = 12 },
                new UI_Common_DecoConstellation.Edge { a = 11, b = 13 },
                new UI_Common_DecoConstellation.Edge { a = 11, b = 14 },

                // Flexible
                new UI_Common_DecoConstellation.Edge { a = 15, b = 16 },
                new UI_Common_DecoConstellation.Edge { a = 16, b = 17 },
                new UI_Common_DecoConstellation.Edge { a = 16, b = 18 },
                new UI_Common_DecoConstellation.Edge { a = 16, b = 19 },
                
                // Connect branches to center
                new UI_Common_DecoConstellation.Edge { a = 0, b = 5 },
                new UI_Common_DecoConstellation.Edge { a = 0, b = 10 },
                new UI_Common_DecoConstellation.Edge { a = 0, b = 15 }
            };

            // Now we can activate it (though it's a prefab, so it might stay inactive until instantiated)
            // constellationPrefab.SetActive(true); 

            heroComp.decoConstellationPrefab = constellationPrefab;

            // Initialize Loadout with default indices (0) to ensure skills are selected by default
            heroComp.loadout = new HeroLoadoutData
            {
                skillQ = 0,
                skillR = 0,
                skillTrait = 0,
                skillMovement = 0
            };

            // 2. Register into DewResources
            RegisterObject(heroComp, "Hero_MasterYi");

            // Register Stat Stars (Destruction)
            RegisterStar<Star_MasterYi_Destruction_AS>("Star_MasterYi_Destruction_AS");
            RegisterStar<Star_MasterYi_Destruction_AD>("Star_MasterYi_Destruction_AD");
            RegisterStar<Star_MasterYi_Destruction_Crit>("Star_MasterYi_Destruction_Crit");
            RegisterStar<Star_MasterYi_Destruction_CritDmg>("Star_MasterYi_Destruction_CritDmg");
            RegisterStar<Star_MasterYi_Destruction_ADPct>("Star_MasterYi_Destruction_ADPct");

            // Register Stat Stars (Life)
            RegisterStar<Star_MasterYi_Life_HP>("Star_MasterYi_Life_HP");
            RegisterStar<Star_MasterYi_Life_Regen>("Star_MasterYi_Life_Regen");
            RegisterStar<Star_MasterYi_Life_Armor>("Star_MasterYi_Life_Armor");
            RegisterStar<Star_MasterYi_Life_MoveSpeed>("Star_MasterYi_Life_MoveSpeed");
            RegisterStar<Star_MasterYi_Life_HPPct>("Star_MasterYi_Life_HPPct");

            // Register Stat Stars (Imagination)
            RegisterStar<Star_MasterYi_Imagination_AP>("Star_MasterYi_Imagination_AP");
            RegisterStar<Star_MasterYi_Imagination_Haste>("Star_MasterYi_Imagination_Haste");
            RegisterStar<Star_MasterYi_Imagination_CritChance>("Star_MasterYi_Imagination_CritChance");
            RegisterStar<Star_MasterYi_Imagination_AttackSpeed>("Star_MasterYi_Imagination_AttackSpeed");
            RegisterStar<Star_MasterYi_Imagination_APPct>("Star_MasterYi_Imagination_APPct");

            // Register Stat Stars (Flexible)
            /*
            RegisterStar<Star_MasterYi_Flexible_MS>("Star_MasterYi_Flexible_MS");
            RegisterStar<Star_MasterYi_Flexible_Range>("Star_MasterYi_Flexible_Range");
            RegisterStar<Star_MasterYi_Flexible_MSFlat>("Star_MasterYi_Flexible_MSFlat");
            RegisterStar<Star_MasterYi_Flexible_CDR>("Star_MasterYi_Flexible_CDR");
            RegisterStar<Star_MasterYi_Flexible_AS>("Star_MasterYi_Flexible_AS");
            */

            // Register Memory Stars
            // Ensure these types exist before registering
            RegisterStar<Star_MasterYi_AlphaStrike>("Star_MasterYi_AlphaStrike");
            RegisterStar<Star_MasterYi_Highlander>("Star_MasterYi_Highlander");
            RegisterStar<Star_MasterYi_DoubleStrike>("Star_MasterYi_DoubleStrike");

            // Localization
            // RegisterLocalization();

            // Manual Patch for GetByType (Fix Ambiguity)
            try
            {
                var harmony = new Harmony("LeagueMod.ManualPatches");

                // Patch Entity Property Getters to fix NullReferenceException
                var entityType = typeof(Entity);
                var props = new[] { "Status", "Skill", "Ability", "Control", "Visual" };
                foreach (var propName in props)
                {
                    var prop = entityType.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance);
                    if (prop != null && prop.GetMethod != null)
                    {
                        var prefix = typeof(MasterYiDefinition).GetMethod("Entity_Property_Prefix", BindingFlags.Static | BindingFlags.Public);
                        harmony.Patch(prop.GetMethod, prefix: new HarmonyMethod(prefix));
                    }
                }

                // Patch Localization
                var locType = typeof(DewLocalization);
                // Use AccessTools to find the method safely, handling potential overloads
                var getUIValue = AccessTools.Method(locType, "GetUIValue", new[] { typeof(string) });
                if (getUIValue != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("Localization_Prefix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(getUIValue, prefix: new HarmonyMethod(prefix));
                }

                // Also patch GetValue just in case
                var getValue = locType.GetMethod("GetValue", BindingFlags.Public | BindingFlags.Static);
                if (getValue != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("Localization_Prefix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(getValue, prefix: new HarmonyMethod(prefix));
                }

                // Patch GetSkillName
                var getSkillName = locType.GetMethod("GetSkillName", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(int) }, null);
                if (getSkillName != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("GetSkillName_Prefix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(getSkillName, prefix: new HarmonyMethod(prefix));
                }

                // Patch GetStarName
                var getStarName = locType.GetMethod("GetStarName", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
                if (getStarName != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("GetStarName_Prefix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(getStarName, prefix: new HarmonyMethod(prefix));
                }

                // Patch GetStarLore
                var getStarLore = locType.GetMethod("GetStarLore", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
                if (getStarLore != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("GetStarLore_Prefix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(getStarLore, prefix: new HarmonyMethod(prefix));
                }

                // Patch GetStarDescription
                var getStarDescription = locType.GetMethod("GetStarDescription", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
                if (getStarDescription != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("GetStarDescription_Prefix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(getStarDescription, prefix: new HarmonyMethod(prefix));
                }

                // Patch GetSkillDescription
                var getSkillDescription = locType.GetMethod("GetSkillDescription", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(int) }, null);
                if (getSkillDescription != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("GetSkillDescription_Prefix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(getSkillDescription, prefix: new HarmonyMethod(prefix));
                }

                // Removed blocking patches for StarSlot, StarList, StarDetails, SkillsSlot


                // Patch UI_StarIcon.Setup to prevent KeyNotFoundException
                Debug.Log("MasterYi: Patching UI_StarIcon.Setup...");
                var starIconSetup = AccessTools.Method(typeof(UI_StarIcon), "Setup");
                if (starIconSetup != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("UI_StarIcon_Setup_Prefix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(starIconSetup, prefix: new HarmonyMethod(prefix));
                    Debug.Log("MasterYi: Patched UI_StarIcon.Setup");
                }
                else
                {
                    Debug.LogError("MasterYi: Failed to find UI_StarIcon.Setup");
                }

                // Patch UI_Lobby_Constellations_StarList.Refresh to prevent ArgumentOutOfRangeException
                Debug.Log("MasterYi: Patching UI_Lobby_Constellations_StarList.Refresh...");
                var starListRefresh = AccessTools.Method(typeof(UI_Lobby_Constellations_StarList), "Refresh", new Type[] { });
                if (starListRefresh != null)
                {
                    var postfix = typeof(MasterYiDefinition).GetMethod("UI_Lobby_Constellations_StarList_Refresh_Postfix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(starListRefresh, postfix: new HarmonyMethod(postfix));
                    Debug.Log("MasterYi: Patched UI_Lobby_Constellations_StarList.Refresh");
                }
                else
                {
                    Debug.LogError("MasterYi: Failed to find UI_Lobby_Constellations_StarList.Refresh");
                }

                // Patch HeroLoadoutData.Validate_Imp to prevent NullReferenceException
                var validateImp = AccessTools.Method("HeroLoadoutData:Validate_Imp");
                if (validateImp != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("HeroLoadoutData_Validate_Imp_Prefix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(validateImp, prefix: new HarmonyMethod(prefix));
                }

                // Patch UI_Lobby_Constellations.OnEnable to prevent infinite loop
                // Removed aggressive SetActive(false) patch. We will patch sub-components instead.
                /*
                var constellationsOnEnable = AccessTools.Method("UI_Lobby_Constellations:OnEnable");
                if (constellationsOnEnable != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("Constellations_OnEnable_Prefix", BindingFlags.Static | BindingFlags.Public);
                    harmony.Patch(constellationsOnEnable, prefix: new HarmonyMethod(prefix));
                }
                */

                // Removed blocking patches for StarCount, StarDecoration, SkillSlot, HeroStat, StarList.selectedStar


                var getByType = typeof(DewResources).GetMethods(BindingFlags.Public | BindingFlags.Static).FirstOrDefault(m =>
                    m.Name == "GetByType" &&
                    !m.IsGenericMethod &&
                    m.GetParameters().Length == 2 &&
                    m.GetParameters()[0].ParameterType == typeof(Type) &&
                    m.GetParameters()[1].ParameterType == typeof(ResourceLoadSettings)
                );

                if (getByType != null)
                {
                    var prefix = typeof(MasterYiDefinition).GetMethod("GetByType_Prefix", BindingFlags.Static | BindingFlags.Public);
                    if (prefix != null)
                    {
                        var patches = Harmony.GetPatchInfo(getByType);
                        if (patches == null || patches.Prefixes.All(p => p.owner != harmony.Id))
                        {
                            harmony.Patch(getByType, prefix: new HarmonyMethod(prefix));
                        }
                    }
                }
            }
            catch (Exception e)
            {
                // Debug.LogError("Failed to manually patch: " + e);
            }

            // 3. Register Skills
            Debug.Log("[MasterYi] Registering Skills...");
            var skillP = RegisterSkill<St_P_DoubleStrike>("St_P_DoubleStrike");
            var skillQ = RegisterSkill<St_Q_AlphaStrike>("St_Q_AlphaStrike");
            var skillW = RegisterSkill<St_W_Meditate>("St_W_Meditate");
            var skillE = RegisterSkill<St_E_WujuStyle>("St_E_WujuStyle");
            var skillR = RegisterSkill<St_R_Highlander>("St_R_Highlander");
            var skillFlash = RegisterSkill<St_Flash>("St_Flash");

            Debug.Log($"[MasterYi] Skills registered. Q: {skillQ}, W: {skillW}, E: {skillE}, R: {skillR}, P: {skillP}, Flash: {skillFlash}");

            // Helper to load icon
            Sprite LoadSkillIcon(string fileName)
            {
                string path = System.IO.Path.Combine(Application.dataPath, "../Mods/LeagueMod/Assets/Champions/MasterYi/Icons/" + fileName);
                if (System.IO.File.Exists(path))
                {
                    byte[] data = System.IO.File.ReadAllBytes(path);
                    Texture2D t = new Texture2D(2, 2);
                    ImageConversion.LoadImage(t, data);
                    return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
                }
                return Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            }

            // Set icons
            if (skillQ.configs != null && skillQ.configs.Length > 0) skillQ.configs[0].triggerIcon = LoadSkillIcon("Q_AlphaStrike.png");
            if (skillW.configs != null && skillW.configs.Length > 0) skillW.configs[0].triggerIcon = LoadSkillIcon("W_Meditate.png");
            if (skillE.configs != null && skillE.configs.Length > 0) skillE.configs[0].triggerIcon = LoadSkillIcon("E_WujuStyle.png");
            if (skillR.configs != null && skillR.configs.Length > 0) skillR.configs[0].triggerIcon = LoadSkillIcon("R_Highlander.png");
            if (skillP.configs != null && skillP.configs.Length > 0) skillP.configs[0].triggerIcon = LoadSkillIcon("Passive_DoubleStrike.png");
            if (skillFlash.configs != null && skillFlash.configs.Length > 0) skillFlash.configs[0].triggerIcon = LoadSkillIcon("Flash.png");

            // Initialize HeroSkill Loadouts
            // Ensure arrays are not null even if skills are null
            hSkill.loadoutQ = new AssetRef<SkillTrigger>[] { new AssetRef<SkillTrigger>(skillQ) };
            hSkill.loadoutR = new AssetRef<SkillTrigger>[] { new AssetRef<SkillTrigger>(skillR) };
            hSkill.loadoutTrait = new AssetRef<SkillTrigger>[] { new AssetRef<SkillTrigger>(skillP) };
            hSkill.loadoutMovement = new AssetRef<SkillTrigger>[] { new AssetRef<SkillTrigger>(skillFlash) };

            Debug.Log($"[MasterYi] Loadouts initialized. Q: {hSkill.loadoutQ?.Length}, R: {hSkill.loadoutR?.Length}");

            // 4. Register Ability Instances
            RegisterAbilityInstance<Ai_Q_AlphaStrike>("Ai_Q_AlphaStrike");

            // 5. Inject into Dew._allHeroes
            InjectIntoAllHeroes(typeof(Hero_MasterYi));

            // Inject Stars into Dew._allStarTypes and Register Prefabs
            // Destruction
            RegisterStar<Star_MasterYi_Destruction_AS>("Star_MasterYi_Destruction_AS");
            InjectStarType(typeof(Star_MasterYi_Destruction_AS));
            RegisterStar<Star_MasterYi_Destruction_AD>("Star_MasterYi_Destruction_AD");
            InjectStarType(typeof(Star_MasterYi_Destruction_AD));
            RegisterStar<Star_MasterYi_Destruction_Crit>("Star_MasterYi_Destruction_Crit");
            InjectStarType(typeof(Star_MasterYi_Destruction_Crit));
            RegisterStar<Star_MasterYi_Destruction_CritDmg>("Star_MasterYi_Destruction_CritDmg");
            InjectStarType(typeof(Star_MasterYi_Destruction_CritDmg));
            RegisterStar<Star_MasterYi_Destruction_ADPct>("Star_MasterYi_Destruction_ADPct");
            InjectStarType(typeof(Star_MasterYi_Destruction_ADPct));

            // Life
            RegisterStar<Star_MasterYi_Life_HP>("Star_MasterYi_Life_HP");
            InjectStarType(typeof(Star_MasterYi_Life_HP));
            RegisterStar<Star_MasterYi_Life_Regen>("Star_MasterYi_Life_Regen");
            InjectStarType(typeof(Star_MasterYi_Life_Regen));
            RegisterStar<Star_MasterYi_Life_Armor>("Star_MasterYi_Life_Armor");
            InjectStarType(typeof(Star_MasterYi_Life_Armor));
            RegisterStar<Star_MasterYi_Life_MoveSpeed>("Star_MasterYi_Life_MoveSpeed");
            InjectStarType(typeof(Star_MasterYi_Life_MoveSpeed));
            RegisterStar<Star_MasterYi_Life_HPPct>("Star_MasterYi_Life_HPPct");
            InjectStarType(typeof(Star_MasterYi_Life_HPPct));

            // Imagination
            RegisterStar<Star_MasterYi_Imagination_AP>("Star_MasterYi_Imagination_AP");
            InjectStarType(typeof(Star_MasterYi_Imagination_AP));
            RegisterStar<Star_MasterYi_Imagination_Haste>("Star_MasterYi_Imagination_Haste");
            InjectStarType(typeof(Star_MasterYi_Imagination_Haste));
            RegisterStar<Star_MasterYi_Imagination_CritChance>("Star_MasterYi_Imagination_CritChance");
            InjectStarType(typeof(Star_MasterYi_Imagination_CritChance));
            RegisterStar<Star_MasterYi_Imagination_AttackSpeed>("Star_MasterYi_Imagination_AttackSpeed");
            InjectStarType(typeof(Star_MasterYi_Imagination_AttackSpeed));
            RegisterStar<Star_MasterYi_Imagination_APPct>("Star_MasterYi_Imagination_APPct");
            InjectStarType(typeof(Star_MasterYi_Imagination_APPct));

            // Flexible
            /*
            RegisterStar<Star_MasterYi_Flexible_MS>("Star_MasterYi_Flexible_MS");
            InjectStarType(typeof(Star_MasterYi_Flexible_MS));
            RegisterStar<Star_MasterYi_Flexible_Range>("Star_MasterYi_Flexible_Range");
            InjectStarType(typeof(Star_MasterYi_Flexible_Range));
            RegisterStar<Star_MasterYi_Flexible_MSFlat>("Star_MasterYi_Flexible_MSFlat");
            InjectStarType(typeof(Star_MasterYi_Flexible_MSFlat));
            RegisterStar<Star_MasterYi_Flexible_CDR>("Star_MasterYi_Flexible_CDR");
            InjectStarType(typeof(Star_MasterYi_Flexible_CDR));
            RegisterStar<Star_MasterYi_Flexible_AS>("Star_MasterYi_Flexible_AS");
            InjectStarType(typeof(Star_MasterYi_Flexible_AS));
            */

            RegisterStar<Star_MasterYi_AlphaStrike>("Star_MasterYi_AlphaStrike");
            InjectStarType(typeof(Star_MasterYi_AlphaStrike));
            RegisterStar<Star_MasterYi_Highlander>("Star_MasterYi_Highlander");
            InjectStarType(typeof(Star_MasterYi_Highlander));
            // DoubleStrike already registered above, but need to inject type
            InjectStarType(typeof(Star_MasterYi_DoubleStrike));

            // 6. Add to HeroOrder
            if (!Dew.HeroOrder.Contains("Hero_MasterYi"))
            {
                Dew.HeroOrder.Add("Hero_MasterYi");
            }
        }

        public static void ReRegister()
        {
            if (HeroPrefab != null)
            {
                var heroComp = HeroPrefab.GetComponent<Hero_MasterYi>();
                if (heroComp != null)
                {
                    // Ensure icon is valid
                    if (heroComp.icon == null)
                    {
                        heroComp.icon = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
                    }
                    RegisterObject(heroComp, "Hero_MasterYi");
                }
            }

            // Re-register all MasterYi stars to ensure typeToGuid mapping exists
            var stars = Resources.FindObjectsOfTypeAll<MasterYiStar>();
            foreach (var star in stars)
            {
                // We only care about the "prefab" instances we created (which are likely inactive)
                // But registering active ones doesn't hurt, as long as the type matches.
                // However, we want to register the specific instance that GetByType should return.
                // Our RegisterStar created one instance per type.
                // If there are multiple (e.g. equipped ones), we might overwrite the GUID mapping with a runtime instance.
                // This is risky if GetByType is expected to return the "prefab".

                // The "prefab" is the one we created in RegisterStar. It is inactive and DontDestroyOnLoad.
                if (star.gameObject.scene.name == "DontDestroyOnLoad" || star.gameObject.scene.name == null)
                {
                    RegisterObject(star, star.GetType().Name);
                }
            }

            // Ensure stars are in save profile (Fix KeyNotFoundException)
            if (DewSave.profileMain != null && DewSave.profileMain.newStars != null)
            {
                var starTypes = Assembly.GetExecutingAssembly().GetTypes()
                    .Where(t => t.IsSubclassOf(typeof(MasterYiStar)) && !t.IsAbstract);

                foreach (var t in starTypes)
                {
                    if (!DewSave.profileMain.newStars.ContainsKey(t.Name))
                    {
                        DewSave.profileMain.newStars.Add(t.Name, new DewProfile.StarData { level = 0 });
                    }
                }
            }
        }

        public static void UI_StarIcon_Setup_Prefix(StarEffect s)
        {
            // Debug.Log("MasterYi: UI_StarIcon_Setup_Prefix called for " + (s != null ? s.name : "null"));
            if (s != null && s.skillType != null)
            {
                string skillName = s.skillType.Name;
                if (skillName.Contains("St_Q_AlphaStrike") || skillName.Contains("St_R_Highlander") ||
                    skillName.Contains("St_P_DoubleStrike") || skillName.Contains("St_W_Meditate") ||
                    skillName.Contains("St_E_WujuStyle") || skillName.Contains("St_Flash"))
                {
                    if (DewSave.profileMain != null && DewSave.profileMain.skills != null)
                    {
                        if (!DewSave.profileMain.skills.ContainsKey(skillName))
                        {
                            // Debug.LogWarning($"MasterYi: Injecting missing skill {skillName} into save profile to prevent crash.");
                            DewSave.profileMain.skills.Add(skillName, new DewProfile.UnlockData
                            {
                                status = UnlockStatus.Complete,
                                isNewHeroOrHeroSkill = true,
                                didReadMemory = true
                            });
                            // Save immediately to persist the fix
                            // DewSave.Save(); // Avoid saving every frame, but maybe once?
                        }
                    }
                }
            }
        }

        public static void UI_Lobby_Constellations_StarList_Refresh_Postfix(UI_Lobby_Constellations_StarList __instance)
        {
            // Debug.Log("MasterYi: UI_Lobby_Constellations_StarList_Refresh_Postfix called");
            // Reset hovered index to prevent ArgumentOutOfRangeException when list size changes
            __instance.hoveredIndex = -1;
        }

        public static bool GetStarName_Prefix(string key, ref string __result)
        {
            if (string.IsNullOrEmpty(key)) return true;

            if (key == "Star_MasterYi_AlphaStrike") { __result = "Alpha Strike Mastery"; return false; }
            if (key == "Star_MasterYi_Highlander") { __result = "Highlander Mastery"; return false; }
            if (key == "Star_MasterYi_DoubleStrike") { __result = "Double Strike Mastery"; return false; }

            if (key.Contains("Star_MasterYi_"))
            {
                if (key.Contains("Destruction_AS")) { __result = "Flow of Combat"; return false; }
                if (key.Contains("Destruction_ADPct")) { __result = "Wuju Style"; return false; }
                if (key.Contains("Destruction_AD")) { __result = "Blade Training"; return false; }
                if (key.Contains("Destruction_CritDmg")) { __result = "Lethal Precision"; return false; }
                if (key.Contains("Destruction_Crit")) { __result = "Focused Strike"; return false; }

                if (key.Contains("Life_HP")) { __result = "Meditative Body"; return false; }
                if (key.Contains("Life_Regen")) { __result = "Rejuvenation"; return false; }
                if (key.Contains("Life_Armor")) { __result = "Hardened Skin"; return false; }
                if (key.Contains("Life_MoveSpeed")) { __result = "Fleet Footwork"; return false; }
                if (key.Contains("Life_HPPct")) { __result = "Enduring Spirit"; return false; }

                if (key.Contains("Imagination_AP")) { __result = "Mental Sharpness"; return false; }
                if (key.Contains("Imagination_Haste")) { __result = "Quick Thinking"; return false; }
                if (key.Contains("Imagination_CritChance")) { __result = "Critical Thinking"; return false; }
                if (key.Contains("Imagination_AttackSpeed")) { __result = "Mental Alacrity"; return false; }
                if (key.Contains("Imagination_APPct")) { __result = "Awakened Power"; return false; }

                if (key.Contains("Flexible_MS")) { __result = "Wuju Agility"; return false; }
                if (key.Contains("Flexible_Range")) { __result = "Extended Reach"; return false; }
            }
            return true;
        }

        public static bool GetStarLore_Prefix(string key, ref string __result)
        {
            if (key.Contains("Star_MasterYi_"))
            {
                __result = "";
                return false;
            }
            return true;
        }

        public static bool GetStarDescription_Prefix(string key, ref List<LocaleNode> __result)
        {
            if (string.IsNullOrEmpty(key)) return true;

            string desc = null;
            if (key == "Star_MasterYi_AlphaStrike") desc = "<color=#ffdd80>Alpha Strike</color> strikes <color=white>2</color> additional targets.";
            else if (key == "Star_MasterYi_Highlander") desc = "<color=#ffdd80>Highlander</color> duration increased by <color=white>3s</color>.";
            else if (key == "Star_MasterYi_DoubleStrike") desc = "<color=#ffdd80>Double Strike</color> triggers every <color=white>3</color> attacks instead of 4.";

            else if (key.Contains("Star_MasterYi_"))
            {
                if (key.Contains("Destruction_AS")) desc = "Increases <color=#ffdd80>Attack Speed</color> by <color=white>15%</color>.";
                else if (key.Contains("Destruction_ADPct")) desc = "Increases <color=#ffdd80>Attack Damage</color> by <color=white>10%</color>.";
                else if (key.Contains("Destruction_AD")) desc = "Increases <color=#ffdd80>Attack Damage</color> by <color=white>10</color>.";
                else if (key.Contains("Destruction_CritDmg")) desc = "Increases <color=#ffdd80>Critical Damage</color> by <color=white>20%</color>.";
                else if (key.Contains("Destruction_Crit")) desc = "Increases <color=#ffdd80>Critical Chance</color> by <color=white>10%</color>.";

                else if (key.Contains("Life_HP")) desc = "Increases <color=#ffdd80>Max Health</color> by <color=white>100</color>.";
                else if (key.Contains("Life_Regen")) desc = "Increases <color=#ffdd80>Health Regen</color> by <color=white>5</color>.";
                else if (key.Contains("Life_Armor")) desc = "Increases <color=#ffdd80>Armor</color> by <color=white>10</color>.";
                else if (key.Contains("Life_MoveSpeed")) desc = "Increases <color=#ffdd80>Move Speed</color> by <color=white>5%</color>.";
                else if (key.Contains("Life_HPPct")) desc = "Increases <color=#ffdd80>Max Health</color> by <color=white>10%</color>.";

                else if (key.Contains("Imagination_AP")) desc = "Increases <color=#ffdd80>Ability Power</color> by <color=white>20</color>.";
                else if (key.Contains("Imagination_Haste")) desc = "Increases <color=#ffdd80>Ability Haste</color> by <color=white>10</color>.";
                else if (key.Contains("Imagination_CritChance")) desc = "Increases <color=#ffdd80>Critical Chance</color> by <color=white>10%</color>.";
                else if (key.Contains("Imagination_AttackSpeed")) desc = "Increases <color=#ffdd80>Attack Speed</color> by <color=white>10%</color>.";
                else if (key.Contains("Imagination_APPct")) desc = "Increases <color=#ffdd80>Ability Power</color> by <color=white>10%</color>.";

                else if (key.Contains("Flexible_MS")) desc = "Increases <color=#ffdd80>Move Speed</color> by <color=white>5%</color>.";
                else if (key.Contains("Flexible_Range")) desc = "Increases <color=#ffdd80>Attack Range</color> by <color=white>10%</color>.";
            }

            if (desc != null)
            {
                __result = new List<LocaleNode>
                {
                    new LocaleNode
                    {
                        type = LocaleNodeType.Text,
                        textData = desc
                    }
                };
                return false;
            }

            return true;
        }

        public static bool Localization_Prefix(string key, ref string __result)
        {
            if (string.IsNullOrEmpty(key)) return true;

            // Special handling for Memory Stars (Flexible)
            if (key.Contains("Star_MasterYi_AlphaStrike"))
            {
                if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Alpha Strike Mastery";
                else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Enhances <color=#ffdd80>Alpha Strike</color>.";
                else if (key.EndsWith("lore") || key.EndsWith("Lore")) __result = "";
                else return true;
                return false;
            }
            if (key.Contains("Star_MasterYi_Highlander"))
            {
                if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Highlander Mastery";
                else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Enhances <color=#ffdd80>Highlander</color>.";
                else if (key.EndsWith("lore") || key.EndsWith("Lore")) __result = "";
                else return true;
                return false;
            }
            if (key.Contains("Star_MasterYi_DoubleStrike"))
            {
                if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Double Strike Mastery";
                else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Enhances <color=#ffdd80>Double Strike</color>.";
                else if (key.EndsWith("lore") || key.EndsWith("Lore")) __result = "";
                else return true;
                return false;
            }

            // Handle "stars.!StarName.name" or "stars.StarName.name" or just "StarName.name"
            if (key.Contains("Star_MasterYi_"))
            {
                // Direct matching for known keys to avoid parsing issues
                if (key.Contains("Destruction_AS"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Flow of Combat";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Attack Speed</color> by <color=white>15%</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Destruction_ADPct"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Style";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Attack Damage</color> by <color=white>10%</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Destruction_AD"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Blade Training";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Attack Damage</color> by <color=white>10</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Destruction_CritDmg"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Lethal Precision";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Critical Damage</color> by <color=white>20%</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Destruction_Crit"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Focused Strike";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Critical Chance</color> by <color=white>10%</color>.";
                    else return true;
                    return false;
                }

                if (key.Contains("Life_HP"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Meditative Body";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Max Health</color> by <color=white>100</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Life_Regen"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Rejuvenation";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Health Regen</color> by <color=white>5</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Life_Armor"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Hardened Skin";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Armor</color> by <color=white>10</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Life_Tenacity"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Unstoppable Mind";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Tenacity</color> by <color=white>10%</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Life_HPPct"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Enduring Spirit";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Max Health</color> by <color=white>10%</color>.";
                    else return true;
                    return false;
                }

                if (key.Contains("Imagination_AP"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Mental Sharpness";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Ability Power</color> by <color=white>20</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Imagination_Haste"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Quick Thinking";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Ability Haste</color> by <color=white>10</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Imagination_Mana"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Deep Reserves";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Max Mana</color> by <color=white>100</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Imagination_ManaRegen"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Inner Peace";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Mana Regen</color> by <color=white>5</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Imagination_APPct"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Awakened Power";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Ability Power</color> by <color=white>10%</color>.";
                    else return true;
                    return false;
                }

                if (key.Contains("Flexible_MS"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Agility";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Move Speed</color> by <color=white>5%</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Flexible_Range"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Reach";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Attack Range</color> by <color=white>50</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Flexible_MSFlat"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Swiftness";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Move Speed</color> by <color=white>20</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Flexible_CDR"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Flow";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Reduces <color=#ffdd80>Cooldowns</color> by <color=white>5%</color>.";
                    else return true;
                    return false;
                }
                if (key.Contains("Flexible_AS"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Alacrity";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases <color=#ffdd80>Attack Speed</color> by <color=white>10%</color>.";
                    else return true;
                    return false;
                }

                if (key.Contains("AlphaStrike"))
                {
                    if (key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Alpha Strike Mastery";
                    else if (key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "This star requires a specific Memory: <color=#ffdd80>Alpha Strike</color>\n\nCasting <color=#ffdd80>Alpha Strike</color> makes you untargetable for 0.5s longer.";
                    else return true;
                    return false;
                }
                if (key.Contains("Highlander"))
                {
                    if (key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Highlander Mastery";
                    else if (key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "This star requires a specific Memory: <color=#ffdd80>Highlander</color>\n\nCasting <color=#ffdd80>Highlander</color> extends its duration by 2s on takedown.";
                    else return true;
                    return false;
                }
                if (key.Contains("DoubleStrike"))
                {
                    if (key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Double Strike Mastery";
                    else if (key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "This star requires a specific Memory: <color=#ffdd80>Double Strike</color>\n\n<color=#ffdd80>Double Strike</color> deals 20% more damage.";
                    else return true;
                    return false;
                }

                // Fallback for other keys
                __result = key.Replace("stars.!", "").Replace("stars.", "").Replace(".name", "").Replace("_", " ");
                return false;
            }



            // Exact match fallback for the reported issue
            if (key == "skills.!Q_AlphaStrike[0].name") { __result = "Alpha Strike"; return false; }
            if (key == "skills.!Q_AlphaStrike[0].desc") { __result = "Master Yi moves so fast he becomes untargetable, striking multiple enemies."; return false; }

            // Handle Skill Names and Descriptions
            if (key.Contains("Q_AlphaStrike"))
            {
                if (key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Alpha Strike"; return false; }
                if (key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Master Yi moves so fast he becomes untargetable, striking multiple enemies."; return false; }
            }
            if (key.Contains("R_Highlander"))
            {
                if (key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Highlander"; return false; }
                if (key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Master Yi channels the art of Wuju to move and attack with incredible speed."; return false; }
            }
            if (key.Contains("P_DoubleStrike"))
            {
                if (key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Double Strike"; return false; }
                if (key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Every few attacks, Master Yi strikes twice."; return false; }
            }
            if (key.Contains("W_Meditate"))
            {
                if (key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Meditate"; return false; }
                if (key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Master Yi channels, restoring Health and reducing incoming damage."; return false; }
            }
            if (key.Contains("E_WujuStyle"))
            {
                if (key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Wuju Style"; return false; }
                if (key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Empowers attacks with true damage."; return false; }
            }
            if (key.Contains("Flash"))
            {
                if (key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Flash"; return false; }
                if (key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) { __result = "Teleport a short distance toward your cursor."; return false; }
            }

            if (key.Contains("MasterYi"))
            {
                if (key.EndsWith("Name")) __result = "Master Yi";
                else if (key.EndsWith("Subtitle")) __result = "The Wuju Bladesman";
                else if (key.EndsWith("Description")) __result = "Master Yi has tempered his body and sharpened his mind, so that thought and action have become almost as one. Though he chooses to enter into violence only as a last resort, the grace and speed of his blade ensures resolution is always swift. As one of the last living practitioners of the Ionian art of Wuju, Yi has devoted his life to continuing the legacy of his people—scrutinizing potential new disciples with the Seven Lenses of Insight to identify the most worthy among them.";
                else if (key.EndsWith("Story")) __result = "Master Yi has tempered his body and sharpened his mind, so that thought and action have become almost as one. Though he chooses to enter into violence only as a last resort, the grace and speed of his blade ensures resolution is always swift. As one of the last living practitioners of the Ionian art of Wuju, Yi has devoted his life to continuing the legacy of his people—scrutinizing potential new disciples with the Seven Lenses of Insight to identify the most worthy among them.";
                else if (key.EndsWith("Class")) __result = "Melee Attacker";
                else if (key.EndsWith("Difficulty")) __result = "Easy";

                // Star Items
                else if (key.Contains("Star_MasterYi_AlphaStrike") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Alpha Strike Memory";
                else if (key.Contains("Star_MasterYi_AlphaStrike") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Master Yi moves so fast he becomes untargetable, striking multiple enemies.";
                else if (key.Contains("Star_MasterYi_Highlander") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Highlander Memory";
                else if (key.Contains("Star_MasterYi_Highlander") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Master Yi channels the art of Wuju to move and attack with incredible speed.";
                else if (key.Contains("Star_MasterYi_DoubleStrike") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Double Strike Memory";
                else if (key.Contains("Star_MasterYi_DoubleStrike") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Every few attacks, Master Yi strikes twice.";

                // Stat Stars (Destruction)
                else if (key.Contains("Star_MasterYi_Destruction_AS") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Speed";
                else if (key.Contains("Star_MasterYi_Destruction_AS") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Attack Speed by 15%.";
                else if (key.Contains("Star_MasterYi_Destruction_AD") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Power";
                else if (key.Contains("Star_MasterYi_Destruction_AD") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Attack Damage by 10.";
                else if (key.Contains("Star_MasterYi_Destruction_Crit") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Precision";
                else if (key.Contains("Star_MasterYi_Destruction_Crit") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Critical Chance by 10%.";
                else if (key.Contains("Star_MasterYi_Destruction_CritDmg") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Lethality";
                else if (key.Contains("Star_MasterYi_Destruction_CritDmg") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Critical Damage by 20%.";
                else if (key.Contains("Star_MasterYi_Destruction_ADPct") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Strength";
                else if (key.Contains("Star_MasterYi_Destruction_ADPct") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Attack Damage by 10%.";

                // Stat Stars (Life)
                else if (key.Contains("Star_MasterYi_Life_HP") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Vitality";
                else if (key.Contains("Star_MasterYi_Life_HP") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Max Health by 100.";
                else if (key.Contains("Star_MasterYi_Life_Regen") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Recovery";
                else if (key.Contains("Star_MasterYi_Life_Regen") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Health Regen by 5.";
                else if (key.Contains("Star_MasterYi_Life_Armor") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Resilience";
                else if (key.Contains("Star_MasterYi_Life_Armor") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Armor by 10.";
                else if (key.Contains("Star_MasterYi_Life_Tenacity") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Focus";
                else if (key.Contains("Star_MasterYi_Life_Tenacity") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Tenacity by 10%.";
                else if (key.Contains("Star_MasterYi_Life_HPPct") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Endurance";
                else if (key.Contains("Star_MasterYi_Life_HPPct") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Max Health by 10%.";

                // Stat Stars (Imagination)
                else if (key.Contains("Star_MasterYi_Imagination_AP") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Mind";
                else if (key.Contains("Star_MasterYi_Imagination_AP") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Ability Power by 20.";
                else if (key.Contains("Star_MasterYi_Imagination_Haste") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Haste";
                else if (key.Contains("Star_MasterYi_Imagination_Haste") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Ability Haste by 10.";
                else if (key.Contains("Star_MasterYi_Imagination_Mana") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Spirit";
                else if (key.Contains("Star_MasterYi_Imagination_Mana") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Max Mana by 100.";
                else if (key.Contains("Star_MasterYi_Imagination_ManaRegen") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Clarity";
                else if (key.Contains("Star_MasterYi_Imagination_ManaRegen") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Mana Regen by 5.";
                else if (key.Contains("Star_MasterYi_Imagination_APPct") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Wisdom";
                else if (key.Contains("Star_MasterYi_Imagination_APPct") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Ability Power by 10%.";

                // Stat Stars (Flexible)
                else if (key.Contains("Star_MasterYi_Flexible_MS") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Agility";
                else if (key.Contains("Star_MasterYi_Flexible_MS") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Move Speed by 5%.";
                else if (key.Contains("Star_MasterYi_Flexible_Range") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Reach";
                else if (key.Contains("Star_MasterYi_Flexible_Range") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Attack Range by 50.";
                else if (key.Contains("Star_MasterYi_Flexible_MSFlat") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Swiftness";
                else if (key.Contains("Star_MasterYi_Flexible_MSFlat") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Move Speed by 20.";
                else if (key.Contains("Star_MasterYi_Flexible_CDR") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Flow";
                else if (key.Contains("Star_MasterYi_Flexible_CDR") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Reduces Cooldowns by 5%.";
                else if (key.Contains("Star_MasterYi_Flexible_AS") && key.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Wuju Alacrity";
                else if (key.Contains("Star_MasterYi_Flexible_AS") && key.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) __result = "Increases Attack Speed by 10%.";

                else __result = key.Replace("ui.!Hero_", "").Replace("_", " ");
                return false;
            }
            return true;
        }

        public static bool GetSkillName_Prefix(string key, int configIndex, ref string __result)
        {
            if (string.IsNullOrEmpty(key)) return true;

            if (key.Contains("Q_AlphaStrike")) { __result = "Alpha Strike"; return false; }
            if (key.Contains("R_Highlander")) { __result = "Highlander"; return false; }
            if (key.Contains("P_DoubleStrike")) { __result = "Double Strike"; return false; }
            if (key.Contains("W_Meditate")) { __result = "Meditate"; return false; }
            if (key.Contains("E_WujuStyle")) { __result = "Wuju Style"; return false; }
            if (key.Contains("Flash")) { __result = "Flash"; return false; }

            return true;
        }

        public static bool GetSkillDescription_Prefix(string key, int configIndex, ref List<LocaleNode> __result)
        {
            if (string.IsNullOrEmpty(key)) return true;

            string desc = null;
            if (key.Contains("Q_AlphaStrike")) desc = "Master Yi moves so fast he becomes untargetable, striking multiple enemies.";
            else if (key.Contains("R_Highlander")) desc = "Master Yi channels the art of Wuju to move and attack with incredible speed.";
            else if (key.Contains("P_DoubleStrike")) desc = "Every few attacks, Master Yi strikes twice.";
            else if (key.Contains("W_Meditate")) desc = "Master Yi channels, restoring Health and reducing incoming damage.";
            else if (key.Contains("E_WujuStyle")) desc = "Empowers attacks with true damage.";
            else if (key.Contains("Flash")) desc = "Teleport a short distance toward your cursor.";

            if (desc != null)
            {
                __result = new List<LocaleNode>
                {
                    new LocaleNode
                    {
                        type = LocaleNodeType.Text,
                        textData = desc
                    }
                };
                return false;
            }

            return true;
        }

        public static bool HeroLoadoutData_Validate_Imp_Prefix(string heroType, ref bool __result)
        {
            if (heroType == "Hero_MasterYi")
            {
                __result = true; // Always valid for Master Yi to prevent crash
                return false;
            }
            return true;
        }

        /*
        public static bool Constellations_OnEnable_Prefix(MonoBehaviour __instance)
        {
            if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
            {
                __instance.gameObject.SetActive(false); // Hide the panel completely
                return false; 
            }
            return true;
        }
        */

        public static bool StarCount_Refresh_Prefix(MonoBehaviour __instance)
        {
            if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
            {
                return false;
            }
            return true;
        }

        public static bool StarDecoration_OnHeroChanged_Prefix(MonoBehaviour __instance)
        {
            if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
            {
                return false;
            }
            return true;
        }

        public static bool SkillSlot_OnLoadoutChanged_Prefix(MonoBehaviour __instance)
        {
            if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
            {
                return false;
            }
            return true;
        }


        public static bool StarList_SelectedStar_Prefix(MonoBehaviour __instance, ref object __result)
        {
            if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
            {
                __result = null; // Return null or handle gracefully
                return false;
            }
            return true;
        }

        public static bool StarSlot_Setup_Prefix(MonoBehaviour __instance, int i, object t)
        {
            if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
            {
                return false;
            }
            return true;
        }

        public static bool StarList_Refresh_Prefix(MonoBehaviour __instance)
        {
            if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
            {
                return false;
            }
            return true;
        }

        public static bool StarDetails_UpdateDetails_Prefix(MonoBehaviour __instance)
        {
            if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
            {
                return false;
            }
            return true;
        }

        public static bool SkillsSlot_Refresh_Prefix(MonoBehaviour __instance)
        {
            if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
            {
                return false;
            }
            return true;
        }

        public static bool Entity_Property_Prefix(Entity __instance, MethodBase __originalMethod, ref object __result)
        {
            if (__instance is Hero_MasterYi)
            {
                string propName = __originalMethod.Name.Replace("get_", "");
                if (propName == "Status")
                {
                    var comp = __instance.GetComponent<EntityStatus>();
                    if (comp == null) comp = __instance.gameObject.AddComponent<EntityStatus>();
                    __result = comp;
                    return false;
                }
                if (propName == "Skill")
                {
                    var comp = __instance.GetComponent<HeroSkill>();
                    if (comp == null) comp = __instance.gameObject.AddComponent<HeroSkill>();
                    __result = comp;
                    return false;
                }
                if (propName == "Ability")
                {
                    var comp = __instance.GetComponent<EntityAbility>();
                    if (comp == null) comp = __instance.gameObject.AddComponent<EntityAbility>();
                    __result = comp;
                    return false;
                }
                if (propName == "Control")
                {
                    var comp = __instance.GetComponent<EntityControl>();
                    if (comp == null) comp = __instance.gameObject.AddComponent<EntityControl>();
                    __result = comp;
                    return false;
                }
                if (propName == "Visual")
                {
                    var comp = __instance.GetComponent<EntityVisual>();
                    if (comp == null) comp = __instance.gameObject.AddComponent<EntityVisual>();
                    __result = comp;
                    return false;
                }
            }
            return true;
        }

        public static bool GetByType_Prefix(Type type, ResourceLoadSettings settings, ref UnityEngine.Object __result)
        {
            if (type == typeof(Hero_MasterYi))
            {
                if (HeroPrefab != null)
                {
                    __result = HeroPrefab.GetComponent<Hero_MasterYi>();
                    return false;
                }
            }
            return true;
        }

        private static void RegisterAbilityInstance<T>(string name) where T : AbilityInstance
        {
            GameObject prefab = new GameObject(name);
            GameObject.DontDestroyOnLoad(prefab);
            prefab.SetActive(false);
            var comp = prefab.AddComponent<T>();
            RegisterObject(comp, name);
        }

        private static void InjectIntoAllHeroes(Type heroType)
        {
            FieldInfo allHeroesField = typeof(Dew).GetField("_allHeroes", BindingFlags.Static | BindingFlags.NonPublic);
            if (allHeroesField != null)
            {
                var list = allHeroesField.GetValue(null) as List<Type>;
                if (list == null)
                {
                    var _ = Dew.allHeroes;
                    list = allHeroesField.GetValue(null) as List<Type>;
                }

                if (list != null && !list.Contains(heroType))
                {
                    list.Add(heroType);
                }
            }
        }

        private static void InjectStarType(Type starType)
        {
            FieldInfo allStarsField = typeof(Dew).GetField("_allStarTypes", BindingFlags.Static | BindingFlags.NonPublic);
            if (allStarsField != null)
            {
                var list = allStarsField.GetValue(null) as List<Type>;
                if (list == null)
                {
                    var _ = Dew.allStarTypes;
                    list = allStarsField.GetValue(null) as List<Type>;
                }

                if (list != null && !list.Contains(starType))
                {
                    list.Add(starType);
                }
            }
        }

        private static T RegisterSkill<T>(string name) where T : SkillTrigger
        {
            GameObject skillPrefab = new GameObject(name);
            GameObject.DontDestroyOnLoad(skillPrefab);
            skillPrefab.SetActive(false);
            var comp = skillPrefab.AddComponent<T>();
            RegisterObject(comp, name);
            return comp;
        }

        private static void RegisterMemory<T>(string name) where T : DewHeroStarItemOld
        {
            RegisterType(typeof(T), name);
        }

        private static void RegisterStar<T>(string name) where T : StarEffect
        {
            GameObject prefab = new GameObject(name);
            GameObject.DontDestroyOnLoad(prefab);
            prefab.SetActive(false);
            var comp = prefab.AddComponent<T>();

            // Manually set type based on name because Awake() is not called on inactive objects
            if (name.Contains("Destruction")) comp.type = StarType.Destruction;
            else if (name.Contains("Life")) comp.type = StarType.Life;
            else if (name.Contains("Imagination")) comp.type = StarType.Imagination;
            else if (name.Contains("Flexible")) comp.type = StarType.Flexible;
            else if (name.Contains("AlphaStrike") || name.Contains("Highlander") || name.Contains("DoubleStrike")) comp.type = StarType.Flexible;

            RegisterObject(comp, name);
        }

        private static void RegisterType(Type type, string name)
        {
            var db = DewResources.database;
            if (db == null) return;

            string guid = System.Guid.NewGuid().ToString();

            if (db.typeNameToType.ContainsKey(name))
                db.typeNameToType[name] = type;
            else
                db.typeNameToType.Add(name, type);

            if (db.typeToGuid.ContainsKey(type))
                db.typeToGuid[type] = guid;
            else
                db.typeToGuid.Add(type, guid);

            if (db.nameToGuid.ContainsKey(name))
                db.nameToGuid[name] = guid;
            else
                db.nameToGuid.Add(name, guid);
        }

        private static void RegisterObject(UnityEngine.Object obj, string name)
        {
            var db = DewResources.database;
            if (db == null) return;

            Type type = obj.GetType();
            string guid = System.Guid.NewGuid().ToString();

            if (name == "Hero_MasterYi")
            {
                MasterYiGuid = guid;
            }

            if (db.typeNameToType.ContainsKey(name))
                db.typeNameToType[name] = type;
            else
                db.typeNameToType.Add(name, type);

            if (db.typeToGuid.ContainsKey(type))
                db.typeToGuid[type] = guid;
            else
                db.typeToGuid.Add(type, guid);

            if (db.nameToGuid.ContainsKey(name))
                db.nameToGuid[name] = guid;
            else
                db.nameToGuid.Add(name, guid);

            // Also register in objectToGuidFallback for robustness
            if (db.objectToGuidFallback != null)
            {
                if (db.objectToGuidFallback.ContainsKey(obj))
                    db.objectToGuidFallback[obj] = guid;
                else
                    db.objectToGuidFallback.Add(obj, guid);
            }

            DewResources_Load_Patch.RegisterCustomResource(guid, obj);
            Debug.Log($"[MasterYi] Registered {name} with GUID {guid}");

            // Register NetworkIdentity if present
            RegisterNetworkIdentity(obj, guid);
        }

        private static void RegisterNetworkIdentity(UnityEngine.Object obj, string guid)
        {
            if (obj is Component comp)
            {
                var ni = comp.GetComponent<NetworkIdentity>();
                if (ni != null)
                {
                    // Generate AssetId from GUID
                    // Use a stable hash if possible, but GetHashCode is okay for runtime
                    uint assetId = (uint)guid.GetHashCode();
                    
                    // Set AssetId on NetworkIdentity
                    // Try field first (Mirror usually uses a field)
                    var assetIdField = typeof(NetworkIdentity).GetField("assetId", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (assetIdField == null)
                    {
                        // Try backing field
                        assetIdField = typeof(NetworkIdentity).GetField("<assetId>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
                    }

                    if (assetIdField != null)
                    {
                        assetIdField.SetValue(ni, assetId);
                    }
                    else
                    {
                        // Try property
                        var assetIdProp = typeof(NetworkIdentity).GetProperty("assetId", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        if (assetIdProp != null && assetIdProp.CanWrite)
                        {
                            assetIdProp.SetValue(ni, assetId);
                        }
                        else
                        {
                            Debug.LogWarning($"[MasterYi] Could not find assetId field/property on NetworkIdentity for {obj.name}");
                        }
                    }

                    // Register in DewResources
                    var db = DewResources.database;
                    if (db != null)
                    {
                        if (db.netObjectAssetIdToGuid.ContainsKey(assetId))
                            db.netObjectAssetIdToGuid[assetId] = guid;
                        else
                            db.netObjectAssetIdToGuid.Add(assetId, guid);
                        
                        Debug.Log($"[MasterYi] Registered NetworkIdentity for {obj.name} with AssetId {assetId}");
                    }

                    // Register Spawn Handler (Critical for Client Spawning and avoiding NRE?)
                    // Note: NetworkClient.RegisterSpawnHandler is static and can be called anytime.
                    try
                    {
                        NetworkClient.RegisterSpawnHandler(assetId, MasterYiSpawnHandler, MasterYiUnspawnHandler);
                        Debug.Log($"[MasterYi] Registered SpawnHandler for AssetId {assetId}");
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[MasterYi] Failed to register SpawnHandler: {e}");
                    }
                }
            }
        }

        public static GameObject MasterYiSpawnHandler(SpawnMessage msg)
        {
            try 
            {
                GameObject prefab = DewResources.GetNetworkedPrefab(msg.assetId);
                if (prefab == null)
                {
                    Debug.LogError($"[MasterYi] SpawnHandler: Failed to find prefab for assetId {msg.assetId}");
                    return null;
                }
                var obj = SpawnManager.Create(prefab, msg.position, msg.rotation);
                
                // CRITICAL: Ensure object is active so Awake() runs and NetworkIdentity initializes
                if (obj != null && !obj.activeSelf)
                {
                    // Debug.Log($"[MasterYi] SpawnHandler: Activating spawned object {obj.name}");
                    obj.SetActive(true);
                }
                
                return obj;
            }
            catch (Exception e)
            {
                Debug.LogError($"[MasterYi] SpawnHandler Exception: {e}");
                return null;
            }
        }

        public static void MasterYiUnspawnHandler(GameObject spawned)
        {
            SpawnManager.Destroy(spawned);
        }
    }

    // DEBUG PATCH: NetworkIdentity.OnStartServer NRE
    // PATCH: EntityControl.ShouldDisableAgent - Prevent NavMeshAgent from enabling at (0,0,0)
    [HarmonyPatch(typeof(EntityControl), "ShouldDisableAgent")]
    public static class EntityControl_ShouldDisableAgent_Patch
    {
        public static void Postfix(EntityControl __instance, ref bool __result)
        {
            // If this is Master Yi and it's at (0,0,0), force disable the agent
            // to prevent NavMesh crashes while waiting for the room to load.
            // This allows the object to be ACTIVE (so Mirror works) but the Agent to be DISABLED (so NavMesh doesn't crash).
            if (__instance.gameObject.name.Contains("MasterYi") && __instance.transform.position.sqrMagnitude < 0.1f)
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(NetworkIdentity), "OnStartServer")]
    public static class NetworkIdentity_OnStartServer_Patch
    {
        public static void Prefix(NetworkIdentity __instance)
        {
            // Just logging for debug
            if (__instance != null && (__instance.gameObject.name == "Hero_MasterYi" || __instance.gameObject.name == "Hero_MasterYi(Clone)"))
            {
                if (!__instance.gameObject.activeSelf)
                {
                    Debug.LogWarning($"[MasterYi] OnStartServer called on INACTIVE object. This might cause Mirror issues. Activating now...");
                    __instance.gameObject.SetActive(true);
                }
            }
        }
    }

    // PATCH: Actor.PrepareAndSpawn - Ensure activation
    [HarmonyPatch(typeof(Actor), "PrepareAndSpawn")]
    public static class Actor_PrepareAndSpawn_Patch
    {
        public static void Prefix(Actor __instance)
        {
            if (__instance.gameObject.name == "Hero_MasterYi" || __instance.gameObject.name == "Hero_MasterYi(Clone)")
            {
                Debug.Log($"[MasterYi] Actor.PrepareAndSpawn: Ensuring object is ACTIVE for Mirror initialization. InstanceID: {__instance.GetInstanceID()}");
                
                if (!__instance.gameObject.activeSelf)
                {
                    __instance.gameObject.SetActive(true);
                }

                // FIX: Force Network_isActive to true to prevent OnStartClient from destroying it
                // Access private field _isActive via reflection or property if available
                try 
                {
                    var isActiveField = typeof(Actor).GetField("_isActive", BindingFlags.NonPublic | BindingFlags.Instance);
                    if (isActiveField != null)
                    {
                        isActiveField.SetValue(__instance, true);
                        Debug.Log($"[MasterYi] Forced _isActive = true for InstanceID: {__instance.GetInstanceID()}");
                    }
                }
                catch (Exception ex) { Debug.LogError($"[MasterYi] Failed to set _isActive: {ex}"); }
            }
        }
    }

    // DEBUG PATCH: PlayGameManager Loop Diagnosis
    [HarmonyPatch(typeof(PlayGameManager), "SpawnHero")]
    public static class PlayGameManager_SpawnHero_Patch
    {
        public static void Prefix(DewPlayer player, Hero hero)
        {
            Debug.Log($"[MasterYi] PlayGameManager.SpawnHero called for player: {player?.name ?? "null"}, Hero: {hero?.name ?? "null"}");
        }
    }

    [HarmonyPatch(typeof(PlayGameManager), "OnLateStartServer")]
    public static class PlayGameManager_OnLateStartServer_Patch
    {
        public static void Prefix()
        {
            Debug.Log($"[MasterYi] PlayGameManager.OnLateStartServer called. LobbyPlayers: {DewPlayer.lobbyPlayers.Count}");
        }
    }

    [HarmonyPatch(typeof(PlayGameManager), "LoadNextZone")]
    public static class PlayGameManager_LoadNextZone_Patch
    {
        public static void Prefix()
        {
            Debug.Log("[MasterYi] PlayGameManager.LoadNextZone called");
        }
    }

    // PATCH: Actor.OnDestroyActor - Debug destruction
    [HarmonyPatch(typeof(Actor), "OnDestroyActor")]
    public static class Actor_OnDestroyActor_Patch
    {
        public static void Prefix(Actor __instance)
        {
            if (__instance.gameObject.name == "Hero_MasterYi" || __instance.gameObject.name == "Hero_MasterYi(Clone)")
            {
                Debug.LogWarning($"[MasterYi] Actor.OnDestroyActor called! InstanceID: {__instance.GetInstanceID()}");
                Debug.LogWarning($"[MasterYi] Destruction StackTrace: {Environment.StackTrace}");
            }
        }
    }

    [HarmonyPatch(typeof(DewResources), "GetGuidOfAsset")]
    public static class DewResources_GetGuidOfAsset_Patch
    {
        public static bool Prefix(UnityEngine.Object obj, ref string __result)
        {
            if (obj != null)
            {
                // Check custom resources first
                var guid = DewResources_Load_Patch.GetGuidByObject(obj);
                if (guid != null)
                {
                    // Debug.Log($"[MasterYi] GetGuidOfAsset found custom GUID for {obj.name}: {guid}");
                    __result = guid;
                    return false;
                }

                if (obj.name == "Hero_MasterYi" || obj is Hero_MasterYi)
                {
                    if (!string.IsNullOrEmpty(MasterYiDefinition.MasterYiGuid))
                    {
                        __result = MasterYiDefinition.MasterYiGuid;
                        return false;
                    }
                }
                if (MasterYiDefinition.HeroPrefab != null && obj == MasterYiDefinition.HeroPrefab)
                {
                    if (!string.IsNullOrEmpty(MasterYiDefinition.MasterYiGuid))
                    {
                        __result = MasterYiDefinition.MasterYiGuid;
                        return false;
                    }
                }
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(DewResources), "TryGetGuidOfAsset")]
    public static class DewResources_TryGetGuidOfAsset_Patch
    {
        public static bool Prefix(UnityEngine.Object obj, ref string guid, ref bool __result)
        {
            if (obj != null)
            {
                var customGuid = DewResources_Load_Patch.GetGuidByObject(obj);
                if (customGuid != null)
                {
                    guid = customGuid;
                    __result = true;
                    return false;
                }
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(UI_Lobby_HeroList), "Start")]
    public static class UI_Lobby_HeroList_Start_Patch
    {
        public static void Postfix(UI_Lobby_HeroList __instance)
        {
            // Ensure Master Yi is registered if missing
            if (MasterYiDefinition.HeroPrefab == null)
            {
                MasterYiDefinition.Register();
            }

            System.Collections.IList items = null;
            var field = typeof(UI_Lobby_HeroList).GetField("_items", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                field = typeof(UI_Lobby_HeroList).GetField("items", BindingFlags.Instance | BindingFlags.Public);
            }

            if (field != null)
            {
                items = field.GetValue(__instance) as System.Collections.IList;
            }

            bool found = false;
            if (items != null)
            {
                foreach (var item in items)
                {
                    var uiItem = item as UI_Lobby_HeroList_Item;
                    if (uiItem != null && (uiItem.name.Contains("MasterYi") || (uiItem.hero.asset != null && uiItem.hero.asset is Hero_MasterYi)))
                    {
                        found = true;
                        break;
                    }
                }
            }

            if (!found && MasterYiDefinition.HeroPrefab != null)
            {
                var heroComp = MasterYiDefinition.HeroPrefab.GetComponent<Hero_MasterYi>();
                if (heroComp != null)
                {
                    if (!DewSave.profileMain.heroes.ContainsKey("Hero_MasterYi"))
                    {
                        DewSave.profileMain.heroes.Add("Hero_MasterYi", new DewProfile.UnlockData
                        {
                            status = UnlockStatus.Complete,
                            isNewHeroOrHeroSkill = true,
                            didReadMemory = true
                        });
                    }

                    UI_Lobby_HeroList_Item item = UnityEngine.Object.Instantiate(__instance.itemPrefab, __instance.parentTransform);
                    item.name = "UI_Item_Hero_MasterYi";

                    AssetRef<Hero> refHero = new AssetRef<Hero>();
                    try
                    {
                        refHero.asset = heroComp;
                        refHero.guid = MasterYiDefinition.MasterYiGuid;
                    }
                    catch { }

                    item.hero = refHero;

                    if (items != null) items.Add(item);
                }
            }
        }
    }

    [HarmonyPatch(typeof(UI_Lobby_HeroList_Item), "Start")]
    public static class UI_Lobby_HeroList_Item_Start_Patch
    {
        public static bool Prefix(UI_Lobby_HeroList_Item __instance)
        {
            if (__instance.hero.asset == null)
            {
                return false;
            }

            string heroName = __instance.hero.asset.GetType().Name;
            if (heroName == "Hero_MasterYi")
            {
                if (DewSave.profileMain != null && DewSave.profileMain.heroes != null)
                {
                    if (!DewSave.profileMain.heroes.ContainsKey(heroName))
                    {
                        DewSave.profileMain.heroes.Add(heroName, new DewProfile.UnlockData
                        {
                            status = UnlockStatus.Complete,
                            isNewHeroOrHeroSkill = true,
                            didReadMemory = true
                        });
                    }
                }
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(DewResources), "Load", new Type[] { typeof(string), typeof(ResourceLoadSettings) })]
    public static class DewResources_Load_Patch
    {
        private static Dictionary<string, UnityEngine.Object> _customResources = new Dictionary<string, UnityEngine.Object>();

        public static void RegisterCustomResource(string guid, UnityEngine.Object obj)
        {
            if (!_customResources.ContainsKey(guid))
                _customResources.Add(guid, obj);
            else
                _customResources[guid] = obj;
        }

        public static string GetGuidByObject(UnityEngine.Object obj)
        {
            foreach (var kvp in _customResources)
            {
                if (kvp.Value == obj) return kvp.Key;
            }
            return null;
        }

        public static bool Prefix(string guid, ResourceLoadSettings settings, ref UnityEngine.Object __result)
        {
            if (_customResources.TryGetValue(guid, out var obj))
            {
                // Debug.Log($"[MasterYi] DewResources.Load found custom resource for {guid}: {obj}");
                __result = obj;
                return false;
            }

            if (guid == "Hero_MasterYi" && MasterYiDefinition.HeroPrefab != null)
            {
                __result = MasterYiDefinition.HeroPrefab.GetComponent<Hero_MasterYi>();
                return false;
            }

            // Debug.LogWarning($"[MasterYi] DewResources.Load failed to find custom resource for {guid}");
            return true;
        }
    }

    [HarmonyPatch(typeof(DewResources), "FindAllByType", new Type[] { typeof(Type), typeof(ResourceLoadSettings) })]
    public static class DewResources_FindAllByType_Patch
    {
        public static void Postfix(Type type, ResourceLoadSettings settings, ref IEnumerable<UnityEngine.Object> __result)
        {
            if (typeof(Hero).IsAssignableFrom(type))
            {
                var list = __result != null ? new List<UnityEngine.Object>(__result) : new List<UnityEngine.Object>();

                if (MasterYiDefinition.HeroPrefab != null && !list.Contains(MasterYiDefinition.HeroPrefab))
                {
                    list.Add(MasterYiDefinition.HeroPrefab);
                    __result = list;
                }
            }
        }
    }

    [HarmonyPatch(typeof(Dew), "IsStarIncludedInGame")]
    public static class Dew_IsStarIncludedInGame_Patch
    {
        public static bool Prefix(string type, ref bool __result)
        {
            if (type.Contains("Star_MasterYi"))
            {
                __result = true;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Dew), "IsHeroIncludedInGame")]
    public static class Dew_IsHeroIncludedInGame_Patch
    {
        public static bool Prefix(string type, ref bool __result)
        {
            if (type == "Hero_MasterYi")
            {
                __result = true;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Dew), "IsSkillIncludedInGame")]
    public static class Dew_IsSkillIncludedInGame_Patch
    {
        public static bool Prefix(string type, ref bool __result)
        {
            if (type.Contains("St_Q_AlphaStrike") ||
                type.Contains("St_W_Meditate") ||
                type.Contains("St_E_WujuStyle") ||
                type.Contains("St_R_Highlander") ||
                type.Contains("St_P_DoubleStrike") ||
                type.Contains("St_Flash"))
            {
                __result = true;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(HeroSkill), "GetLoadoutSkills")]
    public static class HeroSkill_GetLoadoutSkills_Patch
    {
        public static bool Prefix(HeroSkill __instance, HeroSkillLocation type, ref SkillTrigger[] __result)
        {
            // Check if the hero is Master Yi (by checking the component type or name)
            // We must check GetComponent because __instance.hero might be null on the prefab
            if ((__instance.hero != null && __instance.hero is Hero_MasterYi) ||
                __instance.GetComponent<Hero_MasterYi>() != null ||
                __instance.name.Contains("MasterYi") ||
                __instance.gameObject.name.Contains("MasterYi"))
            {
                // Debug.Log($"[MasterYi] GetLoadoutSkills called for {type}");
                __result = GetMasterYiSkills(type);
                return false;
            }
            return true;
        }

        private static SkillTrigger[] GetMasterYiSkills(HeroSkillLocation type)
        {
            string skillName = "";
            switch (type)
            {
                case HeroSkillLocation.Q: skillName = "St_Q_AlphaStrike"; break;
                case HeroSkillLocation.Movement: skillName = "St_Flash"; break;
                case HeroSkillLocation.R: skillName = "St_R_Highlander"; break;
                case HeroSkillLocation.Identity: skillName = "St_P_DoubleStrike"; break;
                case HeroSkillLocation.W: skillName = "St_W_Meditate"; break;
                case HeroSkillLocation.E: skillName = "St_E_WujuStyle"; break;
            }

            if (!string.IsNullOrEmpty(skillName))
            {
                var skill = DewResources.GetByShortTypeName<SkillTrigger>(skillName);
                if (skill != null)
                {
                    return new SkillTrigger[] { skill };
                }
                // Debug.LogError($"[MasterYi] Failed to find skill {skillName} for {type}");
            }

            // Fallback: Return Alpha Strike if nothing else found, to ensure array is never empty
            // This prevents IndexOutOfRangeException in UI_Lobby_Loadout_SkillSlot
            var fallback = DewResources.GetByShortTypeName<SkillTrigger>("St_Q_AlphaStrike");
            if (fallback != null) return new SkillTrigger[] { fallback };

            return new SkillTrigger[0];
        }

        public static void Postfix(ref SkillTrigger[] __result)
        {
            if (__result == null) __result = new SkillTrigger[0];
        }
    }

    [HarmonyPatch(typeof(DewProfile), "Validate")]
    public static class DewProfile_Validate_Patch
    {
        public static void Postfix(DewProfile __instance)
        {
            if (__instance.heroes != null)
            {
                if (!__instance.heroes.ContainsKey("Hero_MasterYi"))
                {
                    __instance.heroes.Add("Hero_MasterYi", new DewProfile.UnlockData
                    {
                        status = UnlockStatus.Complete,
                        isNewHeroOrHeroSkill = true,
                        didReadMemory = true
                    });
                }
                else
                {
                    if (__instance.heroes["Hero_MasterYi"].status == UnlockStatus.Locked)
                    {
                        __instance.heroes["Hero_MasterYi"].status = UnlockStatus.Complete;
                    }
                }
            }

            // Ensure Master Yi stars are in newStars dictionary to prevent KeyNotFoundException in UI
            if (__instance.newStars != null)
            {
                var starTypes = Assembly.GetExecutingAssembly().GetTypes()
                    .Where(t => t.IsSubclassOf(typeof(MasterYiStar)) && !t.IsAbstract);

                foreach (var t in starTypes)
                {
                    if (!__instance.newStars.ContainsKey(t.Name))
                    {
                        __instance.newStars.Add(t.Name, new DewProfile.StarData { level = 0 });
                    }
                }
            }

            if (__instance.skills != null)
            {
                string[] skills = new string[] {
                "St_Q_AlphaStrike", "St_W_Meditate", "St_E_WujuStyle", "St_R_Highlander", "St_P_DoubleStrike", "St_Flash"
            };

                foreach (var skill in skills)
                {
                    if (!__instance.skills.ContainsKey(skill))
                    {
                        __instance.skills.Add(skill, new DewProfile.UnlockData
                        {
                            status = UnlockStatus.Complete,
                            isNewHeroOrHeroSkill = true,
                            didReadMemory = true
                        });
                    }
                }
            }

            if (__instance.heroLoadouts != null)
            {
                if (!__instance.heroLoadouts.ContainsKey("Hero_MasterYi"))
                {
                    var loadouts = new List<HeroLoadoutData>();
                    for (int i = 0; i < 5; i++) loadouts.Add(CreatePopulatedLoadout());
                    __instance.heroLoadouts.Add("Hero_MasterYi", loadouts);
                }
                else
                {
                    var loadouts = __instance.heroLoadouts["Hero_MasterYi"];
                    foreach (var ld in loadouts) EnsureLoadoutPopulated(ld);
                }
            }

            if (__instance.heroEquippedAccs != null)
            {
                if (!__instance.heroEquippedAccs.ContainsKey("Hero_MasterYi"))
                {
                    __instance.heroEquippedAccs.Add("Hero_MasterYi", new List<string>());
                }
            }

            var field = typeof(DewProfile).GetField("preferredGameSettings", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                var dict = field.GetValue(__instance) as Dictionary<string, PreferredGameSettings>;
                if (dict != null)
                {
                    foreach (var kvp in dict)
                    {
                        if (kvp.Value.heroSelectedLoadoutIndex != null)
                        {
                            if (!kvp.Value.heroSelectedLoadoutIndex.ContainsKey("Hero_MasterYi"))
                            {
                                kvp.Value.heroSelectedLoadoutIndex.Add("Hero_MasterYi", 0);
                            }
                        }
                    }
                }
            }
        }

        private static HeroLoadoutData CreatePopulatedLoadout()
        {
            var ld = new HeroLoadoutData();
            EnsureLoadoutPopulated(ld);
            return ld;
        }

        private static void EnsureLoadoutPopulated(HeroLoadoutData ld)
        {
            try
            {
                // Helper to populate a list if empty or null
                List<LoadoutStarItem> EnsureList(List<LoadoutStarItem> list, int count)
                {
                    if (list == null) list = new List<LoadoutStarItem>();
                    // Ensure it has at least 'count' items
                    while (list.Count < count)
                    {
                        var item = new LoadoutStarItem();
                        // Initialize index to -1 to avoid "Equipped" status on star 0
                        var indexField = AccessTools.Field(typeof(LoadoutStarItem), "index");
                        if (indexField != null) indexField.SetValue(item, -1);
                        else
                        {
                            // Try property or other common names if field not found
                            var idxProp = AccessTools.Property(typeof(LoadoutStarItem), "index");
                            if (idxProp != null && idxProp.CanWrite) idxProp.SetValue(item, -1);
                        }
                        list.Add(item);
                    }
                    return list;
                }

                ld.cDestruction = EnsureList(ld.cDestruction, 7);
                ld.cLife = EnsureList(ld.cLife, 3);
                ld.cImagination = EnsureList(ld.cImagination, 4);
                ld.cFlexible = EnsureList(ld.cFlexible, 5);
            }
            catch { }
        }
    }

    // Removed old Localization Patch class as we now use manual patching in Register()
    // [HarmonyPatch(typeof(DewLocalization), "GetUIValue")] ...

    [HarmonyPatch(typeof(DewPlayer), "CmdSetHeroType")]
    public static class DewPlayer_CmdSetHeroType_Patch
    {
        public static void Prefix(string newType)
        {
            if (newType == "Hero_MasterYi")
            {
                if (DewSave.profileMain == null) return;

                // Ensure it exists in Profile
                if (DewSave.profileMain.heroes != null && !DewSave.profileMain.heroes.ContainsKey(newType))
                {
                    DewSave.profileMain.heroes.Add(newType, new DewProfile.UnlockData
                    {
                        status = UnlockStatus.Complete,
                        isNewHeroOrHeroSkill = true,
                        didReadMemory = true
                    });
                }

                // Ensure it exists in Loadouts and is populated
                if (DewSave.profileMain.heroLoadouts != null)
                {
                    if (!DewSave.profileMain.heroLoadouts.ContainsKey(newType))
                    {
                        var loadouts = new List<HeroLoadoutData>();
                        for (int i = 0; i < 5; i++) loadouts.Add(CreatePopulatedLoadout());
                        DewSave.profileMain.heroLoadouts.Add(newType, loadouts);
                    }
                    else
                    {
                        // Check if existing loadouts are populated
                        var loadouts = DewSave.profileMain.heroLoadouts[newType];
                        foreach (var ld in loadouts)
                        {
                            EnsureLoadoutPopulated(ld);
                        }
                    }
                }

                // Ensure it exists in Accessories
                if (DewSave.profileMain.heroEquippedAccs != null && !DewSave.profileMain.heroEquippedAccs.ContainsKey(newType))
                {
                    DewSave.profileMain.heroEquippedAccs.Add(newType, new List<string>());
                }

                // Ensure it exists in Constellations (Fix KeyNotFoundException in StarSlot.Refresh)
                try
                {
                    var constellationsField = typeof(DewProfile).GetField("heroUnlockedStarSlots", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (constellationsField != null)
                    {
                        var dict = constellationsField.GetValue(DewSave.profileMain) as System.Collections.IDictionary;
                        if (dict != null)
                        {
                            if (!dict.Contains(newType))
                            {
                                var valueType = constellationsField.FieldType.GetGenericArguments()[1];
                                var newValue = Activator.CreateInstance(valueType);
                                PopulateUnlockedSlots(newValue, valueType);
                                dict.Add(newType, newValue);
                            }
                            else
                            {
                                // Ensure existing entry is populated
                                var value = dict[newType];
                                var valueType = constellationsField.FieldType.GetGenericArguments()[1];
                                PopulateUnlockedSlots(value, valueType);
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    // Debug.LogError("Failed to init constellations: " + e);
                }

                // Ensure it exists in Preferred Settings (Selected Loadout)
                var field = typeof(DewProfile).GetField("preferredGameSettings", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                {
                    var dict = field.GetValue(DewSave.profileMain) as Dictionary<string, PreferredGameSettings>;
                    if (dict != null)
                    {
                        foreach (var kvp in dict)
                        {
                            if (kvp.Value.heroSelectedLoadoutIndex != null)
                            {
                                if (!kvp.Value.heroSelectedLoadoutIndex.ContainsKey(newType))
                                {
                                    kvp.Value.heroSelectedLoadoutIndex.Add(newType, 0);
                                }
                            }
                        }
                    }
                }
            }
        }

        private static HeroLoadoutData CreatePopulatedLoadout()
        {
            var ld = new HeroLoadoutData();
            EnsureLoadoutPopulated(ld);
            return ld;
        }

        private static void EnsureLoadoutPopulated(HeroLoadoutData ld)
        {
            try
            {
                // Helper to populate a list if empty or null
                List<LoadoutStarItem> EnsureList(List<LoadoutStarItem> list, int count)
                {
                    if (list == null) list = new List<LoadoutStarItem>();
                    // Ensure it has at least 'count' items
                    while (list.Count < count)
                    {
                        var item = new LoadoutStarItem();
                        // Initialize index to -1 to avoid "Equipped" status on star 0
                        var indexField = AccessTools.Field(typeof(LoadoutStarItem), "index");
                        if (indexField != null) indexField.SetValue(item, -1);
                        else
                        {
                            // Try property or other common names if field not found
                            var idxProp = AccessTools.Property(typeof(LoadoutStarItem), "index");
                            if (idxProp != null && idxProp.CanWrite) idxProp.SetValue(item, -1);
                        }
                        list.Add(item);
                    }
                    return list;
                }

                ld.cDestruction = EnsureList(ld.cDestruction, 5);
                ld.cLife = EnsureList(ld.cLife, 5);
                ld.cImagination = EnsureList(ld.cImagination, 5);
                ld.cFlexible = EnsureList(ld.cFlexible, 5);
            }
            catch { }
        }

        private static void PopulateUnlockedSlots(object unlockData, Type type)
        {
            // 5 destruction stars, 5 life, 5 imagination, 5 flexible
            var config = new Dictionary<string, int>
        {
            { "addedDestruction", 5 },
            { "addedLife", 5 },
            { "addedImagination", 5 },
            { "addedFlexible", 5 }
        };

            foreach (var kvp in config)
            {
                var fieldName = kvp.Key;
                var count = kvp.Value;

                var listField = type.GetField(fieldName);
                if (listField != null)
                {
                    var list = listField.GetValue(unlockData) as System.Collections.IList;
                    if (list != null)
                    {
                        // Add indices 0 to count-1 if not present
                        for (int i = 0; i < count; i++)
                        {
                            if (!list.Contains(i)) list.Add(i);
                        }
                    }
                }
            }
        }

        [HarmonyPatch(typeof(UI_Lobby_Loadout_SkillSlot), "OnLoadoutChanged")]
        public static class UI_Lobby_Loadout_SkillSlot_OnLoadoutChanged_Patch
        {
            public static bool Prefix(UI_Lobby_Loadout_SkillSlot __instance)
            {
                if (__instance.hero.asset != null && __instance.hero.asset is Hero_MasterYi)
                {
                    try
                    {
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UI_Lobby_Loadout_SkillSlot), "UpdateHasNewStatus")]
        public static class UI_Lobby_Loadout_SkillSlot_UpdateHasNewStatus_Patch
        {
            public static bool Prefix(UI_Lobby_Loadout_SkillSlot __instance)
            {
                if (__instance.hero.asset != null && __instance.hero.asset is Hero_MasterYi)
                {
                    // Prevent KeyNotFoundException by skipping the check for Master Yi
                    if (__instance.newObject != null) __instance.newObject.SetActive(false);
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UI_Lobby_Constellations_Skills_Slot), "UpdateHasNewStatus")]
        public static class UI_Lobby_Constellations_Skills_Slot_UpdateHasNewStatus_Patch
        {
            public static bool Prefix(UI_Lobby_Constellations_Skills_Slot __instance)
            {
                // We need to access _hero private field or infer from context
                // But simpler: just try/catch the original method or skip if it's Master Yi context
                // Since we can't easily check _hero (private), we can check DewPlayer.local.selectedHeroType

                if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
                {
                    if (__instance.newObject != null) __instance.newObject.SetActive(false);
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UI_Lobby_SelectedHeroInfo_HeroStat), "OnHeroChanged")]
        public static class UI_Lobby_SelectedHeroInfo_HeroStat_OnHeroChanged_Patch
        {
            public static bool Prefix(UI_Lobby_SelectedHeroInfo_HeroStat __instance)
            {
                if (DewPlayer.local != null && DewPlayer.local.selectedHeroType == "Hero_MasterYi")
                {
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(EntityStatus), "OnLevelChanged")]
        public static class EntityStatus_OnLevelChanged_Patch
        {
            static bool Prefix(EntityStatus __instance)
            {
                // 1. Check if entity is linked
                if (__instance.entity == null)
                {
                    // If entity is missing, we can't proceed. 
                    // Skipping is safe because OnPrepare will update stats later.
                    return false;
                }

                // 2. Check if entity is fully initialized (Status component linked)
                // This prevents NRE when accessing base.entity.Status.SetHealth(...)
                if (__instance.entity.Status == null)
                {
                    return false;
                }

                return true;
            }
        }

        // PATCH: EntityControl.ShouldDisableAgent - Prevent agent enable if off-mesh
        [HarmonyPatch(typeof(EntityControl), "ShouldDisableAgent")]
        public static class EntityControl_ShouldDisableAgent_Patch
        {
            public static void Postfix(EntityControl __instance, ref bool __result)
            {
                if (__instance.entity is Hero_MasterYi)
                {
                    if (__instance.transform.position.sqrMagnitude < 0.1f)
                    {
                        __result = true; // Disable agent
                    }
                }
            }
        }

        // REVERSE PATCH: DewNetworkBehaviour.OnStart
        [HarmonyPatch(typeof(DewNetworkBehaviour), "OnStart")]
        public static class DewNetworkBehaviour_OnStart_ReversePatch
        {
            [HarmonyReversePatch]
            public static void DewNetworkBehaviourOnStart(object instance)
            {
                throw new NotImplementedException("It's a stub");
            }
        }

        // PATCH: EntityControl.LogicUpdate - Handle null agent
        [HarmonyPatch(typeof(EntityControl), "LogicUpdate")]
        public static class EntityControl_LogicUpdate_Patch
        {
            public static bool Prefix(EntityControl __instance, float dt)
            {
                // If _agent is null (because we skipped creation), we must manually handle LogicUpdate
                // to avoid NREs when accessing _agent.
                var agentField = typeof(EntityControl).GetField("_agent", BindingFlags.NonPublic | BindingFlags.Instance);
                var agent = agentField.GetValue(__instance) as NavMeshAgent;

                if (agent == null)
                {
                    // LATE INITIALIZATION: If we moved to a valid position, create the agent now!
                    if (__instance.transform.position.sqrMagnitude > 0.1f)
                    {
                        Debug.LogWarning($"[MasterYi] EntityControl.LogicUpdate: Moved to valid position {__instance.transform.position}. Creating NavMeshAgent now.");
                        
                        // Create Agent
                        var newAgent = __instance.gameObject.AddComponent<NavMeshAgent>();
                        agentField.SetValue(__instance, newAgent);
                        
                        // Initialize Agent
                        newAgent.updateRotation = false;
                        newAgent.updatePosition = false;
                        newAgent.autoBraking = false;
                        
                        // Call UpdateObstacleAvoidanceAndPriority
                        var updateObstacle = typeof(EntityControl).GetMethod("UpdateObstacleAvoidanceAndPriority", BindingFlags.NonPublic | BindingFlags.Instance);
                        if (updateObstacle != null) updateObstacle.Invoke(__instance, null);
                        
                        // Resume normal logic (return true to let original LogicUpdate run)
                        return true;
                    }

                    // 1. Call base.LogicUpdate(dt) -> DewNetworkBehaviour.LogicUpdate(dt)
                    // DewNetworkBehaviour.LogicUpdate is empty, so we can skip it.
                    // (EntityComponent does not override it)

                    // 2. Server Logic
                    if (__instance.isServer)
                    {
                        // DoOverrideRotationLogicUpdate(dt);
                        var overrideRotMethod = typeof(EntityControl).GetMethod("DoOverrideRotationLogicUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
                        if (overrideRotMethod != null) overrideRotMethod.Invoke(__instance, new object[] { dt });

                        // UpdateLastMoveTime logic (skipped)
                    }

                    // 3. Skip DoMovementLogicUpdate() (requires agent)

                    // 4. Tick Channels
                    if (__instance.isServer && __instance.ongoingChannels.Count > 0)
                    {
                        var tickChannels = typeof(EntityControl).GetMethod("TickChannels", BindingFlags.NonPublic | BindingFlags.Instance);
                        if (tickChannels != null) tickChannels.Invoke(__instance, new object[] { dt });
                    }

                    // 5. Skip Agent Enable/Disable checks (requires agent)

                    // 6. Stop if dead/spawning
                    if (__instance.isServer && (__instance.entity.IsNullInactiveDeadOrKnockedOut() || __instance.entity.Visual.isSpawning))
                    {
                        __instance.Stop();
                    }

                    // 7. Proxy Collider
                    if (__instance.proxyCollider != null)
                    {
                        // DewPhysics.UpdateProxyPosition(__instance.proxyCollider, __instance.transform.position);
                        var updateProxy = typeof(DewPhysics).GetMethod("UpdateProxyPosition", BindingFlags.Public | BindingFlags.Static);
                        if (updateProxy != null) updateProxy.Invoke(null, new object[] { __instance.proxyCollider, __instance.transform.position });
                    }

                    return false; // Skip original LogicUpdate
                }
                
                // If agent is null but we didn't catch it above (shouldn't happen if logic is correct),
                // we must still prevent original LogicUpdate from running if agent is missing.
                if (agent == null) return false;

                return true;
            }
        }

        // PATCH: EntityControl.FrameUpdate - Prevent crash when NavMeshAgent is missing
        [HarmonyPatch(typeof(EntityControl), "FrameUpdate")]
        public static class EntityControl_FrameUpdate_Patch
        {
            public static bool Prefix(EntityControl __instance)
            {
                // If we skipped NavMeshAgent creation, the _agent field will be null (and the component missing).
                // We must skip FrameUpdate to avoid NREs.
                var agent = __instance.GetComponent<NavMeshAgent>();
                if (agent == null)
                {
                    return false; // Skip original FrameUpdate
                }
                return true;
            }
        }

        // PATCH: Actor.OnDisable - Debug destruction source
        [HarmonyPatch(typeof(Actor), "OnDisable")]
        public static class Actor_OnDisable_Patch
        {
            public static void Prefix(Actor __instance)
            {
                if (__instance.name.Contains("MasterYi") || (__instance.firstEntity is Hero_MasterYi))
                {
                    Debug.LogWarning($"[MasterYi] Actor.OnDisable called for {__instance.name}!");
                    Debug.LogWarning($"[MasterYi] Disable StackTrace: {Environment.StackTrace}");
                }
            }
        }

        // PATCH: EntityControl.OnStart - Prevent crash by toggling active state during AddComponent
        [HarmonyPatch(typeof(EntityControl), "OnStart")]
        public static class EntityControl_OnStart_Patch
        {
            public static bool Prefix(EntityControl __instance)
            {
                // 1. Remove existing NavMeshAgent if present (from prefab) to allow OnStart to add it cleanly
                var existingAgent = __instance.GetComponent<NavMeshAgent>();
                if (existingAgent != null)
                {
                    Debug.LogWarning("[MasterYi] EntityControl.OnStart: Removing existing NavMeshAgent from prefab to allow clean initialization.");
                    UnityEngine.Object.DestroyImmediate(existingAgent);
                }

                // 2. If Master Yi is activating at (0,0,0), we must SKIP adding NavMeshAgent entirely.
                // We will manually execute the rest of OnStart logic, but omit the Agent creation.
                if (__instance.entity is Hero_MasterYi && __instance.transform.position.sqrMagnitude < 0.1f)
                {
                    Debug.LogWarning($"[MasterYi] EntityControl.OnStart: Invalid position! Manually executing OnStart WITHOUT NavMeshAgent. InstanceID: {__instance.GetInstanceID()}");

                    // --- Manual OnStart Implementation (Partial) ---
                    
                    // Call base.OnStart() using Reverse Patch to avoid recursion
                    try 
                    {
                        DewNetworkBehaviour_OnStart_ReversePatch.DewNetworkBehaviourOnStart(__instance);
                    }
                    catch (Exception ex) { Debug.LogError($"[MasterYi] Failed to call base.OnStart: {ex}"); }

                    // SetLayerRecursive(base.gameObject);
                    SetLayerRecursive(__instance.gameObject);

                    // Rigidbody
                    Rigidbody rigidbody = __instance.gameObject.AddComponent<Rigidbody>();
                    rigidbody.useGravity = false;
                    rigidbody.isKinematic = true;
                    rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

                    // ProxyCollider
                    try
                    {
                        // Use reflection for DewPhysics.AddProxyOfEntity
                        var addProxyMethod = typeof(DewPhysics).GetMethod("AddProxyOfEntity", BindingFlags.Public | BindingFlags.Static);
                        if (addProxyMethod != null)
                        {
                            var proxy = addProxyMethod.Invoke(null, new object[] { __instance.entity });
                            var proxyProp = typeof(EntityControl).GetProperty("proxyCollider", BindingFlags.Public | BindingFlags.Instance);
                            proxyProp.SetValue(__instance, proxy);
                        }
                    }
                    catch (Exception ex) { Debug.LogError($"[MasterYi] Failed to setup ProxyCollider: {ex}"); }

                    // SKIP NAVMESH AGENT CREATION
                    Debug.Log("[MasterYi] SKIPPED NavMeshAgent creation.");

                    // DoSyncStart();
                    try
                    {
                        var doSyncStart = typeof(EntityControl).GetMethod("DoSyncStart", BindingFlags.NonPublic | BindingFlags.Instance);
                        doSyncStart.Invoke(__instance, null);
                    }
                    catch (Exception ex) { Debug.LogError($"[MasterYi] Failed to call DoSyncStart: {ex}"); }

                    return false; // Skip original OnStart
                }
                return true;
            }

            private static void SetLayerRecursive(GameObject obj)
            {
                if (obj.GetComponent("ParticleSystem") == null)
                {
                    obj.layer = 8; // Entity layer?
                }
                foreach (Transform item in obj.transform)
                {
                    SetLayerRecursive(item.gameObject);
                }
            }
        }

        [HarmonyPatch]
        public static class DewResources_GetByShortTypeName_Fix
        {
            static MethodBase TargetMethod()
            {
                return typeof(DewResources).GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "GetByShortTypeName" && !m.IsGenericMethod && m.GetParameters().Length == 2);
            }

            public static bool Prefix(string name, ResourceLoadSettings settings, ref UnityEngine.Object __result)
            {
                if (name == "Hero_MasterYi")
                {
                    if (MasterYiDefinition.HeroPrefab == null)
                    {
                        MasterYiDefinition.Register();
                    }

                    if (MasterYiDefinition.HeroPrefab != null)
                    {
                        __result = MasterYiDefinition.HeroPrefab.GetComponent<Hero_MasterYi>();
                        return false;
                    }
                    else
                    {
                        // Debug.LogError("[MasterYi] DewResources.GetByShortTypeName called for Hero_MasterYi but HeroPrefab is NULL!");
                    }
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(CharacterModelDisplay), "Setup", new Type[] { typeof(string) })]
        public static class CharacterModelDisplay_Setup_Patch
        {
            public static bool Prefix(string t)
            {
                if (t == "Hero_MasterYi" && MasterYiDefinition.HeroPrefab == null)
                {
                    // Debug.LogWarning("[MasterYi] CharacterModelDisplay.Setup blocked because HeroPrefab is null.");
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UI_Lobby_HeroList_Item), "Click")]
        public static class UI_Lobby_HeroList_Item_Click_Patch
        {
            public static bool Prefix(UI_Lobby_HeroList_Item __instance)
            {
                // Access private field _heroName
                var field = typeof(UI_Lobby_HeroList_Item).GetField("_heroName", BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null)
                {
                    string heroName = field.GetValue(__instance) as string;
                    if (string.IsNullOrEmpty(heroName))
                    {
                        // If heroName is null, try to recover it from hero asset if available
                        if (__instance.hero.asset != null)
                        {
                            heroName = __instance.hero.asset.GetType().Name;
                            field.SetValue(__instance, heroName);
                        }
                        else
                        {
                            // If still null, abort click to prevent crash
                            return false;
                        }
                    }
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UI_Lobby_HeroList_Item), "ShowTooltip")]
        public static class UI_Lobby_HeroList_Item_ShowTooltip_Patch
        {
            public static bool Prefix(UI_Lobby_HeroList_Item __instance)
            {
                if (__instance.hero.asset == null)
                {
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UI_Lobby_HeroList_Item), "UpdateSelectedStatus")]
        public static class UI_Lobby_HeroList_Item_UpdateSelectedStatus_Patch
        {
            public static bool Prefix(UI_Lobby_HeroList_Item __instance)
            {
                if (DewPlayer.local == null)
                {
                    return false; 
                }
                
                // Additional safety checks for NREs reported in UpdateSelectedStatus
                // The method accesses: DewPlayer.local.selectedHeroType, _heroName, selectedObjects, unselectedObjects, _cg
                
                // We can't easily access private fields like _heroName or _cg via __instance without reflection,
                // but we can check public fields.
                
                if (__instance.selectedObjects == null || __instance.unselectedObjects == null)
                {
                     return false;
                }

                // If _cg (CanvasGroup) is null, it will crash. _cg is private.
                // It is initialized in Start() from icon.GetComponent<CanvasGroup>().
                // If Start() hasn't run or failed, _cg might be null.
                // We can try to re-fetch it if needed, or just skip.
                
                var cgField = typeof(UI_Lobby_HeroList_Item).GetField("_cg", BindingFlags.Instance | BindingFlags.NonPublic);
                if (cgField != null)
                {
                    var cg = cgField.GetValue(__instance);
                    if (cg == null)
                    {
                        // Try to recover it from icon
                        if (__instance.icon != null)
                        {
                            var canvasGroup = __instance.icon.GetComponent("CanvasGroup");
                            if (canvasGroup != null)
                            {
                                cgField.SetValue(__instance, canvasGroup);
                            }
                            else
                            {
                                return false;
                            }
                        }
                        else
                        {
                            return false;
                        }
                    }
                }

                return true;
            }
        }
    }
}
