using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RatOEat
{
    /// <summary>Tiny helpers for building uGUI from code, in the RatOEat look (orange, cream, grey curly lettering).</summary>
    public static class K
    {
        public static readonly Color Orange = new Color32(244, 162, 114, 255);
        public static readonly Color OrangeDark = new Color32(222, 128, 82, 255);
        public static readonly Color Ink = new Color32(91, 86, 86, 255);
        public static readonly Color InkDark = new Color32(58, 54, 54, 255);
        public static readonly Color Cream = new Color32(255, 244, 230, 255);
        public static readonly Color Cheese = new Color32(255, 210, 63, 255);
        public static readonly Color Red = new Color32(214, 78, 64, 255);

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(.5f, .5f);
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        /// <summary>Place a rect at an anchor point (0..1) with an offset in canvas pixels.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static Image Img(Transform parent, string name, Sprite s, Color c, bool sliced = false, float ppuMul = 1f)
        {
            var rt = Rect(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = s; im.color = c; im.raycastTarget = false;
            if (sliced) { im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = ppuMul; }
            else im.preserveAspect = true;
            return im;
        }

        public static Image Panel(Transform parent, string name, Color c) => Img(parent, name, Res.UI("ui_panel", 44), c, true);

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color c, bool fancy = true, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Rect("Text", parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = fancy ? Res.Fancy : Res.Body;
            t.text = text; t.fontSize = size; t.color = c; t.alignment = align;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        public static UIButton Button(Transform parent, string label, Vector2 size, Action onClick, float fontSize = 46)
        {
            var rt = Rect("Button " + label, parent);
            rt.sizeDelta = size;
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = Res.UI("ui_button", 48); bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 1.5f; bg.color = Ink;
            var t = Text(rt, label, fontSize, Cream);
            Stretch(t.rectTransform); t.rectTransform.offsetMin = new Vector2(10, 4);
            var b = rt.gameObject.AddComponent<UIButton>();
            b.bg = bg; b.label = t; b.onClick = onClick;
            return b;
        }
    }

    public class UIButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IPointerDownHandler
    {
        public Image bg; public TextMeshProUGUI label; public Action onClick;
        public Color normal = K.Ink, hover = K.OrangeDark;
        public bool interactable = true;
        bool over; float s = 1f, wob;
        public void OnPointerEnter(PointerEventData e) { if (!interactable) return; over = true; Sfx.Play("hover", 0.6f); }
        public void OnPointerExit(PointerEventData e) { over = false; }
        public void OnPointerDown(PointerEventData e) { if (interactable) s = 0.92f; }
        public void OnPointerClick(PointerEventData e)
        {
            if (!interactable) return;
            Sfx.Play("click", 0.9f);
            wob = 1f;
            onClick?.Invoke();
        }
        void OnDisable() { over = false; s = 1f; transform.localScale = Vector3.one; }
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float target = !interactable ? 1f : (over ? 1.07f : 1f);
            s = Mathf.Lerp(s, target, dt * 14f);
            wob = Mathf.MoveTowards(wob, 0, dt * 3f);
            transform.localScale = Vector3.one * s;
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 30f) * 3f * wob);
            if (bg) bg.color = Color.Lerp(bg.color, !interactable ? new Color(0.6f, 0.58f, 0.58f, 0.6f) : (over ? hover : normal), dt * 16f);
        }
    }

    /// <summary>Simple horizontal slider (0..1) drawn with two images.</summary>
    public class UISlider : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform fill, knob; public Action<float> onChange; public float value;
        RectTransform rt;
        public static UISlider Create(Transform parent, float width, float value, Action<float> onChange)
        {
            var rt = K.Rect("Slider", parent); rt.sizeDelta = new Vector2(width, 44);
            var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var track = K.Img(rt, "Track", Res.UI("ui_round", 40), new Color(0.35f, 0.32f, 0.32f, 0.35f), true, 4f);
            K.Stretch(track.rectTransform); track.rectTransform.offsetMin = new Vector2(0, 12); track.rectTransform.offsetMax = new Vector2(0, -12);
            var fill = K.Img(rt, "Fill", Res.UI("ui_round", 40), K.OrangeDark, true, 4f);
            fill.rectTransform.anchorMin = new Vector2(0, 0); fill.rectTransform.anchorMax = new Vector2(0, 1); fill.rectTransform.pivot = new Vector2(0, .5f);
            fill.rectTransform.offsetMin = new Vector2(0, 12); fill.rectTransform.offsetMax = new Vector2(0, -12);
            var knob = K.Img(rt, "Knob", Res.UI("ui_round", 40), K.Ink, true, 2f);
            K.Place(knob.rectTransform, new Vector2(0, .5f), Vector2.zero, new Vector2(40, 40), new Vector2(.5f, .5f));
            var s = rt.gameObject.AddComponent<UISlider>();
            s.rt = rt; s.fill = fill.rectTransform; s.knob = knob.rectTransform; s.onChange = onChange;
            s.Set(value, false);
            return s;
        }
        public void Set(float v, bool notify = true)
        {
            value = Mathf.Clamp01(v);
            float w = rt.sizeDelta.x;
            fill.sizeDelta = new Vector2(w * value, fill.sizeDelta.y);
            knob.anchoredPosition = new Vector2(w * value, 0);
            if (notify) onChange?.Invoke(value);
        }
        void FromEvent(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var lp))
                Set((lp.x + rt.rect.width * rt.pivot.x) / rt.rect.width);
        }
        public void OnPointerDown(PointerEventData e) { FromEvent(e); Sfx.Play("hover", 0.7f); }
        public void OnDrag(PointerEventData e) => FromEvent(e);
    }

    /// <summary>Bobs / sways a UI element for a little life.</summary>
    public class Bob : MonoBehaviour
    {
        public float amp = 10f, speed = 1.6f, rot = 0f, phase;
        Vector2 basePos; bool init; RectTransform rt;
        void OnEnable() { rt = (RectTransform)transform; if (!init) { basePos = rt.anchoredPosition; init = true; } }
        public void Rebase() { rt = (RectTransform)transform; basePos = rt.anchoredPosition; init = true; }
        void Update()
        {
            float t = Time.unscaledTime * speed + phase;
            rt.anchoredPosition = basePos + new Vector2(0, Mathf.Sin(t) * amp);
            if (rot != 0) rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.8f) * rot);
        }
    }
}
