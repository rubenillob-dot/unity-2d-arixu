using UnityEngine;

namespace Arixu.Data
{
    /// <summary>
    /// Configuración data-driven de un nivel del arcade ImArixu.
    /// Permite ajustar dificultad, visuales, recompensas y pesos de spawn desde el Inspector
    /// sin modificar código.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_01", menuName = "Arixu/Level Config", order = 1)]
    public class LevelConfig : ScriptableObject
    {
        [Header("Identidad del nivel")]
        [Min(1)] public int levelNumber = 1;
        public string levelName = "Directo Tranquilo";

        [Header("Aspecto visual y audio")]
        public Sprite backgroundSprite;
        public Color backgroundTint = Color.white;
        public Color groundTint = Color.white;
        public AudioClip levelMusic;

        [Header("Objetivo para superar el nivel")]
        [Tooltip("Si es true, el nivel se completa al sobrevivir durationSeconds; si es false, al alcanzar targetScoreToAdvance puntos acumulados.")]
        public bool useTimeGoal = false;

        [Min(20)]
        [Tooltip("Puntuación total acumulada requerida para completar este nivel (cuando useTimeGoal es false).")]
        public int targetScoreToAdvance = 150;

        [Min(10f)]
        [Tooltip("Duración en segundos para completar el nivel (cuando useTimeGoal es true).")]
        public float durationSeconds = 45f;

        [Header("Ritmo de Spawning")]
        [Tooltip("Segundos entre spawns al inicio del nivel.")]
        [Range(0.2f, 3f)] public float spawnInterval = 1.15f;

        [Tooltip("Intervalo mínimo al que puede bajar el spawn a medida que avanza el nivel.")]
        [Range(0.15f, 2f)] public float minSpawnInterval = 0.65f;

        [Header("Velocidades")]
        [Range(1f, 15f)] public float hazardFallSpeed = 4.5f;
        [Range(1f, 12f)] public float collectibleFallSpeed = 3.4f;
        [Range(1f, 12f)] public float flyingEnemySpeed = 3.6f;

        [Header("Enemigos Voladores (Helicóptero)")]
        [Range(0, 6)] public int maxActiveFlyingEnemies = 1;
        public float flyingEnemyMinY = 1.2f;
        public float flyingEnemyMaxY = 3.6f;
        [Tooltip("Si está activo, el helicóptero puede soltar un objeto dañino al cruzar la pantalla.")]
        public bool flyingEnemiesDropHazards = false;

        [Header("Pesos de Aparición (Probabilidad relativa)")]
        [Min(0f)] public float coinWeight = 45f;
        [Min(0f)] public float hazardWeight = 40f;
        [Min(0f)] public float flyingEnemyWeight = 12f;
        [Min(0f)] public float heartPickupWeight = 8f;
        [Tooltip("Peso relativo de aparición de pluses/power-ups temporales (Súper Salto, Velocidad, Invisibilidad).")]
        [Min(0f)] public float powerUpWeight = 6f;
        [Tooltip("Peso relativo de aparición de cápsulas/cajas de armas aleatorias.")]
        [Min(0f)] public float weaponDropWeight = 4.5f;

        [Header("Puntuación y Billetes ($)")]
        [Min(1)] public int coinPoints = 10;
        [Min(1)] public int billValue = 5;
        [Min(1)] public int hazardDestroyPoints = 15;
        [Min(1)] public int flyingEnemyKillPoints = 30;

        [Header("Jefe del Nivel (Parodia Battle Royale)")]
        [Tooltip("Si se asigna un BossConfig, aparecerá al alcanzar la meta del nivel.")]
        public BossConfig levelBoss;
        public bool spawnBossAtLevelGoal = true;
    }
}
