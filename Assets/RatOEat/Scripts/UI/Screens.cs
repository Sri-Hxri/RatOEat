using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RatOEat
{
    /// <summary>Builds and drives every screen: menu, level select, how-to, settings, HUD, pause, game over.</summary>
    public class Screens : MonoBehaviour
    {
        public enum Id { None, Menu, Levels, HowTo, Settings, Hud, Pause, Over }
        public Id Current { get; private set; }
        Id settingsReturn = Id.Menu;
        Canvas canvas; RectTransform root;
        readonly Dictionary<Id, GameObject> screens = new Dictionary<Id, GameObject>();
        Image fade; RectTransform cursor;
        Game game;

        // menu
        RectTransform menuRat; TextMeshProUGUI menuStats;
        // levels
        readonly List<System.Action> levelRefresh = new List<System.Action>();
        // hud
        Image lightFill, lightBack, hiddenIcon, dashPip, comboBadge;
        TextMeshProUGUI timeText, scoreText, comboText, bestText, toastText;
        CanvasGroup toastGroup; float toastT;
        RectTransform cheeseArrow; Image cheeseArrowImg;
        RectTransform powerRow; readonly Dictionary<string, (RectTransform rt, Image fill)> powerChips = new Dictionary<string, (RectTransform, Image)>();
        int lastCombo; float comboPunch;
        // intro card
        CanvasGroup introGroup; TextMeshProUGUI introTitle, introSub;
        // game over
        TextMeshProUGUI overTitle, overStats, overScore, overBest, overUnlock;
        RectTransform overPanel;

        public static Screens Create(Game g)
        {
            var go = new GameObject("UI");
            var s = go.AddComponent<Screens>();
            s.game = g;
            s.Build();
            return s;
        }

        void Build()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            root = (RectTransform)transform;
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();
            }

            BuildMenu(); BuildLevels(); BuildHowTo(); BuildSettings(); BuildHud(); BuildPause(); BuildOver(); BuildIntro();

            fade = K.Img(root, "Fade", null, new Color(0.05f, 0.04f, 0.05f, 0f)); K.Stretch(fade.rectTransform); fade.raycastTarget = false;
            var cur = K.Img(root, "Cursor", Res.UI("ui_cursor"), Color.white);
            cursor = cur.rectTransform; cursor.sizeDelta = new Vector2(54, 54);
            foreach (var kv in screens) kv.Value.SetActive(false);
        }

        GameObject Screen(Id id, bool orangeBg)
        {
            var rt = K.Stretch(K.Rect(id.ToString(), root));
            if (orangeBg) { var bg = rt.gameObject.AddComponent<Image>(); bg.color = K.Orange; }
            screens[id] = rt.gameObject;
            return rt.gameObject;
        }

        public void Show(Id id)
        {
            foreach (var kv in screens) kv.Value.SetActive(false);
            if (id == Id.Settings && Current != Id.Settings) settingsReturn = Current == Id.Pause ? Id.Pause : Id.Menu;
            if (id == Id.Pause) screens[Id.Hud].SetActive(true);
            if (id == Id.Over) screens[Id.Hud].SetActive(true);
            if (screens.TryGetValue(id, out var s)) s.SetActive(true);
            if (id == Id.Levels) foreach (var r in levelRefresh) r();
            if (id == Id.Menu) RefreshMenu();
            Current = id;
        }

        public IEnumerator Fade(float to, float dur)
        {
            float from = fade.color.a, t = 0;
            fade.raycastTarget = true;
            while (t < dur) { t += Time.unscaledDeltaTime; var c = fade.color; c.a = Mathf.Lerp(from, to, t / dur); fade.color = c; yield return null; }
            var cc = fade.color; cc.a = to; fade.color = cc;
            fade.raycastTarget = to > 0.5f;
        }

        // ================================================================== MENU
        void BuildMenu()
        {
            var s = Screen(Id.Menu, true).transform;
            // decorative paw prints trail across the background
            for (int i = 0; i < 9; i++)
            {
                var p = K.Img(s, "Paw", Res.UI("ui_paw"), new Color(0.75f, 0.45f, 0.3f, 0.18f));
                K.Place(p.rectTransform, new Vector2(0, 0), new Vector2(120 + i * 210, 80 + (i % 2) * 60 + i * 18), new Vector2(70, 70));
                p.rectTransform.localRotation = Quaternion.Euler(0, 0, -70 + (i % 2) * 20);
            }
            var title = K.Img(s, "Title", Res.UI("title"), Color.white);
            K.Place(title.rectTransform, new Vector2(.5f, 1f), new Vector2(0, -330), new Vector2(980, 260), new Vector2(.5f, .5f));
            title.gameObject.AddComponent<Bob>().amp = 8f;

            var cheese = K.Img(s, "Cheese", Res.Art("cheese", 100), Color.white);
            K.Place(cheese.rectTransform, new Vector2(.5f, 1f), new Vector2(150, -120), new Vector2(260, 210), new Vector2(.5f, .5f));
            var bc = cheese.gameObject.AddComponent<Bob>(); bc.amp = 6; bc.rot = 4; bc.phase = 1.3f;
            var rat = K.Img(s, "Rat", Res.Art("rat_body", 100), Color.white);
            menuRat = rat.rectTransform;
            K.Place(menuRat, new Vector2(.5f, 1f), new Vector2(-120, -125), new Vector2(190, 238), new Vector2(.5f, .42f));

            var col = K.Rect("Buttons", s);
            K.Place(col, new Vector2(.5f, 0f), new Vector2(0, 150), new Vector2(460, 420), new Vector2(.5f, 0f));
#if UNITY_WEBGL
            col.anchoredPosition = new Vector2(0, 190);
#endif
            var vl = col.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 18; vl.childAlignment = TextAnchor.UpperCenter; vl.childControlHeight = false; vl.childControlWidth = false;
            K.Button(col, "play", new Vector2(420, 92), () => Show(Id.Levels), 54);
            K.Button(col, "how to play", new Vector2(420, 80), () => Show(Id.HowTo));
            K.Button(col, "settings", new Vector2(420, 80), () => Show(Id.Settings));
#if !UNITY_WEBGL
            K.Button(col, "quit", new Vector2(420, 80), Quit);
#endif

            var hint = K.Text(s, "\u201c press space to start \u201d", 40, K.Ink);
            K.Place(hint.rectTransform, new Vector2(.5f, 0f), new Vector2(0, 95), new Vector2(900, 60), new Vector2(.5f, .5f));
            hint.gameObject.AddComponent<PulseAlpha>();

            menuStats = K.Text(s, "", 30, K.InkDark, false, TextAlignmentOptions.BottomRight);
            K.Place(menuStats.rectTransform, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(700, 120), new Vector2(1, 0));
            var ver = K.Text(s, "remastered  v" + Application.version, 28, new Color(0.36f, 0.33f, 0.33f, 0.6f), true, TextAlignmentOptions.BottomLeft);
            K.Place(ver.rectTransform, new Vector2(0, 0), new Vector2(40, 30), new Vector2(400, 60), new Vector2(0, 0));
        }

        void RefreshMenu()
        {
            int best = 0; foreach (var id in LevelData.Ids) best = Mathf.Max(best, Save.BestScore(id));
            menuStats.text = Save.CheeseTotal > 0 || best > 0 ? $"best score  {best:N0}\ncheese eaten  {Save.CheeseTotal:N0}" : "";
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ================================================================== LEVELS
        void BuildLevels()
        {
            var s = Screen(Id.Levels, true).transform;
            var h = K.Text(s, "pick a house", 96, K.Ink);
            K.Place(h.rectTransform, new Vector2(.5f, 1), new Vector2(0, -110), new Vector2(1200, 140), new Vector2(.5f, .5f));
            for (int i = 0; i < LevelData.Ids.Length; i++)
            {
                int idx = i;
                var data = LevelData.Load(LevelData.Ids[i]);
                var card = K.Panel(s, "Card" + i, K.Cream);
                K.Place(card.rectTransform, new Vector2(.5f, .5f), new Vector2((i - 1) * 560, -10), new Vector2(500, 600), new Vector2(.5f, .5f));
                card.raycastTarget = true;
                var thumbFrame = K.Img(card.transform, "Frame", Res.UI("ui_round", 40), K.InkDark, true, 2f);
                K.Place(thumbFrame.rectTransform, new Vector2(.5f, 1), new Vector2(0, -36), new Vector2(436, 300), new Vector2(.5f, 1));
                var raw = K.Rect("Thumb", thumbFrame.transform).gameObject.AddComponent<RawImage>();
                raw.texture = Res.Texture("Levels/" + data.id + "_thumb") ?? Res.Texture("Levels/" + data.id); raw.raycastTarget = false;
                K.Stretch(raw.rectTransform, 8);
                var arf = raw.gameObject.AddComponent<AspectRatioFitter>(); arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent; arf.aspectRatio = data.width / data.height;
                var name = K.Text(card.transform, data.name.ToLower(), 56, K.Ink);
                K.Place(name.rectTransform, new Vector2(.5f, 1), new Vector2(0, -380), new Vector2(460, 70), new Vector2(.5f, .5f));
                var sub = K.Text(card.transform, data.subtitle, 30, new Color(0.45f, 0.4f, 0.4f), false);
                K.Place(sub.rectTransform, new Vector2(.5f, 1), new Vector2(0, -432), new Vector2(460, 40), new Vector2(.5f, .5f));
                var stats = K.Text(card.transform, "", 28, K.InkDark, false);
                K.Place(stats.rectTransform, new Vector2(.5f, 1), new Vector2(0, -478), new Vector2(460, 40), new Vector2(.5f, .5f));
                var btn = K.Button(card.transform, "play", new Vector2(240, 74), () => game.StartLevel(idx), 44);
                K.Place((RectTransform)btn.transform, new Vector2(.5f, 0), new Vector2(0, 30), new Vector2(240, 74), new Vector2(.5f, 0));
                var lockGo = K.Img(card.transform, "Lock", Res.UI("ui_panel", 44), new Color(0.2f, 0.18f, 0.18f, 0.93f), true);
                K.Stretch(lockGo.rectTransform, 6);
                var lockIcon = K.Img(lockGo.transform, "Icon", Res.UI("ui_lock"), K.Cream);
                K.Place(lockIcon.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 60), new Vector2(120, 120), new Vector2(.5f, .5f));
                var req = K.Text(lockGo.transform, "", 34, K.Cream, false);
                K.Place(req.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -60), new Vector2(420, 120), new Vector2(.5f, .5f));
                levelRefresh.Add(() =>
                {
                    bool open = LevelData.IsUnlocked(idx, out var need);
                    lockGo.gameObject.SetActive(!open);
                    req.text = "to unlock:\n" + need;
                    btn.interactable = open;
                    float bt = Save.BestTime(data.id); int bs = Save.BestScore(data.id);
                    stats.text = bs > 0 ? $"best {bs:N0}  ·  longest {Game.FormatTime(bt)}" : "not played yet";
                });
            }
            var back = K.Button(s, "back", new Vector2(260, 76), () => Show(Id.Menu));
            K.Place((RectTransform)back.transform, new Vector2(.5f, 0), new Vector2(0, 70), new Vector2(260, 76), new Vector2(.5f, 0));
        }

        // ================================================================== HOW TO
        void BuildHowTo()
        {
            var s = Screen(Id.HowTo, true).transform;
            var h = K.Text(s, "how to play", 96, K.Ink);
            K.Place(h.rectTransform, new Vector2(.5f, 1), new Vector2(0, -100), new Vector2(1200, 130), new Vector2(.5f, .5f));
            (Sprite icon, string text)[] rows =
            {
                (Res.Art("rat_body", 100), "move with your <b>mouse</b> (or WASD / left stick).  <b>space</b> or <b>right-click</b> to dash"),
                (Res.Art("cheese", 100), "your light fades over time. <b>eat cheese</b> to keep it alive, and eat quickly for <b>combos</b>"),
                (Res.Art("cat_body", 100), "glowing eyes in the dark = <b>a cat</b>. hide under beds, sofas, desks and tables"),
                (Res.Art("trap", 100), "<b>mousetraps</b> hide in the shadows. light the way before you run"),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var row = K.Panel(s, "Row" + i, new Color(1f, 0.96f, 0.9f, 0.92f));
                K.Place(row.rectTransform, new Vector2(.5f, 1), new Vector2(0, -230 - i * 150), new Vector2(1300, 130), new Vector2(.5f, 1));
                var ic = K.Img(row.transform, "Icon", rows[i].icon, Color.white);
                K.Place(ic.rectTransform, new Vector2(0, .5f), new Vector2(40, 0), new Vector2(100, 100), new Vector2(0, .5f));
                var t = K.Text(row.transform, rows[i].text, 36, K.InkDark, false, TextAlignmentOptions.MidlineLeft);
                K.Place(t.rectTransform, new Vector2(0, .5f), new Vector2(170, 0), new Vector2(1090, 120), new Vector2(0, .5f));
            }
            var pr = K.Panel(s, "Powerups", new Color(1f, 0.96f, 0.9f, 0.92f));
            K.Place(pr.rectTransform, new Vector2(.5f, 1), new Vector2(0, -830), new Vector2(1300, 110), new Vector2(.5f, 1));
            (string spr, string txt)[] pu = { ("pu_lantern", "firefly jar: no fading, bigger light"), ("pu_coffee", "coffee bean: zoom!"), ("pu_bell", "bell: cats get distracted"), ("cheese_gold", "golden cheese: full light + bonus") };
            for (int i = 0; i < pu.Length; i++)
            {
                var ic = K.Img(pr.transform, "I", Res.Art(pu[i].spr, 100), Color.white);
                K.Place(ic.rectTransform, new Vector2(0, .5f), new Vector2(30 + i * 320, 0), new Vector2(70, 70), new Vector2(0, .5f));
                var t = K.Text(pr.transform, pu[i].txt, 26, K.InkDark, false, TextAlignmentOptions.MidlineLeft);
                K.Place(t.rectTransform, new Vector2(0, .5f), new Vector2(108 + i * 320, 0), new Vector2(210, 100), new Vector2(0, .5f));
            }
            var back = K.Button(s, "got it", new Vector2(300, 80), () => Show(Id.Menu));
            K.Place((RectTransform)back.transform, new Vector2(.5f, 0), new Vector2(0, 40), new Vector2(300, 80), new Vector2(.5f, 0));
        }

        // ================================================================== SETTINGS
        void BuildSettings()
        {
            var s = Screen(Id.Settings, false).transform;
            var dim = s.gameObject.AddComponent<Image>(); dim.color = new Color(K.Orange.r, K.Orange.g, K.Orange.b, 0.97f);
            var h = K.Text(s, "settings", 96, K.Ink);
            K.Place(h.rectTransform, new Vector2(.5f, 1), new Vector2(0, -130), new Vector2(1200, 130), new Vector2(.5f, .5f));
            var panel = K.Panel(s, "Panel", K.Cream);
            K.Place(panel.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -20), new Vector2(900, 520), new Vector2(.5f, .5f));
            void Row(int i, string label, RectTransform control)
            {
                var t = K.Text(panel.transform, label, 46, K.Ink, true, TextAlignmentOptions.MidlineLeft);
                K.Place(t.rectTransform, new Vector2(0, 1), new Vector2(70, -90 - i * 110), new Vector2(360, 80), new Vector2(0, .5f));
                control.SetParent(panel.transform, false);
                control.anchorMin = control.anchorMax = new Vector2(1, 1); control.pivot = new Vector2(1, .5f);
                control.anchoredPosition = new Vector2(-70, -90 - i * 110);
            }
            Row(0, "music", (RectTransform)UISlider.Create(panel.transform, 380, Save.Music, v => Save.Music = v).transform);
            Row(1, "sounds", (RectTransform)UISlider.Create(panel.transform, 380, Save.Sfx, v => { Save.Sfx = v; }).transform);
            UIButton shake = null; shake = K.Button(panel.transform, Save.Shake ? "on" : "off", new Vector2(200, 70), () => { Save.Shake = !Save.Shake; shake.label.text = Save.Shake ? "on" : "off"; }, 40);
            Row(2, "screen shake", (RectTransform)shake.transform);
            UIButton fs = null; fs = K.Button(panel.transform, UnityEngine.Screen.fullScreen ? "on" : "off", new Vector2(200, 70), () =>
            {
                bool f = !UnityEngine.Screen.fullScreen;
                UnityEngine.Screen.fullScreenMode = f ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                UnityEngine.Screen.fullScreen = f; fs.label.text = f ? "on" : "off";
            }, 40);
            Row(3, "fullscreen", (RectTransform)fs.transform);
            var back = K.Button(s, "back", new Vector2(260, 80), () => { PlayerPrefs.Save(); Show(settingsReturn); });
            K.Place((RectTransform)back.transform, new Vector2(.5f, 0), new Vector2(0, 90), new Vector2(260, 80), new Vector2(.5f, 0));
        }

        // ================================================================== HUD
        void BuildHud()
        {
            var s = Screen(Id.Hud, false).transform;
            // light meter
            var meter = K.Rect("Meter", s);
            K.Place(meter, new Vector2(0, 1), new Vector2(40, -36), new Vector2(520, 70), new Vector2(0, 1));
            lightBack = K.Img(meter, "Back", Res.UI("ui_round", 40), new Color(0.1f, 0.09f, 0.1f, 0.75f), true, 1.4f);
            K.Place(lightBack.rectTransform, new Vector2(0, .5f), new Vector2(50, 0), new Vector2(460, 40), new Vector2(0, .5f));
            lightFill = K.Img(lightBack.transform, "Fill", Res.UI("ui_round", 40), K.Cheese, true, 1.8f);
            lightFill.rectTransform.anchorMin = new Vector2(0, 0); lightFill.rectTransform.anchorMax = new Vector2(1, 1);
            lightFill.rectTransform.offsetMin = new Vector2(6, 6); lightFill.rectTransform.offsetMax = new Vector2(-6, -6);
            var bulb = K.Img(meter, "Bulb", Res.UI("ui_bulb"), Color.white);
            K.Place(bulb.rectTransform, new Vector2(0, .5f), new Vector2(0, 0), new Vector2(78, 78), new Vector2(0, .5f));
            hiddenIcon = K.Img(meter, "Hidden", Res.UI("ui_hidden"), Color.white);
            K.Place(hiddenIcon.rectTransform, new Vector2(0, .5f), new Vector2(522, 0), new Vector2(56, 56), new Vector2(0, .5f));
            dashPip = K.Img(meter, "Dash", Res.UI("ui_round", 40), K.Cream, true, 3f);
            K.Place(dashPip.rectTransform, new Vector2(0, 0), new Vector2(60, -12), new Vector2(160, 12), new Vector2(0, 1));
            powerRow = K.Rect("Powers", s);
            K.Place(powerRow, new Vector2(0, 1), new Vector2(46, -140), new Vector2(400, 70), new Vector2(0, 1));
            foreach (var p in new[] { "pu_lantern", "pu_coffee" })
            {
                var chip = K.Img(powerRow, p, Res.UI("ui_round", 40), new Color(0.1f, 0.09f, 0.1f, 0.7f), true, 1.5f);
                chip.rectTransform.sizeDelta = new Vector2(70, 70);
                var ic = K.Img(chip.transform, "Icon", Res.Art(p, 100), Color.white); K.Stretch(ic.rectTransform, 8);
                var f = K.Img(chip.transform, "Timer", Res.UI("ui_round", 40), new Color(1, 1, 1, 0.9f), true, 3f);
                f.rectTransform.anchorMin = new Vector2(0, 0); f.rectTransform.anchorMax = new Vector2(1, 0); f.rectTransform.pivot = new Vector2(0, 0);
                f.rectTransform.offsetMin = new Vector2(6, -10); f.rectTransform.offsetMax = new Vector2(-6, -4);
                powerChips[p] = (chip.rectTransform, f);
            }
            var hl = powerRow.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 12; hl.childControlWidth = false; hl.childControlHeight = false; hl.childAlignment = TextAnchor.UpperLeft;

            timeText = K.Text(s, "00:00", 78, K.Cream);
            timeText.outlineWidth = 0.18f; timeText.outlineColor = new Color32(40, 34, 34, 255);
            K.Place(timeText.rectTransform, new Vector2(.5f, 1), new Vector2(0, -60), new Vector2(400, 100), new Vector2(.5f, .5f));
            scoreText = K.Text(s, "0", 40, K.Cheese, false);
            scoreText.outlineWidth = 0.2f; scoreText.outlineColor = new Color32(40, 34, 34, 255);
            K.Place(scoreText.rectTransform, new Vector2(.5f, 1), new Vector2(0, -122), new Vector2(400, 60), new Vector2(.5f, .5f));
            bestText = K.Text(s, "", 28, new Color(1, 1, 1, 0.55f), false, TextAlignmentOptions.TopRight);
            K.Place(bestText.rectTransform, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(400, 40), new Vector2(1, 1));
            comboBadge = K.Img(s, "Combo", Res.UI("ui_star"), Color.white);
            K.Place(comboBadge.rectTransform, new Vector2(1, 1), new Vector2(-150, -120), new Vector2(150, 150), new Vector2(.5f, .5f));
            comboText = K.Text(comboBadge.transform, "x2", 48, K.InkDark, true);
            K.Stretch(comboText.rectTransform); comboText.rectTransform.offsetMin = new Vector2(0, -6);

            toastText = K.Text(s, "", 56, K.Cream);
            toastText.outlineWidth = 0.2f; toastText.outlineColor = new Color32(40, 34, 34, 255);
            K.Place(toastText.rectTransform, new Vector2(.5f, 1), new Vector2(0, -230), new Vector2(1400, 90), new Vector2(.5f, .5f));
            toastGroup = toastText.gameObject.AddComponent<CanvasGroup>(); toastGroup.alpha = 0;

            cheeseArrowImg = K.Img(s, "CheeseArrow", Res.UI("ui_arrow"), Color.white);
            cheeseArrow = cheeseArrowImg.rectTransform; cheeseArrow.sizeDelta = new Vector2(64, 64);
            var mini = K.Img(cheeseArrow, "Cheese", Res.Art("cheese", 100), Color.white);
            K.Place(mini.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -52), new Vector2(64, 52), new Vector2(.5f, .5f));
        }

        public void Toast(string msg, float time = 2.4f) { toastText.text = msg; toastT = time; toastText.transform.localScale = Vector3.one * 1.25f; }

        // ================================================================== PAUSE
        void BuildPause()
        {
            var s = Screen(Id.Pause, false).transform;
            var dim = s.gameObject.AddComponent<Image>(); dim.color = new Color(0.04f, 0.03f, 0.05f, 0.7f);
            var panel = K.Panel(s, "Panel", K.Orange);
            K.Place(panel.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(620, 640), new Vector2(.5f, .5f));
            var t = K.Text(panel.transform, "paused", 96, K.Ink);
            K.Place(t.rectTransform, new Vector2(.5f, 1), new Vector2(0, -90), new Vector2(560, 120), new Vector2(.5f, .5f));
            var col = K.Rect("Buttons", panel.transform);
            K.Place(col, new Vector2(.5f, 1), new Vector2(0, -180), new Vector2(420, 420), new Vector2(.5f, 1));
            var vl = col.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 16; vl.childAlignment = TextAnchor.UpperCenter; vl.childControlHeight = false; vl.childControlWidth = false;
            K.Button(col, "resume", new Vector2(400, 84), () => game.Resume(), 50);
            K.Button(col, "restart", new Vector2(400, 76), () => game.Restart());
            K.Button(col, "settings", new Vector2(400, 76), () => Show(Id.Settings));
            K.Button(col, "main menu", new Vector2(400, 76), () => game.ToMenu());
        }

        // ================================================================== GAME OVER
        void BuildOver()
        {
            var s = Screen(Id.Over, false).transform;
            var dim = s.gameObject.AddComponent<Image>(); dim.color = new Color(0.04f, 0.03f, 0.05f, 0.6f);
            var panel = K.Panel(s, "Panel", K.Orange);
            overPanel = panel.rectTransform;
            K.Place(overPanel, new Vector2(.5f, .5f), Vector2.zero, new Vector2(900, 800), new Vector2(.5f, .5f));
            overTitle = K.Text(panel.transform, "lights out!", 110, K.Ink);
            K.Place(overTitle.rectTransform, new Vector2(.5f, 1), new Vector2(0, -100), new Vector2(860, 140), new Vector2(.5f, .5f));
            overScore = K.Text(panel.transform, "0", 120, K.Cream);
            overScore.outlineWidth = 0.2f; overScore.outlineColor = new Color32(58, 54, 54, 255);
            K.Place(overScore.rectTransform, new Vector2(.5f, 1), new Vector2(0, -245), new Vector2(860, 140), new Vector2(.5f, .5f));
            overBest = K.Text(panel.transform, "new best!", 50, K.Red);
            K.Place(overBest.rectTransform, new Vector2(.5f, 1), new Vector2(300, -250), new Vector2(300, 70), new Vector2(.5f, .5f));
            overBest.rectTransform.localRotation = Quaternion.Euler(0, 0, -12);
            overStats = K.Text(panel.transform, "", 36, K.InkDark, false);
            K.Place(overStats.rectTransform, new Vector2(.5f, 1), new Vector2(0, -400), new Vector2(800, 150), new Vector2(.5f, .5f));
            overUnlock = K.Text(panel.transform, "", 40, K.Ink, true);
            K.Place(overUnlock.rectTransform, new Vector2(.5f, 1), new Vector2(0, -505), new Vector2(820, 60), new Vector2(.5f, .5f));
            var row = K.Rect("Buttons", panel.transform);
            K.Place(row, new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(840, 100), new Vector2(.5f, 0));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 20; hl.childAlignment = TextAnchor.MiddleCenter; hl.childControlHeight = false; hl.childControlWidth = false;
            K.Button(row, "retry", new Vector2(250, 90), () => game.Restart(), 50);
            K.Button(row, "houses", new Vector2(250, 90), () => game.ToLevels());
            K.Button(row, "menu", new Vector2(250, 90), () => game.ToMenu());
        }

        public void ShowOver(string title, int score, bool best, string stats, string unlock)
        {
            Show(Id.Over);
            overTitle.text = title; overStats.text = stats; overUnlock.text = unlock;
            overBest.gameObject.SetActive(best);
            StartCoroutine(CountUp(score));
            StartCoroutine(Fx.Scale(overPanel, Vector3.one * 0.6f, Vector3.one, 0.5f, true));
        }

        IEnumerator CountUp(int score)
        {
            float t = 0;
            while (t < 1.2f) { t += Time.unscaledDeltaTime; overScore.text = Mathf.RoundToInt(score * Fx.EaseOut(Mathf.Clamp01(t / 1.2f))).ToString("N0"); yield return null; }
            overScore.text = score.ToString("N0");
            if (overBest.gameObject.activeSelf) { Sfx.Play("combo", 1f); StartCoroutine(Fx.Scale(overBest.transform, Vector3.one * 2f, Vector3.one, 0.4f, true)); }
        }

        // ================================================================== INTRO CARD
        void BuildIntro()
        {
            var rt = K.Stretch(K.Rect("Intro", root));
            introGroup = rt.gameObject.AddComponent<CanvasGroup>(); introGroup.alpha = 0; introGroup.blocksRaycasts = false;
            introTitle = K.Text(rt, "", 130, K.Cream);
            introTitle.outlineWidth = 0.15f; introTitle.outlineColor = new Color32(40, 34, 34, 255);
            K.Place(introTitle.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 60), new Vector2(1600, 180), new Vector2(.5f, .5f));
            introSub = K.Text(rt, "", 50, K.Orange);
            K.Place(introSub.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -50), new Vector2(1400, 80), new Vector2(.5f, .5f));
        }

        public IEnumerator Intro(string title, string sub, float dur)
        {
            introTitle.text = title.ToLower(); introSub.text = sub;
            float t = 0;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float a = t < 0.3f ? t / 0.3f : (t > dur - 0.4f ? (dur - t) / 0.4f : 1f);
                introGroup.alpha = a;
                introTitle.transform.localScale = Vector3.one * (1f + 0.05f * t);
                yield return null;
            }
            introGroup.alpha = 0;
        }

        // ================================================================== per-frame
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // custom cursor
            bool showCursor = Controls.Active == Controls.Scheme.Mouse;
            cursor.gameObject.SetActive(showCursor);
            Cursor.visible = false;
            if (showCursor)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, Controls.MouseScreen, null, out var lp);
                cursor.localPosition = lp; cursor.SetAsLastSibling();
                cursor.localScale = Vector3.one * (Current == Id.Hud ? 1f : 0.8f);
            }

            if (Current == Id.Menu && menuRat != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, Controls.MouseScreen, null, out var lp);
                Vector2 d = lp - (Vector2)root.InverseTransformPoint(menuRat.position);
                float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
                menuRat.localRotation = Quaternion.Slerp(menuRat.localRotation, Quaternion.Euler(0, 0, a), dt * 6f);
            }

            if (screens[Id.Hud].activeSelf) UpdateHud(dt);
        }

        void UpdateHud(float dt)
        {
            var r = game.Rat;
            if (r == null) return;
            float l = r.Life01;
            lightFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(lightFill.rectTransform.anchorMax.x, Mathf.Max(0.04f, l), dt * 10f), 1);
            Color c = l > 0.5f ? Color.Lerp(new Color(1f, 0.7f, 0.25f), K.Cheese, (l - 0.5f) * 2f) : Color.Lerp(K.Red, new Color(1f, 0.7f, 0.25f), l * 2f);
            if (l < 0.25f && Mathf.Repeat(Time.unscaledTime * 4f, 1f) > 0.5f) c = Color.Lerp(c, Color.white, 0.5f);
            if (r.LanternTime > 0) c = new Color(1f, 0.97f, 0.6f);
            lightFill.color = c;
            hiddenIcon.gameObject.SetActive(r.Hidden);
            dashPip.rectTransform.sizeDelta = new Vector2(160 * r.DashCooldown01, 12);
            dashPip.color = r.DashCooldown01 >= 1f ? K.Cream : new Color(1, 1, 1, 0.35f);

            timeText.text = Game.FormatTime(game.Elapsed);
            scoreText.text = game.Score.ToString("N0");
            bestText.text = "best " + Save.BestScore(game.Level.id).ToString("N0");

            // combo badge
            if (game.Combo != lastCombo) { if (game.Combo > lastCombo) comboPunch = 1f; lastCombo = game.Combo; }
            comboPunch = Mathf.MoveTowards(comboPunch, 0, dt * 3f);
            bool showCombo = game.Combo >= 2;
            comboBadge.gameObject.SetActive(showCombo);
            if (showCombo)
            {
                comboText.text = "x" + game.Multiplier.ToString("0.#");
                comboBadge.rectTransform.localScale = Vector3.one * (1f + comboPunch * 0.5f) * (0.9f + 0.1f * game.ComboTimer01);
                comboBadge.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 3f) * 8f);
            }

            // power chips
            SetChip("pu_lantern", r.LanternTime, 9f);
            SetChip("pu_coffee", r.CoffeeTime, 7f);

            // toast
            toastT -= dt;
            toastGroup.alpha = Mathf.Clamp01(toastT * 2f);
            toastText.transform.localScale = Vector3.Lerp(toastText.transform.localScale, Vector3.one, dt * 8f);

            // cheese arrow
            var ch = game.CheeseTarget;
            var cam = CameraRig.I.Cam;
            if (ch != null && game.Mode == Game.State.Playing)
            {
                Vector3 vp = cam.WorldToViewportPoint(ch.position);
                bool onScreen = vp.x > 0.04f && vp.x < 0.96f && vp.y > 0.06f && vp.y < 0.94f;
                cheeseArrow.gameObject.SetActive(!onScreen);
                if (!onScreen)
                {
                    Vector2 center = new Vector2(0.5f, 0.5f);
                    Vector2 d = ((Vector2)vp - center);
                    if (vp.z < 0) d = -d;
                    float k = Mathf.Min(0.43f / Mathf.Max(0.001f, Mathf.Abs(d.x)), 0.33f / Mathf.Max(0.001f, Mathf.Abs(d.y)));
                    Vector2 edge = center + d * k;
                    var size = root.rect.size;
                    cheeseArrow.anchorMin = cheeseArrow.anchorMax = Vector2.zero;
                    cheeseArrow.anchoredPosition = new Vector2(edge.x * size.x, edge.y * size.y) + d.normalized * Mathf.Sin(Time.unscaledTime * 6f) * 8f;
                    cheeseArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
                    cheeseArrow.GetChild(0).rotation = Quaternion.identity;
                    cheeseArrowImg.color = game.CheeseIsGolden ? new Color(1f, 0.9f, 0.3f) : Color.white;
                }
            }
            else cheeseArrow.gameObject.SetActive(false);
        }

        void SetChip(string key, float t, float max)
        {
            var (rt, fill) = powerChips[key];
            bool on = t > 0;
            if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on);
            if (on) fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(t / max), 0);
        }
    }

    public class PulseAlpha : MonoBehaviour
    {
        TextMeshProUGUI t;
        void Awake() { t = GetComponent<TextMeshProUGUI>(); }
        void Update() { var c = t.color; c.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f); t.color = c; transform.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(Time.unscaledTime * 3f)); }
    }
}
