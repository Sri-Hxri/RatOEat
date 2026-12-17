using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RatOEat
{
    /// <summary>Smooth follow camera with look-ahead, trauma-based shake, zoom punches and post-processing.</summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I;
        public Camera Cam { get; private set; }
        public Transform target;
        public Rect bounds;
        public float baseSize = 7.2f;
        Vector3 vel; float trauma; float zoomPunch; float seed;
        Vector2 lookAhead;
        Volume volume; Vignette vignette; ChromaticAberration chroma; Bloom bloom;
        float chromaKick; float vignetteBase = 0.32f; Color vignetteColor = Color.black; float dangerPulse;

        public static CameraRig Create()
        {
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) Object.Destroy(c.gameObject); // the template scene's camera
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 7.2f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.028f, 0.035f);
            cam.transform.position = new Vector3(0, 0, -10);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            go.AddComponent<AudioListener>();
            I = go.AddComponent<CameraRig>();
            I.Cam = cam; I.seed = Random.value * 100f;
            I.SetupPost();
            return I;
        }

        void SetupPost()
        {
            var vgo = new GameObject("PostFX"); vgo.transform.SetParent(transform, false);
            volume = vgo.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.85f; bloom.intensity.value = 0.7f; bloom.scatter.value = 0.6f;
            vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = vignetteBase; vignette.smoothness.value = 0.45f; vignette.color.value = Color.black;
            chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.value = 0f;
            volume.profile = profile;
        }

        public void Snap()
        {
            if (target == null) return;
            basePos = new Vector3(target.position.x, target.position.y, -10);
            transform.position = basePos;
            vel = Vector3.zero;
        }

        public void Shake(float amount) { if (Save.Shake) trauma = Mathf.Min(1f, trauma + amount); }
        public void Punch(float zoom) { zoomPunch += zoom; }
        public void Chroma(float k) { chromaKick = Mathf.Max(chromaKick, k); }
        /// <summary>0 = safe, 1 = about to go dark: tints and tightens the vignette.</summary>
        public void Danger(float d) { dangerPulse = d; }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (target != null)
            {
                Vector2 aimOff = Vector2.zero;
                if (Controls.Active == Controls.Scheme.Mouse)
                {
                    var m = Cam.ScreenToWorldPoint(Controls.MouseScreen);
                    aimOff = Vector2.ClampMagnitude((Vector2)(m - target.position) * 0.18f, 1.6f);
                }
                else
                {
                    var rb = target.GetComponent<Rigidbody2D>();
                    if (rb) aimOff = Vector2.ClampMagnitude(rb.linearVelocity * 0.18f, 1.4f);
                }
                lookAhead = Vector2.Lerp(lookAhead, aimOff, dt * 3f);
                Vector3 want = (Vector2)target.position + lookAhead;
                want.z = -10;
                float h = Cam.orthographicSize, w = h * Cam.aspect;
                if (bounds.width > 2 * w) want.x = Mathf.Clamp(want.x, bounds.xMin + w - 1f, bounds.xMax - w + 1f); else want.x = bounds.center.x;
                if (bounds.height > 2 * h) want.y = Mathf.Clamp(want.y, bounds.yMin + h - 1f, bounds.yMax - h + 1f); else want.y = bounds.center.y;
                basePos = Vector3.SmoothDamp(basePos, want, ref vel, 0.16f, Mathf.Infinity, dt);
            }
            // shake (applied as an offset on top of the smoothed position)
            trauma = Mathf.Max(0, trauma - dt * 1.6f);
            float s = trauma * trauma;
            float t = Time.unscaledTime * 22f;
            Vector3 off = new Vector3((Mathf.PerlinNoise(seed, t) - .5f), (Mathf.PerlinNoise(seed + 7, t) - .5f), 0) * s * 1.1f;
            float rot = (Mathf.PerlinNoise(seed + 13, t) - .5f) * s * 6f;
            Cam.transform.localRotation = Quaternion.Euler(0, 0, rot);
            transform.position = basePos + off;

            zoomPunch = Mathf.Lerp(zoomPunch, 0, dt * 6f);
            Cam.orthographicSize = Mathf.Lerp(Cam.orthographicSize, baseSize - zoomPunch, dt * 10f);

            chromaKick = Mathf.MoveTowards(chromaKick, 0, dt * 1.5f);
            if (chroma) chroma.intensity.value = chromaKick;
            if (vignette)
            {
                float pulse = dangerPulse > 0 ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (4f + dangerPulse * 6f))) * dangerPulse : 0f;
                vignette.intensity.value = vignetteBase + dangerPulse * 0.14f + pulse * 0.08f;
                vignette.color.value = Color.Lerp(Color.black, new Color(0.45f, 0.02f, 0.02f), pulse * 0.9f);
            }
        }
        Vector3 basePos = new Vector3(0, 0, -10);
    }
}
