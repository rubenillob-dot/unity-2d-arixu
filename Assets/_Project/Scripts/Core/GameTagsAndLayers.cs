namespace Arixu.Core
{
    /// <summary>
    /// Constantes centralizadas para Tags, Layers, Sorting Layers, Escenas y PlayerPrefs.
    /// Evita errores tipográficos al referenciar nombres de Unity desde código.
    /// </summary>
    public static class GameTagsAndLayers
    {
        // Tags
        public const string TagPlayer = "Player";
        public const string TagHazard = "Hazard";
        public const string TagCollectible = "Collectible";
        public const string TagFlyingEnemy = "FlyingEnemy";
        public const string TagPlayerProjectile = "PlayerProjectile";
        public const string TagGround = "Ground";
        public const string TagWall = "Wall";
        public const string TagHealthPickup = "HealthPickup";
        public const string TagBoss = "Boss";

        // Layers (coinciden con ProjectSettings/TagManager.asset)
        public const string LayerGround = "Ground";
        public const string LayerPlayer = "Player";
        public const string LayerHazard = "Hazard";
        public const string LayerCollectible = "Collectible";
        public const string LayerProjectile = "Projectile";
        public const string LayerWall = "Wall";
        public const string LayerFlyingEnemy = "FlyingEnemy";

        // Sorting Layers
        public const string SortingBackground = "Background";
        public const string SortingEnvironment = "Environment";
        public const string SortingGameplay = "Gameplay";
        public const string SortingPlayer = "Player";
        public const string SortingFX = "FX";

        // Escenas
        public const string SceneMainMenu = "MainMenu";
        public const string SceneGame = "GameScene";
        public const string SceneGameOver = "GameOver";

        // Claves de PlayerPrefs
        public const string PrefHighScore = "Arixu_HighScore";
        public const string PrefBestLevel = "Arixu_BestLevel";
        public const string PrefTotalBills = "Arixu_TotalBills";
        public const string PrefMasterVolume = "Arixu_MasterVolume";
        public const string PrefIsMuted = "Arixu_IsMuted";
        public const string PrefSelectedWeapon = "Arixu_SelectedWeapon";
        public const string PrefSelectedSkin = "Arixu_SelectedSkin";
    }
}
