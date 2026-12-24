using UnityEngine;

namespace PubgClone
{
    /// <summary>Simple canopy above the player while Deploy == chute. Visible to everyone.</summary>
    public class ParachuteVisual : MonoBehaviour
    {
        private PlayerNet _net;
        private GameObject _canopy;
        private float _openT;      // 0 = packed, 1 = fully inflated

        private void Awake()
        {
            _net = GetComponent<PlayerNet>();
            _canopy = Build(transform);
            _canopy.SetActive(false);
        }

        private static GameObject Build(Transform parent)
        {
            var root = new GameObject("Parachute");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, 2.05f, 0f);

            var cfg = VisualConfig.Load();
            if (cfg != null && cfg.parachuteModel != null)
            {
                var model = Instantiate(cfg.parachuteModel, root.transform);
                model.name = "CanopyModel";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one * 0.45f;
                return root;
            }

            Material cloth = MaterialCache.Get(new Color(0.78f, 0.74f, 0.62f));
            Material lines = MaterialCache.Get(new Color(0.25f, 0.25f, 0.25f));

            // Canopy dome: flattened sphere, underside open.
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var dc = dome.GetComponent<Collider>(); if (dc != null) Destroy(dc);
            dome.name = "Canopy";
            dome.transform.SetParent(root.transform, false);
            dome.transform.localPosition = Vector3.zero;
            dome.transform.localScale = new Vector3(2.6f, 0.9f, 2.6f);
            dome.GetComponent<Renderer>().sharedMaterial = cloth;

            // Suspension lines: four thin struts from the dome rim to a point above the head.
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                Vector3 rim = new Vector3(Mathf.Cos(a) * 1.15f, -0.1f, Mathf.Sin(a) * 1.15f);
                var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var lc = line.GetComponent<Collider>(); if (lc != null) Destroy(lc);
                line.name = "Line" + i;
                line.transform.SetParent(root.transform, false);
                line.transform.localPosition = Vector3.Lerp(rim, new Vector3(0f, -3.3f, 0f), 0.5f);
                line.transform.localScale = new Vector3(0.03f, (rim - new Vector3(0f, -3.3f, 0f)).magnitude, 0.03f);
                line.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (rim - new Vector3(0f, -3.3f, 0f)).normalized);
                line.GetComponent<Renderer>().sharedMaterial = lines;
            }
            return root;
        }

        private void Update()
        {
            if (_net == null || _canopy == null) return;
            bool on = _net.Deploy.Value == PlayerFlight.ModeChute;
            if (_canopy.activeSelf != on)
            {
                _canopy.SetActive(on);
                if (on) _openT = 0f;
            }
            if (!on) return;

            // Canopy inflates over ~0.7 s instead of popping in at full size.
            if (_openT < 1f)
            {
                _openT = Mathf.Min(1f, _openT + Time.deltaTime / 0.7f);
                float e = 1f - Mathf.Pow(1f - _openT, 3f);
                float s = Mathf.Lerp(0.18f, 1f, e);
                _canopy.transform.localScale = new Vector3(s, s * Mathf.Lerp(0.35f, 1f, e), s);
            }
        }
    }
}
