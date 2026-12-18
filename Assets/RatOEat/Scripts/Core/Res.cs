using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace RatOEat
{
    public static class SpriteExt
    {
        /// <summary>Runtime-created SpriteRenderers in a player build get Unity's built-in unlit material, so set URP's lit 2D material explicitly.</summary>
        public static SpriteRenderer Lit(this SpriteRenderer sr) { sr.sharedMaterial = Res.LitSprite; return sr; }
    }

    /// <summary>Loads and caches art, audio and fonts from Resources so the game can build itself at runtime.</summary>
    public static class Res
    {
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static TMP_FontAsset fancy, body;

        // Pixels-per-unit for each character / prop sprite (sizes chosen to match the original game's scale).
        public const float PPU_RAT = 450f, PPU_CAT = 300f, PPU_CHEESE = 330f, PPU_TRAP = 320f, PPU_PICKUP = 280f, PPU_FURNITURE = 64f, PPU_LEVEL = 32f;

        public static Sprite Sprite(string path, float ppu, Vector2 pivot, Vector4 border)
        {
            string key = path + "|" + ppu + "|" + pivot + "|" + border;
            if (sprites.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null) { Debug.LogError("[RatOEat] Missing texture: " + path); return null; }
            tex.wrapMode = TextureWrapMode.Clamp;
            s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu, 0, SpriteMeshType.FullRect, border);
            s.name = path;
            sprites[key] = s;
            return s;
        }

        public static Sprite Art(string name, float ppu) => Sprite("Art/" + name, ppu, new Vector2(.5f, .5f), Vector4.zero);
        public static Sprite Art(string name, float ppu, Vector2 pivot) => Sprite("Art/" + name, ppu, pivot, Vector4.zero);
        public static Sprite UI(string name, float border = 0) => Sprite("Art/" + name, 100f, new Vector2(.5f, .5f), new Vector4(border, border, border, border));
        public static Sprite Furniture(string name) => Sprite("Art/Furniture/" + name, PPU_FURNITURE, new Vector2(.5f, .5f), Vector4.zero);
        public static Texture2D Texture(string path) => Resources.Load<Texture2D>(path);
        public static AudioClip Clip(string name) => Resources.Load<AudioClip>("Audio/" + name);

        public static TMP_FontAsset Fancy
        {
            get
            {
                if (fancy == null) fancy = MakeFont("Fonts/EmilysCandy");
                return fancy;
            }
        }

        public static TMP_FontAsset Body
        {
            get
            {
                if (body == null) body = MakeFont("Fonts/Fredoka-SemiBold");
                return body;
            }
        }

        static TMP_FontAsset MakeFont(string path)
        {
            var f = Resources.Load<Font>(path);
            if (f == null) { Debug.LogError("[RatOEat] Missing font " + path); return TMP_Settings.defaultFontAsset; }
            var fa = TMP_FontAsset.CreateFontAsset(f, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
            fa.name = f.name;
            if (TMP_Settings.defaultFontAsset != null)
            {
                if (fa.fallbackFontAssetTable == null) fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
                fa.fallbackFontAssetTable.Add(TMP_Settings.defaultFontAsset);
            }
            return fa;
        }

        /// <summary>Default lit sprite material (reacts to 2D lights).</summary>
        public static Material LitSprite
        {
            get
            {
                if (!materials.TryGetValue("lit", out var m) || m == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
                    m = sh != null ? new Material(sh) : null;
                    if (m == null)
                    {
                        var go = new GameObject("tmp"); m = go.AddComponent<SpriteRenderer>().sharedMaterial; Object.Destroy(go);
                    }
                    materials["lit"] = m;
                }
                return m;
            }
        }

        /// <summary>Unlit sprite material: always fully visible, even in the dark (eyes, sparkles, UI-in-world).</summary>
        public static Material UnlitSprite
        {
            get
            {
                if (!materials.TryGetValue("unlit", out var m) || m == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    m = sh != null ? new Material(sh) : LitSprite;
                    materials["unlit"] = m;
                }
                return m;
            }
        }

        public static Material ParticleMat(bool lit, string tex)
        {
            string key = "p" + lit + tex;
            if (!materials.TryGetValue(key, out var m) || m == null)
            {
                m = new Material(lit ? LitSprite : UnlitSprite);
                m.mainTexture = Texture("Art/" + tex);
                materials[key] = m;
            }
            return m;
        }
    }
}
