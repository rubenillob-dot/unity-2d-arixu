#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using TMPro;
using Arixu.Core;
using Arixu.Data;
using Arixu.Gameplay;
using Arixu.Player;
using Arixu.UI;

namespace Arixu.EditorTools
{
    /// <summary>
    /// Herramienta de Editor todo-en-uno para Unity 2D Arixu:
    /// Configura Tags/Layers/Physics2D, crea los LevelConfig, genera todos los Prefabs
    /// y monta las 3 escenas base (MainMenu, GameScene, GameOver) completamente conectadas.
    /// </summary>
    public static class ArixuProjectBuilder
    {
        private const string PrefabsFolder = "Assets/_Project/Prefabs";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string LevelsFolder = "Assets/_Project/ScriptableObjects/Levels";
        private const string WeaponsFolder = "Assets/_Project/ScriptableObjects/Weapons";
        private const string PowerUpsFolder = "Assets/_Project/ScriptableObjects/PowerUps";
        private const string BossesFolder = "Assets/_Project/ScriptableObjects/Bosses";
        private const string SkinsFolder = "Assets/_Project/ScriptableObjects/Skins";
        private const string FontsFolder = "Assets/_Project/UI/Fonts";
        private const string SourceTtfPath = "Assets/_Project/UI/Fonts/Inter-SemiBold.ttf";
        private const string TmpFontAssetPath = "Assets/_Project/UI/Fonts/Arixu_InterSemiBold_SDF.asset";
        private static TMP_FontAsset cachedTmpFont;

        private struct PrefabBundle
        {
            public GameObject Player;
            public GameObject Simba;
            public BanProjectile2D BanProjectile;
            public Collectible Coin;
            public Collectible HeartPickup;
            public PowerUpPickup PowerUpPickup;
            public WeaponDropPickup WeaponDropPickup;
            public FallingHazard Hazard;
            public FlyingEnemy Helicopter;
            public BossController2D Boss;
            public BossProjectile2D BossProjectile;
        }

        [MenuItem("Tools/Arixu/2. Build Base Project (Prefabs + Levels + Scenes)", false, 20)]
        public static void BuildCompleteBaseProject()
        {
            EnsureFolderExists(PrefabsFolder);
            EnsureFolderExists(ScenesFolder);
            EnsureFolderExists(LevelsFolder);
            EnsureFolderExists(WeaponsFolder);
            EnsureFolderExists(PowerUpsFolder);
            EnsureFolderExists(BossesFolder);
            EnsureFolderExists(SkinsFolder);
            EnsureFolderExists(FontsFolder);

            ConfigurePlayerSettings();
            ArixuAndroidBuildTools.ConfigureAndroidSettings();
            EnsureTagsAndLayers();
            ConfigurePhysics2DMatrix();
            EnsureCrispTmpFontAsset();

            ArtAssetRegistry art = ArixuIncomingArtImporter.SyncIncomingArt(false);
            List<CharacterSkinConfig> skins = BuildOrUpdateSkinConfigs(art);
            List<WeaponConfig> weapons = BuildOrUpdateWeaponConfigs(art);
            List<PowerUpData> powerUps = BuildOrUpdatePowerUpConfigs(art);
            List<BossConfig> bosses = BuildOrUpdateBossConfigs(art);
            List<LevelConfig> levels = BuildOrUpdateLevelConfigs(art, bosses);

            // Guardar ScriptableObjects en disco ANTES de construir prefabs y escenas para evitar referencias {fileID: 0}
            AssetDatabase.SaveAssets();

            PrefabBundle prefabs = BuildOrUpdatePrefabs(art, weapons, skins);
            AssetDatabase.SaveAssets();

            string mainMenuPath = $"{ScenesFolder}/{GameTagsAndLayers.SceneMainMenu}.unity";
            string gameScenePath = $"{ScenesFolder}/{GameTagsAndLayers.SceneGame}.unity";
            string gameOverPath = $"{ScenesFolder}/{GameTagsAndLayers.SceneGameOver}.unity";

            BuildMainMenuScene(mainMenuPath, art, levels, skins);
            BuildGameOverScene(gameOverPath, art);
            BuildGameScene(gameScenePath, art, levels, prefabs);

            RegisterBuildSettings(mainMenuPath, gameScenePath, gameOverPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Dejar MainMenu.unity abierta como escena inicial garantizada
            EditorSceneManager.OpenScene(mainMenuPath, OpenSceneMode.Single);
            Debug.Log("[Arixu Builder] ¡Proyecto actualizado! Escala equilibrada, arena ampliada, power-ups aleatorios y drops de armas en partida.");
        }

        [MenuItem("Tools/Arixu/3. Rebuild GameScene Only", false, 30)]
        public static void RebuildGameSceneOnly()
        {
            EnsureFolderExists(WeaponsFolder);
            EnsureFolderExists(PowerUpsFolder);
            EnsureFolderExists(BossesFolder);
            EnsureFolderExists(SkinsFolder);
            EnsureFolderExists(FontsFolder);
            EnsureTagsAndLayers();
            ConfigurePhysics2DMatrix();
            EnsureCrispTmpFontAsset();

            ArtAssetRegistry art = ArixuIncomingArtImporter.SyncIncomingArt(false);
            List<CharacterSkinConfig> skins = BuildOrUpdateSkinConfigs(art);
            List<WeaponConfig> weapons = BuildOrUpdateWeaponConfigs(art);
            List<PowerUpData> powerUps = BuildOrUpdatePowerUpConfigs(art);
            List<BossConfig> bosses = BuildOrUpdateBossConfigs(art);
            List<LevelConfig> levels = BuildOrUpdateLevelConfigs(art, bosses);
            AssetDatabase.SaveAssets();

            PrefabBundle prefabs = BuildOrUpdatePrefabs(art, weapons, skins);
            AssetDatabase.SaveAssets();

            string gameScenePath = $"{ScenesFolder}/{GameTagsAndLayers.SceneGame}.unity";
            BuildGameScene(gameScenePath, art, levels, prefabs);

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(gameScenePath, OpenSceneMode.Single);
            Debug.Log("[Arixu Builder] GameScene reconstruida con escala equilibrada, power-ups y drops de armas.");
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "ImArixu";
            PlayerSettings.productName = "Unity 2D Arixu";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
        }

        private static void EnsureTagsAndLayers()
        {
            UnityEngine.Object[] tagAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagAssets == null || tagAssets.Length == 0) return;

            SerializedObject tagManager = new SerializedObject(tagAssets[0]);

            // Tags
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            string[] requiredTags =
            {
                GameTagsAndLayers.TagHazard,
                GameTagsAndLayers.TagCollectible,
                GameTagsAndLayers.TagFlyingEnemy,
                GameTagsAndLayers.TagPlayerProjectile,
                GameTagsAndLayers.TagGround,
                GameTagsAndLayers.TagWall,
                GameTagsAndLayers.TagHealthPickup,
                GameTagsAndLayers.TagBoss
            };

            foreach (string tag in requiredTags)
            {
                AddTagIfMissing(tagsProp, tag);
            }

            // User Layers 6..12
            SerializedProperty layersProp = tagManager.FindProperty("layers");
            SetLayerSlot(layersProp, 6, GameTagsAndLayers.LayerGround);
            SetLayerSlot(layersProp, 7, GameTagsAndLayers.LayerPlayer);
            SetLayerSlot(layersProp, 8, GameTagsAndLayers.LayerHazard);
            SetLayerSlot(layersProp, 9, GameTagsAndLayers.LayerCollectible);
            SetLayerSlot(layersProp, 10, GameTagsAndLayers.LayerProjectile);
            SetLayerSlot(layersProp, 11, GameTagsAndLayers.LayerWall);
            SetLayerSlot(layersProp, 12, GameTagsAndLayers.LayerFlyingEnemy);

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddTagIfMissing(SerializedProperty tagsProp, string tag)
        {
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return;
            }

            int index = tagsProp.arraySize;
            tagsProp.InsertArrayElementAtIndex(index);
            tagsProp.GetArrayElementAtIndex(index).stringValue = tag;
        }

        private static void SetLayerSlot(SerializedProperty layersProp, int slotIndex, string layerName)
        {
            if (layersProp == null || slotIndex >= layersProp.arraySize) return;
            SerializedProperty slot = layersProp.GetArrayElementAtIndex(slotIndex);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = layerName;
            }
        }

        private static void ConfigurePhysics2DMatrix()
        {
            int ground = LayerMask.NameToLayer(GameTagsAndLayers.LayerGround);
            int player = LayerMask.NameToLayer(GameTagsAndLayers.LayerPlayer);
            int hazard = LayerMask.NameToLayer(GameTagsAndLayers.LayerHazard);
            int collectible = LayerMask.NameToLayer(GameTagsAndLayers.LayerCollectible);
            int projectile = LayerMask.NameToLayer(GameTagsAndLayers.LayerProjectile);
            int wall = LayerMask.NameToLayer(GameTagsAndLayers.LayerWall);
            int flying = LayerMask.NameToLayer(GameTagsAndLayers.LayerFlyingEnemy);

            IgnoreSafe(projectile, player);
            IgnoreSafe(projectile, collectible);
            IgnoreSafe(projectile, ground);
            IgnoreSafe(projectile, wall);
            IgnoreSafe(projectile, projectile);

            IgnoreSafe(hazard, hazard);
            IgnoreSafe(hazard, collectible);
            IgnoreSafe(hazard, wall);
            IgnoreSafe(hazard, flying);

            IgnoreSafe(collectible, collectible);
            IgnoreSafe(collectible, wall);
            IgnoreSafe(collectible, flying);
            IgnoreSafe(collectible, ground);

            IgnoreSafe(flying, flying);
            IgnoreSafe(flying, wall);
            IgnoreSafe(flying, ground);
        }

        private static void IgnoreSafe(int layerA, int layerB)
        {
            if (layerA >= 0 && layerB >= 0)
            {
                Physics2D.IgnoreLayerCollision(layerA, layerB, true);
            }
        }

        private static List<CharacterSkinConfig> BuildOrUpdateSkinConfigs(ArtAssetRegistry art)
        {
            return new List<CharacterSkinConfig>
            {
                CreateOrUpdateSkin($"{SkinsFolder}/Skin_01_MonoPadel.asset",
                    "mono_padel", "Mono Pádel", 0,
                    art.skinPadelIdle,
                    new[] { art.skinPadelWalk1, art.skinPadelWalk2 },
                    art.skinPadelJump, art.skinPadelCrouch),

                CreateOrUpdateSkin($"{SkinsFolder}/Skin_02_GymRosa.asset",
                    "gym_rosa", "Gym Rosa & Azul", 50,
                    art.skinGymRosaIdle,
                    new[] { art.skinGymRosaWalk1, art.skinGymRosaWalk2 },
                    art.skinGymRosaJump, art.skinGymRosaCrouch),

                CreateOrUpdateSkin($"{SkinsFolder}/Skin_03_GymNegro.asset",
                    "gym_negro", "Gym Negro & Azul", 120,
                    art.skinGymNegroIdle,
                    new[] { art.skinGymNegroWalk1, art.skinGymNegroWalk2 },
                    art.skinGymNegroJump, art.skinGymNegroCrouch)
            };
        }

