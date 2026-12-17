using System;
using UnityEngine;

namespace RatOEat
{
    [Serializable]
    public class PropData
    {
        public string name, kind;
        public float cx, cy, w, h, rot;
    }

    /// <summary>Level layout exported by the art pipeline (Resources/Levels/levelN.json). Coordinates are in layout pixels.</summary>
    [Serializable]
    public class LevelData
    {
        public string id, name, subtitle;
        public float width, height, unitsPerPx;
        public int[] walls;      // x,y,w,h repeated
        public int[] windows;    // x,y,w,h repeated
        public PropData[] props;
        public float[] spawn;
        public float drain, drainRamp, catDelay, unlock;
        public int cats, traps;

        public static readonly string[] Ids = { "level1", "level2", "level3" };

        public static LevelData Load(string id)
        {
            var ta = Resources.Load<TextAsset>("Levels/" + id);
            if (ta == null) { Debug.LogError("[RatOEat] Missing level " + id); return null; }
            return JsonUtility.FromJson<LevelData>(ta.text);
        }

        public Vector2 ToWorld(float px, float py) => new Vector2((px - width / 2f) * unitsPerPx, (height / 2f - py) * unitsPerPx);
        public Vector2 SizeWorld => new Vector2(width * unitsPerPx, height * unitsPerPx);

        /// <summary>Which level must be survived first, and for how long, to unlock this one.</summary>
        public static bool IsUnlocked(int index, out string requirement)
        {
            requirement = "";
            if (index == 0) return true;
            var prev = Load(Ids[index - 1]);
            var me = Load(Ids[index]);
            float need = me != null ? me.unlock : 60f;
            requirement = $"survive {need:0}s in {prev?.name}";
            return Save.BestTime(Ids[index - 1]) >= need;
        }
    }
}
