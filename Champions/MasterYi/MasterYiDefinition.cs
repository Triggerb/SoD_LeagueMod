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

                    hAbility.attackAbilityPreset = new AssetRef<AttackTrigger>(attackTrigger);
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
            heroComp.icon = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero); // Placeholder icon
            heroComp.mainColor = new Color(1f, 0.84f, 0f); // Gold
            heroComp.classType = Hero.HeroClassType.MeleeAttacker;
            heroComp.difficulty = Hero.HeroDifficulty.Easy;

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
            RegisterStar<Star_MasterYi_Life_Tenacity>("Star_MasterYi_Life_Tenacity");
            RegisterStar<Star_MasterYi_Life_HPPct>("Star_MasterYi_Life_HPPct");

            // Register Stat Stars (Imagination)
            RegisterStar<Star_MasterYi_Imagination_AP>("Star_MasterYi_Imagination_AP");
            RegisterStar<Star_MasterYi_Imagination_Haste>("Star_MasterYi_Imagination_Haste");
            RegisterStar<Star_MasterYi_Imagination_Mana>("Star_MasterYi_Imagination_Mana");
            RegisterStar<Star_MasterYi_Imagination_ManaRegen>("Star_MasterYi_Imagination_ManaRegen");
            RegisterStar<Star_MasterYi_Imagination_APPct>("Star_MasterYi_Imagination_APPct");

            // Register Stat Stars (Flexible)
            RegisterStar<Star_MasterYi_Flexible_MS>("Star_MasterYi_Flexible_MS");
            RegisterStar<Star_MasterYi_Flexible_Range>("Star_MasterYi_Flexible_Range");
            RegisterStar<Star_MasterYi_Flexible_MSFlat>("Star_MasterYi_Flexible_MSFlat");
            RegisterStar<Star_MasterYi_Flexible_CDR>("Star_MasterYi_Flexible_CDR");
            RegisterStar<Star_MasterYi_Flexible_AS>("Star_MasterYi_Flexible_AS");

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

            // Set dummy icons to ensure they appear in UI
            var whiteIcon = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            if (skillQ.configs != null && skillQ.configs.Length > 0) skillQ.configs[0].triggerIcon = whiteIcon;
            if (skillW.configs != null && skillW.configs.Length > 0) skillW.configs[0].triggerIcon = whiteIcon;
            if (skillE.configs != null && skillE.configs.Length > 0) skillE.configs[0].triggerIcon = whiteIcon;
            if (skillR.configs != null && skillR.configs.Length > 0) skillR.configs[0].triggerIcon = whiteIcon;
            if (skillP.configs != null && skillP.configs.Length > 0) skillP.configs[0].triggerIcon = whiteIcon;
            if (skillFlash.configs != null && skillFlash.configs.Length > 0) skillFlash.configs[0].triggerIcon = whiteIcon;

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
            RegisterStar<Star_MasterYi_Life_Tenacity>("Star_MasterYi_Life_Tenacity");
            InjectStarType(typeof(Star_MasterYi_Life_Tenacity));
            RegisterStar<Star_MasterYi_Life_HPPct>("Star_MasterYi_Life_HPPct");
            InjectStarType(typeof(Star_MasterYi_Life_HPPct));

            // Imagination
            RegisterStar<Star_MasterYi_Imagination_AP>("Star_MasterYi_Imagination_AP");
            InjectStarType(typeof(Star_MasterYi_Imagination_AP));
            RegisterStar<Star_MasterYi_Imagination_Haste>("Star_MasterYi_Imagination_Haste");
            InjectStarType(typeof(Star_MasterYi_Imagination_Haste));
            RegisterStar<Star_MasterYi_Imagination_Mana>("Star_MasterYi_Imagination_Mana");
            InjectStarType(typeof(Star_MasterYi_Imagination_Mana));
            RegisterStar<Star_MasterYi_Imagination_ManaRegen>("Star_MasterYi_Imagination_ManaRegen");
            InjectStarType(typeof(Star_MasterYi_Imagination_ManaRegen));
            RegisterStar<Star_MasterYi_Imagination_APPct>("Star_MasterYi_Imagination_APPct");
            InjectStarType(typeof(Star_MasterYi_Imagination_APPct));

            // Flexible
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
                            Debug.LogWarning($"MasterYi: Injecting missing skill {skillName} into save profile to prevent crash.");
                            DewSave.profileMain.skills.Add(skillName, new DewProfile.UnlockData
                            {
                                status = UnlockStatus.Complete,
                                isNewHeroOrHeroSkill = true,
                                didReadMemory = true
                            });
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

        public static bool Localization_Prefix(string key, ref string __result)
        {
            if (string.IsNullOrEmpty(key)) return true;

            // Handle "stars.!StarName.name" or "stars.StarName.name" or just "StarName.name"
            if (key.Contains("Star_MasterYi_"))
            {
                // Direct matching for known keys to avoid parsing issues
                if (key.Contains("Destruction_AS"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Speed";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Attack Speed by 15%.";
                    else return true;
                    return false;
                }
                if (key.Contains("Destruction_ADPct"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Strength";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Attack Damage by 10%.";
                    else return true;
                    return false;
                }
                if (key.Contains("Destruction_AD"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Power";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Attack Damage by 10.";
                    else return true;
                    return false;
                }
                if (key.Contains("Destruction_CritDmg"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Lethality";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Critical Damage by 20%.";
                    else return true;
                    return false;
                }
                if (key.Contains("Destruction_Crit"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Precision";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Critical Chance by 10%.";
                    else return true;
                    return false;
                }

                if (key.Contains("Life_HP"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Vitality";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Max Health by 100.";
                    else return true;
                    return false;
                }
                if (key.Contains("Life_Regen"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Recovery";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Health Regen by 5.";
                    else return true;
                    return false;
                }
                if (key.Contains("Life_Armor"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Resilience";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Armor by 10.";
                    else return true;
                    return false;
                }
                if (key.Contains("Life_Tenacity"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Focus";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Tenacity by 10%.";
                    else return true;
                    return false;
                }
                if (key.Contains("Life_HPPct"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Endurance";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Max Health by 10%.";
                    else return true;
                    return false;
                }

                if (key.Contains("Imagination_AP"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Mind";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Ability Power by 20.";
                    else return true;
                    return false;
                }
                if (key.Contains("Imagination_Haste"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Haste";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Ability Haste by 10.";
                    else return true;
                    return false;
                }
                if (key.Contains("Imagination_Mana"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Spirit";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Max Mana by 100.";
                    else return true;
                    return false;
                }
                if (key.Contains("Imagination_ManaRegen"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Clarity";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Mana Regen by 5.";
                    else return true;
                    return false;
                }
                if (key.Contains("Imagination_APPct"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Wisdom";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Ability Power by 10%.";
                    else return true;
                    return false;
                }

                if (key.Contains("Flexible_MS"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Agility";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Move Speed by 5%.";
                    else return true;
                    return false;
                }
                if (key.Contains("Flexible_Range"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Reach";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Attack Range by 50.";
                    else return true;
                    return false;
                }
                if (key.Contains("Flexible_MSFlat"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Swiftness";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Move Speed by 20.";
                    else return true;
                    return false;
                }
                if (key.Contains("Flexible_CDR"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Flow";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Reduces Cooldowns by 5%.";
                    else return true;
                    return false;
                }
                if (key.Contains("Flexible_AS"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Wuju Alacrity";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Increases Attack Speed by 10%.";
                    else return true;
                    return false;
                }

                if (key.Contains("AlphaStrike"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Alpha Strike Memory";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Master Yi moves so fast he becomes untargetable, striking multiple enemies.";
                    else return true;
                    return false;
                }
                if (key.Contains("Highlander"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Highlander Memory";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Master Yi channels the art of Wuju to move and attack with incredible speed.";
                    else return true;
                    return false;
                }
                if (key.Contains("DoubleStrike"))
                {
                    if (key.EndsWith("name") || key.EndsWith("Name")) __result = "Double Strike Memory";
                    else if (key.EndsWith("desc") || key.EndsWith("Desc") || key.EndsWith("Description")) __result = "Every few attacks, Master Yi strikes twice.";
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
            // Re-register to ensure DewResources has the GUID mapping (in case of scene reload)
            MasterYiDefinition.ReRegister();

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
    }
}
