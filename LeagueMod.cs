using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;
using LeagueMod.Champions.MasterYi;

namespace LeagueMod
{
    // ModBehaviour will be instantiated and attached as a component in a container game object named <Your Mod Id>
    // Multiple ModBehaviours in your mod will share the same container.
    public class LeagueMod : ModBehaviour
    {
        private void Awake()
        {
            // Generate placeholder assets if missing
            Tools.AssetGenerator.GeneratePlaceholderAssets();

            // Apply patches first so that GetGuidOfAsset patch is active during registration
            harmony.PatchAll();

            // Register Master Yi
            MasterYiDefinition.Register();
        }

        private void OnDestroy()
        {
            // Make sure you clean up properly to support Live Reload.
            harmony.UnpatchAll();
        }
    }
}