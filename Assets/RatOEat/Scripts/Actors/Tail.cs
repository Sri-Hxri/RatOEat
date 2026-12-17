using UnityEngine;

namespace RatOEat
{
    /// <summary>Verlet-rope tail drawn with two LineRenderers (outline + fill). Trails and swings naturally as its owner turns.</summary>
    public class Tail : MonoBehaviour
    {
        public Transform anchor;
        public int segments = 10;
        public float segLength = 0.11f, width = 0.1f, swish = 0f, swishSpeed = 3f;
        public Color color = new Color(0.95f, 0.63f, 0.66f);
        Vector3[] pos, prev;
        LineRenderer fill, outline;

        public static Tail Create(Transform owner, Transform anchor, int segments, float segLength, float width, Color col, int order)
        {
            var go = new GameObject("Tail");
            go.transform.SetParent(owner.parent, false);
            var t = go.AddComponent<Tail>();
            t.anchor = anchor; t.segments = segments; t.segLength = segLength; t.width = width; t.color = col;
            t.outline = t.Line("Outline", new Color(0.1f, 0.09f, 0.1f), width + 0.045f, order - 1);
            t.fill = t.Line("Fill", col, width, order);
            t.Reset();
            return t;
        }

        LineRenderer Line(string n, Color c, float w, int order)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Res.LitSprite;
            lr.positionCount = segments; lr.useWorldSpace = true;
            lr.numCapVertices = 4; lr.numCornerVertices = 2;
            lr.widthCurve = new AnimationCurve(new Keyframe(0, w), new Keyframe(1, w * 0.25f));
            lr.startColor = lr.endColor = c;
            lr.sortingOrder = order;
            lr.alignment = LineAlignment.TransformZ;
            return lr;
        }

        public void Reset()
        {
            pos = new Vector3[segments]; prev = new Vector3[segments];
            for (int i = 0; i < segments; i++) pos[i] = prev[i] = anchor.position - anchor.up * segLength * i;
        }

        public void SetColor(Color c) { if (fill) fill.startColor = fill.endColor = c; }
        public void SetAlpha(float a)
        {
            if (fill) { var c = fill.startColor; c.a = a; fill.startColor = fill.endColor = c; }
            if (outline) { var c = outline.startColor; c.a = a; outline.startColor = outline.endColor = c; }
        }

        void LateUpdate()
        {
            if (anchor == null) return;
            float dt = Mathf.Clamp(Time.deltaTime, 0.001f, 0.033f);
            pos[0] = anchor.position;
            Vector3 back = -anchor.up;
            for (int i = 1; i < segments; i++)
            {
                var v = (pos[i] - prev[i]) * 0.86f;
                prev[i] = pos[i];
                // gentle pull backwards (keeps the tail behind the body) + optional swish
                Vector3 side = new Vector3(-back.y, back.x, 0);
                float sw = swish * Mathf.Sin(Time.time * swishSpeed - i * 0.6f) * (i / (float)segments);
                pos[i] += v + (back * 0.9f + side * sw) * dt * 1.6f;
            }
            for (int it = 0; it < 4; it++)
                for (int i = 1; i < segments; i++)
                {
                    var d = pos[i] - pos[i - 1];
                    float len = d.magnitude;
                    if (len > 0.0001f) pos[i] = pos[i - 1] + d / len * segLength;
                }
            fill.SetPositions(pos);
            outline.SetPositions(pos);
        }
    }
}
