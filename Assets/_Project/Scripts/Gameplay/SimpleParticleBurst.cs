using UnityEngine;
using Arixu.Core;

namespace Arixu.Gameplay
{
    /// <summary>
    /// Generador ligero de partículas 2D sin dependencias de shaders/materiales externos.
    /// Funciona por igual en Built-in 2D y URP 2D sin riesgo de cuadrados rosas.
    /// </summary>
    public static class SimpleParticleBurst
    {
        private static Sprite cachedDotSprite;

        private static Sprite GetDotSprite()
        {
            if (cachedDotSprite != null) return cachedDotSprite;

            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float center = (size - 1) * 0.5f;
            float radiusSq = (size * 0.45f) * (size * 0.45f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    bool inside = (dx * dx + dy * dy) <= radiusSq;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }

            tex.Apply();
            cachedDotSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return cachedDotSprite;
        }

        public static void Spawn(Vector3 position, Color color, int count = 10, float speed = 4.2f, float lifetime = 0.45f)
        {
            Sprite dot = GetDotSprite();
            for (int i = 0; i < count; i++)
            {
                GameObject p = new GameObject("FX_Particle");
                p.transform.position = position;

                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = dot;
                sr.color = color;
                sr.sortingLayerName = GameTagsAndLayers.SortingFX;
                sr.sortingOrder = 20;

                float scale = Random.Range(0.28f, 0.65f);
                p.transform.localScale = Vector3.one * scale;

                float angle = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(speed * 0.45f, speed);
                Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd;

                ParticleRunner runner = p.AddComponent<ParticleRunner>();
                runner.Initialize(velocity, color, lifetime * Random.Range(0.75f, 1.15f));
            }
        }

        private sealed class ParticleRunner : MonoBehaviour
        {
            private Vector2 velocity;
            private Color startColor;
            private float duration;
            private float elapsed;
            private SpriteRenderer sr;
            private Vector3 initialScale;

            public void Initialize(Vector2 initialVelocity, Color color, float life)
            {
                velocity = initialVelocity;
                startColor = color;
                duration = Mathf.Max(0.05f, life);
                sr = GetComponent<SpriteRenderer>();
                initialScale = transform.localScale;
            }

            private void Update()
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                velocity.y -= 6f * Time.deltaTime; // Gravedad ligera
                transform.position += (Vector3)(velocity * Time.deltaTime);
                transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, t);

                if (sr != null)
                {
                    Color c = startColor;
                    c.a = 1f - t;
                    sr.color = c;
                }

                if (elapsed >= duration)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
