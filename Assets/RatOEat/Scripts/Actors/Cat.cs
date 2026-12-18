using System.Collections.Generic;
using UnityEngine;

namespace RatOEat
{
    /// <summary>A house cat that prowls the dark. Glowing eyes give it away. Hide under furniture to shake it off.</summary>
    public class Cat : MonoBehaviour
    {
        enum State { Patrol, Investigate, Chase, Search, Pounce, Satisfied, Distracted }
        State state = State.Patrol;
        Transform visual; SpriteRenderer body, eyes; Tail tail; Squash squash;
        readonly List<Vector2> path = new List<Vector2>();
        int pathIdx; float repathT, stateT, sightMemory, alertCd, purrT;
        Vector2 goal, lastSeen; float angle;
        Rat rat;
        const float Radius = 0.55f;

        public bool Stunned => state == State.Satisfied || state == State.Distracted;

        public static Cat Spawn(Transform parent, Vector2 pos, Rat rat)
        {
            var go = new GameObject("Cat");
            go.layer = Layers.Cat;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var c = go.AddComponent<Cat>();
            c.rat = rat;
            c.Build();
            return c;
        }

        void Build()
        {
            visual = new GameObject("Visual").transform; visual.SetParent(transform, false);
            squash = visual.gameObject.AddComponent<Squash>();
            body = new GameObject("Body").AddComponent<SpriteRenderer>().Lit();
            body.transform.SetParent(visual, false);
            body.sprite = Res.Art("cat_body", Res.PPU_CAT, new Vector2(0.5f, 0.45f));
            body.sortingOrder = Sorting.Cat;
            eyes = new GameObject("Eyes").AddComponent<SpriteRenderer>().Lit();
            eyes.transform.SetParent(visual, false);
            eyes.transform.localPosition = new Vector3(0, (880 * 0.55f - 215) / Res.PPU_CAT, 0);
            eyes.sprite = Res.Art("cat_eyes", Res.PPU_CAT);
            eyes.sharedMaterial = Res.UnlitSprite;
            eyes.sortingOrder = Sorting.Cat + 1;
            var root = new GameObject("TailRoot").transform; root.SetParent(visual, false); root.localPosition = new Vector3(0, -1.25f, 0);
            tail = Tail.Create(transform, root, 13, 0.16f, 0.2f, new Color(0.88f, 0.54f, 0.24f), Sorting.Cat - 1);
            tail.swish = 2.2f; tail.swishSpeed = 2.5f;
            transform.localScale = Vector3.one;
            squash.baseScale = Vector2.one * 0.92f;
            Pick(State.Patrol);
            Sfx.Play("meow", 0.7f, 0.95f);
        }

        float SpeedFor(State s)
        {
            float ramp = Mathf.Min(0.9f, Game.I.Elapsed * 0.006f);
            switch (s)
            {
                case State.Chase: return 5.4f + ramp;
                case State.Investigate: return 3.9f + ramp * 0.5f;
                case State.Search: return 2.8f;
                case State.Pounce: return 9.5f;
                case State.Satisfied: case State.Distracted: return 0f;
                default: return 2.5f + ramp * 0.4f;
            }
        }

        void Pick(State s)
        {
            state = s; stateT = 0; path.Clear(); pathIdx = 0; repathT = 0;
            if (s == State.Patrol)
            {
                Vector2 me = transform.position;
                goal = Game.I.Nav.RandomFree(p => (p - me).sqrMagnitude > 64f);
            }
        }

        /// <summary>Something made a noise (dash, trap snap).</summary>
        public void Hear(Vector2 pos, float radius)
        {
            if (Stunned || state == State.Chase || state == State.Pounce) return;
            if (Vector2.Distance(pos, transform.position) > radius) return;
            goal = Walkable(pos); lastSeen = goal;
            if (state != State.Investigate) { Fx.Text(transform.position + Vector3.up * 1.6f, "?", new Color(1f, 0.85f, 0.4f), 6f); }
            state = State.Investigate; stateT = 0; path.Clear(); repathT = 0;
        }

        public void Distract(float seconds)
        {
            Pick(State.Distracted); stateT = -seconds;
            Fx.Text(transform.position + Vector3.up * 1.6f, "ooh!", new Color(1f, 0.9f, 0.5f), 5f, 1.2f, 1.6f);
        }

        bool CanSee()
        {
            if (rat == null || !rat.Alive || rat.Hidden) return false;
            Vector2 me = transform.position, r = rat.transform.position;
            Vector2 d = r - me; float dist = d.magnitude;
            bool inCone = Vector2.Angle(visual.up, d) < 65f && dist < 8.5f;
            bool close = dist < 2.4f;
            // a rat shining its light straight at a cat gets noticed from further away
            bool lit = dist < rat.Life01 * 9f && Vector2.Angle(rat.Facing, -d) < 40f;
            if (!(inCone || close || lit)) return false;
            return !Physics2D.Linecast(me, r, Layers.SolidMask);
        }

