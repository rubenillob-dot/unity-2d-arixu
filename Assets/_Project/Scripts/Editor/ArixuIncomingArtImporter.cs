#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Arixu.Data;
using Arixu.UI;

namespace Arixu.EditorTools
{
    /// <summary>
    /// Escanea Assets/_Project/Art/Incoming/ y mapea automáticamente tus imágenes a los slots
    /// del juego sin romper referencias. Cualquier imagen que falte usa su placeholder marcado
    /// en Assets/_Project/Art/Placeholders/.
    /// </summary>
    public static class ArixuIncomingArtImporter
    {
        public const string IncomingFolder = "Assets/_Project/Art/Incoming";
        public const string PlaceholdersFolder = "Assets/_Project/Art/Placeholders";
        public const string RegistryAssetPath = "Assets/_Project/ScriptableObjects/ArtRegistry.asset";
        private const string PrefabsFolder = "Assets/_Project/Prefabs";
        private const string LevelsFolder = "Assets/_Project/ScriptableObjects/Levels";

        private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".webp" };

        [MenuItem("Tools/Arixu/1. Sync Incoming Art", false, 10)]
        public static void SyncIncomingArtMenu()
        {
            ArtAssetRegistry registry = SyncIncomingArt(true);
            if (registry != null)
            {
                Selection.activeObject = registry;
                EditorGUIUtility.PingObject(registry);
            }
        }

        public static ArtAssetRegistry SyncIncomingArt(bool logReport = true)
        {
            EnsureFolderExists("Assets/_Project/ScriptableObjects");
            EnsureFolderExists(IncomingFolder);
            EnsureFolderExists(PlaceholdersFolder);

            // 1. Asegurar que todos los placeholders y entrantes estén importados como Sprite 2D
            List<string> placeholderPaths = FindImageAssetPaths(PlaceholdersFolder);
            List<string> incomingPaths = FindImageAssetPaths(IncomingFolder);

            foreach (string path in placeholderPaths)
            {
                bool isBg = Path.GetFileNameWithoutExtension(path).IndexOf("bg", StringComparison.OrdinalIgnoreCase) >= 0;
                EnsureSpriteImportSettings(path, isBg ? 54f : 100f);
            }

            foreach (string path in incomingPaths)
            {
                string fileName = NormalizeForMatch(Path.GetFileNameWithoutExtension(path));
                bool isBg = fileName.Contains("fondo") || fileName.Contains("bg") || fileName.Contains("background");
                bool isPixelArt = fileName.Contains("ban_hammer");
                EnsureSpriteImportSettings(path, isBg ? 108f : 100f, autoFitPpuForIncoming: true, isBackground: isBg, pointFilter: isPixelArt);
            }

            AssetDatabase.Refresh();

            // 2. Cargar o crear ArtAssetRegistry
            ArtAssetRegistry registry = AssetDatabase.LoadAssetAtPath<ArtAssetRegistry>(RegistryAssetPath);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<ArtAssetRegistry>();
                AssetDatabase.CreateAsset(registry, RegistryAssetPath);
            }

            // 3. Mapear cada slot (prioridad: Incoming -> fallback: Placeholders)
            var report = new StringBuilder();
            report.AppendLine("[Arixu Art Sync] Resultado del mapeo de sprites:");

            registry.playerImArixu = ResolveSlot("Player ImArixu", incomingPaths, "PH_Player_ImArixu.png",
                new[] { "imarixu", "arixu", "player", "jugador", "prota" }, report);

            registry.companionSimba = ResolveSlot("Companion Simba", incomingPaths, "PH_Companion_Simba.png",
                new[] { "simba", "perro", "dog", "mascota", "pet" }, report);

            registry.attackBan = ResolveSlot("Ataque BAN", incomingPaths, "PH_Attack_Ban.png",
                new[] { "ban_hammer", "martillo", "hammer", "ban", "ataque", "attack", "proyectil" }, report);

            registry.enemyHelicopter = ResolveSlot("Helicoptero / Enemigo Volador", incomingPaths, "PH_Enemy_Helicopter.png",
                new[] { "helicoptero", "helicopter", "heli", "volador", "flying", "enemigo", "enemy" }, report);

            registry.fallingHazard = ResolveSlot("Peligro Cayendo", incomingPaths, "PH_Hazard_Falling.png",
                new[] { "hazard", "peligro", "bomba", "bomb", "meteor", "trampa", "roca", "spike" }, report);

