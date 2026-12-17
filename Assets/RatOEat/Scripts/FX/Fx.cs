using System.Collections;
using TMPro;
using UnityEngine;

namespace RatOEat
{
    /// <summary>One-shot particle bursts, floating text and small tween helpers.</summary>
    public static class Fx
    {
        public static Transform Root;

        static ParticleSystem MakeSystem(string name, Vector3 pos, Material mat, int sortingOrder)
        {
            var go = new GameObject(name);
            if (Root) go.transform.SetParent(Root, false);
            go.transform.position = pos;
            go.SetActive(false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.enabled = true; em.rateOverTime = 0;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.1f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.sortingOrder = sortingOrder; r.renderMode = ParticleSystemRenderMode.Billboard;
            go.SetActive(true);
            return ps;
        }

        /// <summary>Radial burst of small blobs.</summary>
        public static void Burst(Vector3 pos, Color a, Color b, int count, float speed, float size, float life, bool lit = false, string tex = "dot", float gravity = 0f, float drag = 2.5f)
        {
            var ps = MakeSystem("burst", pos, Res.ParticleMat(lit, tex), Sorting.FX);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.gravityModifier = gravity;
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.12f; lim.limit = 0.1f; lim.drag = drag;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Emit(count);
        }

        public static void Dust(Vector3 pos, float amount = 1f) =>
            Burst(pos, new Color(0.75f, 0.7f, 0.62f, 0.5f), new Color(0.55f, 0.5f, 0.45f, 0.35f), Mathf.RoundToInt(4 * amount), 1.2f, 0.28f, 0.5f, true, "glow");

        public static void Crumbs(Vector3 pos) =>
            Burst(pos, new Color(1f, 0.85f, 0.3f), new Color(1f, 0.65f, 0.15f), 18, 5f, 0.22f, 0.7f, true, "crumb");

        public static void Sparkle(Vector3 pos, Color c, int n = 16) =>
            Burst(pos, c, Color.white, n, 4.5f, 0.35f, 0.9f, false, "glow");

        public static void Stars(Vector3 pos) =>
            Burst(pos, new Color(1f, 0.95f, 0.5f), new Color(1f, 0.6f, 0.2f), 12, 6f, 0.4f, 0.6f, false, "glow");

        // ------------------------------------------------------------------ floating text
        public static TextMeshPro Text(Vector3 pos, string s, Color c, float size = 5f, float rise = 1.4f, float life = 1.1f)
        {
            var go = new GameObject("ftext");
            if (Root) go.transform.SetParent(Root, false);
            go.transform.position = pos;
            var t = go.AddComponent<TextMeshPro>();
            t.font = Res.Fancy; t.text = s; t.fontSize = size; t.color = c;
            t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
            t.outlineWidth = 0.22f; t.outlineColor = new Color32(40, 34, 34, 255);
            t.sortingOrder = Sorting.Text;
            t.rectTransform.sizeDelta = new Vector2(10, 2);
            go.AddComponent<FloatUp>().Init(rise, life);
            return t;
        }

        public static IEnumerator Scale(Transform t, Vector3 from, Vector3 to, float dur, bool unscaled = false)
        {
            float e = 0;
            while (e < dur && t != null)
            {
                e += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                float k = BackOut(Mathf.Clamp01(e / dur));
                t.localScale = Vector3.LerpUnclamped(from, to, k);
                yield return null;
            }
            if (t != null) t.localScale = to;
        }

        public static float BackOut(float x) { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }
        public static float EaseOut(float x) => 1 - (1 - x) * (1 - x);
    }

    public class FloatUp : MonoBehaviour
    {
        float rise, life, age; TextMeshPro t; Vector3 start;
        public void Init(float r, float l) { rise = r; life = l; t = GetComponent<TextMeshPro>(); start = transform.position; transform.localScale = Vector3.one * 0.2f; }
        void Update()
        {
            age += Time.deltaTime;
            float p = age / life;
            transform.position = start + Vector3.up * rise * Fx.EaseOut(Mathf.Clamp01(p));
            float s = p < 0.15f ? Fx.BackOut(p / 0.15f) : 1f;
            transform.localScale = Vector3.one * Mathf.Max(0.01f, s);
            var c = t.color; c.a = p > 0.65f ? 1 - (p - 0.65f) / 0.35f : 1; t.color = c;
            if (age >= life) Destroy(gameObject);
        }
    }

    /// <summary>Squash & stretch spring for a visual transform.</summary>
    public class Squash : MonoBehaviour
    {
        Vector2 s = Vector2.one, v;
        public float stiffness = 260f, damping = 14f;
        public Vector2 baseScale = Vector2.one;
        public void Kick(Vector2 add) { v += add; }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            var acc = (Vector2.one - s) * stiffness - v * damping;
            v += acc * dt; s += v * dt;
            transform.localScale = new Vector3(baseScale.x * s.x, baseScale.y * s.y, 1);
        }
    }
}