        void Update()
        {
            if (rat == null) return;
            float dt = Time.deltaTime;
            stateT += dt; alertCd -= dt;
            Vector2 me = transform.position;
            bool sees = !Stunned && CanSee();
            float distRat = Vector2.Distance(me, rat.transform.position);

            switch (state)
            {
                case State.Patrol:
                case State.Investigate:
                case State.Search:
                    if (sees)
                    {
                        state = State.Chase; stateT = 0; path.Clear();
                        if (alertCd <= 0)
                        {
                            alertCd = 4f;
                            Fx.Text(transform.position + Vector3.up * 1.7f, "!", new Color(1f, 0.45f, 0.3f), 8f);
                            Sfx.Play("alert", 0.8f); Sfx.Play("hiss", 0.6f);
                            squash.Kick(new Vector2(-3f, 4f));
                            CameraRig.I.Shake(0.15f);
                        }
                    }
                    else if (state == State.Search && stateT > 3.5f) Pick(State.Patrol);
                    else if (state != State.Search && (ReachedGoal() || stateT > 9f)) { if (state == State.Investigate) { state = State.Search; stateT = 0; } else Pick(State.Patrol); }
                    break;
                case State.Chase:
                    if (sees) { lastSeen = rat.transform.position; sightMemory = 1.2f; goal = lastSeen; }
                    else
                    {
                        bool justLost = sightMemory > 0 && sightMemory - dt <= 0;
                        sightMemory -= dt;
                        if (justLost) lastSeen = Walkable(lastSeen);
                        goal = lastSeen;
                        if (sightMemory <= -2.5f || (sightMemory <= 0 && ReachedGoal())) { state = State.Search; stateT = 0; Fx.Text(transform.position + Vector3.up * 1.6f, "?", new Color(1f, 0.85f, 0.4f), 6f); }
                    }
                    if (sees && distRat < 2.6f) { state = State.Pounce; stateT = 0; goal = rat.transform.position; Sfx.Play("hiss", 0.8f, 1.2f); squash.Kick(new Vector2(-4f, 6f)); }
                    break;
                case State.Pounce:
                    if (stateT > 0.45f) { state = State.Chase; stateT = 0; }
                    break;
                case State.Satisfied:
                    if (stateT > 3.2f) Pick(State.Patrol);
                    break;
                case State.Distracted:
                    if (stateT > 0f) Pick(State.Patrol);
                    break;
            }

            // catch
            if (!Stunned && rat.Alive && !rat.Hidden && distRat < 0.95f)
            {
                Game.I.CatCaught(this, rat);
                Pick(State.Satisfied);
                Sfx.Play("meow", 0.9f, 1.15f);
                Fx.Text(transform.position + Vector3.up * 1.6f, "mrrp!", new Color(1f, 0.75f, 0.5f), 5f);
            }

            Move(dt, me);

            // look around while searching / distracted
            if (state == State.Search || state == State.Distracted || state == State.Satisfied)
            {
                float look = Mathf.Sin(stateT * 2.2f) * 60f;
                visual.localRotation = Quaternion.Euler(0, 0, angle + look);
            }
            eyes.color = new Color(1, 1, 1, state == State.Satisfied ? 0.35f : (state == State.Chase || state == State.Pounce ? 1f : 0.85f));
            eyes.transform.localScale = state == State.Chase || state == State.Pounce ? new Vector3(1.1f, 1.25f, 1) : Vector3.one;
            tail.swish = state == State.Chase ? 4f : (state == State.Satisfied ? 0.8f : 2.2f);

            if (state == State.Satisfied) { purrT -= dt; if (purrT <= 0) { purrT = 1f; squash.Kick(new Vector2(0.6f, -0.6f)); } }
        }

        static Vector2 Walkable(Vector2 p) { var n = Game.I.Nav; var c = n.Nearest(p); return n.CellCenter(c.x, c.y); }

        bool ReachedGoal() => Vector2.Distance(transform.position, goal) < 0.9f;

        void Move(float dt, Vector2 me)
        {
            float spd = SpeedFor(state);
            if (spd <= 0) return;
            Vector2 target;
            if (state == State.Pounce)
                target = goal;
            else if ((state == State.Chase) && !Physics2D.CircleCast(me, Radius * 0.8f, goal - me, Vector2.Distance(me, goal), Layers.CatBlockMask))
                target = goal;
            else
            {
                repathT -= dt;
                if (repathT <= 0 || pathIdx >= path.Count)
                {
                    repathT = state == State.Chase ? 0.35f : 1.2f;
                    Game.I.Nav.FindPath(me, goal, path, Radius * 0.8f, Layers.CatBlockMask);
                    pathIdx = 0;
                }
                if (pathIdx >= path.Count) { if (state == State.Patrol && stateT > 1f) Pick(State.Patrol); return; }
                target = path[pathIdx];
                if (Vector2.Distance(me, target) < 0.35f) { pathIdx++; return; }
            }
            Vector2 dir = (target - me).normalized;
            Vector2 step = dir * spd * dt;
            // don't clip through walls/furniture if something changed
            var hit = Physics2D.CircleCast(me, Radius * 0.7f, dir, step.magnitude, Layers.CatBlockMask);
            if (hit.collider != null && state != State.Pounce) { repathT = 0; step *= 0.2f; }
            else if (hit.collider != null) { state = State.Chase; return; }
            transform.position = me + step;
            float a = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            angle = Mathf.LerpAngle(angle, a, 1f - Mathf.Exp(-8f * dt));
            visual.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
