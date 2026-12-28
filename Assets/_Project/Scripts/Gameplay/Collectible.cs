using UnityEngine;
using Arixu.Core;
using Arixu.Player;

namespace Arixu.Gameplay
{
    public enum CollectibleType
    {
        Coin,
        ExtraLife
    }

    /// <summary>
    /// Objeto coleccionable que cae desde arriba: monedas (puntos) o corazones (vida extra).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Collectible : MonoBehaviour
    {
        [Header("Tipo y Recompensa")]
        [SerializeField] private CollectibleType collectibleType = CollectibleType.Coin;
        [SerializeField] private int pointValue = 10;
        [SerializeField] private int healAmount = 1;

        [Header("Movimiento")]
        [SerializeField] private float fallSpeed = 3.4f;
        [SerializeField] private float swayAmplitude = 0.25f;
        [SerializeField] private float swayFrequency = 3.5f;
        [SerializeField] private float destroyBelowY = -6.2f;

        [Header("Audio (Opcional)")]
        [SerializeField] private AudioClip pickupSfx;

        private float baseX;
        private float spawnTime;

        public void Configure(float speed, int points)
        {
            fallSpeed = Mathf.Max(0.5f, speed);
            pointValue = Mathf.Max(1, points);
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        private void Start()
        {
            baseX = transform.position.x;
            spawnTime = Time.time;
        }

        private void Update()
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                return;
            }

            float newY = transform.position.y - fallSpeed * Time.deltaTime;
            float sway = Mathf.Sin((Time.time - spawnTime) * swayFrequency) * swayAmplitude;
            transform.position = new Vector3(baseX + sway, newY, transform.position.z);

            if (newY < destroyBelowY)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            bool pickedByPlayer = other.GetComponent<PlayerController2D>() != null;
            bool pickedBySimba = collectibleType == CollectibleType.Coin && other.GetComponent<SimbaCompanion2D>() != null;

            if (!pickedByPlayer && !pickedBySimba) return;

            if (GameManager.Instance != null)
            {
                if (collectibleType == CollectibleType.Coin)
                {
                    GameManager.Instance.AddScore(pointValue);
                    SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.85f, 0.15f), 10, 4.2f, 0.35f);
                }
                else
                {
                    GameManager.Instance.HealPlayer(healAmount);
                    SimpleParticleBurst.Spawn(transform.position, new Color(0.95f, 0.28f, 0.55f), 14, 4.6f, 0.45f);
                }
            }

            if (pickupSfx != null)
            {
                AudioSource.PlayClipAtPoint(pickupSfx, transform.position, 0.8f);
            }

            Destroy(gameObject);
        }
    }
}
