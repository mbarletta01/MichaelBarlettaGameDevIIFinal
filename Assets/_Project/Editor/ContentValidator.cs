using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using GarlicGame.Data;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GarlicGame.EditorTools
{
    /// <summary>
    /// GarlicGame > Validate Content: reports content mistakes (flag typos, unplayable conversations,
    /// impossible hand-ins, objectives without a target, broken recipes, items that do nothing, weapons without
    /// light steps, weapon moves with their own damage type / status, elements without a type, colliders / renderers left on
    /// Default layers). One clickable warning each. Changes nothing.
    /// </summary>
    public static partial class ContentValidator
    {
        // Scene components raise flags too (Victory Flag): read from scene text so they aren't "never set".
        // Flag-setting fields in scenes: plain values, and prefab-instance overrides (propertyPath + value lines).
        private static readonly Regex SceneFlagField = new Regex(
            @"^\s*(?:victoryFlag|clearedFlag|flagOnTake):\s*(\S.*)$|propertyPath: (?:victoryFlag|clearedFlag|flagOnTake|flags\.Array\.data\[\d+\])\s*\n\s*value:\s*(\S.*)$",
            RegexOptions.Multiline);
        // StoryFlagTrigger's list, written as "flags:" then "- name" lines.
        private static readonly Regex SceneFlagList = new Regex(@"^\s*flags:\s*\n((?:\s*- .*\n)+)", RegexOptions.Multiline);

        [MenuItem("GarlicGame/Validate Content", priority = 22)]
        public static void Validate()
        {
            ContentCatalogBuilder.Refresh();

            List<QuestDefinition> quests = LoadAll<QuestDefinition>();
            List<DialogueDefinition> dialogues = LoadAll<DialogueDefinition>();
            List<ItemDefinition> items = LoadAll<ItemDefinition>();
            int problems = 0;

            void Warn(Object asset, string message)
            {
                problems++;
                Debug.LogWarning($"[Content] {asset.name}: {message}", asset);
            }

            // ----- Where flags are set, and who starts each quest -----
            var flagsSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var questStarters = new HashSet<QuestDefinition>();
            foreach (DialogueDefinition d in dialogues)
            {
                foreach (DialogueDefinition.Conversation c in d.Conversations)
                {
                    if (!string.IsNullOrEmpty(c.SetFlag)) flagsSet.Add(c.SetFlag);
                    if (c.StartQuest != null) questStarters.Add(c.StartQuest);
                }
            }
            foreach (QuestDefinition q in quests)
                if (q.FollowUpQuest != null) questStarters.Add(q.FollowUpQuest);
            foreach (string flag in FlagsSetInBuildScenes()) flagsSet.Add(flag);

            var flagsRead = new List<(string flag, Object where)>();

            // ----- Dialogue -----
            foreach (DialogueDefinition d in dialogues)
            {
                if (d.Conversations.Count == 0) Warn(d, "has no conversations, so the character has nothing to say.");

                bool fallbackAbove = false;
                for (int i = 0; i < d.Conversations.Count; i++)
                {
                    DialogueDefinition.Conversation c = d.Conversations[i];
                    string label = $"conversation {i + 1}" + (string.IsNullOrEmpty(c.Note) ? "" : $" (\"{c.Note}\")");

                    if (fallbackAbove)
                        Warn(d, $"{label} can never play: a conversation above it has no conditions, so that one always " +
                                "wins. Move this one higher.");
                    if (!c.HasConditions) fallbackAbove = true;

                    if (string.IsNullOrWhiteSpace(c.Script))
                        Warn(d, $"{label} has no lines. Talking just runs its effects with no text box.");
                    if (c.Quest == null && c.QuestIs != QuestCondition.Any)
                        Warn(d, $"{label} sets Quest Is = {c.QuestIs} but has no Quest, so the condition is ignored.");
                    if (c.Quest != null && c.QuestIs == QuestCondition.Any)
                        Warn(d, $"{label} names quest '{c.Quest.name}' but Quest Is = Any, so the quest is ignored.");
                    if (c.QuestIs == QuestCondition.ReadyToHandIn && c.Quest != null && !HasTalkToStep(c.Quest, d))
                        Warn(d, $"{label} waits for '{c.Quest.name}' to be Ready To Hand In, but that quest has no Talk To " +
                                "objective pointing at this dialogue, so it never will be.");
                    if (c.StartQuest != null && c.StartQuest == c.Quest && c.QuestIs != QuestCondition.NotStarted &&
                        c.QuestIs != QuestCondition.NotCompleted && c.QuestIs != QuestCondition.Any)
                        Warn(d, $"{label} starts quest '{c.Quest.name}' but only plays when it's already {c.QuestIs}.");

                    if (!string.IsNullOrEmpty(c.RequiresFlag)) flagsRead.Add((c.RequiresFlag, d));
                    if (!string.IsNullOrEmpty(c.UnlessFlag)) flagsRead.Add((c.UnlessFlag, d));
                }
            }

            // ----- Quests -----
            foreach (QuestDefinition q in quests)
            {
                if (q.Objectives.Count == 0) Warn(q, "has no objectives, so it completes the moment it starts.");
                if (!questStarters.Contains(q))
                    Warn(q, "isn't started by any Dialogue or quest Follow-Up. Fine if an NPC's quick lines start it; " +
                            "otherwise the player can never get it.");

                bool hasTalkTo = false;
                for (int i = 0; i < q.Objectives.Count; i++)
                {
                    QuestObjective o = q.Objectives[i];
                    string label = $"objective {i + 1} (\"{o.DescriptionOrDefault}\")";
                    switch (o.Type)
                    {
                        case ObjectiveType.Collect:
                            if (o.TargetItem == null) Warn(q, $"{label} is Collect but has no Target Item.");
                            break;
                        case ObjectiveType.TalkTo:
                            hasTalkTo = true;
                            if (o.TargetDialogue == null && string.IsNullOrEmpty(o.TargetId))
                                Warn(q, $"{label} is Talk To but has no Target Dialogue.");
                            else if (o.TargetDialogue == null)
                                Warn(q, $"{label} finds its NPC by the typed name '{o.TargetId}'. Dragging the NPC's " +
                                        "Dialogue asset into Target Dialogue is safer (renaming the NPC won't break it).");
                            break;
                        case ObjectiveType.Flag:
                            if (string.IsNullOrEmpty(o.TargetId)) Warn(q, $"{label} is Flag but has no flag name in Target Id.");
                            else flagsRead.Add((o.TargetId, q));
                            break;
                    }
                }
                if (hasTalkTo && !q.ObjectivesInOrder && q.Objectives.Count > 1)
                    Warn(q, "has a Talk To step but Objectives In Order is off, so talking counts even before the " +
                            "other steps are done. Turn it on for hand-ins.");

                if (FollowUpLoops(q)) Warn(q, "is part of a Follow-Up Quest loop; the chain never ends.");
            }

            // ----- Flags read but never set (usually a typo) -----
            foreach ((string flag, Object where) in flagsRead)
                if (!flagsSet.Contains(flag))
                    Warn(where, $"checks flag '{flag}', but nothing sets it (no Dialogue's Set Flag, no scene's Victory " +
                                "Flag). Check the spelling.");

            // ----- Recipes and usable items -----
            List<RecipeBook> books = LoadAll<RecipeBook>();
            foreach (RecipeBook book in books) CheckRecipes(book, Warn);
            foreach (ItemDefinition item in items)
                if (item is ConsumableItem consumable) CheckConsumable(consumable, Warn);
            foreach (ItemDefinition item in items)
                if (item is GarlicGame.Weapons.WeaponDefinition weapon) CheckWeapon(weapon, Warn);
            foreach (ItemDefinition item in items)
                if (item is GarlicGame.Weapons.ElementDefinition element) CheckElement(element, Warn);
            foreach (BuffEffect effect in LoadAll<BuffEffect>())
                if (effect.Buff == null) Warn(effect, "has no Buff set, so using an item with it does nothing.");

            // ----- Save ids -----
            var ids = new Dictionary<string, ContentAsset>();
            foreach (ContentAsset asset in AllContent(items, quests))
            {
                if (ids.TryGetValue(asset.Id, out ContentAsset other))
                    Warn(asset, $"has the same save Id as '{other.name}'. Run GarlicGame > Refresh Content Catalog.");
                else
                    ids[asset.Id] = asset;
            }

            // ----- Layers (ContentValidator.Layers.cs) -----
            CheckLayers(Warn);

            if (problems == 0)
                Debug.Log($"[Content] All good: {quests.Count} quests, {dialogues.Count} dialogues, {items.Count} items, " +
                          $"{books.Count} recipe books checked.");
            else
                Debug.LogWarning($"[Content] {problems} problem(s) found in {quests.Count} quests, {dialogues.Count} dialogues " +
                                 $"and {items.Count} items. Click a warning to select the asset.");
        }

        private static void CheckRecipes(RecipeBook book, Action<Object, string> warn)
        {
            for (int i = 0; i < book.Recipes.Count; i++)
            {
                RecipeBook.Recipe r = book.Recipes[i];
                string label = $"recipe {i + 1}";
                if (r.InputA == null || r.InputB == null) warn(book, $"{label} is missing an ingredient; it never shows.");
                if (r.Output == null) warn(book, $"{label} has no result; it never shows.");
                if (r.Count < 1) warn(book, $"{label} makes {r.Count}; set Count to 1 or more.");
                if (!CraftingRules.IsValid(r)) continue;

                for (int earlier = 0; earlier < i; earlier++)
                {
                    if (!CraftingRules.Matches(book.Recipes[earlier], r.InputA, r.InputB)) continue;
                    warn(book, $"{label} uses the same two ingredients as recipe {earlier + 1}. Both are listed; " +
                               "check that's intended.");
                    break;
                }

                if (r.Output.IsKeyItem) warn(book, $"{label} makes key item '{r.Output.name}'; key items can't be dropped or sold.");
            }
        }

        private static void CheckWeapon(GarlicGame.Weapons.WeaponDefinition weapon, Action<Object, string> warn)
        {
            if (weapon.LightSteps.Count == 0) warn(weapon, "has no Light Steps, so tapping attack does nothing.");
            for (int i = 0; i < weapon.LightSteps.Count; i++)
                if (weapon.LightSteps[i] == null) warn(weapon, $"light step {i + 1} is empty; the combo stops there.");

            // Elements give weapon hits their type and status; a move's own would vanish whenever an element is set.
            var moves = new List<GarlicGame.Weapons.AttackMoveSettings>(weapon.LightSteps) { weapon.HeavyAttack };
            foreach (GarlicGame.Weapons.AttackMoveSettings move in moves)
            {
                if (move == null) continue;
                if (move.DamageType != null)
                    warn(move, $"(a {weapon.name} move) has its own Damage Type '{move.DamageType.name}'. Weapon moves " +
                               "should be untyped: the element set in the bag gives the type.");
                if (move.OnHitDamageOverTime != null)
                    warn(move, $"(a {weapon.name} move) has its own On Hit Damage Over Time '{move.OnHitDamageOverTime.name}'. " +
                               "Weapon moves should have none: the element gives the status.");
            }

            for (int tier = 1; tier <= weapon.TierCount; tier++)
            {
                GarlicGame.Weapons.WeaponTier t = weapon.TierAt(tier);
                if (t != null && t.DamageMultiplier <= 0f) warn(weapon, $"tier {tier} has Damage Multiplier 0: it deals no damage.");
                if (tier > 1 && weapon.DamageMultiplierAt(tier) < weapon.DamageMultiplierAt(tier - 1))
                    warn(weapon, $"tier {tier} hits softer than tier {tier - 1}. Intended?");
            }
        }

        private static void CheckElement(GarlicGame.Weapons.ElementDefinition element, Action<Object, string> warn)
        {
            if (element.DamageType == null)
                warn(element, "has no Damage Type: weapon hits turn untyped and the element has no colour (torches won't light).");
            if (!element.IsKeyItem) warn(element, "isn't a key item. Elements are kept forever: tick Is Key Item.");
        }

        private static void CheckConsumable(ConsumableItem item, Action<Object, string> warn)
        {
            bool hasEffect = false;
            foreach (ItemEffect effect in item.Effects)
            {
                if (effect == null) warn(item, "has an empty slot in Effects.");
                else hasEffect = true;
            }
            if (item.HealAmount <= 0f && !hasEffect) warn(item, "heals 0 and has no Effects, so using it does nothing.");
        }

        private static bool HasTalkToStep(QuestDefinition quest, DialogueDefinition dialogue)
        {
            foreach (QuestObjective o in quest.Objectives)
                if (o.Type == ObjectiveType.TalkTo && o.TargetDialogue == dialogue) return true;
            return false;
        }

        private static bool FollowUpLoops(QuestDefinition start)
        {
            QuestDefinition q = start.FollowUpQuest;
            for (int steps = 0; q != null && steps < 100; steps++, q = q.FollowUpQuest)
                if (q == start) return true;
            return false;
        }

        private static IEnumerable<string> FlagsSetInBuildScenes()
        {
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (!File.Exists(scene.path)) continue;
                string text = File.ReadAllText(scene.path);
                foreach (Match m in SceneFlagField.Matches(text))
                    yield return (m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).Trim().Trim('\'', '"');
                foreach (Match m in SceneFlagList.Matches(text))
                    foreach (string line in m.Groups[1].Value.Split('\n'))
                        if (line.Trim().StartsWith("- ")) yield return line.Trim().Substring(2).Trim().Trim('\'', '"');
            }
        }

        private static IEnumerable<ContentAsset> AllContent(List<ItemDefinition> items, List<QuestDefinition> quests)
        {
            foreach (ItemDefinition i in items) yield return i;
            foreach (QuestDefinition q in quests) yield return q;
        }

        private static List<T> LoadAll<T>() where T : Object
        {
            var list = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && !list.Contains(asset)) list.Add(asset);
            }
            return list;
        }
    }
}
