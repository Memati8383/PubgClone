using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Three-quad impact puff rendered on SpriteRenderers only (no canvas, no HUD).
    /// Grows over 0.1 s with an ease-out, then fades over 0.15 s and destroys itself.
    /// </summary>
    public class MiniPuff : MonoBehaviour
    {
        private const float GrowTime = 0.1f;
        private const float FadeTime = 0.15f;
        private const float BaseScale = 0.35f;

        private static readonly float[] StartMul = { 0.35f, 0.25f, 0.20f };
        private static readonly float[] EndMul = { 0.65f, 1.00f, 1.40f };

        private SpriteRenderer[] _parts;
        private Color[] _colors;
        private float _age;

        public static void Spawn(Vector3 position, Color color, Sprite sprite)
        {
            if (sprite == null) return;

            var go = new GameObject("ImpactPuff");
            go.transform.position = position;
            var puff = go.AddComponent<MiniPuff>();
            puff.Build(sprite, color);
        }

        private void Build(Sprite sprite, Color color)
        {
            int n = EndMul.Length;
            _parts = new SpriteRenderer[n];
            _colors = new Color[n];

            for (int i = 0; i < n; i++)
            {
                var child = new GameObject("Puff" + i);
                child.transform.SetParent(transform, false);
                child.transform.localPosition = Vector3.zero;
                // Fixed fan of angles so the single sprite reads as a soft irregular cluster.
                child.transform.localRotation = Quaternion.Euler(0f, 0f, i * 37f);

                var sr = child.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = 100 + i;
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sr.receiveShadows = false;

                Color c = color;
                c.a = color.a * (1f - i * 0.18f);
                sr.color = c;
                _colors[i] = c;

                child.transform.localScale = Vector3.one * (BaseScale * StartMul[i]);
                _parts[i] = sr;
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;

            float grow = Mathf.Clamp01(_age / GrowTime);
            float eased = 1f - (1f - grow) * (1f - grow);

            float alpha = 1f;
            if (_age > GrowTime)
                alpha = 1f - Mathf.Clamp01((_age - GrowTime) / FadeTime);

            int n = _parts.Length;
            for (int i = 0; i < n; i++)
            {
                SpriteRenderer sr = _parts[i];
                if (sr == null) continue;

                float scale = BaseScale * Mathf.Lerp(StartMul[i], EndMul[i], eased);
                sr.transform.localScale = new Vector3(scale, scale, 1f);

                Color c = _colors[i];
                c.a *= alpha;
                sr.color = c;
            }

            if (_age >= GrowTime + FadeTime) Destroy(gameObject);
        }
    }
}