            registry.uiHeartEmpty = ResolveSlot("HUD Corazon Vacio", incomingPaths, "PH_UI_Heart_Empty.png",
                new[] { "corazon_vacio", "heart_empty", "vida_vacia", "empty_heart", "corazonvacio" }, report);

            registry.heartPickup = ResolveSlot("Pickup Vida Extra", incomingPaths, "PH_Pickup_Heart.png",
                new[] { "vida_extra", "pickup_heart", "extra_life", "curacion", "heal", "botiquin" }, report);

            registry.uiHeartFull = ResolveSlot("HUD Corazon Lleno", incomingPaths, "PH_UI_Heart_Full.png",
                new[] { "corazon", "heart", "vida", "life" }, report,
                excludeKeywords: new[] { "vacio", "empty", "extra", "pickup" });

            registry.coin = ResolveSlot("Moneda", incomingPaths, "PH_Collectible_Coin.png",
                new[] { "moneda", "coin", "oro", "gold" }, report);

            registry.viceBill = ResolveSlot("Billete estilo GTA VI", incomingPaths, "PH_Collectible_ViceBill.png",
                new[] { "billete", "bill", "vice", "cash", "dinero", "dolar", "buck", "gta" }, report);

            registry.weaponPadel = ResolveSlot("Arma Pala de Padel", incomingPaths, "PH_Weapon_Padel.png",
                new[] { "pala", "padel", "raqueta", "racket" }, report,
                excludeKeywords: new[] { "skin", "idle", "walk", "jump", "crouch" });

            registry.weaponDumbbell = ResolveSlot("Arma Mancuerna", incomingPaths, "PH_Weapon_Dumbbell.png",
                new[] { "mancuerna", "dumbbell", "pesa_mano", "gym_bar" }, report);

            registry.weaponKettlebell = ResolveSlot("Arma Pesa Rusa (Kettlebell)", incomingPaths, "PH_Weapon_Kettlebell.png",
                new[] { "kettlebell", "pesa_rusa", "pesarusa", "kettle" }, report);

            registry.weaponWeightPlate = ResolveSlot("Arma Disco Olimpico", incomingPaths, "PH_Weapon_WeightPlate.png",
                new[] { "disco", "plate", "weight_plate", "disco_gym", "20kg" }, report);

            registry.powerUpSuperJump = ResolveSlot("Power-Up Super Salto", incomingPaths, "PH_PowerUp_SuperJump.png",
                new[] { "powerup_superjump", "super_salto", "supersalto", "superjump", "salto_extra" }, report);

            registry.powerUpSpeedBoost = ResolveSlot("Power-Up Velocidad Extra", incomingPaths, "PH_PowerUp_SpeedBoost.png",
                new[] { "powerup_speed", "velocidad", "speed_boost", "speedboost", "turbo", "rayo" }, report);

            registry.powerUpInvisibility = ResolveSlot("Power-Up Invisibilidad", incomingPaths, "PH_PowerUp_Invisibility.png",
                new[] { "powerup_invisibility", "invisibilidad", "invisibility", "invisible", "fantasma", "ghost" }, report);

            registry.weaponDropCrate = ResolveSlot("Capsula Drop de Arma", incomingPaths, "PH_Pickup_WeaponCrate.png",
                new[] { "weapon_crate", "caja_arma", "capsula_arma", "weapon_drop", "cofre_arma" }, report);

            registry.bossAeroBus = ResolveSlot("Jefe 1 Aero-Bus", incomingPaths, "PH_Boss_AeroBus.png",
                new[] { "boss_bus", "aerobus", "jefe_bus", "bus_boss", "autobus" }, report);

            registry.bossStormCore = ResolveSlot("Jefe 2 Nucleo Tormenta", incomingPaths, "PH_Boss_StormCore.png",
                new[] { "boss_storm", "tormenta", "storm_core", "jefe_tormenta" }, report);

            registry.bossMegaLlama = ResolveSlot("Jefe 3 Mega-Llama Pinata", incomingPaths, "PH_Boss_MegaLlama.png",
                new[] { "boss_llama", "llama", "pinata", "jefe_llama" }, report);

            registry.bossMechaTitan = ResolveSlot("Jefe 4 Mecha-Titan", incomingPaths, "PH_Boss_MechaTitan.png",
                new[] { "boss_mecha", "mecha", "titan", "robot_boss", "jefe_mecha" }, report);

