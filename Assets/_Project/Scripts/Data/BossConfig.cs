using UnityEngine;

namespace Arixu.Data
{
    public enum BossAttackPattern
    {
        /// <summary>Estilo Bus aéreo parodia: barridos horizontales soltando oleadas de bombas/peligros.</summary>
        CarpetDropSweep,
        /// <summary>Estilo Tormenta parodia: flotación en ocho disparando ráfagas triples dirigidas al jugador.</summary>
        StormPulseVolley,
        /// <summary>Estilo Mega-Llama piñata parodia: rebotes rápidos soltando lluvia mixta de peligros y billetes bonus al recibir daño.</summary>
        PinataChaosBounce,
        /// <summary>Estilo Mecha titán parodia: alterna salvas de misiles en abanico con bombardeo vertical.</summary>
        MechaBarrage
    }

    /// <summary>
    /// Configuración modular de un jefe arcade inspirado en parodias de Battle Royale (bus, tormenta, llama, mecha).
    /// </summary>
    [CreateAssetMenu(fileName = "Boss_New", menuName = "Arixu/Boss Config", order = 4)]
    public class BossConfig : ScriptableObject
    {
        [Header("Identidad del Jefe")]
        public string bossId = "aero_bus";
        public string bossName = "EL AERO-BUS TROLL";
        public string subtitle = "Jefe Nivel 1 · Bombardeo Aéreo";

        [Header("Aspecto Visual")]
        public Sprite bossSprite;
        public Color bossTint = Color.white;
        public Color enrageTint = new Color(1f, 0.45f, 0.45f);
        [Range(1f, 3.5f)] public float bossScale = 2.15f;

        [Header("Combate y Patrón")]
        public BossAttackPattern attackPattern = BossAttackPattern.CarpetDropSweep;
        [Min(4)] public int maxHealth = 12;
        [Range(1.5f, 9f)] public float moveSpeed = 3.8f;
        [Range(0.45f, 3.5f)] public float attackInterval = 1.65f;
        [Range(0.15f, 0.7f)] public float enrageHealthPercent = 0.4f;

        [Header("Proyectiles del Jefe")]
        public Color projectileTint = new Color(0.85f, 0.25f, 1f);
        [Range(3f, 14f)] public float projectileSpeed = 6.2f;

        [Header("Recompensas al Derrotarlo")]
        [Min(50)] public int rewardScore = 200;
        [Min(5)] public int rewardBills = 25;
    }
}
