using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RatOEat
{
    /// <summary>
    /// RatOEat Remastered. The whole game builds itself from code + Resources, so the scene only needs to exist.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public enum State { Menu, Playing, Paused, Over }
        public enum LoseReason { LightsOut, Caught }

        public State Mode { get; private set; } = State.Menu;
        public LevelData Level { get; private set; }
        public NavGrid Nav => built?.nav;
        public Rat Rat { get; private set; }
        public float Elapsed { get; private set; }
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public float Multiplier => 1f + Mathf.Min(Mathf.Max(0, Combo - 1), 4) * 0.5f;
        public float ComboTimer01 => Mathf.Clamp01(comboT / ComboWindow);
        public Transform CheeseTarget => golden != null ? golden.transform : (cheese != null ? cheese.transform : null);
        public bool CheeseIsGolden => golden != null;

        const float ComboWindow = 7f;
        Screens ui;
        Transform world;
        LevelBuilder.Built built;
        Pickup cheese, golden, power;
        readonly List<Trap> traps = new List<Trap>();
        readonly List<Cat> cats = new List<Cat>();
        int levelIndex, cheeseEaten, bestCombo, trapsHit, timesCaught, pendingTraps;
        float comboT, powerT, trapT, trapRespawnT, scoreTimeAcc, hitstopT;
        Vector2 lastCheesePos;
        bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            new GameObject("RatOEat").AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
#if !UNITY_WEBGL
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;
#endif
            Sfx.Create();
            CameraRig.Create();
            ui = Screens.Create(this);
            world = new GameObject("World").transform;
            Fx.Root = world;
            ui.Show(Screens.Id.Menu);
            StartCoroutine(ui.Fade(0, 0.6f));
        }

        public static string FormatTime(float t) => $"{Mathf.FloorToInt(t / 60f):00}:{Mathf.FloorToInt(t % 60f):00}";

        // ================================================================== flow
        public void StartLevel(int index) { if (!busy) StartCoroutine(StartRoutine(index)); }
        public void Restart() => StartLevel(levelIndex);

        IEnumerator StartRoutine(int index)
        {
            busy = true;
            yield return ui.Fade(1, 0.35f);
            Time.timeScale = 1f;
            levelIndex = index;
            Clear();
            Level = LevelData.Load(LevelData.Ids[index]);
            built = LevelBuilder.Build(Level, world);
            Rat = Rat.Spawn(world, built.spawn);
            var cam = CameraRig.I; cam.target = Rat.transform; cam.bounds = built.bounds; cam.Snap();
            Elapsed = 0; Score = 0; Combo = 0; comboT = 0; cheeseEaten = 0; bestCombo = 0; trapsHit = 0; timesCaught = 0;
            powerT = Random.Range(14f, 20f); trapT = 40f; pendingTraps = 0; trapRespawnT = 0; scoreTimeAcc = 0;
            lastCheesePos = built.spawn;
            for (int i = 0; i < Level.traps; i++) SpawnTrap(6f);
            SpawnCheese(true);
            ui.Show(Screens.Id.Hud);
            Sfx.Muffle(0); Sfx.MusicLevel(0.85f); Sfx.MusicPitch(1f);
            Mode = State.Playing;
            Time.timeScale = 0f; // frozen while the title card shows
            StartCoroutine(ui.Fade(0, 0.4f));
            yield return ui.Intro(Level.name, Level.subtitle, 1.7f);
            if (Mode == State.Playing) Time.timeScale = 1f;
            if (Save.ShowHelp) { ui.Toast("eat the cheese to keep your light on!", 3.5f); Save.ShowHelp = false; }
            busy = false;
        }

        void Clear()
        {
            hitstopT = 0;
            for (int i = world.childCount - 1; i >= 0; i--) Destroy(world.GetChild(i).gameObject);
            cats.Clear(); traps.Clear(); cheese = golden = power = null; Rat = null; built = null;
            CameraRig.I.Danger(0); Sfx.Heartbeat(0);
        }

        public void ToMenu() { if (!busy) StartCoroutine(MenuRoutine(Screens.Id.Menu)); }
        public void ToLevels() { if (!busy) StartCoroutine(MenuRoutine(Screens.Id.Levels)); }

        IEnumerator MenuRoutine(Screens.Id screen)
        {
            busy = true;
            yield return ui.Fade(1, 0.3f);
            Time.timeScale = 1f;
            Clear(); Level = null;
            Mode = State.Menu;
            ui.Show(screen);
            Sfx.Muffle(0); Sfx.MusicLevel(1f); Sfx.MusicPitch(1f);
            yield return ui.Fade(0, 0.35f);
            busy = false;
        }

        public void Pause()
        {
            if (Mode != State.Playing || busy) return;
            Mode = State.Paused; Time.timeScale = 0f;
            ui.Show(Screens.Id.Pause); Sfx.Muffle(0.85f); Sfx.Heartbeat(0);
        }

        public void Resume()
        {
            if (Mode != State.Paused) return;
            Mode = State.Playing; Time.timeScale = 1f;
            ui.Show(Screens.Id.Hud); Sfx.Muffle(0);
        }

        public void Lose(LoseReason why)
        {
            if (Mode != State.Playing) return;
            Mode = State.Over;
            StartCoroutine(LoseRoutine(why));
        }

        IEnumerator LoseRoutine(LoseReason why)
        {
            Sfx.Heartbeat(0); Sfx.Muffle(0.7f); Sfx.MusicLevel(0.5f);
            Sfx.Play("gameover", 0.9f, 1f, 0f);
            CameraRig.I.Shake(0.4f); CameraRig.I.Punch(1.2f);
            Time.timeScale = 0.25f;
            yield return new WaitForSecondsRealtime(1.3f);
            Time.timeScale = 0f;
            bool unlockedBefore = levelIndex + 1 < LevelData.Ids.Length && LevelData.IsUnlocked(levelIndex + 1, out _);
            bool best = Save.Record(Level.id, Score, Elapsed);
            Save.AddCheese(cheeseEaten); PlayerPrefs.Save();
            string unlock = "";
            if (levelIndex + 1 < LevelData.Ids.Length && !unlockedBefore && LevelData.IsUnlocked(levelIndex + 1, out _))
                unlock = "new house unlocked: " + LevelData.Load(LevelData.Ids[levelIndex + 1]).name.ToLower() + "!";
            else if (levelIndex + 1 < LevelData.Ids.Length && !LevelData.IsUnlocked(levelIndex + 1, out var need))
                unlock = need;
            string title = why == LoseReason.Caught ? "caught by the cat!" : "lights out!";
            string stats = $"survived {FormatTime(Elapsed)}   ·   cheese {cheeseEaten}   ·   best combo x{bestCombo}\ntraps snapped {trapsHit}   ·   cat swipes {timesCaught}";
            ui.ShowOver(title, Score, best, stats, unlock);
        }

        // ================================================================== loop
        void Update()
        {
            Controls.Tick();
            if (Mode == State.Menu && !busy)
            {
                if (ui.Current == Screens.Id.Menu && Controls.Confirm) { Sfx.Play("click"); ui.Show(Screens.Id.Levels); }
                else if (ui.Current == Screens.Id.Levels && Controls.Confirm) StartLevel(0);
                else if (ui.Current != Screens.Id.Menu && Controls.Back) ui.Show(Screens.Id.Menu);
                return;
            }
            if (Mode == State.Paused)
            {
                if (Controls.Pause || Controls.Back) { if (ui.Current == Screens.Id.Settings) ui.Show(Screens.Id.Pause); else Resume(); }
                return;
            }
            if (Mode == State.Over)
            {
                if (Controls.Retry || (Controls.Confirm && ui.Current == Screens.Id.Over)) Restart();
                return;
            }
#if UNITY_EDITOR
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f9Key.wasPressedThisFrame)
            {
                System.IO.Directory.CreateDirectory("Screenshots");
                ScreenCapture.CaptureScreenshot($"Screenshots/shot_{System.DateTime.Now:HHmmss}.png");
            }