            registry.bossProjectile = ResolveSlot("Proyectil de Jefe", incomingPaths, "PH_Boss_Projectile.png",
                new[] { "boss_proj", "proyectil_jefe", "rayo_jefe", "misil_jefe" }, report);

            registry.ground = ResolveSlot("Suelo", incomingPaths, "PH_Environment_Ground.png",
                new[] { "suelo", "ground", "floor", "plataforma", "piso" }, report);

            registry.backgroundLevel1 = ResolveSlot("Fondo Nivel 1", incomingPaths, "PH_Bg_Level1.png",
                new[] { "fondo1", "fondo_1", "bg1", "bg_1", "background1", "nivel1", "level1", "fondo", "bg", "background" }, report,
                excludeKeywords: new[] { "2", "3" });

            registry.backgroundLevel2 = ResolveSlot("Fondo Nivel 2", incomingPaths, "PH_Bg_Level2.png",
                new[] { "fondo2", "fondo_2", "bg2", "bg_2", "background2", "nivel2", "level2" }, report);

            registry.backgroundLevel3 = ResolveSlot("Fondo Nivel 3", incomingPaths, "PH_Bg_Level3.png",
                new[] { "fondo3", "fondo_3", "bg3", "bg_3", "background3", "nivel3", "level3" }, report);

            registry.uiBtnLeft = ResolveSlot("Boton Tactil Izquierda", incomingPaths, "PH_UI_Btn_Left.png",
                new[] { "btn_left", "boton_izq", "flecha_izq", "left_btn", "izquierda" }, report);

            registry.uiBtnRight = ResolveSlot("Boton Tactil Derecha", incomingPaths, "PH_UI_Btn_Right.png",
                new[] { "btn_right", "boton_der", "flecha_der", "right_btn", "derecha" }, report);

            registry.uiBtnJump = ResolveSlot("Boton Tactil Saltar", incomingPaths, "PH_UI_Btn_Jump.png",
                new[] { "btn_jump", "boton_salto", "saltar", "jump_btn" }, report);

            registry.uiBtnBan = ResolveSlot("Boton Tactil Ataque BAN", incomingPaths, "PH_UI_Btn_Ban.png",
                new[] { "btn_ban", "boton_ban", "boton_ataque", "attack_btn", "ban_btn", "ban_hammer" }, report);

            registry.appIcon = ResolveSlot("Icono App Android", incomingPaths, "PH_App_Icon.png",
                new[] { "app_icon", "icono_app", "icon_android", "appicon" }, report);

            registry.logoArixu = ResolveSlot("Logo Oficial Arixu", incomingPaths, "PH_App_Icon.png",
                new[] { "logo_arixu", "logo", "emblema" }, report);

            // Estilos / Vestimentas de ImArixu (Idle + Walk1/Walk2 + Jump + Crouch)
            registry.skinPadelIdle = ResolveSlot("Estilo 1 Mono Padel (Idle)", incomingPaths, "PH_Player_ImArixu.png",
                new[] { "skin_padel_idle", "padel_idle", "arixu" }, report);
            registry.skinPadelWalk1 = ResolveOptionalIncoming(incomingPaths, new[] { "skin_padel_walk1", "padel_walk1" }, registry.skinPadelIdle);
            registry.skinPadelWalk2 = ResolveOptionalIncoming(incomingPaths, new[] { "skin_padel_walk2", "padel_walk2" }, registry.skinPadelIdle);
            registry.skinPadelJump = ResolveOptionalIncoming(incomingPaths, new[] { "skin_padel_jump", "padel_jump" }, registry.skinPadelIdle);
            registry.skinPadelCrouch = ResolveOptionalIncoming(incomingPaths, new[] { "skin_padel_crouch", "padel_crouch" }, null);

            registry.skinGymRosaIdle = ResolveSlot("Estilo 2 Gym Rosa (Idle)", incomingPaths, "PH_Player_ImArixu.png",
                new[] { "skin_gymrosa_idle", "gymrosa_idle", "gym_rosa" }, report);
            registry.skinGymRosaWalk1 = ResolveOptionalIncoming(incomingPaths, new[] { "skin_gymrosa_walk1", "gymrosa_walk1" }, registry.skinGymRosaIdle);
            registry.skinGymRosaWalk2 = ResolveOptionalIncoming(incomingPaths, new[] { "skin_gymrosa_walk2", "gymrosa_walk2" }, registry.skinGymRosaIdle);
            registry.skinGymRosaJump = ResolveOptionalIncoming(incomingPaths, new[] { "skin_gymrosa_jump", "gymrosa_jump" }, registry.skinGymRosaIdle);
            registry.skinGymRosaCrouch = ResolveOptionalIncoming(incomingPaths, new[] { "skin_gymrosa_crouch", "gymrosa_crouch" }, null);

