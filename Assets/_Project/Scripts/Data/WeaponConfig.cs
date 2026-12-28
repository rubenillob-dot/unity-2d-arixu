using UnityEngine;

namespace Arixu.Data
{
    /// <summary>
    /// Configuración data-driven de un arma lanzable del jugador (Pala de Pádel,
    /// Mancuernas, Pesa Rusa / Kettlebell, Disco Olímpico, Martillo BAN, etc.).
    /// Permite equilibrar, añadir o desbloquear armas con billetes sin tocar código.
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon_New", menuName = "Arixu/Weapon Config", order = 3)]
    public class WeaponConfig : ScriptableObject
    {
        [Header("Identidad del Arma")]
        public string weaponId = "padel_racket";
        public string displayName = "Pala de Pádel";
        [TextArea(1, 3)] public string description = "Equilibrada y rápida. Ideal para derribar peligros y helicópteros.";

        [Header("Visuales y Audio")]
        public Sprite iconSprite;
        public Sprite projectileSprite;
        public Color projectileTint = Color.white;
        public Color burstColor = new Color(0.95f, 0.28f, 0.55f);
        public AudioClip throwSfx;

        [Header("Estadísticas de Combate")]
        [Min(1)] public int damage = 1;
        [Range(0.25f, 3f)] public float cooldown = 0.95f;
        [Range(4f, 22f)] public float projectileSpeed = 13.5f;
        public float spinSpeed = 520f;
        [Range(0.4f, 2f)] public float projectileScale = 0.85f;

        [Header("Patrón de Disparo")]
        [Range(1, 3)] public int projectileCount = 1;
        [Range(0f, 35f)] public float spreadAngle = 14f;
        [Tooltip("Si está activo, el proyectil atraviesa varios enemigos/peligros en lugar de destruirse al primer impacto.")]
        public bool piercing = false;
        [Tooltip("Gravedad opcional en el proyectil (0 = recto; >0 = arco pesado estilo pesa rusa).")]
        [Range(0f, 18f)] public float gravityPull = 0f;

        [Header("Cuerpo a Cuerpo (AttackOrigin) y Drops en Partida")]
        [Min(1)] public int meleeDamage = 1;
        [Range(0.75f, 1.45f)] public float meleeRangeMultiplier = 1f;
        [Tooltip("Si está activo, esta arma puede caer en cápsulas/cajas aleatorias durante la partida.")]
        public bool includeInRandomDrops = true;
        [Min(0.1f)] public float dropWeight = 1f;

        [Header("Desbloqueo por Billetes ($)")]
        [Min(0)] public int unlockCostBills = 0;
    }
}
