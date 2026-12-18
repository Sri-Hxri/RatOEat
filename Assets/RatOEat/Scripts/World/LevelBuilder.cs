using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RatOEat
{
    public static class Layers
    {
        public const int Walls = 6, Furniture = 7, Hide = 8, Rat = 9, Cat = 10, Pickup = 11;
        public static int SolidMask => (1 << Walls) | (1 << Furniture);
        public static int CatBlockMask => (1 << Walls) | (1 << Furniture) | (1 << Hide);
    }

    public static class Sorting
    {
        public const int Floor = -100, Trap = 3, Pickup = 5, RatFeet = 8, RatTail = 9, Rat = 10, Cat = 14, Furniture = 20, FX = 40, Text = 100;
    }

    /// <summary>Turns a LevelData into a lit, collidable world.</summary>
    public static class LevelBuilder
    {
        static FieldInfo shapePathField;

        public static Light2D Light(Transform parent, Vector2 localPos, Color col, float radius, float intensity, float angle = 360f, bool shadows = true, string name = "Light")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = col; l.intensity = intensity;
            l.pointLightOuterRadius = radius; l.pointLightInnerRadius = 0f;
            l.pointLightOuterAngle = angle; l.pointLightInnerAngle = angle >= 360f ? 360f : angle * 0.45f;
            l.falloffIntensity = 0.55f;
            l.shadowsEnabled = shadows; l.shadowIntensity = shadows ? 0.92f : 0f; l.shadowSoftness = 0.25f;
            return l;
        }

        /// <summary>Adds a box ShadowCaster2D of local size 1x1 to an (inactive) object; scale the transform to size it.</summary>
        public static void AddBoxShadow(GameObject go)
        {
            bool wasActive = go.activeSelf;
            go.SetActive(false);
            var sc = go.AddComponent<ShadowCaster2D>();
            if (shapePathField == null) shapePathField = typeof(ShadowCaster2D).GetField("m_ShapePath", BindingFlags.NonPublic | BindingFlags.Instance);
            if (shapePathField != null)
                shapePathField.SetValue(sc, new Vector3[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) });
            sc.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
            go.SetActive(wasActive);
        }

        public class Built
        {
            public Transform root;
            public NavGrid nav;
            public Vector2 spawn;
            public Rect bounds;
            public readonly List<HideSpot> hideSpots = new List<HideSpot>();
            public readonly List<Light2D> lamps = new List<Light2D>();
        }

        public static Built Build(LevelData L, Transform parent)
        {
            var b = new Built();
            var root = new GameObject("Level_" + L.id).transform;
            root.SetParent(parent, false);
            b.root = root;
            float u = L.unitsPerPx;
            var size = L.SizeWorld;
            b.bounds = new Rect(-size / 2f, size);

            // Floor (floors, rugs and walls are baked into one image)
            var bg = new GameObject("Floor").AddComponent<SpriteRenderer>().Lit();
            bg.transform.SetParent(root, false);
            bg.sprite = Res.Sprite("Levels/" + L.id, Res.PPU_LEVEL, new Vector2(.5f, .5f), Vector4.zero);
            bg.sortingOrder = Sorting.Floor;

            // Global darkness
            var gl = new GameObject("Global Light").AddComponent<Light2D>();
            gl.transform.SetParent(root, false);
            gl.lightType = Light2D.LightType.Global;
            gl.color = new Color(0.55f, 0.6f, 0.85f);
            gl.intensity = 0.018f;

            // Walls
            var walls = new GameObject("Walls").transform; walls.SetParent(root, false);
            for (int i = 0; i + 3 < L.walls.Length; i += 4)
            {
                float x = L.walls[i], y = L.walls[i + 1], w = L.walls[i + 2], h = L.walls[i + 3];
                var go = new GameObject("Wall");
                go.layer = Layers.Walls;
                go.transform.SetParent(walls, false);
                go.transform.localPosition = L.ToWorld(x + w / 2f, y + h / 2f);
                go.transform.localScale = new Vector3(w * u, h * u, 1f);
                go.AddComponent<BoxCollider2D>().size = Vector2.one;
                AddBoxShadow(go);
            }

            // Moonlight through windows
            for (int i = 0; i + 3 < L.windows.Length; i += 4)
            {
                float x = L.windows[i], y = L.windows[i + 1], w = L.windows[i + 2], h = L.windows[i + 3];
                Vector2 c = L.ToWorld(x + w / 2f, y + h / 2f);
                Vector2 inward = w > h ? new Vector2(0, -Mathf.Sign(c.y)) : new Vector2(-Mathf.Sign(c.x), 0);
                var l = Light(root, c + inward * 0.6f, new Color(0.55f, 0.68f, 1f), Mathf.Max(w, h) * u * 0.9f + 3f, 0.16f, 120f, true, "Moonlight");
                l.transform.up = inward;
                l.pointLightInnerAngle = 40f;
            }

            // Furniture
            var furn = new GameObject("Furniture").transform; furn.SetParent(root, false);
            foreach (var p in L.props)
            {
                var go = new GameObject(p.name);
                go.transform.SetParent(furn, false);
                go.transform.localPosition = L.ToWorld(p.cx, p.cy);
                go.transform.localRotation = Quaternion.Euler(0, 0, p.rot);
                var sr = go.AddComponent<SpriteRenderer>().Lit();
                sr.sprite = Res.Furniture(p.name);
                sr.sortingOrder = Sorting.Furniture;
                var sz = new Vector2(p.w * u, p.h * u);
                switch (p.kind)
                {
                    case "hide":
                    {
                        go.layer = Layers.Hide;
                        var bc = go.AddComponent<BoxCollider2D>(); bc.isTrigger = true; bc.size = sz * 0.88f;
                        b.hideSpots.Add(go.AddComponent<HideSpot>());
                        break;
                    }
                    case "plant":
                    case "lamp":
                    {
                        go.layer = Layers.Furniture;
                        go.AddComponent<CircleCollider2D>().radius = sz.x * 0.42f;
                        if (p.kind == "lamp")
                        {
                            var lamp = Light(go.transform, Vector2.zero, new Color(1f, 0.78f, 0.45f), 3.4f, 0.6f, 360f, true, "LampLight");
                            lamp.gameObject.AddComponent<Flicker>().amount = 0.08f;
                            b.lamps.Add(lamp);
                        }
                        break;
                    }
                    default:
                    {
                        go.layer = Layers.Furniture;
                        go.AddComponent<BoxCollider2D>().size = sz * 0.94f;
                        var sh = new GameObject("Shadow"); sh.layer = Layers.Furniture;
                        sh.transform.SetParent(go.transform, false);
                        sh.transform.localScale = new Vector3(sz.x * 0.9f, sz.y * 0.9f, 1f);
                        AddBoxShadow(sh);
                        break;
                    }
                }
            }

            b.spawn = L.ToWorld(L.spawn[0], L.spawn[1]);
            b.nav = new NavGrid(b.bounds.min, b.bounds.size, 0.5f, 0.55f, Layers.CatBlockMask);
            return b;
        }
    }

    /// <summary>Furniture a rat can scurry under. Cats can't see you there.</summary>
    public class HideSpot : MonoBehaviour
    {
        SpriteRenderer sr; int inside; float a = 1f;
        void Awake() { sr = GetComponent<SpriteRenderer>(); }
        public void Enter() => inside++;
        public void Exit() => inside = Mathf.Max(0, inside - 1);
        void Update()
        {
            a = Mathf.MoveTowards(a, inside > 0 ? 0.3f : 1f, Time.deltaTime * 4f);
            var c = sr.color; c.a = a; sr.color = c;
        }
    }

    /// <summary>Gentle random flicker for lamps / low-battery lights.</summary>
    public class Flicker : MonoBehaviour
    {
        public float amount = 0.1f, speed = 6f;
        Light2D l; float baseI; float seed;
        void Start() { l = GetComponent<Light2D>(); baseI = l.intensity; seed = Random.value * 100f; }
        void Update() { l.intensity = baseI * (1f + (Mathf.PerlinNoise(seed, Time.time * speed) - 0.5f) * 2f * amount); }
    }
}
