using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Cargo plane blockout, built from primitives so the flight phase has something to look at.
    /// Local origin is the fuselage centre, nose on +Z, ~24 m long, ~30 m wingspan.
    /// Swap in a real model later by assigning the child "Model" slot.
    /// </summary>
    public class PlaneVisual : MonoBehaviour
    {
        private Transform[] _props;
        private float _spin;

        public static PlaneVisual Create(Transform parent)
        {
            var root = new GameObject("CargoPlane");
            root.transform.SetParent(parent, false);
            var v = root.AddComponent<PlaneVisual>();
            v.Build();
            return v;
        }

        private void Build()
        {
            var cfg = VisualConfig.Load();
            if (cfg != null && cfg.planeModel != null)
            {
                var model = Instantiate(cfg.planeModel, transform);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                return;
            }

            Material body = MaterialCache.Get(new Color(0.42f, 0.45f, 0.42f));
            Material dark = MaterialCache.Get(new Color(0.22f, 0.24f, 0.25f));
            Material glass = MaterialCache.Get(new Color(0.20f, 0.30f, 0.40f));

            // Fuselage: cylinder laid along +Z, nose cone at the front, tail cone behind.
            Part("Fuselage", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(3.2f, 11f, 3.2f), body);
            Part("Nose", PrimitiveType.Sphere, new Vector3(0f, -0.1f, 11.2f), Quaternion.identity, new Vector3(3.0f, 2.6f, 4.8f), body);
            Part("TailCone", PrimitiveType.Cylinder, new Vector3(0f, 0.9f, -13.5f), Quaternion.Euler(78f, 0f, 0f), new Vector3(2.0f, 3.2f, 1.8f), body);
            Part("Cockpit", PrimitiveType.Cube, new Vector3(0f, 1.35f, 9.6f), Quaternion.Euler(-18f, 0f, 0f), new Vector3(2.2f, 0.5f, 2.0f), glass);

            // Wings: one slab per side, slight dihedral.
            Part("WingL", PrimitiveType.Cube, new Vector3(-8.6f, 0.55f, 0.5f), Quaternion.Euler(0f, 0f, 4f), new Vector3(14.5f, 0.45f, 4.2f), body);
            Part("WingR", PrimitiveType.Cube, new Vector3(8.6f, 0.55f, 0.5f), Quaternion.Euler(0f, 0f, -4f), new Vector3(14.5f, 0.45f, 4.2f), body);

            // Tail: vertical fin + horizontal stabiliser.
            Part("Fin", PrimitiveType.Cube, new Vector3(0f, 3.4f, -13.2f), Quaternion.Euler(-8f, 0f, 0f), new Vector3(0.4f, 5.0f, 3.4f), body);
            Part("Stab", PrimitiveType.Cube, new Vector3(0f, 1.6f, -14.2f), Quaternion.identity, new Vector3(9.0f, 0.35f, 2.6f), body);

            // Four engine nacelles under the wings, each with a spinning propeller.
            _props = new Transform[4];
            float[] xs = { -5.2f, -8.6f, 5.2f, 8.6f };
            for (int i = 0; i < xs.Length; i++)
            {
                Part("Nacelle" + i, PrimitiveType.Cylinder, new Vector3(xs[i], -0.85f, 1.6f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.05f, 1.7f, 1.05f), dark);
                Part("Spinner" + i, PrimitiveType.Cylinder, new Vector3(xs[i], -0.85f, 3.6f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.45f, 0.5f, 0.45f), dark);

                var prop = new GameObject("Prop" + i).transform;
                prop.SetParent(transform, false);
                prop.localPosition = new Vector3(xs[i], -0.85f, 3.95f);
                Part("BladeA" + i, PrimitiveType.Cube, Vector3.zero, Quaternion.identity, new Vector3(0.12f, 3.6f, 0.08f), dark, prop);
                Part("BladeB" + i, PrimitiveType.Cube, Vector3.zero, Quaternion.Euler(0f, 0f, 90f), new Vector3(0.12f, 3.6f, 0.08f), dark, prop);
                _props[i] = prop;
            }

            // Landing gear stubs, retracted look.
            Part("GearL", PrimitiveType.Cube, new Vector3(-3.4f, -1.5f, 2.0f), Quaternion.identity, new Vector3(0.5f, 0.9f, 2.2f), dark);
            Part("GearR", PrimitiveType.Cube, new Vector3(3.4f, -1.5f, 2.0f), Quaternion.identity, new Vector3(0.5f, 0.9f, 2.2f), dark);
        }

        private GameObject Part(string name, PrimitiveType type, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            // No parent passed means the plane itself — passing null used to drop parts at world origin.
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private void Update()
        {
            if (_props == null) return;
            _spin += Time.deltaTime * 2400f;
            for (int i = 0; i < _props.Length; i++)
            {
                if (_props[i] != null) _props[i].localRotation = Quaternion.Euler(0f, 0f, _spin * (i % 2 == 0 ? 1f : -1f));
            }
        }
    }
}
