using UnityEngine;
using Arixu.Core;
using Arixu.Player;

namespace Arixu.Gameplay
{
    /// <summary>
    /// Peligro que cae desde la parte superior de la pantalla.
    /// Daña al jugador al tocarlo, se destruye al tocar el suelo y opcionalmente
    /// puede ser destruido con el ataque BAN para ganar puntos extra.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class FallingHazard : MonoBehaviour
    {
        [Header("Movimiento")]
        [SerializeField] private float fallSpeed = 4.5f;
        [SerializeField] private float spinSpeed = 160f;
        [SerializeField] private float destroyBelowY = -6.2f;

        [Header("Daño y Combate")]
        [SerializeField] private int damage = 1;
        [SerializeField] private bool canBeDestroyedByAttack = true;
        [SerializeField] private int pointsOnDestroy = 15;

        [Header("Audio (Opcional)")]
        [SerializeField] private AudioClip destroySfx;

        public bool CanBeDestroyedByAttack => canBeDestroyedByAttack;

        public void Configure(float speed, int destroyPoints)
        {
            fallSpeed = Mathf.Max(0.5f, speed);
            pointsOnDestroy = Mathf.Max(1, destroyPoints);
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        private void Update()
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                return;
            }

            transform.position += Vector3.down * (fallSpeed * Time.deltaTime);
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

            if (transform.position.y < destroyBelowY)
            {
                Destroy(gameObject);
            }
        }

        public void DestroyByPlayerAttack()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(pointsOnDestroy);
            }

            if (CameraShake2D.Instance != null)
            {
                CameraShake2D.Instance.Shake(0.08f, 0.09f);
            }

            if (destroySfx != null)
            {
                AudioSource.PlayClipAtPoint(destroySfx, transform.position, 0.7f);
            }

            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController2D player = other.GetComponent<PlayerController2D>();
            if (player != null)
            {
                player.TakeDamage(damage);
                SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.45f, 0.1f), 10, 4f);
                Destroy(gameObject);
                return;
            }

            if (other.CompareTag(GameTagsAndLayers.TagGround))
            {
                SimpleParticleBurst.Spawn(transform.position, new Color(0.85f, 0.55f, 0.25f), 6, 2.5f, 0.3f);
                Destroy(gameObject);
            }
        }
    }
}
