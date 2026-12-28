using UnityEngine;
using Arixu.Core;
using Arixu.Data;
using Arixu.Player;

namespace Arixu.Gameplay
{
    /// <summary>
    /// Cápsula / caja coleccionable de arma que cae en partida desde SpawnerController.
    /// Muestra el marco de la cápsula y el icono del arma contenida; al recogerla ImArixu
    /// equipa INMEDIATAMENTE esa arma, actualiza AttackOrigin y HUD, y muestra aviso visual/sonoro.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class WeaponDropPickup : MonoBehaviour
    {
        [Header("Movimiento")]
        [SerializeField] private float fallSpeed = 2.65f;
        [SerializeField] private float swayAmplitude = 0.28f;
        [SerializeField] private float swayFrequency = 2.4f;
        [SerializeField] private float pulseSpeed = 4.6f;
        [SerializeField] private float pulseAmplitude = 0.08f;
        [SerializeField] private float destroyBelowY = -6.8f;

        [Header("Referencias Visuales")]
        [SerializeField] private SpriteRenderer frameRenderer;
        [SerializeField] private SpriteRenderer weaponIconRenderer;

        [Header("Arma Contenida")]
        [SerializeField] private WeaponConfig weaponConfig;

        private float baseX;
        private float spawnTime;
        private Vector3 baseScale = Vector3.one;
        private bool collected;

        private static AudioClip proceduralEquipClip;

        private void Awake()
        {
            if (frameRenderer == null) frameRenderer = GetComponent<SpriteRenderer>();
            if (weaponIconRenderer == null)
            {
                Transform iconChild = transform.Find("WeaponIcon");
                if (iconChild != null) weaponIconRenderer = iconChild.GetComponent<SpriteRenderer>();
            }

            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
            baseScale = transform.localScale;
        }

        private void Start()
        {
            baseX = transform.position.x;
            spawnTime = Time.time;
            ApplyVisuals();
        }

        public void Configure(WeaponConfig weapon, float speed)
        {
            weaponConfig = weapon;
            fallSpeed = Mathf.Max(0.8f, speed);
            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            if (weaponConfig == null) return;

            if (weaponIconRenderer == null)
            {
                GameObject iconObj = new GameObject("WeaponIcon");
                iconObj.transform.SetParent(transform, false);
                iconObj.transform.localPosition = Vector3.zero;
                weaponIconRenderer = iconObj.AddComponent<SpriteRenderer>();
                weaponIconRenderer.sortingLayerName = GameTagsAndLayers.SortingGameplay;
                weaponIconRenderer.sortingOrder = 10;
            }

            Sprite icon = weaponConfig.iconSprite != null ? weaponConfig.iconSprite : weaponConfig.projectileSprite;
            if (icon != null)
            {
                weaponIconRenderer.sprite = icon;
                weaponIconRenderer.color = weaponConfig.projectileTint;
                if (icon.bounds.size.sqrMagnitude > 0.001f)
                {
                    float maxDim = Mathf.Max(icon.bounds.size.x, icon.bounds.size.y);
                    float iconScale = 0.62f / maxDim;
                    weaponIconRenderer.transform.localScale = new Vector3(iconScale, iconScale, 1f);
                }
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                return;
            }

            float elapsed = Time.time - spawnTime;
            float newY = transform.position.y - fallSpeed * Time.deltaTime;
            float sway = Mathf.Sin(elapsed * swayFrequency) * swayAmplitude;
            transform.position = new Vector3(baseX + sway, newY, transform.position.z);

            float pulse = 1f + Mathf.Sin(elapsed * pulseSpeed) * pulseAmplitude;
            transform.localScale = baseScale * pulse;

            if (newY < destroyBelowY)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;
            PlayerController2D player = other.GetComponent<PlayerController2D>() ?? other.GetComponentInParent<PlayerController2D>();
            if (player == null) return;

            collected = true;
            if (weaponConfig != null)
            {
                player.EquipWeaponFromDrop(weaponConfig);

                string bannerMsg = $"¡NUEVA ARMA: {weaponConfig.displayName.ToUpperInvariant()}!";
                GameManager.Instance?.NotifyHudAnnouncement(bannerMsg, weaponConfig.burstColor);

                SimpleParticleBurst.Spawn(transform.position, weaponConfig.burstColor, 18, 5.6f, 0.45f);
                SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.85f, 0.1f), 10, 4.4f, 0.35f);

                AudioClip clip = weaponConfig.throwSfx != null ? weaponConfig.throwSfx : GetProceduralEquipClip();
                if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, 0.85f);
            }

            Destroy(gameObject);
        }

        private static AudioClip GetProceduralEquipClip()
        {
            if (proceduralEquipClip != null) return proceduralEquipClip;

            const int sampleRate = 22050;
            const int length = sampleRate / 3; // 0.33s fanfarria corta de cambio de arma
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float freq = t < 0.33f ? 440f : (t < 0.66f ? 587.33f : 880f);
                float env = Mathf.Clamp01(1f - t * 0.7f) * Mathf.Clamp01(t * 12f);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * env * 0.42f;
            }

            proceduralEquipClip = AudioClip.Create("WeaponEquipFanfareSFX", length, 1, sampleRate, false);
            proceduralEquipClip.SetData(data, 0);
            return proceduralEquipClip;
        }
    }
}
