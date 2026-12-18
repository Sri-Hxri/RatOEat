using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RatOEat
{
    /// <summary>The player. Follows the mouse (or WASD / gamepad); its flashlight is its life.</summary>
    public class Rat : MonoBehaviour
    {
        public const float MaxLife = 100f;
        public float Life { get; private set; } = MaxLife;
        public float Life01 => Life / MaxLife;
        public bool Hidden => hideCount > 0;
        public bool Alive { get; private set; } = true;
        public Vector2 Facing => visual.up;
        public float DashCooldown01 => Mathf.Clamp01(1f - dashCd / DashCooldown);
        public Rigidbody2D Body { get; private set; }

        // power-up timers
        public float LanternTime, CoffeeTime;

        const float Speed = 6.2f, Accel = 46f, DashSpeed = 15f, DashTime = 0.17f, DashCooldown = 2.0f;
        Transform visual, tailRoot;
        SpriteRenderer body;
        readonly List<Transform> feet = new List<Transform>();
        readonly List<Vector3> feetHome = new List<Vector3>();
        Light2D flashlight, aura;
        Tail tail;
        Squash squash;
        int hideCount;
        float dashCd, dashT, stunT, invulnT, stepPhase, dustT, flickerT, lowTick;
        Vector2 dashDir;
        float angle;
        public static bool Autopilot;              // editor-only testing aid (F8)
        readonly List<Vector2> autoPath = new List<Vector2>(); float autoRepath; int autoIdx;

        public static Rat Spawn(Transform parent, Vector2 pos)
        {
            var go = new GameObject("Rat");
            go.layer = Layers.Rat;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var r = go.AddComponent<Rat>();
            r.Build();
            return r;
        }

        void Build()
        {
            Body = gameObject.AddComponent<Rigidbody2D>();
            Body.gravityScale = 0; Body.freezeRotation = true; Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.linearDamping = 0;
            var col = gameObject.AddComponent<CircleCollider2D>(); col.radius = 0.34f;

            visual = new GameObject("Visual").transform; visual.SetParent(transform, false);
            squash = visual.gameObject.AddComponent<Squash>();
            var bodyGo = new GameObject("Body"); bodyGo.transform.SetParent(visual, false);
            body = bodyGo.AddComponent<SpriteRenderer>().Lit();
            body.sprite = Res.Art("rat_body", Res.PPU_RAT, new Vector2(0.5f, 0.42f));
            body.sortingOrder = Sorting.Rat;

            var footSprite = Res.Art("rat_foot", 520f);
            Vector3[] fp = { new Vector3(-0.3f, 0.22f), new Vector3(0.3f, 0.22f), new Vector3(-0.34f, -0.42f), new Vector3(0.34f, -0.42f) };
            foreach (var p in fp)
            {
                var f = new GameObject("Foot").AddComponent<SpriteRenderer>().Lit();
                f.sprite = footSprite; f.sortingOrder = Sorting.RatFeet;
                f.transform.SetParent(visual, false); f.transform.localPosition = p;
                feet.Add(f.transform); feetHome.Add(p);
            }
            tailRoot = new GameObject("TailRoot").transform; tailRoot.SetParent(visual, false); tailRoot.localPosition = new Vector3(0, -0.62f, 0);
            tail = Tail.Create(transform, tailRoot, 11, 0.11f, 0.085f, new Color(0.95f, 0.63f, 0.66f), Sorting.RatTail);
            tail.transform.SetParent(transform.parent, false);

            flashlight = LevelBuilder.Light(visual, new Vector2(0, 0.35f), new Color(1f, 0.94f, 0.8f), 11f, 1.05f, 82f, true, "Flashlight");
            flashlight.pointLightInnerAngle = 48f; flashlight.falloffIntensity = 0.4f;
            aura = LevelBuilder.Light(transform, Vector2.zero, new Color(1f, 0.92f, 0.78f), 2.4f, 0.5f, 360f, false, "Aura");
        }

        public void Reveal() => tail.Reset();
        public void EnterHide() { hideCount++; }
        public void ExitHide() { hideCount = Mathf.Max(0, hideCount - 1); }

        // ------------------------------------------------------------------ life
        public void Heal(float amount)
        {
            Life = Mathf.Min(MaxLife, Life + amount);
            squash.Kick(new Vector2(4f, -3f));
            flickerT = 0;
        }

        public bool Hurt(float amount, Vector2 knock, float stun, Game.LoseReason reason = Game.LoseReason.LightsOut)
        {
            if (!Alive || invulnT > 0) return false;
            Life -= amount;
            Body.linearVelocity = knock;
            stunT = stun; invulnT = 1.4f;
            squash.Kick(new Vector2(-4f, 5f));
            Sfx.Play("hurt", 0.9f);
            if (Life <= 0) Kill(reason);
            return true;
        }

        void Die() => Kill(Game.LoseReason.LightsOut);

        public void Kill(Game.LoseReason why) { if (!Alive) return; Alive = false; Life = 0; Body.linearVelocity = Vector2.zero; Game.I.Lose(why); }

        // ------------------------------------------------------------------ update
        void Update()
        {
            float dt = Time.deltaTime;
            if (!Alive)
            {
                flashlight.intensity = Mathf.MoveTowards(flashlight.intensity, 0, dt * 1.5f);
                aura.intensity = Mathf.MoveTowards(aura.intensity, 0.15f, dt);
                return;
            }
            var g = Game.I;
            if (LanternTime <= 0)
                Life -= (g.Level.drain + g.Level.drainRamp * g.Elapsed) * dt;
            LanternTime = Mathf.Max(0, LanternTime - dt);
            CoffeeTime = Mathf.Max(0, CoffeeTime - dt);
            if (Life <= 0) { Die(); return; }

            dashCd = Mathf.Max(0, dashCd - dt);
            stunT = Mathf.Max(0, stunT - dt);
            invulnT = Mathf.Max(0, invulnT - dt);

            // aim
            Vector2 aim = Facing;
            Vector2 pos = transform.position;
            Vector2 move = Vector2.zero;
            if (Autopilot && Game.I.CheeseTarget != null)
            {
                autoRepath -= dt;
                if (autoRepath <= 0 || autoIdx >= autoPath.Count) { autoRepath = 0.5f; Game.I.Nav.FindPath(pos, Game.I.CheeseTarget.position, autoPath, 0.3f, Layers.SolidMask); autoIdx = 0; }
                if (autoIdx < autoPath.Count && Vector2.Distance(pos, autoPath[autoIdx]) < 0.4f) autoIdx++;
                Vector2 tgt = autoIdx < autoPath.Count ? autoPath[autoIdx] : (Vector2)Game.I.CheeseTarget.position;
                move = (tgt - pos).normalized; aim = move;
            }
            else if (Controls.Active == Controls.Scheme.Mouse)
            {
                Vector2 m = CameraRig.I.Cam.ScreenToWorldPoint(Controls.MouseScreen);
                Vector2 d = m - pos;
                if (d.sqrMagnitude > 0.04f) aim = d.normalized;
                move = d.normalized * Mathf.Clamp01((d.magnitude - 0.35f) / 2.2f);
            }
            else
            {
                move = Controls.Move;
                var pa = Controls.PadAim;
                if (pa != Vector2.zero) aim = pa.normalized;
                else if (move.sqrMagnitude > 0.02f) aim = move.normalized;
            }

            if (Controls.Dash && dashCd <= 0 && stunT <= 0) StartDash(move.sqrMagnitude > 0.01f ? move.normalized : aim);

            float targetAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg - 90f;
            angle = Mathf.LerpAngle(angle, targetAngle, 1f - Mathf.Exp(-16f * dt));
            visual.localRotation = Quaternion.Euler(0, 0, angle + Mathf.Sin(stepPhase) * 4f * Mathf.Clamp01(Body.linearVelocity.magnitude / Speed));

            // velocity
            float spd = Speed * (CoffeeTime > 0 ? 1.45f : 1f) * (Hidden ? 0.85f : 1f);
            Vector2 want = move * spd;
            if (stunT > 0) want = Vector2.zero;
            if (dashT > 0)
            {
                dashT -= dt;
                Body.linearVelocity = dashDir * DashSpeed;
                if (Random.value < 0.6f) Fx.Dust(transform.position, 0.6f);
            }
            else
            {
                Body.linearVelocity = Vector2.MoveTowards(Body.linearVelocity, want, (stunT > 0 ? 18f : Accel) * dt);
            }

            // feet & bob animation
            float sp = Body.linearVelocity.magnitude;
            stepPhase += dt * (6f + sp * 3.2f) * (sp > 0.3f ? 1 : 0);
            for (int i = 0; i < feet.Count; i++)
            {
                float ph = stepPhase + (i == 0 || i == 3 ? 0 : Mathf.PI);
                feet[i].localPosition = feetHome[i] + new Vector3(0, Mathf.Sin(ph) * 0.09f * Mathf.Clamp01(sp / 3f), 0);
            }
            dustT -= dt;
            if (sp > 4.5f && dustT <= 0) { dustT = 0.12f; Fx.Dust(transform.position - (Vector3)(Body.linearVelocity.normalized * 0.4f), 0.4f); }

            // flashlight = life
            float l = Life01;
            float radius = Mathf.Lerp(3.2f, 11.5f, Mathf.Sqrt(l)) * (LanternTime > 0 ? 1.25f : 1f);
            flashlight.pointLightOuterRadius = Mathf.Lerp(flashlight.pointLightOuterRadius, radius, dt * 6f);
            flashlight.pointLightOuterAngle = LanternTime > 0 ? 110f : 82f;
            float inten = Mathf.Lerp(0.85f, 1.45f, l);
            if (LanternTime > 0) { inten = 1.6f; flashlight.color = new Color(1f, 0.9f, 0.55f); }
            else flashlight.color = Color.Lerp(new Color(1f, 0.6f, 0.4f), new Color(1f, 0.94f, 0.8f), Mathf.Clamp01(l * 2f));
            if (l < 0.25f)
            {
                flickerT -= dt;
                if (flickerT <= 0) { flickerT = Random.Range(0.05f, 0.5f) * (0.3f + l * 3f); if (Random.value < 0.35f) { inten *= 0.15f; Sfx.Play("flicker", 0.3f); } }
                inten *= 0.85f + Mathf.PerlinNoise(Time.time * 18f, 0) * 0.3f;
            }
            flashlight.intensity = inten;
            aura.pointLightOuterRadius = LanternTime > 0 ? 3.6f : 2.4f;

            // visuals for hidden / invulnerable
            float alpha = invulnT > 0 ? (Mathf.Repeat(Time.time * 12f, 1f) > 0.5f ? 0.35f : 1f) : 1f;
            body.color = new Color(Hidden ? 0.7f : 1f, Hidden ? 0.7f : 1f, Hidden ? 0.75f : 1f, alpha);
            tail.SetAlpha(alpha);

            // danger feedback
            float danger = Mathf.Clamp01((0.3f - l) / 0.3f);
            CameraRig.I.Danger(danger);
            Sfx.Heartbeat(danger);
            if (danger > 0) { lowTick -= dt; }
        }

        void StartDash(Vector2 dir)
        {
            dashDir = dir; dashT = DashTime; dashCd = DashCooldown;
            Life = Mathf.Max(1f, Life - 2.5f);
            squash.Kick(new Vector2(-5f, 6f));
            Sfx.Play("dash", 0.8f); Sfx.Play("squeak", 0.5f, 1.15f);
            CameraRig.I.Punch(-0.25f);
            Game.I.Noise(transform.position, 7f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var h = other.GetComponent<HideSpot>();
            if (h) { h.Enter(); EnterHide(); return; }
            if (!Alive) return;
            var p = other.GetComponent<Pickup>();
            if (p) { p.Collect(this); return; }
            var t = other.GetComponent<Trap>();
            if (t) t.Trigger(this);
        }

        void OnTriggerExit2D(Collider2D other)
        {
            var h = other.GetComponent<HideSpot>();
            if (h) { h.Exit(); ExitHide(); }
        }
    }
}