            registry.skinGymNegroIdle = ResolveSlot("Estilo 3 Gym Negro (Idle)", incomingPaths, "PH_Player_ImArixu.png",
                new[] { "skin_gymnegro_idle", "gymnegro_idle", "gym_negro" }, report);
            registry.skinGymNegroWalk1 = ResolveOptionalIncoming(incomingPaths, new[] { "skin_gymnegro_walk1", "gymnegro_walk1" }, registry.skinGymNegroIdle);
            registry.skinGymNegroWalk2 = ResolveOptionalIncoming(incomingPaths, new[] { "skin_gymnegro_walk2", "gymnegro_walk2" }, registry.skinGymNegroIdle);
            registry.skinGymNegroJump = ResolveOptionalIncoming(incomingPaths, new[] { "skin_gymnegro_jump", "gymnegro_jump" }, registry.skinGymNegroIdle);
            registry.skinGymNegroCrouch = ResolveOptionalIncoming(incomingPaths, new[] { "skin_gymnegro_crouch", "gymnegro_crouch" }, null);

            EditorUtility.SetDirty(registry);

            // 4. Actualizar sprites en prefabs y niveles ya existentes sin romper referencias
            ApplyRegistryToExistingPrefabsAndLevels(registry);

            AssetDatabase.SaveAssets();

            if (logReport)
            {
                Debug.Log(report.ToString());
            }

