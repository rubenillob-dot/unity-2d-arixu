using UnityEngine;

namespace Arixu.Data
{
    /// <summary>
    /// Registro central de sprites del proyecto.
    /// Permite mapear imágenes entrantes desde Assets/_Project/Art/Incoming/ con fallback
    /// automático a los placeholders en Assets/_Project/Art/Placeholders/ sin romper referencias.
    /// </summary>
    [CreateAssetMenu(fileName = "ArtRegistry", menuName = "Arixu/Art Asset Registry", order = 2)]
    public class ArtAssetRegistry : ScriptableObject
    {
        [Header("Personajes y Combate")]
        public Sprite playerImArixu;
        public Sprite companionSimba;
        public Sprite attackBan;

        [Header("Enemigos y Peligros")]
        public Sprite enemyHelicopter;
        public Sprite fallingHazard;

        [Header("Coleccionables y HUD")]
        public Sprite viceBill;
        public Sprite coin;
        public Sprite heartPickup;
        public Sprite uiHeartFull;
        public Sprite uiHeartEmpty;

        [Header("Armas (Pádel, Gimnasio y BAN)")]
        public Sprite weaponPadel;
        public Sprite weaponDumbbell;
        public Sprite weaponKettlebell;
        public Sprite weaponWeightPlate;

        [Header("Pluses (Power-Ups) y Drops de Armas")]
        public Sprite powerUpSuperJump;
        public Sprite powerUpSpeedBoost;
        public Sprite powerUpInvisibility;
        public Sprite weaponDropCrate;

        [Header("Jefes Parodia (Estilo Battle Royale)")]
        public Sprite bossAeroBus;
        public Sprite bossStormCore;
        public Sprite bossMegaLlama;
        public Sprite bossMechaTitan;
        public Sprite bossProjectile;

        [Header("Escenario y Fondos")]
        public Sprite ground;
        public Sprite backgroundLevel1;
        public Sprite backgroundLevel2;
        public Sprite backgroundLevel3;

        [Header("Controles Táctiles Android e Icono App")]
        public Sprite uiBtnLeft;
        public Sprite uiBtnRight;
        public Sprite uiBtnJump;
        public Sprite uiBtnBan;
        public Sprite appIcon;
        public Sprite logoArixu;

        [Header("Estilos / Vestimentas de ImArixu (Idle + Acciones)")]
        public Sprite skinPadelIdle;
        public Sprite skinPadelWalk1;
        public Sprite skinPadelWalk2;
        public Sprite skinPadelJump;
        public Sprite skinPadelCrouch;

        public Sprite skinGymRosaIdle;
        public Sprite skinGymRosaWalk1;
        public Sprite skinGymRosaWalk2;
        public Sprite skinGymRosaJump;
        public Sprite skinGymRosaCrouch;

        public Sprite skinGymNegroIdle;
        public Sprite skinGymNegroWalk1;
        public Sprite skinGymNegroWalk2;
        public Sprite skinGymNegroJump;
        public Sprite skinGymNegroCrouch;

        public Sprite GetBackgroundForLevel(int levelIndexZeroBased)
        {
            switch (levelIndexZeroBased % 3)
            {
                case 0: return backgroundLevel1;
                case 1: return backgroundLevel2;
                default: return backgroundLevel3;
            }
        }
    }
}
