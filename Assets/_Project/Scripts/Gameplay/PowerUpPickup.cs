using UnityEngine;
using Arixu.Core;
using Arixu.Data;
using Arixu.Player;

namespace Arixu.Gameplay
{
    /// <summary>
    /// Objeto coleccionable de plus / power-up que cae desde la parte superior con vaivén y pulso luminoso.
    /// Al recogerlo ImArixu, activa el efecto temporal en PowerUpManager.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PowerUpPickup : MonoBehaviour
    {
        [Header("Movimiento")]
        [SerializeField] private float fallSpeed = 2.8f;
        [SerializeField] private float swayAmplitude = 0.35f;
        [SerializeField] private float swayFrequency = 2.8f;
        [SerializeField] private float pulseSpeed = 5.5f;
        [SerializeField] private float pulseAmplitude = 0.09f;
        [SerializeField] private float destroyBelowY = -6.8f;

        [Header("Configuración")]
        [SerializeField] private PowerUpData powerUpData;

        private SpriteRenderer sr;
        private float baseX;
        private float spawnTime;
        private Vector3 baseScale = Vector3.one;
        private bool collected;

        private static AudioClip proceduralPickupClip;

        private void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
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

        public void Configure(PowerUpData data, float speed)
        {
            powerUpData = data;
            fallSpeed = Mathf.Max(0.8f, speed);
            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            if (sr == null || powerUpData == null) return;

            Sprite s = powerUpData.pickupSprite != null ? powerUpData.pickupSprite : powerUpData.hudIconSprite;
            if (s != null) sr.sprite = s;
            sr.color = Color.white;

            if (sr.sprite != null && sr.sprite.bounds.size.sqrMagnitude > 0.001f)
            {
                float maxDim = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
                float normalized = 0.92f / maxDim;
                baseScale = new Vector3(normalized, normalized, 1f);
                transform.localScale = baseScale;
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
            if (powerUpData != null)
            {
                PowerUpManager mgr = PowerUpManager.Instance;
                if (mgr == null)
                {
                    GameObject go = new GameObject("PowerUpManager");
                    mgr = go.AddComponent<PowerUpManager>();
                }
                mgr.ActivatePowerUp(powerUpData);

                SimpleParticleBurst.Spawn(transform.position, powerUpData.accentColor, 16, 5.2f, 0.45f);
                SimpleParticleBurst.Spawn(transform.position, Color.white, 8, 4.0f, 0.3f);

                AudioClip clip = powerUpData.pickupSfx != null ? powerUpData.pickupSfx : GetProceduralChimeClip();
                if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, 0.8f);
            }

            Destroy(gameObject);
        }

        private static AudioClip GetProceduralChimeClip()
        {
            if (proceduralPickupClip != null) return proceduralPickupClip;

            const int sampleRate = 22050;
            const int length = sampleRate / 4; // 0.25s acorde arcade ascendente
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float freq = t < 0.45f ? 523.25f : (t < 0.75f ? 659.25f : 783.99f);
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * env * 0.4f;
            }

            proceduralPickupClip = AudioClip.Create("PowerUpChimeSFX", length, 1, sampleRate, false);
            proceduralPickupClip.SetData(data, 0);
            return proceduralPickupClip;
        }
    }
}
