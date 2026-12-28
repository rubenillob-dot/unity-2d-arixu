using UnityEngine;

namespace Arixu.Data
{
    public enum PowerUpType
    {
        SuperJump,
        SpeedBoost,
        Invisibility
    }

    public enum DamageSourceKind
    {
        NormalHazard,
        FlyingEnemy,
        BossAttack
    }

    /// <summary>
    /// Configuración modular (ScriptableObject) de un plus / power-up temporal del arcade ImArixu.
    /// Permite ajustar duración, multiplicadores, color, peso de aparición e icono desde el Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "PowerUp_New", menuName = "Arixu/Power-Up Data", order = 6)]
    public class PowerUpData : ScriptableObject
    {
        [Header("Identidad")]
        public string powerUpId = "super_jump";
        public string displayName = "Súper Salto";
        public string hudShortLabel = "SÚPER SALTO";
        [TextArea(1, 3)] public string description = "Aumenta la altura y fuerza del salto durante unos segundos.";

        [Header("Tipo y Parámetros")]
        public PowerUpType powerUpType = PowerUpType.SuperJump;
        [Range(2f, 25f)] public float durationSeconds = 8f;
        [Tooltip("Multiplicador de salto/velocidad (>1) o alpha fantasma (0.2–0.5) en Invisibilidad.")]
        [Range(0.15f, 2.5f)] public float valueMultiplier = 1.38f;
        [Tooltip("Solo para Invisibilidad: si es false, bloquea peligros/bombas y helicópteros normales pero NO los ataques de Jefes.")]
        public bool affectsBossAttacks = false;

        [Header("Visuales, Audio y Spawning")]
        public Sprite pickupSprite;
        public Sprite hudIconSprite;
        public Color accentColor = new Color(0f, 0.9f, 1f);
        public AudioClip pickupSfx;
        [Min(0.05f)] public float spawnWeight = 1f;
    }
}