            return registry;
        }

        private static Sprite ResolveSlot(
            string slotLabel,
            List<string> incomingPaths,
            string placeholderFileName,
            string[] keywords,
            StringBuilder report,
            string[] excludeKeywords = null)
        {
            string matchedPath = FindBestIncomingMatch(incomingPaths, keywords, excludeKeywords);
            if (!string.IsNullOrEmpty(matchedPath))
            {
                Sprite incomingSprite = AssetDatabase.LoadAssetAtPath<Sprite>(matchedPath);
                if (incomingSprite != null)
                {
                    report.AppendLine($"  - {slotLabel}: [REAL] {matchedPath}");
                    return incomingSprite;
                }
            }

            string placeholderPath = $"{PlaceholdersFolder}/{placeholderFileName}";
            Sprite placeholderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(placeholderPath);
            report.AppendLine($"  - {slotLabel}: [PLACEHOLDER] {placeholderPath}");
            return placeholderSprite;
        }

        private static Sprite ResolveOptionalIncoming(List<string> incomingPaths, string[] keywords, Sprite fallback)
        {
            string matchedPath = FindBestIncomingMatch(incomingPaths, keywords, null);
            if (!string.IsNullOrEmpty(matchedPath))
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(matchedPath);
                if (s != null) return s;
            }
            return fallback;
        }

        private static string FindBestIncomingMatch(List<string> paths, string[] keywords, string[] excludeKeywords)
        {
            foreach (string keyword in keywords)
            {
                foreach (string path in paths)
                {
                    string normalizedName = NormalizeForMatch(Path.GetFileNameWithoutExtension(path));
                    if (excludeKeywords != null && ContainsAny(normalizedName, excludeKeywords))
                    {
                        continue;
                    }

                    if (normalizedName.Contains(keyword))
                    {
                        return path;
                    }
                }
            }

            return null;
        }

        private static bool ContainsAny(string text, string[] terms)
        {
            foreach (string term in terms)
            {
                if (text.Contains(term)) return true;
            }
            return false;
        }

        private static string NormalizeForMatch(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            string formD = input.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(formD.Length);
            foreach (char c in formD)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        private static List<string> FindImageAssetPaths(string folder)
        {
            var results = new List<string>();
            if (!AssetDatabase.IsValidFolder(folder)) return results;

            string fullDir = Path.GetFullPath(folder);
            if (!Directory.Exists(fullDir)) return results;

            foreach (string file in Directory.GetFiles(fullDir, "*.*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (Array.IndexOf(ImageExtensions, ext) < 0) continue;

                string relPath = "Assets" + file.Substring(Application.dataPath.Length).Replace('\\', '/');
                results.Add(relPath);
            }

            results.Sort(StringComparer.OrdinalIgnoreCase);
            return results;
        }

        private static void EnsureSpriteImportSettings(string assetPath, float defaultPpu, bool autoFitPpuForIncoming = false, bool isBackground = false, bool pointFilter = false)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }

            if (pointFilter)
            {
                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    dirty = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }
            }

            if (autoFitPpuForIncoming)
            {
                importer.GetSourceTextureWidthAndHeight(out int texW, out int texH);
                if (texW > 0 && texH > 0)
                {
                    // Normaliza automáticamente cualquier resolución (512px, 1080p, etc.) al tamaño en mundo
                    float targetPpu = isBackground ? Mathf.Max(10f, texH / 10f) : Mathf.Max(64f, Mathf.Max(texW, texH));
                    if (!Mathf.Approximately(importer.spritePixelsPerUnit, targetPpu))
                    {
                        importer.spritePixelsPerUnit = targetPpu;
                        dirty = true;
                    }
                }
            }
            else if (importer.spritePixelsPerUnit <= 0f)
            {
                importer.spritePixelsPerUnit = defaultPpu;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static void ApplyRegistryToExistingPrefabsAndLevels(ArtAssetRegistry registry)
        {
            UpdatePrefabSprite($"{PrefabsFolder}/Player_ImArixu.prefab", registry.playerImArixu);
            UpdatePrefabSprite($"{PrefabsFolder}/Companion_Simba.prefab", registry.companionSimba);
            UpdatePrefabSprite($"{PrefabsFolder}/Projectile_Ban.prefab", registry.attackBan);
            UpdatePrefabSprite($"{PrefabsFolder}/Enemy_Helicopter.prefab", registry.enemyHelicopter);
            UpdatePrefabSprite($"{PrefabsFolder}/Hazard_Falling.prefab", registry.fallingHazard);
            UpdatePrefabSprite($"{PrefabsFolder}/Collectible_Coin.prefab", registry.viceBill != null ? registry.viceBill : registry.coin);
            UpdatePrefabSprite($"{PrefabsFolder}/Pickup_Heart.prefab", registry.heartPickup);
            UpdatePrefabSprite($"{PrefabsFolder}/Pickup_WeaponDrop.prefab", registry.weaponDropCrate);
            UpdatePrefabSprite($"{PrefabsFolder}/Boss_Projectile.prefab", registry.bossProjectile);

            UpdateLevelBackground($"{LevelsFolder}/Level_01_DirectoTranquilo.asset", registry.backgroundLevel1);
            UpdateLevelBackground($"{LevelsFolder}/Level_02_ChatDescontrolado.asset", registry.backgroundLevel2);
            UpdateLevelBackground($"{LevelsFolder}/Level_03_CaosTotal.asset", registry.backgroundLevel3);

            // Si GameScene está abierta, actualizamos también los sprites del HUD
#if UNITY_6000_0_OR_NEWER
            HUDController hud = UnityEngine.Object.FindFirstObjectByType<HUDController>();
#else
            HUDController hud = UnityEngine.Object.FindObjectOfType<HUDController>();
#endif
            if (hud != null)
            {
                hud.SetHeartSprites(registry.uiHeartFull, registry.uiHeartEmpty);
                EditorUtility.SetDirty(hud);
            }
        }

        private static void UpdatePrefabSprite(string prefabPath, Sprite sprite)
        {
            if (sprite == null || !File.Exists(prefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;

            try
            {
                SpriteRenderer sr = root.GetComponentInChildren<SpriteRenderer>();
                if (sr != null && sr.sprite != sprite)
                {
                    sr.sprite = sprite;
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdateLevelBackground(string levelAssetPath, Sprite bgSprite)
        {
            if (bgSprite == null) return;
            LevelConfig cfg = AssetDatabase.LoadAssetAtPath<LevelConfig>(levelAssetPath);
            if (cfg != null && cfg.backgroundSprite != bgSprite)
            {
                cfg.backgroundSprite = bgSprite;
                EditorUtility.SetDirty(cfg);
            }
        }

        private static void EnsureFolderExists(string unityFolderPath)
        {
            string[] parts = unityFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
