using System;
using System.IO;
using UnityEngine;

namespace LeagueMod.Tools
{
    public static class AssetGenerator
    {
        public static void GeneratePlaceholderAssets()
        {
            string basePath = Path.Combine(Application.dataPath, "../Mods/LeagueMod/Assets/Champions/MasterYi");
            
            // Ensure directories exist
            Directory.CreateDirectory(Path.Combine(basePath, "Icons"));
            Directory.CreateDirectory(Path.Combine(basePath, "Models"));
            Directory.CreateDirectory(Path.Combine(basePath, "Animations"));
            Directory.CreateDirectory(Path.Combine(basePath, "Effects"));

            // Generate Icons
            CreateSolidColorTexture(Path.Combine(basePath, "Icons/MasterYi_Icon.png"), new Color(1f, 0.84f, 0f), 128, 128); // Gold
            CreateSolidColorTexture(Path.Combine(basePath, "Icons/Passive_DoubleStrike.png"), new Color(0.5f, 0.5f, 0.5f), 64, 64); // Grey
            CreateSolidColorTexture(Path.Combine(basePath, "Icons/Q_AlphaStrike.png"), new Color(0f, 1f, 0f), 64, 64); // Green
            CreateSolidColorTexture(Path.Combine(basePath, "Icons/W_Meditate.png"), new Color(0f, 0f, 1f), 64, 64); // Blue
            CreateSolidColorTexture(Path.Combine(basePath, "Icons/E_WujuStyle.png"), new Color(1f, 0f, 0f), 64, 64); // Red
            CreateSolidColorTexture(Path.Combine(basePath, "Icons/R_Highlander.png"), new Color(1f, 0.5f, 0f), 64, 64); // Orange
            CreateSolidColorTexture(Path.Combine(basePath, "Icons/Flash.png"), new Color(1f, 1f, 0f), 64, 64); // Yellow

            Debug.Log("[AssetGenerator] Placeholder assets generated at " + basePath);
        }

        private static void CreateSolidColorTexture(string path, Color color, int width, int height)
        {
            if (File.Exists(path)) return; // Don't overwrite

            Texture2D tex = new Texture2D(width, height);
            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();

            byte[] bytes = ImageConversion.EncodeToPNG(tex);
            File.WriteAllBytes(path, bytes);
            
            // Cleanup
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
