using System.Collections.Generic;
using GarlicGame.Data;
using UnityEditor;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>Throwaway in-memory test assets, set via SerializedObject. Nothing on disk.</summary>
    public class TestAssets
    {
        private readonly List<Object> created = new List<Object>();

        public T Make<T>(string name = null) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name ?? typeof(T).Name;
            created.Add(asset);
            return asset;
        }

        public void DestroyAll()
        {
            foreach (Object o in created)
                if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        public DamageRules Rules(bool wholeNumbers = true, float minimum = 1f)
        {
            var rules = Make<DamageRules>();
            var so = new SerializedObject(rules);
            so.FindProperty("wholeNumberDamage").boolValue = wholeNumbers;
            so.FindProperty("minimumDamage").floatValue = minimum;
            so.ApplyModifiedPropertiesWithoutUndo();
            return rules;
        }

        public CombatantStats Stats(float armor = 0f, float armorMinFraction = 0.2f,
            params (DamageType type, float modifier)[] resistances)
        {
            var stats = Make<CombatantStats>();
            var so = new SerializedObject(stats);
            so.FindProperty("armor").floatValue = armor;
            so.FindProperty("armorMinDamageFraction").floatValue = armorMinFraction;
            SerializedProperty list = so.FindProperty("resistances");
            list.arraySize = resistances.Length;
            for (int i = 0; i < resistances.Length; i++)
            {
                SerializedProperty row = list.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("Type").objectReferenceValue = resistances[i].type;
                row.FindPropertyRelative("Modifier").floatValue = resistances[i].modifier;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return stats;
        }

        public ItemDefinition Item(string name, int maxStack = 99)
        {
            var item = Make<ItemDefinition>(name);
            var so = new SerializedObject(item);
            so.FindProperty("maxStack").intValue = maxStack;
            so.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        public DamageOverTimeConfig Dot(float tickDamage, float interval, float duration, int maxStacks = 1)
        {
            var dot = Make<DamageOverTimeConfig>();
            var so = new SerializedObject(dot);
            so.FindProperty("tickDamage").floatValue = tickDamage;
            so.FindProperty("tickInterval").floatValue = interval;
            so.FindProperty("duration").floatValue = duration;
            so.FindProperty("maxStacks").intValue = maxStacks;
            so.ApplyModifiedPropertiesWithoutUndo();
            return dot;
        }

        /// <summary>One Quest() objective. `target`: enemy config, item or dialogue.</summary>
        public struct Obj
        {
            public ObjectiveType Type;
            public Object Target;
            public string Id;
            public int Count;

            public static Obj Kill(EnemyConfigBase enemy, int count = 1) => new Obj { Type = ObjectiveType.Kill, Target = enemy, Count = count };
            public static Obj Collect(ItemDefinition item, int count) => new Obj { Type = ObjectiveType.Collect, Target = item, Count = count };
            public static Obj Talk(DialogueDefinition dialogue) => new Obj { Type = ObjectiveType.TalkTo, Target = dialogue, Count = 1 };
            public static Obj Flag(string flag) => new Obj { Type = ObjectiveType.Flag, Id = flag, Count = 1 };
        }

        public QuestDefinition Quest(string name, bool inOrder, params Obj[] objectives) =>
            Quest(name, inOrder, null, objectives);

        public QuestDefinition Quest(string name, bool inOrder, QuestDefinition followUp, params Obj[] objectives)
        {
            var quest = Make<QuestDefinition>(name);
            var so = new SerializedObject(quest);
            so.FindProperty("objectivesInOrder").boolValue = inOrder;
            so.FindProperty("followUpQuest").objectReferenceValue = followUp;
            SerializedProperty list = so.FindProperty("objectives");
            list.arraySize = objectives.Length;
            for (int i = 0; i < objectives.Length; i++)
            {
                SerializedProperty o = list.GetArrayElementAtIndex(i);
                Obj spec = objectives[i];
                o.FindPropertyRelative("Type").enumValueIndex = (int)spec.Type;
                o.FindPropertyRelative("TargetEnemy").objectReferenceValue = spec.Target as EnemyConfigBase;
                o.FindPropertyRelative("TargetItem").objectReferenceValue = spec.Target as ItemDefinition;
                o.FindPropertyRelative("TargetDialogue").objectReferenceValue = spec.Target as DialogueDefinition;
                o.FindPropertyRelative("TargetId").stringValue = spec.Id ?? "";
                o.FindPropertyRelative("RequiredCount").intValue = Mathf.Max(1, spec.Count);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return quest;
        }

        /// <summary>Stamp a save Id, like the editor.</summary>
        public static void SetId(ContentAsset asset, string id)
        {
            var so = new SerializedObject(asset);
            so.FindProperty("id").stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
