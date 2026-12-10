using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GarlicGame.Data;
using GarlicGame.Systems;
using GarlicGame.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GarlicGame.EditorTools
{
    /// <summary>
    /// GarlicGame > Simulate Playtest Loot: rolls every LootDrop on the playtest route many times with the real
    /// LootRules and prints coins at the merchant and boss (mean, 10th / 90th percentile), hearts and items per room.
    /// Reads the rooms; changes nothing. Assumes every placed enemy and breakable is defeated / broken.
    /// </summary>
    public static class LootSimulator
    {
        private const string RouteFolder = "Assets/_Project/Scenes/Rooms/Playtest";
        private const string MerchantRoom = "PT_04_Merchant";
        private const string BossRoom = "PT_07_Boss";
        private const int Runs = 10000;

        private struct Source
        {
            public string Room;
            public string Name;
            public LootTable Table;
            public bool InWave;
        }

        [MenuItem("GarlicGame/Simulate Playtest Loot", priority = 23)]
        public static void Run()
        {
            List<Source> sources = GatherSources(out List<string> rooms);
            Debug.Log(Report(sources, rooms, new System.Random(1234)));
        }

        private static List<Source> GatherSources(out List<string> rooms)
        {
            var sources = new List<Source>();
            rooms = AssetDatabase.FindAssets("t:Scene", new[] { RouteFolder })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal).ToList();

            foreach (string path in rooms)
            {
                Scene scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.IsValid() && scene.isLoaded;
                if (!wasOpen) scene = OpenQuietly(path);
                try
                {
                    foreach (GameObject root in scene.GetRootGameObjects())
                        foreach (LootDrop drop in root.GetComponentsInChildren<LootDrop>(true))
                            sources.Add(new Source
                            {
                                Room = scene.name,
                                Name = drop.name,
                                Table = drop.Table,
                                InWave = drop.GetComponentInParent<EncounterWave>(true) != null,
                            });
                }
                finally
                {
                    if (!wasOpen) EditorSceneManager.CloseScene(scene, removeScene: true);
                }
            }
            rooms = rooms.Select(System.IO.Path.GetFileNameWithoutExtension).ToList();
            return sources;
        }

        // Every room has a Global Light 2D, so opening one next to the open scene logs "More than one global light".
        // Harmless here (read only, closed right away): mute the log for the open only.
        private static Scene OpenQuietly(string path)
        {
            bool wasEnabled = Debug.unityLogger.logEnabled;
            Debug.unityLogger.logEnabled = false;
            try { return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); }
            finally { Debug.unityLogger.logEnabled = wasEnabled; }
        }

        private static string Report(List<Source> sources, List<string> rooms, System.Random rng)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[Loot] Playtest route, {Runs} runs, every placed LootDrop defeated / broken. " +
                          "Enemy-spawned enemies (boss adds, splitter halves) drop nothing and aren't counted.");

            foreach (string room in rooms)
            {
                List<Source> here = sources.Where(s => s.Room == room).ToList();
                if (here.Count == 0) continue;
                string groups = string.Join(", ", here.GroupBy(s => (s.Table != null ? s.Table.name : "no table"))
                    .Select(g => $"{g.Count()} x {g.Key}"));
                int inWaves = here.Count(s => s.InWave);
                sb.AppendLine($"  {room}: {here.Count} drops ({groups}); {inWaves} in waves");
            }

            int merchantIndex = rooms.IndexOf(MerchantRoom);
            int bossIndex = rooms.IndexOf(BossRoom);
            var atMerchant = new int[Runs];
            var beforeBoss = new int[Runs];
            var afterBoss = new int[Runs];
            var hearts = new Dictionary<string, int>();
            var items = new Dictionary<string, int>();
            var rolled = new List<(ItemDefinition item, int count)>();
            Func<float> random = () => (float)rng.NextDouble();

            for (int run = 0; run < Runs; run++)
            {
                int total = 0;
                for (int r = 0; r < rooms.Count; r++)
                {
                    if (r == merchantIndex) atMerchant[run] = total;
                    if (r == bossIndex) beforeBoss[run] = total;
                    foreach (Source s in sources)
                    {
                        if (s.Room != rooms[r]) continue;
                        total += LootRules.Roll(s.Table, random, rolled, out bool heart);
                        if (heart) Bump(hearts, s.Room, 1);
                        foreach ((ItemDefinition item, int count) in rolled) Bump(items, item.name, count);
                    }
                }
                afterBoss[run] = total;
            }

            sb.AppendLine($"  Coins arriving at {MerchantRoom}: {Stats(atMerchant)}");
            sb.AppendLine($"  Coins arriving at {BossRoom} (no shopping): {Stats(beforeBoss)}");
            sb.AppendLine($"  Coins after the boss: {Stats(afterBoss)}");
            sb.AppendLine("  Hearts per run: " + (hearts.Count == 0 ? "none" :
                string.Join(", ", hearts.Select(h => $"{h.Key} {h.Value / (float)Runs:0.00}"))));
            sb.AppendLine("  Items per run (whole route): " + (items.Count == 0 ? "none" :
                string.Join(", ", items.OrderBy(i => i.Key).Select(i => $"{i.Key} {i.Value / (float)Runs:0.00}"))));
            return sb.ToString();
        }

        private static void Bump(Dictionary<string, int> counts, string key, int by) =>
            counts[key] = counts.TryGetValue(key, out int n) ? n + by : by;

        private static string Stats(int[] values)
        {
            int[] sorted = values.OrderBy(v => v).ToArray();
            double mean = sorted.Average();
            int p10 = sorted[(int)(sorted.Length * 0.1)];
            int p90 = sorted[(int)(sorted.Length * 0.9)];
            return $"mean {mean:0.0}, 10th {p10}, 90th {p90}";
        }
    }
}
