using UnityEngine;
using Arixu.Core;
using Arixu.Gameplay;

namespace Arixu.Player
{
    /// <summary>
    /// Proyectil del ataque especial "BAN" lanzado por ImArixu.
    /// Se desplaza hacia arriba (con una ligera inclinación según el movimiento)
    /// para derribar helicópteros enemigos y destruir peligros que caen.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BanProjectile2D : MonoBehaviour
    {
        [Header("Movimiento")]
        [SerializeField] private float speed = 13f;
        [SerializeField] private float spinSpeed = 540f;
        [SerializeField] private float maxLifetime = 2.2f;

        [Header("Combate")]
        [SerializeField] private int damage = 1;
        [SerializeField] private bool destroyOnHit = true;

        private Vector2 moveDirection = Vector2.up;
        private float lifeTimer;

        public void Launch(Vector2 direction)
        {
            moveDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        private void Update()
        {
            transform.position += (Vector3)(moveDirection * (speed * Time.deltaTime));
            transform.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);

            lifeTimer += Time.deltaTime;
            if (lifeTimer >= maxLifetime || transform.position.y > 7.5f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Impacto contra enemigo volador (helicóptero)
            FlyingEnemy flyingEnemy = other.GetComponent<FlyingEnemy>();
            if (flyingEnemy != null)
            {
                flyingEnemy.TakeHit(damage);
                SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.25f, 0.35f), 14, 5.2f);
                if (destroyOnHit) Destroy(gameObject);
                return;
            }

            // Impacto contra peligro cayendo
            FallingHazard hazard = other.GetComponent<FallingHazard>();
            if (hazard != null && hazard.CanBeDestroyedByAttack)
            {
                hazard.DestroyByPlayerAttack();
                SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.65f, 0.15f), 12, 4.6f);
                if (destroyOnHit) Destroy(gameObject);
            }
        }
    }
}
