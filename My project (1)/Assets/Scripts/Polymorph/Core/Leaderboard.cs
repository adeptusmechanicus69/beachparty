using System;
using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    [Serializable]
    public class ScoreEntry
    {
        public string name;
        public int score;
        public int wave;
        public int kills;
        public string date;
    }

    [Serializable]
    class ScoreList
    {
        public List<ScoreEntry> entries = new List<ScoreEntry>();
    }

    /// <summary>Local top-10 leaderboard saved in PlayerPrefs as JSON.</summary>
    public static class Leaderboard
    {
        const string Key = "polymorph_board";
        public const int Max = 10;
        static ScoreList cache;

        public static List<ScoreEntry> Entries { get { Load(); return cache.entries; } }

        static void Load()
        {
            if (cache != null) return;
            string json = PlayerPrefs.GetString(Key, "");
            cache = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<ScoreList>(json);
            if (cache == null) cache = new ScoreList();
            if (cache.entries == null) cache.entries = new List<ScoreEntry>();
        }

        static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(cache));
            PlayerPrefs.Save();
        }

        /// <summary>Adds the run and returns its rank (0 = first) or -1 if it didn't make the top 10.</summary>
        public static int Submit(ScoreEntry e)
        {
            Load();
            cache.entries.Add(e);
            cache.entries.Sort((a, b) => b.score.CompareTo(a.score));
            int rank = cache.entries.IndexOf(e);
            if (cache.entries.Count > Max) cache.entries.RemoveRange(Max, cache.entries.Count - Max);
            Save();
            return rank < Max ? rank : -1;
        }

        public static void Rename(int rank, string newName)
        {
            Load();
            if (rank < 0 || rank >= cache.entries.Count) return;
            cache.entries[rank].name = newName;
            Save();
        }
    }
}
