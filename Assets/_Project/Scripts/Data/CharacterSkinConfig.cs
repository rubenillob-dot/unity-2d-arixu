using UnityEngine;

namespace Arixu.Data
{
    /// <summary>
    /// Configuración modular de una vestimenta/estilo jugable de ImArixu
    /// (Mono Pádel, Gym Rosa & Azul, Gym Negro & Azul, etc.) con sus sprites de animación:
    /// Idle, Caminar, Saltar, Agacharse y Atacar.
    /// </summary>
    [CreateAssetMenu(fileName = "Skin_New", menuName = "Arixu/Character Skin Config", order = 5)]
    public class CharacterSkinConfig : ScriptableObject
    {
        [Header("Identidad del Estilo")]
        public string skinId = "mono_padel";
        public string displayName = "Mono Pádel";
        [Min(0)] public int unlockCostBills = 0;

        [Header("Sprites de Animación 2D")]
        [Tooltip("Sprite mostrado en el selector de estilos del menú.")]
        public Sprite previewSprite;

        [Tooltip("Pose base parada (Idle).")]
        public Sprite idleSprite;

        [Tooltip("Frames del ciclo de caminar/correr (2 o más sprites).")]
        public Sprite[] walkSprites;

        [Tooltip("Pose en el aire al saltar.")]
        public Sprite jumpSprite;

        [Tooltip("Pose agachada para esquivar enemigos/proyectiles.")]
        public Sprite crouchSprite;

        [Tooltip("Pose opcional al lanzar un arma (si está vacía usa la pose activa).")]
        public Sprite attackSprite;

        [Header("Ajustes de Orientación")]
        [Tooltip("Marca true si el sprite Idle mira por defecto hacia la izquierda.")]
        public bool idleFacesLeft = false;
    }
}