#endif
            if (Mode != State.Playing || Rat == null || busy) return;
#if UNITY_EDITOR
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f8Key.wasPressedThisFrame) { Rat.Autopilot = !Rat.Autopilot; ui.Toast(Rat.Autopilot ? "autopilot on" : "autopilot off", 1f); }
#endif
            if (Controls.Pause) { Pause(); return; }
            if (Controls.Retry) { Restart(); return; }

            float dt = Time.deltaTime;
            Elapsed += dt;
            scoreTimeAcc += dt * 10f;
            if (scoreTimeAcc >= 1f) { int s = Mathf.FloorToInt(scoreTimeAcc); Score += s; scoreTimeAcc -= s; }

            if (Combo > 0) { comboT -= dt; if (comboT <= 0) Combo = 0; }

            // cats arrive over time
            int wantCats = Elapsed < Level.catDelay ? 0 : Mathf.Min(Level.cats, 1 + Mathf.FloorToInt((Elapsed - Level.catDelay) / 45f));
            if (Elapsed > Level.catDelay + 180f) wantCats++;   // late-game bonus cat
            if (cats.Count < wantCats) SpawnCat();

            // power-ups
            if (power == null) { powerT -= dt; if (powerT <= 0) { SpawnPower(); powerT = Random.Range(22f, 32f); } }

            // more traps as time goes on
            trapT -= dt;
            if (trapT <= 0 && traps.Count < Level.traps + 4) { trapT = 40f; SpawnTrap(7f); }
            if (pendingTraps > 0) { trapRespawnT -= dt; if (trapRespawnT <= 0) { pendingTraps--; trapRespawnT = 3f; SpawnTrap(7f); } }

            if (cheese == null) SpawnCheese(false);

            // music tension when a cat is chasing
            Sfx.MusicPitch(Rat.Life01 < 0.25f ? 0.94f : 1f);
        }

        // ================================================================== spawning
        Vector2 FindSpot(float minFromRat, float maxFromRat, float minFromOthers)
        {
            Vector2 rp = Rat != null ? (Vector2)Rat.transform.position : built.spawn;
            var nav = built.nav;
            for (int pass = 0; pass < 3; pass++)
            {
                float min = minFromRat * (1f - pass * 0.3f), max = maxFromRat * (1f + pass * 0.5f);
                if (nav.TryRandomFree(c =>
                {
                    float d = Vector2.Distance(c, rp);
                    if (d < min || d > max) return false;
                    foreach (var t in traps) if (t && Vector2.Distance(t.transform.position, c) < minFromOthers) return false;
                    if (cheese && Vector2.Distance(cheese.transform.position, c) < minFromOthers) return false;
                    if (power && Vector2.Distance(power.transform.position, c) < minFromOthers) return false;
                    if (golden && Vector2.Distance(golden.transform.position, c) < minFromOthers) return false;
                    return Physics2D.OverlapCircle(c, 0.6f, Layers.CatBlockMask) == null;
                }, 300, out var p)) return p;
            }
            return nav.RandomFree(null);
        }

        void SpawnCheese(bool first)
        {
            var p = FindSpot(first ? 6f : 9f, first ? 14f : 30f, 3f);
            if (!first) for (int i = 0; i < 6 && Vector2.Distance(p, lastCheesePos) < 8f; i++) p = FindSpot(9f, 30f, 3f);
            cheese = Pickup.Spawn(world, p, Pickup.Kind.Cheese);
            lastCheesePos = p;
        }

        void SpawnGolden()
        {
            var p = FindSpot(8f, 22f, 3f);
            golden = Pickup.Spawn(world, p, Pickup.Kind.Golden, 15f);
            ui.Toast("a golden cheese appeared!", 2.2f);
            Sfx.Play("power", 0.6f, 1.3f);
        }

        void SpawnPower()
        {
            var kinds = new List<Pickup.Kind> { Pickup.Kind.Lantern, Pickup.Kind.Coffee };
            if (cats.Count > 0) kinds.Add(Pickup.Kind.Bell);
            var p = FindSpot(6f, 20f, 3f);
            power = Pickup.Spawn(world, p, kinds[Random.Range(0, kinds.Count)], 20f);
        }

        void SpawnTrap(float minFromRat)
        {
            var p = FindSpot(minFromRat, 60f, 4f);
            traps.Add(Trap.Spawn(world, p));
        }

        void SpawnCat()
        {
            Vector2 rp = Rat.transform.position;
            var p = built.nav.RandomFree(c => Vector2.Distance(c, rp) > 16f && Physics2D.Linecast(c, rp, Layers.SolidMask), 400);
            cats.Add(Cat.Spawn(world, p, Rat));
            ui.Toast(cats.Count == 1 ? "uh oh... a cat is prowling" : "another cat sneaks in!", 3f);
            CameraRig.I.Shake(0.2f);
        }

        // ================================================================== events
        public void Collected(Pickup p, Rat rat)
        {
            Vector3 pos = p.transform.position;
            switch (p.kind)
            {
                case Pickup.Kind.Cheese:
                case Pickup.Kind.Golden:
                {
                    bool gold = p.kind == Pickup.Kind.Golden;
                    Combo = comboT > 0 ? Combo + 1 : 1; comboT = ComboWindow;
                    bestCombo = Mathf.Max(bestCombo, Combo);
                    int pts = Mathf.RoundToInt((gold ? 500 : 100) * Multiplier);
                    Score += pts; cheeseEaten++;
                    rat.Heal(gold ? 100f : 30f);
                    Fx.Crumbs(pos);
                    if (gold) { Fx.Sparkle(pos, new Color(1f, 0.85f, 0.3f), 30); CameraRig.I.Shake(0.25f); }
                    Fx.Text(pos + Vector3.up * 0.6f, "+" + pts + (Combo >= 2 ? $"  x{Multiplier:0.#}" : ""), gold ? new Color(1f, 0.85f, 0.25f) : K.Cream, gold ? 6f : 4.5f);
                    Sfx.Play("eat", 1f, 1f + Mathf.Min(Combo, 5) * 0.04f);
                    Sfx.Play(Combo >= 2 ? "combo" : "pickup", 0.55f, 1f + Mathf.Min(Combo, 6) * 0.06f, 0f);
                    CameraRig.I.Punch(0.35f);
                    if (gold) golden = null;
                    else
                    {
                        cheese = null; SpawnCheese(false);
                        if (golden == null && cheeseEaten >= 3 && Random.value < 0.16f) SpawnGolden();
                    }
                    break;
                }
                case Pickup.Kind.Lantern:
                    rat.LanternTime = 9f; rat.Heal(15f); power = null;
                    ui.Toast("firefly jar! your light won't fade"); Sfx.Play("power", 0.8f);
                    Fx.Sparkle(pos, new Color(1f, 1f, 0.6f), 24); break;
                case Pickup.Kind.Coffee:
                    rat.CoffeeTime = 7f; power = null;
                    ui.Toast("coffee bean! zoom zoom"); Sfx.Play("power", 0.8f, 1.2f);
                    Fx.Sparkle(pos, new Color(1f, 0.6f, 0.3f), 20); break;
                case Pickup.Kind.Bell:
                    power = null;
                    foreach (var c in cats) if (c) c.Distract(7f);
                    ui.Toast("ding! the cats are distracted"); Sfx.Play("bell", 0.9f, 1f, 0f);
                    Fx.Sparkle(pos, new Color(1f, 0.9f, 0.4f), 20); break;
            }
        }

        public void PickupExpired(Pickup p)
        {
            if (p == power) power = null;
            if (p == golden) golden = null;
        }

        public void TrapSnapped(Trap t, Rat rat)
        {
            Vector2 away = ((Vector2)rat.transform.position - (Vector2)t.transform.position).normalized;
            if (away == Vector2.zero) away = -rat.Facing;
            rat.Hurt(30f, away * 7f, 0.55f);
            trapsHit++; Combo = 0;
            Sfx.Play("snap", 1f); Sfx.Play("squeak", 0.8f, 0.8f);
            Fx.Stars(t.transform.position);
            Fx.Text(t.transform.position + Vector3.up * 0.8f, "SNAP!", new Color(1f, 0.5f, 0.4f), 6f);
            CameraRig.I.Shake(0.55f); CameraRig.I.Chroma(0.6f);
            Hitstop(0.09f);
            Noise(t.transform.position, 14f);
        }

        public void TrapGone(Trap t)
        {
            traps.Remove(t);
            pendingTraps++; trapRespawnT = 3f;
        }

        public void CatCaught(Cat c, Rat rat)
        {
            Vector2 away = ((Vector2)rat.transform.position - (Vector2)c.transform.position).normalized;
            if (rat.Hurt(40f, away * 13f, 0.4f, LoseReason.Caught))
            {
                timesCaught++; Combo = 0;
                CameraRig.I.Shake(0.75f); CameraRig.I.Chroma(1f); CameraRig.I.Punch(0.8f);
                Fx.Stars(rat.transform.position);
                Hitstop(0.14f);
            }
        }

        /// <summary>A noise that cats within `radius` will come to investigate.</summary>
        public void Noise(Vector2 pos, float radius) { foreach (var c in cats) if (c) c.Hear(pos, radius); }

        void Hitstop(float seconds) { StartCoroutine(HitstopRoutine(seconds)); }
        IEnumerator HitstopRoutine(float s)
        {
            hitstopT = s;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(s);
            hitstopT = 0;
            if (Mode == State.Playing) Time.timeScale = 1f;
        }
    }
}
