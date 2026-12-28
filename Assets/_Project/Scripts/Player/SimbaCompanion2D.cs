using UnityEngine;

namespace Arixu.Player
{
    /// <summary>
    /// Compañero temático Simba (perro de ImArixu).
    /// Sigue al jugador por el suelo con movimiento suave y un trote alegre.
    /// Opcionalmente puede recoger monedas cercanas si lleva un Collider2D trigger.
    /// </summary>
    public class SimbaCompanion2D : MonoBehaviour
    {
        [SerializeField] private PlayerController2D playerTarget;
        [SerializeField] private float followOffsetX = 1.35f;
        [SerializeField] private float followSpeed = 6.5f;
        [SerializeField] private float groundY = -3.75f;
        [SerializeField] private float trotBounceHeight = 0.1f;
        [SerializeField] private float trotBounceSpeed = 12f;

        private SpriteRenderer sr;

        private void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
        }

        private void Start()
        {
            if (playerTarget == null)
            {
#if UNITY_6000_0_OR_NEWER
                playerTarget = FindFirstObjectByType<PlayerController2D>();
#else
                playerTarget = FindObjectOfType<PlayerController2D>();
#endif
            }
        }

        private void Update()
        {
            if (playerTarget == null) return;

            float desiredX = playerTarget.transform.position.x - (playerTarget.FacingDirection * followOffsetX);
            float nextX = Mathf.Lerp(transform.position.x, desiredX, Time.deltaTime * followSpeed);
            float deltaX = nextX - transform.position.x;

            float bounce = Mathf.Abs(deltaX) > 0.005f
                ? Mathf.Abs(Mathf.Sin(Time.time * trotBounceSpeed)) * trotBounceHeight
                : 0f;

            transform.position = new Vector3(nextX, groundY + bounce, transform.position.z);

            if (sr != null && Mathf.Abs(deltaX) > 0.004f)
            {
                sr.flipX = deltaX < 0f;
            }
        }

        public void SetPlayerTarget(PlayerController2D target, float floorY)
        {
            playerTarget = target;
            groundY = floorY;
        }
    }
}
