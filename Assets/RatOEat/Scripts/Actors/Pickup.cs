using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RatOEat
{
    /// <summary>Cheese, golden cheese and power-ups.</summary>
    public class Pickup : MonoBehaviour
    {
        public enum Kind { Cheese, Golden, Lantern, Coffee, Bell }
        public Kind kind;
        public float lifetime = -1f;
        SpriteRenderer sr; Light2D glow; Transform vis;
        float age, seed, glowBase; bool taken;

        public static Pickup Spawn(Transform parent, Vector2 pos, Kind k, float lifetime = -1f)
        {
            var go = new GameObject(k.ToString());
            go.layer = Layers.Pickup;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var p = go.AddComponent<Pickup>();
            p.kind = k; p.lifetime = lifetime; p.seed = Random.value * 10f;
            var col = go.AddComponent<CircleCollider2D>(); col.isTrigger = true; col.radius = 0.5f;
            p.vis = new GameObject("Visual").transform; p.vis.SetParent(go.transform, false);
            p.sr = p.vis.gameObject.AddComponent<SpriteRenderer>().Lit();
            p.sr.sortingOrder = Sorting.Pickup;
            Color gc; float gr, gi;
            switch (k)
            {
                case Kind.Golden: p.sr.sprite = Res.Art("cheese_gold", Res.PPU_CHEESE * 0.85f); gc = new Color(1f, 0.85f, 0.3f); gr = 3.2f; gi = 0.9f; break;
                case Kind.Lantern: p.sr.sprite = Res.Art("pu_lantern", Res.PPU_PICKUP); gc = new Color(1f, 0.95f, 0.5f); gr = 2.6f; gi = 0.8f; break;
                case Kind.Coffee: p.sr.sprite = Res.Art("pu_coffee", Res.PPU_PICKUP); gc = new Color(1f, 0.6f, 0.35f); gr = 2.2f; gi = 0.6f; break;
                case Kind.Bell: p.sr.sprite = Res.Art("pu_bell", Res.PPU_PICKUP); gc = new Color(1f, 0.85f, 0.4f); gr = 2.2f; gi = 0.6f; break;
                default: p.sr.sprite = Res.Art("cheese", Res.PPU_CHEESE); gc = new Color(1f, 0.82f, 0.4f); gr = 1.7f; gi = 0.38f; break;
            }
            p.glow = LevelBuilder.Light(go.transform, Vector2.zero, gc, gr, gi, 360f, false, "Glow");
            p.glowBase = gi;
            p.vis.localScale = Vector3.zero;
            p.StartCoroutine(Fx.Scale(p.vis, Vector3.zero, Vector3.one, 0.45f));
            return p;
        }

        void Update()
        {
            age += Time.deltaTime;
            float bob = Mathf.Sin((age + seed) * 3f) * 0.08f;
            sr.transform.localPosition = new Vector3(0, bob, 0);
            if (kind != Kind.Cheese) sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin((age + seed) * 2.2f) * 8f);
            glow.intensity = glowBase * (0.8f + 0.4f * Mathf.PerlinNoise(seed, age * 2.5f));
            if (kind == Kind.Golden && Random.value < Time.deltaTime * 4f) Fx.Sparkle(transform.position + (Vector3)Random.insideUnitCircle * 0.4f, new Color(1f, 0.9f, 0.4f), 2);
            if (lifetime > 0)
            {
                float left = lifetime - age;
                if (left < 4f) sr.enabled = Mathf.Repeat(age * (left < 1.5f ? 10f : 5f), 1f) > 0.3f;
                if (left <= 0) { Game.I.PickupExpired(this); Destroy(gameObject); }
            }
        }

        public void Collect(Rat rat)
        {
            if (taken) return;
            taken = true;
            Game.I.Collected(this, rat);
            Destroy(gameObject);
        }
    }

    /// <summary>Mousetrap: hard to see in the dark. Snaps once, then reloads elsewhere.</summary>
    public class Trap : MonoBehaviour
    {
        SpriteRenderer sr; bool sprung; float t;
        public bool Armed => !sprung;

        public static Trap Spawn(Transform parent, Vector2 pos)
        {
            var go = new GameObject("Trap");
            go.layer = Layers.Pickup;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 4) * 90f + Random.Range(-15f, 15f));
            var tr = go.AddComponent<Trap>();
            var col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(0.55f, 0.85f);
            tr.sr = go.AddComponent<SpriteRenderer>().Lit();
            tr.sr.sprite = Res.Art("trap", Res.PPU_TRAP);
            tr.sr.sortingOrder = Sorting.Trap;
            return tr;
        }

        public void Trigger(Rat rat)
        {
            if (sprung) return;
            sprung = true;
            sr.sprite = Res.Art("trap_sprung", Res.PPU_TRAP);
            Game.I.TrapSnapped(this, rat);
        }

        void Update()
        {
            if (!sprung) return;
            t += Time.deltaTime;
            if (t > 5f)
            {
                var c = sr.color; c.a = Mathf.Clamp01(1f - (t - 5f)); sr.color = c;
                if (t > 6f) { Game.I.TrapGone(this); Destroy(gameObject); }
            }
        }
    }
}