        private static CharacterSkinConfig CreateOrUpdateSkin(
            string assetPath, string id, string displayName, int unlockCost,
            Sprite idle, Sprite[] walkFrames, Sprite jump, Sprite crouch)
        {
            CharacterSkinConfig cfg = AssetDatabase.LoadAssetAtPath<CharacterSkinConfig>(assetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<CharacterSkinConfig>();
                AssetDatabase.CreateAsset(cfg, assetPath);
            }

            cfg.skinId = id;
            cfg.displayName = displayName;
            cfg.unlockCostBills = unlockCost;
            cfg.previewSprite = idle;
            cfg.idleSprite = idle;
            cfg.walkSprites = walkFrames;
            cfg.jumpSprite = jump;
            cfg.crouchSprite = crouch;
            cfg.attackSprite = null;

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static List<WeaponConfig> BuildOrUpdateWeaponConfigs(ArtAssetRegistry art)
        {
            // Martillo BAN en índice 0 para que sea el ataque principal por defecto al pulsar B / BAN!
            return new List<WeaponConfig>
            {
                CreateOrUpdateWeapon($"{WeaponsFolder}/Weapon_05_MartilloBan.asset",
                    "ban_hammer", "Martillo BAN", "El martillo icónico de ImArixu: lanzamiento lento giratorio con arco y 5 HP de daño.",
                    art.attackBan, new Color(0.18f, 0.92f, 0.35f), 5, 1.15f, 7.8f, 540f, 1.05f, 1, 0f, false, 3.2f, 0,
                    meleeDmg: 1, meleeRangeMult: 1.05f, includeInDrops: true, dropWeight: 0.7f),

                CreateOrUpdateWeapon($"{WeaponsFolder}/Weapon_01_PalaPadel.asset",
                    "padel_racket", "Pala de Pádel", "Rápida y equilibrada para esquivar y rematar en el aire.",
                    art.weaponPadel, new Color(0.65f, 0.35f, 1f), 1, 0.85f, 14f, 540f, 0.9f, 1, 0f, false, 0f, 0,
                    meleeDmg: 1, meleeRangeMult: 1.15f, includeInDrops: true, dropWeight: 1.1f),

                CreateOrUpdateWeapon($"{WeaponsFolder}/Weapon_02_Mancuerna.asset",
                    "gym_dumbbell", "Mancuerna Doble", "Lanza 2 mancuernas en abanico para cubrir más cielo.",
                    art.weaponDumbbell, new Color(0.22f, 0.78f, 1f), 1, 1.1f, 12.8f, 680f, 0.85f, 2, 16f, false, 0f, 25,
                    meleeDmg: 1, meleeRangeMult: 1.0f, includeInDrops: true, dropWeight: 1.15f),

                CreateOrUpdateWeapon($"{WeaponsFolder}/Weapon_03_Kettlebell.asset",
                    "gym_kettlebell", "Pesa Rusa 16kg", "Impacto pesado (daño 2) con ligero arco demoledor contra jefes.",
                    art.weaponKettlebell, new Color(1f, 0.78f, 0.15f), 2, 1.35f, 14.5f, 420f, 0.95f, 1, 0f, false, 4.5f, 50,
                    meleeDmg: 2, meleeRangeMult: 1.05f, includeInDrops: true, dropWeight: 1.0f),

                CreateOrUpdateWeapon($"{WeaponsFolder}/Weapon_04_DiscoGym.asset",
                    "gym_plate", "Disco Olímpico 20kg", "Disco perforante que atraviesa peligros y golpea fuerte (daño 2).",
                    art.weaponWeightPlate, new Color(0.95f, 0.25f, 0.25f), 2, 1.5f, 12.5f, 760f, 1.0f, 1, 0f, true, 0f, 80,
                    meleeDmg: 2, meleeRangeMult: 1.12f, includeInDrops: true, dropWeight: 0.9f)
            };
        }

        private static WeaponConfig CreateOrUpdateWeapon(
            string assetPath, string id, string displayName, string description, Sprite sprite,
            Color burstCol, int damage, float cooldown, float speed, float spin, float scale,
            int count, float spread, bool piercing, float gravityPull, int unlockCost,
            int meleeDmg = 1, float meleeRangeMult = 1f, bool includeInDrops = true, float dropWeight = 1f)
        {
            WeaponConfig cfg = AssetDatabase.LoadAssetAtPath<WeaponConfig>(assetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<WeaponConfig>();
                AssetDatabase.CreateAsset(cfg, assetPath);
            }

            cfg.weaponId = id;
            cfg.displayName = displayName;
            cfg.description = description;
            cfg.iconSprite = sprite;
            cfg.projectileSprite = sprite;
            cfg.projectileTint = Color.white;
            cfg.burstColor = burstCol;
            cfg.damage = damage;
            cfg.cooldown = cooldown;
            cfg.projectileSpeed = speed;
            cfg.spinSpeed = spin;
            cfg.projectileScale = scale;
            cfg.projectileCount = count;
            cfg.spreadAngle = spread;
            cfg.piercing = piercing;
            cfg.gravityPull = gravityPull;
            cfg.meleeDamage = meleeDmg;
            cfg.meleeRangeMultiplier = meleeRangeMult;
            cfg.includeInRandomDrops = includeInDrops;
            cfg.dropWeight = dropWeight;
            cfg.unlockCostBills = unlockCost;

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static List<PowerUpData> BuildOrUpdatePowerUpConfigs(ArtAssetRegistry art)
        {
            return new List<PowerUpData>
            {
                CreateOrUpdatePowerUp($"{PowerUpsFolder}/PowerUp_01_SuperSalto.asset",
                    "super_jump", "Súper Salto", "SÚPER SALTO",
                    "Multiplica la fuerza y altura de salto (+38%) durante 8 segundos.",
                    PowerUpType.SuperJump, 8f, 1.38f, false,
                    art.powerUpSuperJump, new Color(0f, 0.9f, 1f), 1.0f),

                CreateOrUpdatePowerUp($"{PowerUpsFolder}/PowerUp_02_VelocidadExtra.asset",
                    "speed_boost", "Velocidad Extra", "VELOCIDAD",
                    "Aumenta la velocidad de carrera horizontal (+45%) durante 8 segundos.",
                    PowerUpType.SpeedBoost, 8f, 1.45f, false,
                    art.powerUpSpeedBoost, new Color(1f, 0.84f, 0.04f), 1.0f),

                CreateOrUpdatePowerUp($"{PowerUpsFolder}/PowerUp_03_Invisibilidad.asset",
                    "invisibility", "Invisibilidad", "INVISIBLE",
                    "Modo fantasma (alpha 0.34): ignora peligros/bombas y enemigos normales durante 7 segundos (NO anula ataques de Jefes).",
                    PowerUpType.Invisibility, 7f, 0.34f, false,
                    art.powerUpInvisibility, new Color(0.69f, 0.34f, 1f), 0.8f)
            };
        }

        private static PowerUpData CreateOrUpdatePowerUp(
            string assetPath, string id, string displayName, string shortLabel, string description,
            PowerUpType type, float duration, float valueMult, bool affectsBoss,
            Sprite sprite, Color accentCol, float weight)
        {
            PowerUpData cfg = AssetDatabase.LoadAssetAtPath<PowerUpData>(assetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<PowerUpData>();
                AssetDatabase.CreateAsset(cfg, assetPath);
            }

            cfg.powerUpId = id;
            cfg.displayName = displayName;
            cfg.hudShortLabel = shortLabel;
            cfg.description = description;
            cfg.powerUpType = type;
            cfg.durationSeconds = duration;
            cfg.valueMultiplier = valueMult;
            cfg.affectsBossAttacks = affectsBoss;
            cfg.pickupSprite = sprite;
            cfg.hudIconSprite = sprite;
            cfg.accentColor = accentCol;
            cfg.spawnWeight = weight;

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static List<BossConfig> BuildOrUpdateBossConfigs(ArtAssetRegistry art)
        {
            // 3 Jefes principales con vida escalada exactamente: Nivel 1 = 10 HP, Nivel 2 = 20 HP, Nivel 3 = 30 HP
            return new List<BossConfig>
            {
                CreateOrUpdateBoss($"{BossesFolder}/Boss_01_AeroBus.asset",
                    "aero_bus", "EL AERO-BUS TROLL", "Jefe Nivel 1 · Bombardeo Aéreo",
                    art.bossAeroBus, BossAttackPattern.CarpetDropSweep, 10, 3.8f, 1.55f, 5.6f,
                    new Color(0.25f, 0.78f, 1f), 200, 25, 2.4f),

                CreateOrUpdateBoss($"{BossesFolder}/Boss_02_StormCore.asset",
                    "storm_core", "NÚCLEO DE LA TORMENTA", "Jefe Nivel 2 · Ráfagas Violetas",
                    art.bossStormCore, BossAttackPattern.StormPulseVolley, 20, 4.3f, 1.45f, 6.2f,
                    new Color(0.75f, 0.28f, 1f), 350, 45, 2.35f),

                CreateOrUpdateBoss($"{BossesFolder}/Boss_03_MegaLlama.asset",
                    "mega_llama", "MEGA-LLAMA PIÑATA", "Jefe Final Nivel 3 · Lluvia de Botín y Bombas",
                    art.bossMegaLlama, BossAttackPattern.PinataChaosBounce, 30, 4.8f, 1.30f, 6.6f,
                    new Color(0.96f, 0.35f, 0.75f), 500, 75, 2.45f)
            };
        }

        private static BossConfig CreateOrUpdateBoss(
            string assetPath, string id, string bossName, string subtitle, Sprite sprite,
            BossAttackPattern pattern, int maxHp, float moveSpeed, float attackInterval, float projSpeed,
            Color projTint, int rewardScore, int rewardBills, float scale)
        {
            BossConfig cfg = AssetDatabase.LoadAssetAtPath<BossConfig>(assetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<BossConfig>();
                AssetDatabase.CreateAsset(cfg, assetPath);
            }

            cfg.bossId = id;
            cfg.bossName = bossName;
            cfg.subtitle = subtitle;
            cfg.bossSprite = sprite;
            cfg.bossTint = Color.white;
            cfg.enrageTint = new Color(1f, 0.48f, 0.48f);
            cfg.bossScale = scale;
            cfg.attackPattern = pattern;
            cfg.maxHealth = maxHp;
            cfg.moveSpeed = moveSpeed;
            cfg.attackInterval = attackInterval;
            cfg.enrageHealthPercent = 0.4f;
            cfg.projectileTint = projTint;
            cfg.projectileSpeed = projSpeed;
            cfg.rewardScore = rewardScore;
            cfg.rewardBills = rewardBills;

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static List<LevelConfig> BuildOrUpdateLevelConfigs(ArtAssetRegistry art, List<BossConfig> bosses)
        {
            // 3 niveles definidos con progresión de jefe 10 HP -> 20 HP -> 30 HP y Victoria al completar Nivel 3
            return new List<LevelConfig>
            {
                CreateOrUpdateLevel(
                    $"{LevelsFolder}/Level_01_DirectoTranquilo.asset",
                    1, "Directo Tranquilo", art.backgroundLevel1, Color.white, Color.white,
                    120, 1.15f, 0.72f, 4.3f, 3.2f, 3.6f, 1, false,
                    48f, 36f, 12f, 8f, 6f, 5f, 10, 5, 15, 30, bosses.Count > 0 ? bosses[0] : null),

                CreateOrUpdateLevel(
                    $"{LevelsFolder}/Level_02_ChatDescontrolado.asset",
                    2, "Chat Descontrolado", art.backgroundLevel2, Color.white, new Color(0.95f, 0.85f, 1f),
                    380, 0.92f, 0.54f, 5.4f, 3.8f, 4.4f, 2, true,
                    42f, 42f, 18f, 9f, 7.5f, 6f, 15, 10, 20, 40, bosses.Count > 1 ? bosses[1] : null),

                CreateOrUpdateLevel(
                    $"{LevelsFolder}/Level_03_CaosTotal.asset",
                    3, "Caos Total en Stream", art.backgroundLevel3, Color.white, new Color(1f, 0.82f, 0.78f),
                    750, 0.76f, 0.42f, 6.4f, 4.3f, 5.1f, 3, true,
                    38f, 46f, 24f, 10f, 9f, 7f, 20, 15, 25, 50, bosses.Count > 2 ? bosses[2] : null)
            };
        }

        private static LevelConfig CreateOrUpdateLevel(
            string assetPath,
            int number,
            string displayName,
            Sprite bg,
            Color bgTint,
            Color groundTint,
            int targetScore,
            float spawnInterval,
            float minSpawnInterval,
            float hazardSpeed,
            float collectibleSpeed,
            float flyingSpeed,
            int maxFlying,
            bool flyingDrops,
            float coinW,
            float hazardW,
            float flyingW,
            float heartW,
            float powerUpW,
            float weaponDropW,
            int coinPts,
            int billVal,
            int hazardPts,
            int flyingPts,
            BossConfig boss)
        {
            LevelConfig cfg = AssetDatabase.LoadAssetAtPath<LevelConfig>(assetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<LevelConfig>();
                AssetDatabase.CreateAsset(cfg, assetPath);
            }

            cfg.levelNumber = number;
            cfg.levelName = displayName;
            cfg.backgroundSprite = bg;
            cfg.backgroundTint = bgTint;
            cfg.groundTint = groundTint;
            cfg.useTimeGoal = false;
            cfg.targetScoreToAdvance = targetScore;
            cfg.durationSeconds = 45f;
            cfg.spawnInterval = spawnInterval;
            cfg.minSpawnInterval = minSpawnInterval;
            cfg.hazardFallSpeed = hazardSpeed;
            cfg.collectibleFallSpeed = collectibleSpeed;
            cfg.flyingEnemySpeed = flyingSpeed;
            cfg.maxActiveFlyingEnemies = maxFlying;
            cfg.flyingEnemyMinY = 0.8f;
            cfg.flyingEnemyMaxY = 3.4f;
            cfg.flyingEnemiesDropHazards = flyingDrops;
            cfg.coinWeight = coinW;
            cfg.hazardWeight = hazardW;
            cfg.flyingEnemyWeight = flyingW;
            cfg.heartPickupWeight = heartW;
            cfg.powerUpWeight = powerUpW;
            cfg.weaponDropWeight = weaponDropW;
            cfg.coinPoints = coinPts;
            cfg.billValue = billVal;
            cfg.hazardDestroyPoints = hazardPts;
            cfg.flyingEnemyKillPoints = flyingPts;
            cfg.levelBoss = boss;
            cfg.spawnBossAtLevelGoal = boss != null;

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static PrefabBundle BuildOrUpdatePrefabs(ArtAssetRegistry art, List<WeaponConfig> weapons, List<CharacterSkinConfig> skins)
        {
            var bundle = new PrefabBundle();

            // 1. Proyectil Martillo BAN / Arma (daño 5 HP, trayectoria lenta girando con arco)
            GameObject banGo = CreateSpriteObject("Projectile_Ban", art.attackBan, GameTagsAndLayers.SortingFX, 5, 1.05f);
            banGo.tag = GameTagsAndLayers.TagPlayerProjectile;
            SetLayerSafe(banGo, GameTagsAndLayers.LayerProjectile);
            CircleCollider2D banCol = banGo.AddComponent<CircleCollider2D>();
            banCol.isTrigger = true;
            banCol.radius = 0.45f;
            BanProjectile2D banComp = banGo.AddComponent<BanProjectile2D>();
            SerializedObject banSo = new SerializedObject(banComp);
            banSo.FindProperty("speed").floatValue = 7.8f;
            banSo.FindProperty("spinSpeed").floatValue = 540f;
            banSo.FindProperty("maxLifetime").floatValue = 4.0f;
            banSo.FindProperty("gravityPull").floatValue = 3.2f;
            banSo.FindProperty("damage").intValue = 5;
            banSo.FindProperty("destroyOnHit").boolValue = true;
            banSo.ApplyModifiedPropertiesWithoutUndo();
            GameObject banPrefabGo = SaveAndDestroyTempPrefab(banGo, $"{PrefabsFolder}/Projectile_Ban.prefab");
            bundle.BanProjectile = banPrefabGo.GetComponent<BanProjectile2D>();

            // 2. Jugador ImArixu (escala equilibrada ~1.95 con más espacio horizontal/vertical en cámara 5.4)
            GameObject playerGo = new GameObject("Player_ImArixu");
            playerGo.tag = GameTagsAndLayers.TagPlayer;
            SetLayerSafe(playerGo, GameTagsAndLayers.LayerPlayer);

            Sprite defaultPlayerSprite = art.skinPadelIdle != null ? art.skinPadelIdle : art.playerImArixu;
            GameObject visualGo = CreateSpriteObject("Visual", defaultPlayerSprite, GameTagsAndLayers.SortingPlayer, 10, 1.95f);
            visualGo.transform.SetParent(playerGo.transform, false);
            SpriteRenderer playerSr = visualGo.GetComponent<SpriteRenderer>();

            Rigidbody2D playerRb = playerGo.AddComponent<Rigidbody2D>();
            playerRb.gravityScale = 3.2f;
            playerRb.freezeRotation = true;
            playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D playerCol = playerGo.AddComponent<BoxCollider2D>();
            playerCol.size = new Vector2(0.90f, 1.78f);
            playerCol.offset = new Vector2(0f, -0.04f);

            GameObject groundCheck = new GameObject("GroundCheck");
            groundCheck.transform.SetParent(playerGo.transform, false);
            groundCheck.transform.localPosition = new Vector3(0f, -0.95f, 0f);

            GameObject attackOrigin = new GameObject("AttackOrigin");
            attackOrigin.transform.SetParent(playerGo.transform, false);
            attackOrigin.transform.localPosition = new Vector3(0f, 1.02f, 0f);

            PadelSwingHitbox2D swingHitbox = playerGo.AddComponent<PadelSwingHitbox2D>();
            SerializedObject swingSo = new SerializedObject(swingHitbox);
            swingSo.FindProperty("swingOffset").vector2Value = new Vector2(0.72f, 0.35f);
            swingSo.FindProperty("swingRadius").floatValue = 1.90f;
            swingSo.ApplyModifiedPropertiesWithoutUndo();

            PlayerController2D playerCtrl = playerGo.AddComponent<PlayerController2D>();
            SerializedObject playerSo = new SerializedObject(playerCtrl);
            playerSo.FindProperty("moveSpeed").floatValue = 9.4f;
            playerSo.FindProperty("jumpForce").floatValue = 14.2f;
            playerSo.FindProperty("horizontalMargin").floatValue = 0.75f;
            playerSo.FindProperty("swingHitbox").objectReferenceValue = swingHitbox;
            playerSo.FindProperty("groundCheckPoint").objectReferenceValue = groundCheck.transform;
            playerSo.FindProperty("groundCheckSize").vector2Value = new Vector2(0.84f, 0.22f);
            playerSo.FindProperty("attackOrigin").objectReferenceValue = attackOrigin.transform;
            playerSo.FindProperty("banProjectilePrefab").objectReferenceValue = bundle.BanProjectile;
            playerSo.FindProperty("spriteRenderer").objectReferenceValue = playerSr;
            playerSo.FindProperty("restrictCyclingToCollectedInRun").boolValue = true;
            playerSo.FindProperty("showEquippedWeaponAtOrigin").boolValue = true;
            SerializedProperty weaponsProp = playerSo.FindProperty("availableWeapons");
            weaponsProp.arraySize = weapons.Count;
            for (int i = 0; i < weapons.Count; i++)
            {
                weaponsProp.GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
            }
            int groundLayerIdx = LayerMask.NameToLayer(GameTagsAndLayers.LayerGround);
            if (groundLayerIdx >= 0)
            {
                playerSo.FindProperty("groundLayer").intValue = 1 << groundLayerIdx;
            }
            playerSo.ApplyModifiedPropertiesWithoutUndo();

            PlayerAnimator2D playerAnim = playerGo.AddComponent<PlayerAnimator2D>();
            SerializedObject animSo = new SerializedObject(playerAnim);
            animSo.FindProperty("spriteRenderer").objectReferenceValue = playerSr;
            SerializedProperty skinsProp = animSo.FindProperty("availableSkins");
            skinsProp.arraySize = skins.Count;
            for (int i = 0; i < skins.Count; i++)
            {
                skinsProp.GetArrayElementAtIndex(i).objectReferenceValue = skins[i];
            }
            animSo.ApplyModifiedPropertiesWithoutUndo();

            bundle.Player = SaveAndDestroyTempPrefab(playerGo, $"{PrefabsFolder}/Player_ImArixu.prefab");

            // 3. Compañero Simba (escala equilibrada ~1.28 proporcional a ImArixu)
            GameObject simbaGo = CreateSpriteObject("Companion_Simba", art.companionSimba, GameTagsAndLayers.SortingPlayer, 8, 1.28f);
            CircleCollider2D simbaCol = simbaGo.AddComponent<CircleCollider2D>();
            simbaCol.isTrigger = true;
            simbaCol.radius = 0.42f;
            simbaGo.AddComponent<SimbaCompanion2D>();
            bundle.Simba = SaveAndDestroyTempPrefab(simbaGo, $"{PrefabsFolder}/Companion_Simba.prefab");

            // 4. Billete Coleccionable estilo GTA VI ($)
            Sprite billSprite = art.viceBill != null ? art.viceBill : art.coin;
            GameObject coinGo = CreateSpriteObject("Collectible_Coin", billSprite, GameTagsAndLayers.SortingGameplay, 4, 0.92f);
            coinGo.tag = GameTagsAndLayers.TagCollectible;
            SetLayerSafe(coinGo, GameTagsAndLayers.LayerCollectible);
            CircleCollider2D coinCol = coinGo.AddComponent<CircleCollider2D>();
            coinCol.isTrigger = true;
            coinCol.radius = 0.44f;
            Collectible coinComp = coinGo.AddComponent<Collectible>();
            SerializedObject coinSo = new SerializedObject(coinComp);
            coinSo.FindProperty("collectibleType").enumValueIndex = (int)CollectibleType.ViceBill;
            coinSo.FindProperty("pointValue").intValue = 10;
            coinSo.FindProperty("billValue").intValue = 5;
            coinSo.ApplyModifiedPropertiesWithoutUndo();
            bundle.Coin = SaveAndDestroyTempPrefab(coinGo, $"{PrefabsFolder}/Collectible_Coin.prefab").GetComponent<Collectible>();

            // 5. Pickup Corazón (Vida Extra)
            GameObject heartGo = CreateSpriteObject("Pickup_Heart", art.heartPickup, GameTagsAndLayers.SortingGameplay, 5, 0.85f);
            heartGo.tag = GameTagsAndLayers.TagHealthPickup;
            SetLayerSafe(heartGo, GameTagsAndLayers.LayerCollectible);
            CircleCollider2D heartCol = heartGo.AddComponent<CircleCollider2D>();
            heartCol.isTrigger = true;
            heartCol.radius = 0.42f;
            Collectible heartComp = heartGo.AddComponent<Collectible>();
            SerializedObject heartSo = new SerializedObject(heartComp);
            heartSo.FindProperty("collectibleType").enumValueIndex = (int)CollectibleType.ExtraLife;
            heartSo.FindProperty("healAmount").intValue = 1;
            heartSo.ApplyModifiedPropertiesWithoutUndo();
            bundle.HeartPickup = SaveAndDestroyTempPrefab(heartGo, $"{PrefabsFolder}/Pickup_Heart.prefab").GetComponent<Collectible>();

            // 6. Peligro Cayendo
            GameObject hazardGo = CreateSpriteObject("Hazard_Falling", art.fallingHazard, GameTagsAndLayers.SortingGameplay, 6, 0.9f);
            hazardGo.tag = GameTagsAndLayers.TagHazard;
            SetLayerSafe(hazardGo, GameTagsAndLayers.LayerHazard);
            CircleCollider2D hazardCol = hazardGo.AddComponent<CircleCollider2D>();
            hazardCol.isTrigger = true;
            hazardCol.radius = 0.42f;
            hazardGo.AddComponent<FallingHazard>();
            bundle.Hazard = SaveAndDestroyTempPrefab(hazardGo, $"{PrefabsFolder}/Hazard_Falling.prefab").GetComponent<FallingHazard>();

            // 7. Enemigo Volador (Helicóptero)
            GameObject heliGo = CreateSpriteObject("Enemy_Helicopter", art.enemyHelicopter, GameTagsAndLayers.SortingGameplay, 7, 1.35f);
            heliGo.tag = GameTagsAndLayers.TagFlyingEnemy;
            SetLayerSafe(heliGo, GameTagsAndLayers.LayerFlyingEnemy);
            BoxCollider2D heliCol = heliGo.AddComponent<BoxCollider2D>();
            heliCol.isTrigger = true;
            heliCol.size = new Vector2(1.25f, 0.72f);
            heliGo.AddComponent<FlyingEnemy>();
            bundle.Helicopter = SaveAndDestroyTempPrefab(heliGo, $"{PrefabsFolder}/Enemy_Helicopter.prefab").GetComponent<FlyingEnemy>();

            // 8. Proyectil de Jefe
            GameObject bossProjGo = CreateSpriteObject("Boss_Projectile", art.bossProjectile, GameTagsAndLayers.SortingGameplay, 8, 0.72f);
            bossProjGo.tag = GameTagsAndLayers.TagHazard;
            SetLayerSafe(bossProjGo, GameTagsAndLayers.LayerHazard);
            CircleCollider2D bpCol = bossProjGo.AddComponent<CircleCollider2D>();
            bpCol.isTrigger = true;
            bpCol.radius = 0.36f;
            bossProjGo.AddComponent<BossProjectile2D>();
            bundle.BossProjectile = SaveAndDestroyTempPrefab(bossProjGo, $"{PrefabsFolder}/Boss_Projectile.prefab").GetComponent<BossProjectile2D>();

            // 9. Jefe Modular (configurado al vuelo con BossConfig; hitbox amplio y fiable para pala, BAN y parry)
            GameObject bossGo = CreateSpriteObject("Boss_Modular", art.bossAeroBus, GameTagsAndLayers.SortingGameplay, 9, 2.2f);
            bossGo.tag = GameTagsAndLayers.TagBoss;
            SetLayerSafe(bossGo, GameTagsAndLayers.LayerFlyingEnemy);
            BoxCollider2D bossCol = bossGo.AddComponent<BoxCollider2D>();
            bossCol.isTrigger = true;
            bossCol.size = new Vector2(2.3f, 1.55f);
            bossGo.AddComponent<BossController2D>();
            bundle.Boss = SaveAndDestroyTempPrefab(bossGo, $"{PrefabsFolder}/Boss_Modular.prefab").GetComponent<BossController2D>();

            // 10. Pickup Power-Up Temporal (Súper Salto, Velocidad Extra, Invisibilidad)
            GameObject puGo = CreateSpriteObject("Pickup_PowerUp", art.powerUpSuperJump, GameTagsAndLayers.SortingGameplay, 8, 0.92f);
            puGo.tag = GameTagsAndLayers.TagCollectible;
            SetLayerSafe(puGo, GameTagsAndLayers.LayerCollectible);
            CircleCollider2D puCol = puGo.AddComponent<CircleCollider2D>();
            puCol.isTrigger = true;
            puCol.radius = 0.48f;
            puGo.AddComponent<PowerUpPickup>();
            bundle.PowerUpPickup = SaveAndDestroyTempPrefab(puGo, $"{PrefabsFolder}/Pickup_PowerUp.prefab").GetComponent<PowerUpPickup>();

            // 11. Cápsula / Caja de Arma Aleatoria en Partida
            GameObject wdGo = CreateSpriteObject("Pickup_WeaponDrop", art.weaponDropCrate, GameTagsAndLayers.SortingGameplay, 8, 1.05f);
            wdGo.tag = GameTagsAndLayers.TagCollectible;
            SetLayerSafe(wdGo, GameTagsAndLayers.LayerCollectible);
            CircleCollider2D wdCol = wdGo.AddComponent<CircleCollider2D>();
            wdCol.isTrigger = true;
            wdCol.radius = 0.52f;
            GameObject wdIconObj = new GameObject("WeaponIcon");
            wdIconObj.transform.SetParent(wdGo.transform, false);
            SpriteRenderer wdIconSr = wdIconObj.AddComponent<SpriteRenderer>();
            wdIconSr.sprite = art.weaponDumbbell;
            wdIconSr.sortingLayerName = GameTagsAndLayers.SortingGameplay;
            wdIconSr.sortingOrder = 10;
            WeaponDropPickup wdComp = wdGo.AddComponent<WeaponDropPickup>();
            SerializedObject wdSo = new SerializedObject(wdComp);
            wdSo.FindProperty("frameRenderer").objectReferenceValue = wdGo.GetComponent<SpriteRenderer>();
            wdSo.FindProperty("weaponIconRenderer").objectReferenceValue = wdIconSr;
            wdSo.ApplyModifiedPropertiesWithoutUndo();
            bundle.WeaponDropPickup = SaveAndDestroyTempPrefab(wdGo, $"{PrefabsFolder}/Pickup_WeaponDrop.prefab").GetComponent<WeaponDropPickup>();

            return bundle;
        }

        private static ArtAssetRegistry LoadArtFromDisk()
        {
            return AssetDatabase.LoadAssetAtPath<ArtAssetRegistry>(ArixuIncomingArtImporter.RegistryAssetPath);
        }

        private static List<CharacterSkinConfig> LoadSkinsFromDisk()
        {
            return new List<CharacterSkinConfig>
            {
                AssetDatabase.LoadAssetAtPath<CharacterSkinConfig>($"{SkinsFolder}/Skin_01_MonoPadel.asset"),
                AssetDatabase.LoadAssetAtPath<CharacterSkinConfig>($"{SkinsFolder}/Skin_02_GymRosa.asset"),
                AssetDatabase.LoadAssetAtPath<CharacterSkinConfig>($"{SkinsFolder}/Skin_03_GymNegro.asset")
            };
        }

        private static List<LevelConfig> LoadLevelsFromDisk()
        {
            return new List<LevelConfig>
            {
                AssetDatabase.LoadAssetAtPath<LevelConfig>($"{LevelsFolder}/Level_01_DirectoTranquilo.asset"),
                AssetDatabase.LoadAssetAtPath<LevelConfig>($"{LevelsFolder}/Level_02_ChatDescontrolado.asset"),
                AssetDatabase.LoadAssetAtPath<LevelConfig>($"{LevelsFolder}/Level_03_CaosTotal.asset")
            };
        }

        private static List<PowerUpData> LoadPowerUpsFromDisk()
        {
            return new List<PowerUpData>
            {
                AssetDatabase.LoadAssetAtPath<PowerUpData>($"{PowerUpsFolder}/PowerUp_01_SuperSalto.asset"),
                AssetDatabase.LoadAssetAtPath<PowerUpData>($"{PowerUpsFolder}/PowerUp_02_VelocidadExtra.asset"),
                AssetDatabase.LoadAssetAtPath<PowerUpData>($"{PowerUpsFolder}/PowerUp_03_Invisibilidad.asset")
            };
        }

        private static List<WeaponConfig> LoadWeaponsFromDisk()
        {
            return new List<WeaponConfig>
            {
                AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{WeaponsFolder}/Weapon_05_MartilloBan.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{WeaponsFolder}/Weapon_01_PalaPadel.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{WeaponsFolder}/Weapon_02_Mancuerna.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{WeaponsFolder}/Weapon_03_Kettlebell.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{WeaponsFolder}/Weapon_04_DiscoGym.asset")
            };
        }

        private static PrefabBundle LoadPrefabsFromDisk()
        {
            return new PrefabBundle
            {
                Player = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Player_ImArixu.prefab"),
                Simba = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Companion_Simba.prefab"),
                BanProjectile = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Projectile_Ban.prefab")?.GetComponent<BanProjectile2D>(),
                Coin = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Collectible_Coin.prefab")?.GetComponent<Collectible>(),
                HeartPickup = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Pickup_Heart.prefab")?.GetComponent<Collectible>(),
                PowerUpPickup = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Pickup_PowerUp.prefab")?.GetComponent<PowerUpPickup>(),
                WeaponDropPickup = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Pickup_WeaponDrop.prefab")?.GetComponent<WeaponDropPickup>(),
                Hazard = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Hazard_Falling.prefab")?.GetComponent<FallingHazard>(),
                Helicopter = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Enemy_Helicopter.prefab")?.GetComponent<FlyingEnemy>(),
                Boss = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Boss_Modular.prefab")?.GetComponent<BossController2D>(),
                BossProjectile = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Boss_Projectile.prefab")?.GetComponent<BossProjectile2D>()
            };
        }

        private static void BuildMainMenuScene(string scenePath, ArtAssetRegistry art, List<LevelConfig> levels, List<CharacterSkinConfig> skins)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Recargar assets desde disco tras NewScene(Single) porque Unity descarga assets no referenciados al cambiar de escena
            art = LoadArtFromDisk();
            levels = LoadLevelsFromDisk();
            skins = LoadSkinsFromDisk();
            cachedTmpFont = LoadTmpFontFromDisk();

            CreateMainCamera();
            CreateEventSystem();
            CreateGameManagerObject(levels);
            CreatePersistentAudioManager();

            Canvas canvas = CreateUiCanvas("MainMenu_Canvas");

            // Fondo protagonista a pantalla completa (pistas de pádel / azotea) sin recortes ni oscurecimiento excesivo
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(canvas.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = art.backgroundLevel1;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;
            RectTransform bgRt = bgImg.rectTransform;
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            AspectRatioFitter bgFitter = bgObj.AddComponent<AspectRatioFitter>();
            bgFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            bgFitter.aspectRatio = 16f / 9f;

            // Viñeta nocturna muy suave (14%) para dar contraste a textos dejando las pistas 100% visibles
            CreateFullScreenImage(canvas.transform, "NightTintOverlay", null, ArixuThemeColors.WithAlpha(ArixuThemeColors.PanelBase, 0.14f));

            RectTransform safeRoot = CreateSafeAreaRoot(canvas.transform);

            // Barra superior compacta translúcida (58% opacidad)
            RectTransform headerBar = CreateAnchoredPanel(safeRoot, "HeaderStatsBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(-64f, 54f), ArixuThemeColors.WithAlpha(ArixuThemeColors.TopHudGlass, 0.58f));
            AddNeonBorder(headerBar.gameObject, ArixuThemeColors.WithAlpha(ArixuThemeColors.ArcadeGold, 0.8f), 2f);
            TMP_Text highScoreTxt = CreateText(headerBar, "HighScoreText", "RÉCORD: 0   |   MEJOR NIVEL: 1/3   |   BANCO: $0",
                25, FontStyle.Bold, ArixuThemeColors.ArcadeGold, Vector2.zero, new Vector2(1420f, 44f));

            // ZONA IZQUIERDA (sin caja opaca: el logo oficial flota limpio sobre el cielo y las pistas)
            Sprite heroLogo = art.logoArixu != null ? art.logoArixu : art.appIcon;
            if (heroLogo != null)
            {
                Image logoImg = CreateUiImage(safeRoot, "OfficialLogo", heroLogo, new Vector2(-590f, 125f), new Vector2(360f, 360f));
                logoImg.preserveAspect = true;
                logoImg.gameObject.AddComponent<ArixuMenuCharacterFloat>();
            }
            TextMeshProUGUI titleTxt = CreateText(safeRoot, "TitleText", "UNITY 2D\nARIXU", 58, FontStyle.Bold, ArixuThemeColors.TextPrimary, new Vector2(-590f, -110f), new Vector2(460f, 140f));
            titleTxt.enableVertexGradient = true;
            titleTxt.colorGradient = new VertexGradient(ArixuThemeColors.TextPrimary, ArixuThemeColors.TextPrimary, ArixuThemeColors.NeonCyan, ArixuThemeColors.ElectricMagenta);
            CreateText(safeRoot, "SubtitleText", "ARCADE EDITION · ANDROID & PC", 20, FontStyle.Bold, ArixuThemeColors.NeonCyan, new Vector2(-590f, -198f), new Vector2(460f, 36f));

            // ZONA CENTRAL COMPACTA Y SEMITRANSPARENTE (44% opacidad, elevada para dejar ver la pista abajo)
            RectTransform buttonsPanel = CreatePanel(safeRoot, "MainButtonsPanel", new Vector2(486f, 504f), ArixuThemeColors.WithAlpha(ArixuThemeColors.PanelBase, 0.44f));
            buttonsPanel.anchoredPosition = new Vector2(0f, 65f);
            AddNeonBorder(buttonsPanel.gameObject, ArixuThemeColors.WithAlpha(ArixuThemeColors.NeonCyan, 0.9f), 2.5f);

            Button playBtn = CreateThemedButton(buttonsPanel, "PlayButton", "▶  PLAY", new Vector2(0f, 185f), new Vector2(436f, 84f),
                ArixuThemeColors.ElectricMagenta, ArixuThemeColors.TextPrimary, ArixuThemeColors.ArcadeGold, 35);

            Button levelsBtn = CreateThemedButton(buttonsPanel, "LevelsButton", "NIVELES (1 – 3)", new Vector2(0f, 88f), new Vector2(436f, 68f),
                ArixuThemeColors.NeonCyan, ArixuThemeColors.PanelBase, ArixuThemeColors.TextPrimary, 27);

            Button audioBtn = CreateThemedButton(buttonsPanel, "AudioButton", "AUDIO: 85%", new Vector2(-112f, 2f), new Vector2(212f, 64f),
                ArixuThemeColors.ViceGreen, ArixuThemeColors.PanelBase, ArixuThemeColors.TextPrimary, 22);
            TMP_Text audioBtnLabel = audioBtn.GetComponentInChildren<TMP_Text>();

            Button settingsBtn = CreateThemedButton(buttonsPanel, "SettingsButton", "AJUSTES", new Vector2(112f, 2f), new Vector2(212f, 64f),
                ArixuThemeColors.NeonPurple, ArixuThemeColors.TextPrimary, ArixuThemeColors.NeonCyan, 24);

            Button creditsBtn = CreateThemedButton(buttonsPanel, "CreditsButton", "RÉCORD / CRÉDITOS", new Vector2(0f, -84f), new Vector2(436f, 64f),
                ArixuThemeColors.WithAlpha(ArixuThemeColors.SubPanel, 0.85f), ArixuThemeColors.ArcadeGold, ArixuThemeColors.ArcadeGold, 24);

            Button quitBtn = CreateThemedButton(buttonsPanel, "QuitButton", "SALIR", new Vector2(0f, -172f), new Vector2(260f, 54f),
                ArixuThemeColors.WithAlpha(ArixuThemeColors.ButtonNeutral, 0.82f), ArixuThemeColors.TextSecondary, ArixuThemeColors.WithAlpha(ArixuThemeColors.NeonCyan, 0.6f), 22);

            // ZONA DERECHA COMPACTA Y SEMITRANSPARENTE (48% opacidad): Tienda + Selector de Estilos de ImArixu
            RectTransform skinBox = CreatePanel(safeRoot, "SkinSelectorBox", new Vector2(400f, 514f), ArixuThemeColors.WithAlpha(ArixuThemeColors.SubPanel, 0.48f));
            skinBox.anchoredPosition = new Vector2(595f, 65f);
            AddNeonBorder(skinBox.gameObject, ArixuThemeColors.WithAlpha(ArixuThemeColors.ElectricMagenta, 0.92f), 2.5f);

            TMP_Text skinNameTxt = CreateText(skinBox, "SkinNameText", "ESTILO 1/3: MONO PÁDEL", 20, FontStyle.Bold, ArixuThemeColors.NeonCyan, new Vector2(0f, 220f), new Vector2(372f, 38f));

            Sprite initialSkinSprite = art.skinPadelIdle != null ? art.skinPadelIdle : art.playerImArixu;
            Image skinPreviewImg = CreateUiImage(skinBox, "SkinPreviewImage", initialSkinSprite, new Vector2(0f, 34f), new Vector2(250f, 286f));
            skinPreviewImg.preserveAspect = true;
            ArixuMenuCharacterFloat charFloat = skinPreviewImg.gameObject.AddComponent<ArixuMenuCharacterFloat>();
            SerializedObject cfSo = new SerializedObject(charFloat);
            cfSo.FindProperty("phaseOffset").floatValue = 1.6f;
            cfSo.FindProperty("floatAmplitude").floatValue = 7f;
            cfSo.ApplyModifiedPropertiesWithoutUndo();

            Button prevSkinBtn = CreateThemedButton(skinBox, "PrevSkinButton", "<", new Vector2(-156f, 34f), new Vector2(56f, 68f),
                ArixuThemeColors.NeonPurple, ArixuThemeColors.TextPrimary, ArixuThemeColors.NeonCyan, 30);
            Button nextSkinBtn = CreateThemedButton(skinBox, "NextSkinButton", ">", new Vector2(156f, 34f), new Vector2(56f, 68f),
                ArixuThemeColors.NeonPurple, ArixuThemeColors.TextPrimary, ArixuThemeColors.NeonCyan, 30);

            Button skinActionBtn = CreateThemedButton(skinBox, "SkinActionButton", "EQUIPADO", new Vector2(0f, -150f), new Vector2(332f, 56f),
                ArixuThemeColors.ViceGreen, ArixuThemeColors.PanelBase, ArixuThemeColors.ArcadeGold, 22);
            TMP_Text skinActionLabel = skinActionBtn.GetComponentInChildren<TMP_Text>();
            Image skinActionBg = skinActionBtn.GetComponent<Image>();

            TMP_Text skinFeedbackTxt = CreateText(skinBox, "SkinFeedbackText", "Desbloquea estilos con billetes ($)", 16, FontStyle.Bold, ArixuThemeColors.TextSecondary, new Vector2(0f, -214f), new Vector2(368f, 36f));

            // Barra inferior fina de controles (62% opacidad) sin tapar la pista
            RectTransform footerBar = CreateAnchoredPanel(safeRoot, "ControlsFooterBar",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(-64f, 46f), ArixuThemeColors.WithAlpha(ArixuThemeColors.TopHudGlass, 0.62f));
            AddNeonBorder(footerBar.gameObject, ArixuThemeColors.WithAlpha(ArixuThemeColors.NeonCyan, 0.55f), 1.5f);
            CreateText(footerBar, "ControlsHintText",
                "PC: Mover (A/D o ←/→) · Saltar (↑ / W) · Golpear/Pala (ESPACIO) · BAN (B) · Agachar (S/↓) · Arma (Q/E)   |   ANDROID: Táctil",
                19, FontStyle.Bold, ArixuThemeColors.TextPrimary, Vector2.zero, new Vector2(1740f, 38f));

            // SUBPANEL 1: Selección de Niveles (1–3)
            RectTransform levelsPanel = CreatePanel(safeRoot, "LevelsSelectPanel", new Vector2(820f, 620f), ArixuThemeColors.PanelBase);
            AddNeonBorder(levelsPanel.gameObject, ArixuThemeColors.NeonCyan, 3f);
            CreateText(levelsPanel, "LevelsTitle", "SELECCIONAR NIVEL", 44, FontStyle.Bold, ArixuThemeColors.NeonCyan, new Vector2(0f, 235f), new Vector2(740f, 64f));
            Button lvl1Btn = CreateThemedButton(levelsPanel, "Level1Button", "NIVEL 1 · Directo Tranquilo (Jefe 10 HP)", new Vector2(0f, 115f), new Vector2(680f, 82f),
                ArixuThemeColors.SubPanel, ArixuThemeColors.TextPrimary, ArixuThemeColors.NeonCyan, 26);
            Button lvl2Btn = CreateThemedButton(levelsPanel, "Level2Button", "NIVEL 2 · Chat Descontrolado (Jefe 20 HP)", new Vector2(0f, 10f), new Vector2(680f, 82f),
                ArixuThemeColors.SubPanel, ArixuThemeColors.TextPrimary, ArixuThemeColors.NeonPurple, 26);
            Button lvl3Btn = CreateThemedButton(levelsPanel, "Level3Button", "NIVEL 3 · Caos Total en Stream (Jefe 30 HP)", new Vector2(0f, -95f), new Vector2(680f, 82f),
                ArixuThemeColors.SubPanel, ArixuThemeColors.TextPrimary, ArixuThemeColors.ElectricMagenta, 26);
            Button closeLevelsBtn = CreateThemedButton(levelsPanel, "CloseLevelsButton", "VOLVER", new Vector2(0f, -225f), new Vector2(300f, 66f),
                ArixuThemeColors.ButtonNeutral, ArixuThemeColors.TextPrimary, ArixuThemeColors.NeonCyan, 26);
            levelsPanel.gameObject.SetActive(false);

            // SUBPANEL 2: Audio Rápido
            RectTransform audioPanel = CreatePanel(safeRoot, "QuickAudioPanel", new Vector2(760f, 430f), ArixuThemeColors.PanelBase);
            AddNeonBorder(audioPanel.gameObject, ArixuThemeColors.ViceGreen, 3f);
            CreateText(audioPanel, "AudioTitle", "AUDIO RÁPIDO", 44, FontStyle.Bold, ArixuThemeColors.ViceGreen, new Vector2(0f, 150f), new Vector2(660f, 60f));
            TMP_Text quickVolTxt = CreateText(audioPanel, "QuickVolumeText", "VOLUMEN: 85%", 28, FontStyle.Bold, ArixuThemeColors.ArcadeGold, new Vector2(0f, 65f), new Vector2(620f, 44f));
            Slider quickVolSlider = CreateInteractiveSlider(audioPanel, "QuickVolumeSlider", new Vector2(0f, 12f), new Vector2(580f, 34f));
            Button quickMuteBtn = CreateThemedButton(audioPanel, "QuickMuteButton", "MUTEAR SONIDO", new Vector2(0f, -68f), new Vector2(360f, 64f),
                ArixuThemeColors.ViceGreen, ArixuThemeColors.PanelBase, ArixuThemeColors.TextPrimary, 26);
            TMP_Text quickMuteLabel = quickMuteBtn.GetComponentInChildren<TMP_Text>();
            Image quickMuteBg = quickMuteBtn.GetComponent<Image>();
            Button closeAudioBtn = CreateThemedButton(audioPanel, "CloseAudioButton", "VOLVER", new Vector2(0f, -155f), new Vector2(260f, 58f),
                ArixuThemeColors.ButtonNeutral, ArixuThemeColors.TextPrimary, ArixuThemeColors.NeonCyan, 24);
            audioPanel.gameObject.SetActive(false);

            // SUBPANEL 3: Récord y Créditos de la Comunidad
            RectTransform creditsPanel = CreatePanel(safeRoot, "CreditsPanel", new Vector2(880f, 560f), ArixuThemeColors.PanelBase);
            AddNeonBorder(creditsPanel.gameObject, ArixuThemeColors.ArcadeGold, 3f);
            CreateText(creditsPanel, "CreditsTitle", "RÉCORD Y CRÉDITOS", 44, FontStyle.Bold, ArixuThemeColors.ArcadeGold, new Vector2(0f, 215f), new Vector2(760f, 60f));
            RectTransform creditsInner = CreatePanel(creditsPanel, "CreditsBox", new Vector2(780f, 290f), ArixuThemeColors.SubPanel);
            creditsInner.anchoredPosition = new Vector2(0f, 10f);
            AddNeonBorder(creditsInner.gameObject, ArixuThemeColors.WithAlpha(ArixuThemeColors.NeonCyan, 0.7f), 2f);
            TextMeshProUGUI creditsSummaryTxt = CreateText(creditsInner, "CreditsSummaryText", "Cargando récord y créditos...",
                23, FontStyle.Normal, ArixuThemeColors.TextPrimary, Vector2.zero, new Vector2(730f, 260f));
            creditsSummaryTxt.alignment = TextAlignmentOptions.MidlineLeft;
            Button closeCreditsBtn = CreateThemedButton(creditsPanel, "CloseCreditsButton", "VOLVER", new Vector2(0f, -205f), new Vector2(300f, 64f),
                ArixuThemeColors.NeonPurple, ArixuThemeColors.TextPrimary, ArixuThemeColors.ArcadeGold, 26);
            creditsPanel.gameObject.SetActive(false);

            // SUBPANEL 4: Ajustes Completos
            SettingsMenuController settingsMenu = BuildSettingsOverlay(safeRoot);

            MainMenuController ctrl = canvas.gameObject.AddComponent<MainMenuController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("highScoreText").objectReferenceValue = highScoreTxt;
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("levelsButton").objectReferenceValue = levelsBtn;
            so.FindProperty("audioButton").objectReferenceValue = audioBtn;
            so.FindProperty("audioButtonLabel").objectReferenceValue = audioBtnLabel;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("creditsButton").objectReferenceValue = creditsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;
            so.FindProperty("settingsMenu").objectReferenceValue = settingsMenu;
            so.FindProperty("levelsPanel").objectReferenceValue = levelsPanel.gameObject;
            so.FindProperty("level1Button").objectReferenceValue = lvl1Btn;
            so.FindProperty("level2Button").objectReferenceValue = lvl2Btn;
            so.FindProperty("level3Button").objectReferenceValue = lvl3Btn;
            so.FindProperty("closeLevelsButton").objectReferenceValue = closeLevelsBtn;
            so.FindProperty("quickAudioPanel").objectReferenceValue = audioPanel.gameObject;
            so.FindProperty("quickVolumeSlider").objectReferenceValue = quickVolSlider;
            so.FindProperty("quickVolumeText").objectReferenceValue = quickVolTxt;
            so.FindProperty("quickMuteButton").objectReferenceValue = quickMuteBtn;
            so.FindProperty("quickMuteLabel").objectReferenceValue = quickMuteLabel;
            so.FindProperty("quickMuteBg").objectReferenceValue = quickMuteBg;
            so.FindProperty("closeAudioButton").objectReferenceValue = closeAudioBtn;
            so.FindProperty("creditsPanel").objectReferenceValue = creditsPanel.gameObject;
            so.FindProperty("creditsSummaryText").objectReferenceValue = creditsSummaryTxt;
            so.FindProperty("closeCreditsButton").objectReferenceValue = closeCreditsBtn;
            so.FindProperty("skinPreviewImage").objectReferenceValue = skinPreviewImg;
            so.FindProperty("skinNameText").objectReferenceValue = skinNameTxt;
            so.FindProperty("prevSkinButton").objectReferenceValue = prevSkinBtn;
            so.FindProperty("nextSkinButton").objectReferenceValue = nextSkinBtn;
            so.FindProperty("skinActionButton").objectReferenceValue = skinActionBtn;
            so.FindProperty("skinActionButtonLabel").objectReferenceValue = skinActionLabel;
            so.FindProperty("skinActionButtonBg").objectReferenceValue = skinActionBg;
            so.FindProperty("skinFeedbackText").objectReferenceValue = skinFeedbackTxt;
            SerializedProperty menuSkinsProp = so.FindProperty("availableSkins");
            menuSkinsProp.arraySize = skins.Count;
            for (int i = 0; i < skins.Count; i++)
            {
                menuSkinsProp.GetArrayElementAtIndex(i).objectReferenceValue = skins[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildGameOverScene(string scenePath, ArtAssetRegistry art)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            art = LoadArtFromDisk();
            cachedTmpFont = LoadTmpFontFromDisk();

            CreateMainCamera();
            CreateEventSystem();
            CreatePersistentAudioManager();

            Canvas canvas = CreateUiCanvas("GameOver_Canvas");
            CreateFullScreenImage(canvas.transform, "Background", art.backgroundLevel3, new Color(0.45f, 0.25f, 0.38f, 1f));
            CreateFullScreenImage(canvas.transform, "NightTintOverlay", null, ArixuThemeColors.WithAlpha(ArixuThemeColors.PanelBase, 0.55f));

            RectTransform safeRoot = CreateSafeAreaRoot(canvas.transform);

            RectTransform card = CreatePanel(safeRoot, "GameOverCard", new Vector2(900f, 680f), ArixuThemeColors.PanelBase);
            AddNeonBorder(card.gameObject, ArixuThemeColors.ElectricMagenta, 3f);

            CreateText(card, "TitleText", "GAME OVER", 74, FontStyle.Bold, ArixuThemeColors.DangerCrimson, new Vector2(0f, 230f), new Vector2(720f, 100f));

            GameObject badgeObj = CreateText(card, "NewRecordBadge", "★ ¡NUEVO RÉCORD! ★", 34, FontStyle.Bold, ArixuThemeColors.ArcadeGold, new Vector2(0f, 145f), new Vector2(600f, 56f)).gameObject;
            badgeObj.SetActive(false);

            RectTransform statsBox = CreatePanel(card, "StatsBox", new Vector2(760f, 210f), ArixuThemeColors.SubPanel);
            statsBox.anchoredPosition = new Vector2(0f, 12f);
            AddNeonBorder(statsBox.gameObject, ArixuThemeColors.WithAlpha(ArixuThemeColors.NeonCyan, 0.7f), 2f);

            TMP_Text finalScoreTxt = CreateText(statsBox, "FinalScoreText", "PUNTUACIÓN FINAL: 0  |  +$ 0", 36, FontStyle.Bold, ArixuThemeColors.TextPrimary, new Vector2(0f, 54f), new Vector2(720f, 52f));
            TMP_Text highScoreTxt = CreateText(statsBox, "HighScoreText", "RÉCORD: 0  |  BANCO: $0", 30, FontStyle.Bold, ArixuThemeColors.ArcadeGold, new Vector2(0f, 0f), new Vector2(720f, 46f));
            TMP_Text levelTxt = CreateText(statsBox, "LevelReachedText", "NIVEL ALCANZADO: 1", 26, FontStyle.Bold, ArixuThemeColors.NeonCyan, new Vector2(0f, -52f), new Vector2(720f, 42f));

            Button retryBtn = CreateThemedButton(card, "RetryButton", "REINTENTAR", new Vector2(-190f, -165f), new Vector2(340f, 78f),
                ArixuThemeColors.ElectricMagenta, ArixuThemeColors.TextPrimary, ArixuThemeColors.ArcadeGold, 30);
            Button menuBtn = CreateThemedButton(card, "MainMenuButton", "MENÚ PRINCIPAL", new Vector2(190f, -165f), new Vector2(340f, 78f),
                ArixuThemeColors.NeonCyan, ArixuThemeColors.PanelBase, ArixuThemeColors.TextPrimary, 28);
            Button settingsBtn = CreateThemedButton(card, "GameOverSettingsButton", "AJUSTES / AUDIO", new Vector2(0f, -260f), new Vector2(320f, 58f),
                ArixuThemeColors.NeonPurple, ArixuThemeColors.TextPrimary, ArixuThemeColors.NeonCyan, 24);

            SettingsMenuController settingsMenu = BuildSettingsOverlay(safeRoot);

            GameOverController ctrl = canvas.gameObject.AddComponent<GameOverController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("finalScoreText").objectReferenceValue = finalScoreTxt;
            so.FindProperty("highScoreText").objectReferenceValue = highScoreTxt;
            so.FindProperty("levelReachedText").objectReferenceValue = levelTxt;
            so.FindProperty("newRecordBadge").objectReferenceValue = badgeObj;
            so.FindProperty("retryButton").objectReferenceValue = retryBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("mainMenuButton").objectReferenceValue = menuBtn;
            so.FindProperty("settingsMenu").objectReferenceValue = settingsMenu;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildGameScene(string scenePath, ArtAssetRegistry art, List<LevelConfig> levels, PrefabBundle prefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Recargar assets desde disco tras NewScene(Single) para asegurar GUIDs válidos en GameScene.unity
            art = LoadArtFromDisk();
            levels = LoadLevelsFromDisk();
            prefabs = LoadPrefabsFromDisk();
            List<PowerUpData> powerUps = LoadPowerUpsFromDisk();
            List<WeaponConfig> weapons = LoadWeaponsFromDisk();
            cachedTmpFont = LoadTmpFontFromDisk();

            CreateMainCamera();
            CreateEventSystem();
            CreateGameManagerObject(levels);
            CreatePersistentAudioManager();

            // Gestor de Power-Ups temporales en escena
            GameObject powerUpMgrObj = new GameObject("PowerUpManager");
            powerUpMgrObj.AddComponent<PowerUpManager>();

            // 1. Fondo a pantalla completa adaptable a 16:9 y cualquier móvil Android mediante BackgroundFitter2D
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.position = new Vector3(0f, 0f, 5f);
            SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
            bgSr.sprite = art.backgroundLevel1;
            bgSr.sortingLayerName = GameTagsAndLayers.SortingBackground;
            bgSr.sortingOrder = -10;
            BackgroundFitter2D bgFitter = bgObj.AddComponent<BackgroundFitter2D>();
            bgFitter.FitNow();

            // 2. Suelo y límites laterales ampliados y coordinados con Main Camera (orthographicSize = 5.4)
            // Superficie superior de Ground: -4.90 + (0.64 * 1.4)/2 = -4.452
            GameObject envRoot = new GameObject("Environment");

            GameObject groundObj = new GameObject("Ground");
            groundObj.transform.SetParent(envRoot.transform, false);
            groundObj.transform.position = new Vector3(0f, -4.90f, 0f);
            groundObj.tag = GameTagsAndLayers.TagGround;
            SetLayerSafe(groundObj, GameTagsAndLayers.LayerGround);
            SpriteRenderer groundSr = groundObj.AddComponent<SpriteRenderer>();
            groundSr.sprite = art.ground;
            groundSr.sortingLayerName = GameTagsAndLayers.SortingEnvironment;
            groundSr.sortingOrder = 0;
            groundObj.transform.localScale = new Vector3(12.5f, 1.4f, 1f);
            BoxCollider2D groundCol = groundObj.AddComponent<BoxCollider2D>();
            groundCol.size = new Vector2(2.56f, 0.64f);

            CreateSideWall(envRoot.transform, "Wall_Left", new Vector3(-10.15f, 0f, 0f));
            CreateSideWall(envRoot.transform, "Wall_Right", new Vector3(10.15f, 0f, 0f));

            // 3. Instancias del Jugador y Simba pisando exactamente sobre y = -4.452
            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Player);
            playerInstance.transform.position = new Vector3(0f, -3.52f, 0f);

            GameObject simbaInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Simba);
            simbaInstance.transform.position = new Vector3(-1.55f, -3.86f, 0f);
            SimbaCompanion2D simbaComp = simbaInstance.GetComponent<SimbaCompanion2D>();
            if (simbaComp != null)
            {
                SerializedObject simbaSo = new SerializedObject(simbaComp);
                simbaSo.FindProperty("playerTarget").objectReferenceValue = playerInstance.GetComponent<PlayerController2D>();
                simbaSo.FindProperty("followOffsetX").floatValue = 1.50f;
                simbaSo.FindProperty("groundY").floatValue = -3.86f;
                simbaSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // 4. SpawnerController
            GameObject spawnerObj = new GameObject("SpawnerController");
            AudioSource musicSource = spawnerObj.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = 0.45f;

            SpawnerController spawner = spawnerObj.AddComponent<SpawnerController>();
            SerializedObject spawnerSo = new SerializedObject(spawner);
            spawnerSo.FindProperty("coinPrefab").objectReferenceValue = prefabs.Coin;
            spawnerSo.FindProperty("fallingHazardPrefab").objectReferenceValue = prefabs.Hazard;
            spawnerSo.FindProperty("flyingEnemyPrefab").objectReferenceValue = prefabs.Helicopter;
            spawnerSo.FindProperty("heartPickupPrefab").objectReferenceValue = prefabs.HeartPickup;
            spawnerSo.FindProperty("bossPrefab").objectReferenceValue = prefabs.Boss;
            spawnerSo.FindProperty("bossProjectilePrefab").objectReferenceValue = prefabs.BossProjectile;
            spawnerSo.FindProperty("powerUpPickupPrefab").objectReferenceValue = prefabs.PowerUpPickup;
            SerializedProperty puListProp = spawnerSo.FindProperty("availablePowerUps");
            puListProp.arraySize = powerUps.Count;
            for (int i = 0; i < powerUps.Count; i++) puListProp.GetArrayElementAtIndex(i).objectReferenceValue = powerUps[i];
            spawnerSo.FindProperty("weaponDropPrefab").objectReferenceValue = prefabs.WeaponDropPickup;
            SerializedProperty wdListProp = spawnerSo.FindProperty("randomWeaponDrops");
            wdListProp.arraySize = weapons.Count;
            for (int i = 0; i < weapons.Count; i++) wdListProp.GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
            spawnerSo.FindProperty("avoidRepeatingEquippedWeapon").boolValue = true;
            spawnerSo.FindProperty("backgroundRenderer").objectReferenceValue = bgSr;
            spawnerSo.FindProperty("groundRenderer").objectReferenceValue = groundSr;
            spawnerSo.FindProperty("musicSource").objectReferenceValue = musicSource;
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();

            // 5. HUD completo 1920x1080
            BuildGameHud(art);

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildGameHud(ArtAssetRegistry art)
        {
            Canvas canvas = CreateUiCanvas("HUD_Canvas");
            HUDController hud = canvas.gameObject.AddComponent<HUDController>();

            // Contenedor adaptado al Safe Area de Android (evita notches y bordes curvos)
            RectTransform safeRoot = CreateSafeAreaRoot(canvas.transform);

            // Barra superior (paleta nocturna índigo + acentos neón)
            RectTransform topBar = CreateAnchoredPanel(safeRoot, "TopHUD",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 122f), ArixuThemeColors.TopHudGlass);
            AddNeonBorder(topBar.gameObject, ArixuThemeColors.WithAlpha(ArixuThemeColors.NeonCyan, 0.65f), 2f);

            // 3 Corazones (izquierda)
            var hearts = new List<Image>();
            for (int i = 0; i < 3; i++)
            {
                Image heart = CreateUiImage(topBar, $"Heart_{i + 1}", art.uiHeartFull, new Vector2(72f + i * 82f, 0f), new Vector2(68f, 68f));
                RectTransform hrt = heart.rectTransform;
                hrt.anchorMin = new Vector2(0f, 0.5f);
                hrt.anchorMax = new Vector2(0f, 0.5f);
                hrt.pivot = new Vector2(0.5f, 0.5f);
                hrt.anchoredPosition = new Vector2(72f + i * 82f, 0f);
                heart.preserveAspect = true;
                hearts.Add(heart);
            }

            // Nivel y Barra de Progreso (centro)
            TMP_Text levelTxt = CreateText(topBar, "LevelText", "NIVEL 1/3 · Directo Tranquilo", 30, FontStyle.Bold, ArixuThemeColors.TextPrimary, new Vector2(-30f, 22f), new Vector2(640f, 44f));
            Slider progressSlider = CreateProgressSlider(topBar, "LevelProgressSlider", new Vector2(-30f, -24f), new Vector2(480f, 22f));
            progressSlider.fillRect.GetComponent<Image>().color = ArixuThemeColors.NeonCyan;

            // Puntos, Billetes ($) y Récord (derecha, dejando hueco para botón táctil de pausa)
            TextMeshProUGUI scoreTxt = CreateText(topBar, "ScoreText", "PUNTOS: 0", 30, FontStyle.Bold, ArixuThemeColors.ArcadeGold, Vector2.zero, new Vector2(360f, 36f));
            scoreTxt.alignment = TextAlignmentOptions.MidlineRight;
            scoreTxt.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            scoreTxt.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            scoreTxt.rectTransform.pivot = new Vector2(1f, 0.5f);
            scoreTxt.rectTransform.anchoredPosition = new Vector2(-124f, 34f);

            TextMeshProUGUI billsTxt = CreateText(topBar, "BillsText", "$ 0 (BANCO: $0)", 22, FontStyle.Bold, ArixuThemeColors.ViceGreen, Vector2.zero, new Vector2(360f, 30f));
            billsTxt.alignment = TextAlignmentOptions.MidlineRight;
            billsTxt.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            billsTxt.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            billsTxt.rectTransform.pivot = new Vector2(1f, 0.5f);
            billsTxt.rectTransform.anchoredPosition = new Vector2(-124f, 0f);

            TextMeshProUGUI highScoreTxt = CreateText(topBar, "HighScoreText", "RÉCORD: 0", 21, FontStyle.Bold, ArixuThemeColors.TextSecondary, Vector2.zero, new Vector2(360f, 30f));
            highScoreTxt.alignment = TextAlignmentOptions.MidlineRight;
            highScoreTxt.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            highScoreTxt.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            highScoreTxt.rectTransform.pivot = new Vector2(1f, 0.5f);
            highScoreTxt.rectTransform.anchoredPosition = new Vector2(-124f, -34f);

            // Barra de vida del Jefe (oculta hasta que aparece un jefe)
            RectTransform bossBarRoot = CreateAnchoredPanel(safeRoot, "BossHealthBarRoot",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -134f), new Vector2(780f, 76f), ArixuThemeColors.PanelBase);
            AddNeonBorder(bossBarRoot.gameObject, ArixuThemeColors.ElectricMagenta, 3f);
            TMP_Text bossNameTxt = CreateText(bossBarRoot, "BossNameText", "JEFE NIVEL 1 · EL AERO-BUS TROLL  (10/10)", 24, FontStyle.Bold, ArixuThemeColors.ArcadeGold, new Vector2(0f, 16f), new Vector2(740f, 32f));
            Slider bossHpSlider = CreateProgressSlider(bossBarRoot, "BossHealthSlider", new Vector2(0f, -16f), new Vector2(710f, 22f));
            bossHpSlider.fillRect.GetComponent<Image>().color = ArixuThemeColors.ElectricMagenta;
            bossBarRoot.gameObject.SetActive(false);

            // Botón de Pausa táctil (esquina superior derecha)
            Button pauseHudBtn = CreateThemedButton(topBar, "PauseHudButton", "||", Vector2.zero, new Vector2(78f, 78f),
                ArixuThemeColors.SubPanel, ArixuThemeColors.NeonCyan, ArixuThemeColors.NeonCyan, 30);
            RectTransform pauseBtnRt = pauseHudBtn.GetComponent<RectTransform>();
            pauseBtnRt.anchorMin = new Vector2(1f, 0.5f);
            pauseBtnRt.anchorMax = new Vector2(1f, 0.5f);
            pauseBtnRt.pivot = new Vector2(1f, 0.5f);
            pauseBtnRt.anchoredPosition = new Vector2(-24f, 0f);

            // Indicador de arma activa y cooldown (parte inferior central)
            RectTransform banBox = CreateAnchoredPanel(safeRoot, "BanCooldownBox",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 20f), new Vector2(430f, 72f), ArixuThemeColors.PanelBase);
            AddNeonBorder(banBox.gameObject, ArixuThemeColors.WithAlpha(ArixuThemeColors.ElectricMagenta, 0.85f), 2f);

            Image activeWeaponImg = CreateUiImage(banBox, "ActiveWeaponIcon", art.attackBan != null ? art.attackBan : art.weaponPadel, new Vector2(-175f, 4f), new Vector2(56f, 56f));
            activeWeaponImg.preserveAspect = true;

            GameObject banFillObj = new GameObject("BanFill");
            banFillObj.transform.SetParent(banBox, false);
            Image banFillImg = banFillObj.AddComponent<Image>();
            banFillImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            banFillImg.type = Image.Type.Filled;
            banFillImg.fillMethod = Image.FillMethod.Horizontal;
            banFillImg.fillAmount = 1f;
            banFillImg.color = ArixuThemeColors.ElectricMagenta;
            RectTransform banFillRt = banFillImg.rectTransform;
            banFillRt.anchorMin = new Vector2(0f, 0f);
            banFillRt.anchorMax = new Vector2(1f, 0.26f);
            banFillRt.offsetMin = new Vector2(74f, 6f);
            banFillRt.offsetMax = new Vector2(-10f, 0f);

            TMP_Text banStatusTxt = CreateText(banBox, "BanStatusText", "[ESPACIO] PALA · [B] MARTILLO BAN", 18, FontStyle.Bold, ArixuThemeColors.TextPrimary, new Vector2(32f, 9f), new Vector2(335f, 34f));

            // Panel de Pluses / Power-Ups activos (arriba-izquierda debajo de los corazones, oculto si inactivo)
            var powerUpTypes = new[] { PowerUpType.SuperJump, PowerUpType.SpeedBoost, PowerUpType.Invisibility };
            var powerUpIcons = new[] { art.powerUpSuperJump, art.powerUpSpeedBoost, art.powerUpInvisibility };
            var powerUpLabels = new[] { "SÚPER SALTO", "VELOCIDAD", "INVISIBLE" };
            var powerUpColors = new[] { ArixuThemeColors.NeonCyan, ArixuThemeColors.ArcadeGold, ArixuThemeColors.NeonPurple };
            var builtPowerUpSlots = new List<PowerUpHudSlot>();

            for (int i = 0; i < powerUpTypes.Length; i++)
            {
                RectTransform slotPanel = CreateAnchoredPanel(safeRoot, $"PowerUpSlot_{powerUpTypes[i]}",
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(24f, -138f - i * 68f), new Vector2(286f, 58f), ArixuThemeColors.WithAlpha(ArixuThemeColors.PanelBase, 0.88f));
                AddNeonBorder(slotPanel.gameObject, powerUpColors[i], 2f);

                Image puIcon = CreateUiImage(slotPanel, "Icon", powerUpIcons[i], new Vector2(-110f, 0f), new Vector2(44f, 44f));
                puIcon.preserveAspect = true;

                TextMeshProUGUI puLabel = CreateText(slotPanel, "Label", powerUpLabels[i], 16, FontStyle.Bold, ArixuThemeColors.TextPrimary, new Vector2(-12f, 11f), new Vector2(146f, 22f));
                puLabel.alignment = TextAlignmentOptions.MidlineLeft;

                TextMeshProUGUI puTimer = CreateText(slotPanel, "Timer", "8.0s", 16, FontStyle.Bold, powerUpColors[i], new Vector2(102f, 11f), new Vector2(66f, 22f));
                puTimer.alignment = TextAlignmentOptions.MidlineRight;

                GameObject fillBgObj = new GameObject("BarBg");
                fillBgObj.transform.SetParent(slotPanel, false);
                Image fillBg = fillBgObj.AddComponent<Image>();
                fillBg.color = ArixuThemeColors.SubPanel;
                RectTransform fillBgRt = fillBg.rectTransform;
                fillBgRt.anchorMin = new Vector2(0f, 0f);
                fillBgRt.anchorMax = new Vector2(1f, 0f);
                fillBgRt.pivot = new Vector2(0.5f, 0f);
                fillBgRt.offsetMin = new Vector2(62f, 8f);
                fillBgRt.offsetMax = new Vector2(-12f, 20f);

                GameObject fillObj = new GameObject("Fill");
                fillObj.transform.SetParent(fillBgObj.transform, false);
                Image puFill = fillObj.AddComponent<Image>();
                puFill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                puFill.type = Image.Type.Filled;
                puFill.fillMethod = Image.FillMethod.Horizontal;
                puFill.fillAmount = 1f;
                puFill.color = powerUpColors[i];
                RectTransform puFillRt = puFill.rectTransform;
                puFillRt.anchorMin = Vector2.zero;
                puFillRt.anchorMax = Vector2.one;
                puFillRt.offsetMin = Vector2.zero;
                puFillRt.offsetMax = Vector2.zero;

                slotPanel.gameObject.SetActive(false);
                builtPowerUpSlots.Add(new PowerUpHudSlot
                {
                    powerUpType = powerUpTypes[i],
                    root = slotPanel.gameObject,
                    iconImage = puIcon,
                    timerFillBar = puFill,
                    labelText = puLabel,
                    timerText = puTimer
                });
            }

            // Banner de aviso flotante para Power-Ups y Cambio de Arma ("¡NUEVA ARMA: MANCUERNAS!")
            RectTransform bannerRoot = CreateAnchoredPanel(safeRoot, "AnnouncementBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -220f), new Vector2(720f, 62f), ArixuThemeColors.PanelBase);
            AddNeonBorder(bannerRoot.gameObject, ArixuThemeColors.ArcadeGold, 2.5f);
            Image bannerBg = bannerRoot.GetComponent<Image>();
            TMP_Text bannerTxt = CreateText(bannerRoot, "AnnouncementText", "¡NUEVA ARMA: MARTILLO BAN!", 26, FontStyle.Bold, ArixuThemeColors.TextPrimary, Vector2.zero, new Vector2(690f, 50f));
            bannerRoot.gameObject.SetActive(false);

            // Controles táctiles Android (visibles también en Editor para pruebas rápidas)
            TouchControlsUI touchControls = BuildTouchControls(safeRoot, art);

            // Cuenta atrás inicial centrada ("3", "2", "1", "¡EMPIEZA!")
            GameObject countdownObj = new GameObject("CountdownRoot");
            countdownObj.transform.SetParent(safeRoot, false);
            RectTransform cdRootRt = countdownObj.AddComponent<RectTransform>();
            cdRootRt.anchorMin = new Vector2(0.5f, 0.5f);
            cdRootRt.anchorMax = new Vector2(0.5f, 0.5f);
            cdRootRt.sizeDelta = new Vector2(960f, 260f);
            cdRootRt.anchoredPosition = new Vector2(0f, 45f);

            TextMeshProUGUI countdownTxt = CreateText(countdownObj.transform, "CountdownText", "3", 148, FontStyle.Bold, ArixuThemeColors.ArcadeGold, Vector2.zero, new Vector2(940f, 240f));

            CountdownController countdownCtrl = canvas.gameObject.AddComponent<CountdownController>();
            SerializedObject cdSo = new SerializedObject(countdownCtrl);
            cdSo.FindProperty("countdownRoot").objectReferenceValue = countdownObj;
            cdSo.FindProperty("countdownText").objectReferenceValue = countdownTxt;
            cdSo.FindProperty("stepDuration").floatValue = 0.85f;
            cdSo.FindProperty("goDisplayDuration").floatValue = 0.65f;
            cdSo.ApplyModifiedPropertiesWithoutUndo();

            // Panel Nivel Completado / Victoria
            RectTransform lvlPanel = CreatePanel(safeRoot, "LevelCompletePanel", new Vector2(820f, 460f), ArixuThemeColors.PanelBase);
            AddNeonBorder(lvlPanel.gameObject, ArixuThemeColors.ArcadeGold, 3f);
            TMP_Text lvlCompleteTitle = CreateText(lvlPanel, "LevelCompleteTitle", "¡NIVEL 1 SUPERADO!", 44, FontStyle.Bold, ArixuThemeColors.ViceGreen, new Vector2(0f, 100f), new Vector2(750f, 165f));
            Button nextLvlBtn = CreateThemedButton(lvlPanel, "NextLevelButton", "SIGUIENTE NIVEL", new Vector2(-180f, -110f), new Vector2(330f, 78f),
                ArixuThemeColors.ElectricMagenta, ArixuThemeColors.TextPrimary, ArixuThemeColors.ArcadeGold, 28);
            TMP_Text nextLvlBtnLabel = nextLvlBtn.GetComponentInChildren<TMP_Text>();
            Button lvlMenuBtn = CreateThemedButton(lvlPanel, "LevelCompleteMenuButton", "MENÚ PRINCIPAL", new Vector2(180f, -110f), new Vector2(330f, 78f),
                ArixuThemeColors.NeonCyan, ArixuThemeColors.PanelBase, ArixuThemeColors.TextPrimary, 26);
            lvlPanel.gameObject.SetActive(false);

            // Panel Pausa + Menú de Ajustes + Cambiar Estilo en vivo
            RectTransform pausePanel = CreatePanel(safeRoot, "PausePanel", new Vector2(600f, 640f), ArixuThemeColors.PanelBase);
            AddNeonBorder(pausePanel.gameObject, ArixuThemeColors.NeonCyan, 3f);
            CreateText(pausePanel, "PauseTitle", "PAUSA", 54, FontStyle.Bold, ArixuThemeColors.NeonCyan, new Vector2(0f, 245f), new Vector2(460f, 70f));
            Button resumeBtn = CreateThemedButton(pausePanel, "ResumeButton", "REANUDAR", new Vector2(0f, 140f), new Vector2(400f, 66f),
                ArixuThemeColors.ViceGreen, ArixuThemeColors.PanelBase, ArixuThemeColors.TextPrimary, 28);
            Button pauseSkinBtn = CreateThemedButton(pausePanel, "PauseSkinButton", "ESTILO: MONO PÁDEL", new Vector2(0f, 58f), new Vector2(400f, 64f),
                ArixuThemeColors.ElectricMagenta, ArixuThemeColors.TextPrimary, ArixuThemeColors.ArcadeGold, 24);
            TMP_Text pauseSkinLabel = pauseSkinBtn.GetComponentInChildren<TMP_Text>();
            Button pauseSettingsBtn = CreateThemedButton(pausePanel, "PauseSettingsButton", "AJUSTES / AUDIO", new Vector2(0f, -24f), new Vector2(400f, 64f),
                ArixuThemeColors.NeonPurple, ArixuThemeColors.TextPrimary, ArixuThemeColors.NeonCyan, 25);
            Button pauseRetryBtn = CreateThemedButton(pausePanel, "PauseRetryButton", "REINTENTAR", new Vector2(0f, -106f), new Vector2(400f, 64f),
                ArixuThemeColors.SubPanel, ArixuThemeColors.ArcadeGold, ArixuThemeColors.ArcadeGold, 25);
            Button pauseMenuBtn = CreateThemedButton(pausePanel, "PauseMenuButton", "MENÚ PRINCIPAL", new Vector2(0f, -188f), new Vector2(400f, 64f),
                ArixuThemeColors.NeonCyan, ArixuThemeColors.PanelBase, ArixuThemeColors.TextPrimary, 26);
            pausePanel.gameObject.SetActive(false);

            SettingsMenuController settingsMenu = BuildSettingsOverlay(safeRoot);

            // Panel Game Over (Fallback en escena)
            RectTransform goPanel = CreatePanel(safeRoot, "GameOverFallbackPanel", new Vector2(720f, 450f), ArixuThemeColors.PanelBase);
            AddNeonBorder(goPanel.gameObject, ArixuThemeColors.DangerCrimson, 3f);
            CreateText(goPanel, "GOTitle", "GAME OVER", 58, FontStyle.Bold, ArixuThemeColors.DangerCrimson, new Vector2(0f, 135f), new Vector2(560f, 80f));
            TMP_Text goSummaryTxt = CreateText(goPanel, "GOSummary", "PUNTUACIÓN: 0\nRÉCORD: 0", 30, FontStyle.Bold, ArixuThemeColors.ArcadeGold, new Vector2(0f, 30f), new Vector2(560f, 95f));
            Button goRetryBtn = CreateThemedButton(goPanel, "GORetryButton", "REINTENTAR", new Vector2(-160f, -110f), new Vector2(280f, 72f),
                ArixuThemeColors.ElectricMagenta, ArixuThemeColors.TextPrimary, ArixuThemeColors.ArcadeGold, 28);
            Button goMenuBtn = CreateThemedButton(goPanel, "GOMenuButton", "MENÚ PRINCIPAL", new Vector2(160f, -110f), new Vector2(280f, 72f),
                ArixuThemeColors.NeonCyan, ArixuThemeColors.PanelBase, ArixuThemeColors.TextPrimary, 26);
            goPanel.gameObject.SetActive(false);

            // Conectar todo al HUDController
            SerializedObject hudSo = new SerializedObject(hud);
            SerializedProperty heartsProp = hudSo.FindProperty("heartImages");
            heartsProp.arraySize = hearts.Count;
            for (int i = 0; i < hearts.Count; i++)
            {
                heartsProp.GetArrayElementAtIndex(i).objectReferenceValue = hearts[i];
            }

            hudSo.FindProperty("heartFullSprite").objectReferenceValue = art.uiHeartFull;
            hudSo.FindProperty("heartEmptySprite").objectReferenceValue = art.uiHeartEmpty;
            hudSo.FindProperty("scoreText").objectReferenceValue = scoreTxt;
            hudSo.FindProperty("highScoreText").objectReferenceValue = highScoreTxt;
            hudSo.FindProperty("billsText").objectReferenceValue = billsTxt;
            hudSo.FindProperty("levelText").objectReferenceValue = levelTxt;
            hudSo.FindProperty("banStatusText").objectReferenceValue = banStatusTxt;
            hudSo.FindProperty("activeWeaponIcon").objectReferenceValue = activeWeaponImg;
            hudSo.FindProperty("bossBarRoot").objectReferenceValue = bossBarRoot.gameObject;
            hudSo.FindProperty("bossNameText").objectReferenceValue = bossNameTxt;
            hudSo.FindProperty("bossHealthSlider").objectReferenceValue = bossHpSlider;
            SerializedProperty puSlotsProp = hudSo.FindProperty("powerUpSlots");
            puSlotsProp.arraySize = builtPowerUpSlots.Count;
            for (int i = 0; i < builtPowerUpSlots.Count; i++)
            {
                SerializedProperty elem = puSlotsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("powerUpType").enumValueIndex = (int)builtPowerUpSlots[i].powerUpType;
                elem.FindPropertyRelative("root").objectReferenceValue = builtPowerUpSlots[i].root;
                elem.FindPropertyRelative("iconImage").objectReferenceValue = builtPowerUpSlots[i].iconImage;
                elem.FindPropertyRelative("timerFillBar").objectReferenceValue = builtPowerUpSlots[i].timerFillBar;
                elem.FindPropertyRelative("labelText").objectReferenceValue = builtPowerUpSlots[i].labelText;
                elem.FindPropertyRelative("timerText").objectReferenceValue = builtPowerUpSlots[i].timerText;
            }
            hudSo.FindProperty("announcementBannerRoot").objectReferenceValue = bannerRoot.gameObject;
            hudSo.FindProperty("announcementBannerText").objectReferenceValue = bannerTxt;
            hudSo.FindProperty("announcementBannerBg").objectReferenceValue = bannerBg;
            hudSo.FindProperty("levelProgressSlider").objectReferenceValue = progressSlider;
            hudSo.FindProperty("banCooldownFill").objectReferenceValue = banFillImg;
            hudSo.FindProperty("pauseHudButton").objectReferenceValue = pauseHudBtn;
            hudSo.FindProperty("touchControlsUI").objectReferenceValue = touchControls;
            hudSo.FindProperty("levelCompletePanel").objectReferenceValue = lvlPanel.gameObject;
            hudSo.FindProperty("levelCompleteTitleText").objectReferenceValue = lvlCompleteTitle;
            hudSo.FindProperty("nextLevelButton").objectReferenceValue = nextLvlBtn;
            hudSo.FindProperty("nextLevelButtonLabel").objectReferenceValue = nextLvlBtnLabel;
            hudSo.FindProperty("levelCompleteMenuButton").objectReferenceValue = lvlMenuBtn;
            hudSo.FindProperty("pausePanel").objectReferenceValue = pausePanel.gameObject;
            hudSo.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            hudSo.FindProperty("pauseChangeSkinButton").objectReferenceValue = pauseSkinBtn;
            hudSo.FindProperty("pauseSkinButtonLabel").objectReferenceValue = pauseSkinLabel;
            hudSo.FindProperty("pauseSettingsButton").objectReferenceValue = pauseSettingsBtn;
            hudSo.FindProperty("pauseRetryButton").objectReferenceValue = pauseRetryBtn;
            hudSo.FindProperty("pauseMenuButton").objectReferenceValue = pauseMenuBtn;
            hudSo.FindProperty("settingsMenu").objectReferenceValue = settingsMenu;
            hudSo.FindProperty("gameOverPanel").objectReferenceValue = goPanel.gameObject;
            hudSo.FindProperty("gameOverSummaryText").objectReferenceValue = goSummaryTxt;
            hudSo.FindProperty("gameOverRetryButton").objectReferenceValue = goRetryBtn;
            hudSo.FindProperty("gameOverMenuButton").objectReferenceValue = goMenuBtn;
            hudSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TouchControlsUI BuildTouchControls(Transform safeRoot, ArtAssetRegistry art)
        {
            GameObject rootObj = new GameObject("TouchControlsRoot");
            rootObj.transform.SetParent(safeRoot, false);
            RectTransform rootRt = rootObj.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            MobileInputBridge bridge = rootObj.AddComponent<MobileInputBridge>();
            TouchControlsUI touchUi = rootObj.AddComponent<TouchControlsUI>();

            // Izquierda / Derecha / Agacharse (abajo-izquierda)
            TouchHoldButton leftBtn = CreateTouchActionButton(rootRt, "Btn_Touch_Left", art.uiBtnLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(115f, 110f), new Vector2(146f, 146f), TouchControlAction.MoveLeft);
            TouchHoldButton rightBtn = CreateTouchActionButton(rootRt, "Btn_Touch_Right", art.uiBtnRight,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(290f, 110f), new Vector2(146f, 146f), TouchControlAction.MoveRight);
            TouchHoldButton crouchBtn = CreateTouchActionButton(rootRt, "Btn_Touch_Crouch", art.uiBtnJump,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(202f, 250f), new Vector2(108f, 108f), TouchControlAction.Crouch);
            crouchBtn.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            CreateText(crouchBtn.transform, "CrouchHint", "BAJAR", 17, FontStyle.Bold, Color.white, new Vector2(0f, 44f), new Vector2(110f, 26f)).transform.localRotation = Quaternion.Euler(0f, 0f, 180f);

            // Saltar, Atacar (Martillo BAN!) y Cambiar Arma (abajo-derecha)
            Sprite banBtnIcon = art.attackBan != null ? art.attackBan : art.uiBtnBan;
            TouchHoldButton banBtn = CreateTouchActionButton(rootRt, "Btn_Touch_Ban", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-290f, 115f), new Vector2(154f, 154f), TouchControlAction.SpecialAttackBan);
            Image banBtnBg = banBtn.GetComponent<Image>();
            if (banBtnBg != null)
            {
                banBtnBg.color = new Color(0.08f, 0.24f, 0.14f, 0.9f);
            }
            AddNeonBorder(banBtn.gameObject, new Color(0.18f, 0.92f, 0.35f, 0.95f), 3f);
            Image banHammerIcon = CreateUiImage(banBtn.transform, "BanHammerIcon", banBtnIcon, new Vector2(0f, 8f), new Vector2(114f, 114f));
            banHammerIcon.preserveAspect = true;
            CreateText(banBtn.transform, "BanLabel", "BAN!", 20, FontStyle.Bold, ArixuThemeColors.ArcadeGold, new Vector2(0f, -52f), new Vector2(120f, 28f));

            TouchHoldButton jumpBtn = CreateTouchActionButton(rootRt, "Btn_Touch_Jump", art.uiBtnJump,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-115f, 125f), new Vector2(162f, 162f), TouchControlAction.Jump);
            TouchHoldButton cycleWeaponBtn = CreateTouchActionButton(rootRt, "Btn_Touch_Weapon", art.weaponDumbbell,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-290f, 260f), new Vector2(106f, 106f), TouchControlAction.CycleWeapon);
            CreateText(cycleWeaponBtn.transform, "WeaponHint", "ARMA", 18, FontStyle.Bold, Color.white, new Vector2(0f, -44f), new Vector2(110f, 26f));

            // Overlay radial de cooldown sobre el botón táctil BAN
            GameObject cooldownObj = new GameObject("BanCooldownOverlay");
            cooldownObj.transform.SetParent(banBtn.transform, false);
            Image cooldownImg = cooldownObj.AddComponent<Image>();
            cooldownImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            cooldownImg.type = Image.Type.Filled;
            cooldownImg.fillMethod = Image.FillMethod.Radial360;
            cooldownImg.fillAmount = 0f;
            cooldownImg.color = new Color(0f, 0f, 0f, 0.58f);
            cooldownImg.raycastTarget = false;
            RectTransform cdRt = cooldownImg.rectTransform;
            cdRt.anchorMin = Vector2.zero;
            cdRt.anchorMax = Vector2.one;
            cdRt.offsetMin = Vector2.zero;
            cdRt.offsetMax = Vector2.zero;

            SerializedObject so = new SerializedObject(touchUi);
            so.FindProperty("showInEditorForTesting").boolValue = true;
            so.FindProperty("controlsRoot").objectReferenceValue = rootObj;
            so.FindProperty("inputBridge").objectReferenceValue = bridge;
            so.FindProperty("leftButton").objectReferenceValue = leftBtn;
            so.FindProperty("rightButton").objectReferenceValue = rightBtn;
            so.FindProperty("crouchButton").objectReferenceValue = crouchBtn;
            so.FindProperty("jumpButton").objectReferenceValue = jumpBtn;
            so.FindProperty("banButton").objectReferenceValue = banBtn;
            so.FindProperty("cycleWeaponButton").objectReferenceValue = cycleWeaponBtn;
            so.FindProperty("banCooldownOverlay").objectReferenceValue = cooldownImg;
            so.ApplyModifiedPropertiesWithoutUndo();

            return touchUi;
        }

        private static SettingsMenuController BuildSettingsOverlay(Transform parent)
        {
            RectTransform panel = CreatePanel(parent, "SettingsMenuPanel", new Vector2(980f, 780f), ArixuThemeColors.PanelBase);
            AddNeonBorder(panel.gameObject, ArixuThemeColors.NeonCyan, 3f);
            CreateText(panel, "SettingsTitle", "CONFIGURACIÓN Y CONTROLES", 46, FontStyle.Bold, ArixuThemeColors.NeonCyan, new Vector2(0f, 330f), new Vector2(900f, 64f));

            TMP_Text volLabel = CreateText(panel, "VolumeValueText", "VOLUMEN: 85%", 28, FontStyle.Bold, ArixuThemeColors.ArcadeGold, new Vector2(0f, 245f), new Vector2(680f, 40f));
            Slider volSlider = CreateInteractiveSlider(panel, "VolumeSlider", new Vector2(0f, 195f), new Vector2(640f, 34f));

            Button muteBtn = CreateThemedButton(panel, "MuteToggleButton", "MUTEAR SONIDO", new Vector2(0f, 122f), new Vector2(380f, 62f),
                ArixuThemeColors.ViceGreen, ArixuThemeColors.PanelBase, ArixuThemeColors.TextPrimary, 26);
            TMP_Text muteLabel = muteBtn.GetComponentInChildren<TMP_Text>();
            Image muteBg = muteBtn.GetComponent<Image>();

            RectTransform controlsBox = CreatePanel(panel, "ControlsBox", new Vector2(880f, 320f), ArixuThemeColors.SubPanel);
            controlsBox.anchoredPosition = new Vector2(0f, -88f);
            AddNeonBorder(controlsBox.gameObject, ArixuThemeColors.WithAlpha(ArixuThemeColors.ElectricMagenta, 0.8f), 2f);
            TextMeshProUGUI controlsTxt = CreateText(controlsBox, "ControlsExplanationText", SettingsMenuController.DefaultControlsExplanation,
                22, FontStyle.Normal, ArixuThemeColors.TextPrimary, Vector2.zero, new Vector2(830f, 290f));
            controlsTxt.alignment = TextAlignmentOptions.MidlineLeft;

            Button closeBtn = CreateThemedButton(panel, "CloseSettingsButton", "VOLVER", new Vector2(0f, -315f), new Vector2(320f, 66f),
                ArixuThemeColors.ElectricMagenta, ArixuThemeColors.TextPrimary, ArixuThemeColors.ArcadeGold, 28);

            SettingsMenuController ctrl = panel.gameObject.AddComponent<SettingsMenuController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("panelRoot").objectReferenceValue = panel.gameObject;
            so.FindProperty("volumeSlider").objectReferenceValue = volSlider;
            so.FindProperty("volumeValueText").objectReferenceValue = volLabel;
            so.FindProperty("muteToggleButton").objectReferenceValue = muteBtn;
            so.FindProperty("muteButtonLabel").objectReferenceValue = muteLabel;
            so.FindProperty("muteButtonBackground").objectReferenceValue = muteBg;
            so.FindProperty("controlsExplanationText").objectReferenceValue = controlsTxt;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            panel.gameObject.SetActive(false);
            return ctrl;
        }

        private static RectTransform CreateSafeAreaRoot(Transform canvasTransform)
        {
            GameObject safeRootObj = new GameObject("SafeAreaRoot");
            safeRootObj.transform.SetParent(canvasTransform, false);
            RectTransform safeRoot = safeRootObj.AddComponent<RectTransform>();
            safeRoot.anchorMin = Vector2.zero;
            safeRoot.anchorMax = Vector2.one;
            safeRoot.offsetMin = Vector2.zero;
            safeRoot.offsetMax = Vector2.zero;
            safeRootObj.AddComponent<SafeAreaFitter>();
            return safeRoot;
        }

        private static void AddNeonBorder(GameObject target, Color color, float thickness = 3f)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
        }

        private static Button CreateThemedButton(
            Transform parent, string name, string label, Vector2 pos, Vector2 size,
            Color bgColor, Color textColor, Color borderColor, int fontSize = 28)
        {
            Button btn = CreateButton(parent, name, label, pos, size, bgColor);
            AddNeonBorder(btn.gameObject, borderColor, 2.5f);
            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>();
            if (txt != null)
            {
                txt.color = textColor;
                txt.fontSize = fontSize;
            }
            return btn;
        }

        private static void CreatePersistentAudioManager()
        {
            GameObject audioObj = new GameObject("AudioManager");
            audioObj.AddComponent<AudioManager>();
        }

        private static Slider CreateInteractiveSlider(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            Slider slider = CreateProgressSlider(parent, name, pos, size);
            slider.interactable = true;
            slider.transition = Selectable.Transition.ColorTint;

            GameObject handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(slider.transform, false);
            RectTransform areaRt = handleArea.AddComponent<RectTransform>();
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = new Vector2(12f, 0f);
            areaRt.offsetMax = new Vector2(-12f, 0f);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            Image handleImg = handle.AddComponent<Image>();
            handleImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            handleImg.color = Color.white;
            RectTransform handleRt = handleImg.rectTransform;
            handleRt.sizeDelta = new Vector2(36f, 36f);

            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.value = 0.85f;
            return slider;
        }

        private static TouchHoldButton CreateTouchActionButton(
            Transform parent, string name, Sprite sprite,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size,
            TouchControlAction action)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);

            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = new Color(1f, 1f, 1f, 0.85f);
            img.raycastTarget = true;

            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            TouchHoldButton holdBtn = obj.AddComponent<TouchHoldButton>();
            SerializedObject btnSo = new SerializedObject(holdBtn);
            btnSo.FindProperty("action").enumValueIndex = (int)action;
            btnSo.ApplyModifiedPropertiesWithoutUndo();
            return holdBtn;
        }

        private static void CreateMainCamera()
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 0f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.07f, 0.16f);

            camObj.AddComponent<AudioListener>();
            AspectRatioCamera2D aspectCam = camObj.AddComponent<AspectRatioCamera2D>();
            SerializedObject camSo = new SerializedObject(aspectCam);
            camSo.FindProperty("baseOrthographicSize").floatValue = 5.4f;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            camObj.AddComponent<CameraShake2D>();
        }

