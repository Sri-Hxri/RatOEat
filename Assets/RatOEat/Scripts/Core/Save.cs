using UnityEngine;

namespace RatOEat
{
    /// <summary>Persistent progress and settings (PlayerPrefs).</summary>
    public static class Save
    {
        public static int BestScore(string level) => PlayerPrefs.GetInt("best_" + level, 0);
        public static float BestTime(string level) => PlayerPrefs.GetFloat("bestTime_" + level, 0f);

        /// <summary>Records a run. Returns true if it is a new best score.</summary>
        public static bool Record(string level, int score, float time)
        {
            bool best = score > BestScore(level);
            if (best) PlayerPrefs.SetInt("best_" + level, score);
            if (time > BestTime(level)) PlayerPrefs.SetFloat("bestTime_" + level, time);
            PlayerPrefs.SetInt("runs", PlayerPrefs.GetInt("runs", 0) + 1);
            PlayerPrefs.SetInt("cheeseTotal", PlayerPrefs.GetInt("cheeseTotal", 0));
            PlayerPrefs.Save();
            return best;
        }

        public static void AddCheese(int n) => PlayerPrefs.SetInt("cheeseTotal", PlayerPrefs.GetInt("cheeseTotal", 0) + n);
        public static int CheeseTotal => PlayerPrefs.GetInt("cheeseTotal", 0);

        public static float Music { get => PlayerPrefs.GetFloat("vol_music", 0.6f); set => PlayerPrefs.SetFloat("vol_music", value); }
        public static float Sfx { get => PlayerPrefs.GetFloat("vol_sfx", 0.85f); set => PlayerPrefs.SetFloat("vol_sfx", value); }
        public static bool Shake { get => PlayerPrefs.GetInt("shake", 1) == 1; set => PlayerPrefs.SetInt("shake", value ? 1 : 0); }
        public static bool ShowHelp { get => PlayerPrefs.GetInt("seenHelp", 0) == 0; set => PlayerPrefs.SetInt("seenHelp", value ? 0 : 1); }
    }
}
