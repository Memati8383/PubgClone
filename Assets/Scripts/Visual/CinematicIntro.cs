using System.Collections;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// One-shot camera move when the lobby closes: sweeps from a wide shot of the staging
    /// island up into a chase view behind the cargo plane, then hands the camera back.
    /// </summary>
    public class CinematicIntro : MonoBehaviour
    {
        public static bool BlockCamera;

        public static void Play(Vector3 stagingCenter)
        {
            if (BlockCamera) return;
            var cam = Camera.main;
            if (cam == null) return;
            BlockCamera = true;
            var go = new GameObject("CinematicIntro");
            var c = go.AddComponent<CinematicIntro>();
            c.StartCoroutine(c.Run(cam, stagingCenter));
        }

        private IEnumerator Run(Camera cam, Vector3 staging)
        {
            float dur = 3.4f;
            float t = 0f;

            Vector3 startPos = staging + new Vector3(38f, 26f, -38f);
            Vector3 startLook = staging + new Vector3(0f, 4f, 0f);

            Quaternion startRot = Quaternion.LookRotation(startLook - startPos, Vector3.up);

            var flight = FlightController.Instance;
            Vector3 planePos = flight != null ? flight.CurrentPosition : staging + new Vector3(0f, 120f, 0f);
            Vector3 endPos = planePos - (flight != null && flight.End.Value != flight.Start.Value
                ? (flight.End.Value - flight.Start.Value).normalized * 26f
                : Vector3.forward * 26f) + Vector3.up * 9f;
            Quaternion endRot = Quaternion.LookRotation(planePos - endPos, Vector3.up);

            while (t < 1f)
            {
                t += Time.deltaTime / dur;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

                Vector3 p0 = Vector3.Lerp(startPos, endPos, e);
                p0.y += Mathf.Sin(e * Mathf.PI) * 14f;   // gentle arc in the middle
                cam.transform.position = p0;
                cam.transform.rotation = Quaternion.Slerp(startRot, endRot, e);

                // follow the plane once we're near it
                if (flight != null && e > 0.65f)
                {
                    Vector3 target = flight.CurrentPosition;
                    Vector3 chase = target - (flight.End.Value - flight.Start.Value).normalized * 26f + Vector3.up * 9f;
                    cam.transform.position = Vector3.Lerp(p0, chase, Mathf.InverseLerp(0.65f, 1f, e));
                    cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(target - chase, Vector3.up), Mathf.InverseLerp(0.65f, 1f, e));
                }
                yield return null;
            }

            BlockCamera = false;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            BlockCamera = false;
        }
    }
}