        private static void CreateEventSystem()
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }

        private static void CreateGameManagerObject(List<LevelConfig> levels)
        {
            GameObject gmObj = new GameObject("GameManager");
            GameManager gm = gmObj.AddComponent<GameManager>();
            gmObj.AddComponent<ArixuDebugController>();
            gm.SetLevels(levels);

            SerializedObject so = new SerializedObject(gm);
            SerializedProperty levelsProp = so.FindProperty("levels");
            levelsProp.arraySize = levels.Count;
            for (int i = 0; i < levels.Count; i++)
            {
                levelsProp.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(gm);
        }

        private static void CreateSideWall(Transform parent, string name, Vector3 pos)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.position = pos;
            wall.tag = GameTagsAndLayers.TagWall;
            SetLayerSafe(wall, GameTagsAndLayers.LayerWall);

            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 14f);
        }

        private static GameObject CreateSpriteObject(string name, Sprite sprite, string sortingLayer, int sortingOrder, float targetMaxDimension)
        {
            GameObject go = new GameObject(name);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;

            if (sprite != null && sprite.bounds.size.sqrMagnitude > 0.0001f)
            {
                float maxDim = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
                float scale = targetMaxDimension / maxDim;
                go.transform.localScale = new Vector3(scale, scale, 1f);
            }

            return go;
        }

        private static void FitSpriteToCameraView(Transform target, SpriteRenderer sr, float widthUnits, float heightUnits)
        {
            if (sr == null || sr.sprite == null) return;
            Vector2 size = sr.sprite.bounds.size;
            if (size.x <= 0.001f || size.y <= 0.001f) return;

            float scaleX = widthUnits / size.x;
            float scaleY = heightUnits / size.y;
            float uniformScale = Mathf.Max(scaleX, scaleY);
            target.localScale = new Vector3(uniformScale, uniformScale, 1f);
        }

        private static GameObject SaveAndDestroyTempPrefab(GameObject tempObj, string prefabPath)
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(tempObj, prefabPath);
            UnityEngine.Object.DestroyImmediate(tempObj);
            return saved;
        }

        private static void SetLayerSafe(GameObject go, string layerName)
        {
            int idx = LayerMask.NameToLayer(layerName);
            if (idx >= 0) go.layer = idx;
        }

        private static Canvas CreateUiCanvas(string name)
        {
            GameObject canvasObj = new GameObject(name);
            canvasObj.layer = LayerMask.NameToLayer("UI");

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void CreateFullScreenImage(Transform parent, string name, Sprite sprite, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;

            RectTransform rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 size, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = color;

            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        private static RectTransform CreateAnchoredPanel(
            Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = color;

            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        private static Image CreateUiImage(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;

            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return img;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color, Vector2 pos, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);

            TextMeshProUGUI txt = obj.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset fontAsset = LoadTmpFontFromDisk();
            if (fontAsset != null)
            {
                txt.font = fontAsset;
                if (fontAsset.material != null)
                {
                    txt.fontSharedMaterial = fontAsset.material;
                }
            }

            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style == FontStyle.Bold ? FontStyles.Bold : FontStyles.Normal;
            txt.color = color;
            txt.alignment = TextAlignmentOptions.Center;
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.overflowMode = TextOverflowModes.Overflow;
            txt.extraPadding = true;
            txt.raycastTarget = false;

            RectTransform rt = txt.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);

            Image img = obj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = obj.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;

            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            TextMeshProUGUI txt = CreateText(obj.transform, "Label", label, 30, FontStyle.Bold, Color.white, Vector2.zero, size);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(8f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-8f, -4f);

            return btn;
        }

        private static Slider CreateProgressSlider(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject sliderObj = new GameObject(name);
            sliderObj.transform.SetParent(parent, false);

            RectTransform sliderRt = sliderObj.AddComponent<RectTransform>();
            sliderRt.anchorMin = new Vector2(0.5f, 0.5f);
            sliderRt.anchorMax = new Vector2(0.5f, 0.5f);
            sliderRt.sizeDelta = size;
            sliderRt.anchoredPosition = pos;

            Image bgImg = sliderObj.AddComponent<Image>();
            bgImg.color = ArixuThemeColors.SubPanel;

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = new Vector2(3f, 3f);
            fillAreaRt.offsetMax = new Vector2(-3f, -3f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = ArixuThemeColors.NeonCyan;
            RectTransform fillRt = fillImg.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fillRt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;

            return slider;
        }

        private static TMP_FontAsset EnsureCrispTmpFontAsset()
        {
            EnsureFolderExists(FontsFolder);

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontAssetPath);
            if (existing != null && existing.atlasTexture != null && existing.material != null)
            {
                ConfigureTmpSdfMaterial(existing.material);
                EditorUtility.SetDirty(existing.material);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                cachedTmpFont = existing;
                return existing;
            }

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(TmpFontAssetPath);
            }

            AssetDatabase.ImportAsset(SourceTtfPath, ImportAssetOptions.ForceUpdate);
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceTtfPath);
            if (sourceFont == null)
            {
                sourceFont = GetSafeBuiltinFont();
            }

            // Atlas SDFAA 2048x2048 con muestreo 90pt y padding 9px para máxima nitidez en PC y Android
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                90,
                9,
                GlyphRenderMode.SDFAA,
                2048,
                2048,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null)
            {
                Debug.LogWarning("[Arixu Builder] No se pudo generar TMP_FontAsset desde Inter-SemiBold.ttf.");
                return null;
            }

            fontAsset.name = "Arixu_InterSemiBold_SDF";

            const string preloadChars =
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
                "ÁÉÍÓÚÜÑáéíóúüñ¡¿!?.:,;-–—·/\\()[]{}<>@#$%&*+=|\"'~`^ " +
                "★▶←→↑↓✓✕";
            fontAsset.TryAddCharacters(preloadChars, out _);

            AssetDatabase.CreateAsset(fontAsset, TmpFontAssetPath);

            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = "Arixu_InterSemiBold_SDF Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = "Arixu_InterSemiBold_SDF Material";
                ConfigureTmpSdfMaterial(fontAsset.material);
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            cachedTmpFont = fontAsset;
            Debug.Log("[Arixu Builder] Font Asset TextMeshPro SDF 2048x2048 generado: " + TmpFontAssetPath);
            return fontAsset;
        }

        private static void ConfigureTmpSdfMaterial(Material mat)
        {
            if (mat == null) return;

            mat.EnableKeyword("OUTLINE_ON");
            mat.EnableKeyword("UNDERLAY_ON");

            if (mat.HasProperty("_FaceDilate")) mat.SetFloat("_FaceDilate", 0.04f);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", 0.11f);
            if (mat.HasProperty("_OutlineSoftness")) mat.SetFloat("_OutlineSoftness", 0.02f);
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", new Color(0.03f, 0.04f, 0.09f, 0.96f));

            if (mat.HasProperty("_UnderlayColor")) mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.65f));
            if (mat.HasProperty("_UnderlayOffsetX")) mat.SetFloat("_UnderlayOffsetX", 0.35f);
            if (mat.HasProperty("_UnderlayOffsetY")) mat.SetFloat("_UnderlayOffsetY", -0.35f);
            if (mat.HasProperty("_UnderlayDilate")) mat.SetFloat("_UnderlayDilate", 0.12f);
            if (mat.HasProperty("_UnderlaySoftness")) mat.SetFloat("_UnderlaySoftness", 0.2f);
        }

        private static TMP_FontAsset LoadTmpFontFromDisk()
        {
            if (cachedTmpFont != null && cachedTmpFont.atlasTexture != null)
            {
                return cachedTmpFont;
            }

            cachedTmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontAssetPath);
            if (cachedTmpFont == null)
            {
                cachedTmpFont = EnsureCrispTmpFontAsset();
            }
            return cachedTmpFont;
        }

        private static Font GetSafeBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
        }

        private static void RegisterBuildSettings(string mainMenuPath, string gameScenePath, string gameOverPath)
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(mainMenuPath, true),
                new EditorBuildSettingsScene(gameScenePath, true),
                new EditorBuildSettingsScene(gameOverPath, true)
            };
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
