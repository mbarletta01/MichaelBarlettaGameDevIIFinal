using System.Collections.Generic;
using GarlicGame.Data;
using GarlicGame.Systems;
using NUnit.Framework;
using UnityEditor;

namespace GarlicGame.Tests
{
    /// <summary>QuestLog: progress, hand-ins, chains, save/load, dialogue picking.</summary>
    public class QuestTests
    {
        private TestAssets assets;
        private InventoryModel bag;
        private HashSet<string> flags;
        private QuestLog log;

        private ChargerConfig charger;
        private LobberConfig lobber;
        private ItemDefinition material;
        private DialogueDefinition villager;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            bag = new InventoryModel(20);
            flags = new HashSet<string>();
            log = new QuestLog(() => bag, f => flags.Contains(f));
            bag.Changed += log.ReportInventory; // wired like GameSession does

            charger = assets.Make<ChargerConfig>("ChargerConfig");
            lobber = assets.Make<LobberConfig>("LobberConfig");
            material = assets.Item("Material");
            villager = assets.Make<DialogueDefinition>("Dialogue_Villager");
        }

        [TearDown]
        public void TearDown() => assets.DestroyAll();

        private void SetFlag(string flag)
        {
            flags.Add(flag);
            log.ReportFlag(flag);
        }

        [Test]
        public void Kill_CountsOnlyTheTargetType()
        {
            QuestDefinition q = assets.Quest("Q", false, TestAssets.Obj.Kill(charger, 3));
            log.Start(q);
            log.ReportKill(charger);
            log.ReportKill(lobber);
            log.ReportKill(charger);
            Assert.AreEqual(2, log.Find(q).Progress[0]);
        }

        [Test]
        public void Kill_WithNoTarget_CountsAnyEnemy()
        {
            QuestDefinition q = assets.Quest("Q", false, TestAssets.Obj.Kill(null, 2));
            log.Start(q);
            log.ReportKill(charger);
            log.ReportKill(lobber);
            Assert.IsTrue(log.IsCompleted(q));
        }

        [Test]
        public void InOrder_OneEvent_AdvancesOnlyOneStep()
        {
            QuestDefinition q = assets.Quest("Q", true, TestAssets.Obj.Kill(charger), TestAssets.Obj.Kill(charger));
            log.Start(q);
            log.ReportKill(charger);
            Assert.AreEqual(new[] { 1, 0 }, log.Find(q).Progress);
        }

        [Test]
        public void Flag_SetBeforeTheQuestStarts_StillCounts()
        {
            SetFlag("Arena_Cleared");
            QuestDefinition q = assets.Quest("Q", false, TestAssets.Obj.Flag("Arena_Cleared"));
            log.Start(q);
            Assert.IsTrue(log.IsCompleted(q));
        }

        [Test]
        public void Collect_FollowsTheBag_UpAndDown()
        {
            QuestDefinition q = assets.Quest("Q", false, TestAssets.Obj.Collect(material, 3), TestAssets.Obj.Flag("Other"));
            bag.Add(material, 2);
            log.Start(q);
            Assert.AreEqual(2, log.Find(q).Progress[0]);
            bag.Remove(material, 1);
            Assert.AreEqual(1, log.Find(q).Progress[0]);
        }

        [Test]
        public void HandIn_OnlyCountsTalkingOnceTheItemsAreThere()
        {
            QuestDefinition q = assets.Quest("Gather", true,
                TestAssets.Obj.Collect(material, 3), TestAssets.Obj.Talk(villager));
            log.Start(q);

            log.ReportTalk(villager, "Villager"); // too early: still collecting
            Assert.IsFalse(log.IsReadyToHandIn(q, villager));
            Assert.AreEqual(0, log.Find(q).Progress[1]);

            bag.Add(material, 3);
            Assert.IsTrue(log.IsReadyToHandIn(q, villager));

            log.ReportTalk(villager, "Villager");
            Assert.IsTrue(log.IsCompleted(q));
        }

        [Test]
        public void FollowUpQuest_StartsWhenTheFirstCompletes()
        {
            QuestDefinition second = assets.Quest("Second", false, TestAssets.Obj.Kill(charger));
            QuestDefinition first = assets.Quest("First", false, second, TestAssets.Obj.Flag("Go"));
            log.Start(first);
            SetFlag("Go");
            Assert.IsTrue(log.IsCompleted(first));
            Assert.IsTrue(log.IsActive(second));
        }

        [Test]
        public void RewardsThatChangeTheBag_WhileCompleting_AreSafe()
        {
            // A's reward re-checks quests mid-completion; B needs those items.
            QuestDefinition a = assets.Quest("A", false, TestAssets.Obj.Flag("Go"));
            QuestDefinition b = assets.Quest("B", false, TestAssets.Obj.Collect(material, 2));
            log.QuestCompleted += quest => { if (quest == a) bag.Add(material, 2); };
            log.Start(a);
            log.Start(b);

            Assert.DoesNotThrow(() => SetFlag("Go"));
            Assert.IsTrue(log.IsCompleted(a));
            Assert.IsTrue(log.IsCompleted(b));
        }

        [Test]
        public void Changed_FiresOnProgress()
        {
            QuestDefinition q = assets.Quest("Q", false, TestAssets.Obj.Kill(charger, 5));
            log.Start(q);
            int fired = 0;
            log.Changed += () => fired++;
            log.ReportKill(charger);
            log.ReportKill(lobber); // no matching objective: no change
            Assert.AreEqual(1, fired);
        }

        // ---------- Save / load ----------

        [Test]
        public void Import_RestoresProgress_AndConvertsOldFileNameIds()
        {
            QuestDefinition q = assets.Quest("Quest_Kill", false, TestAssets.Obj.Kill(charger, 5));
            QuestDefinition done = assets.Quest("Quest_Done", false, TestAssets.Obj.Flag("x"));
            TestAssets.SetId(q, "guid-kill");
            TestAssets.SetId(done, "guid-done");

            var catalog = assets.Make<ContentCatalog>();
            var so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("quests");
            list.arraySize = 2;
            list.GetArrayElementAtIndex(0).objectReferenceValue = q;
            list.GetArrayElementAtIndex(1).objectReferenceValue = done;
            so.ApplyModifiedPropertiesWithoutUndo();

            var active = new List<QuestProgressEntry> { new QuestProgressEntry { QuestId = "guid-kill", Progress = new[] { 3 } } };
            var completed = new List<string> { "Quest_Done" }; // an old save that stored the file name

            log.Import(active, completed, catalog);
            Assert.AreEqual(3, log.Find(q).Progress[0]);
            Assert.IsTrue(log.IsCompleted(done));
        }

        // ---------- Dialogue ----------

        [Test]
        public void Dialogue_PicksTheFirstConversationWhoseConditionsPass()
        {
            QuestDefinition q = assets.Quest("Gather", true, TestAssets.Obj.Collect(material, 1), TestAssets.Obj.Talk(villager));
            var so = new SerializedObject(villager);
            SerializedProperty list = so.FindProperty("conversations");
            list.arraySize = 3;
            SetConversation(list.GetArrayElementAtIndex(0), "done", q, QuestCondition.Completed);
            SetConversation(list.GetArrayElementAtIndex(1), "hand-in", q, QuestCondition.ReadyToHandIn);
            SetConversation(list.GetArrayElementAtIndex(2), "fallback", null, QuestCondition.Any);
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual("fallback", villager.Pick(log, flags.Contains).Note);
            log.Start(q);
            bag.Add(material, 1);
            Assert.AreEqual("hand-in", villager.Pick(log, flags.Contains).Note);
            log.ReportTalk(villager, "Villager");
            Assert.AreEqual("done", villager.Pick(log, flags.Contains).Note);
        }

        private static void SetConversation(SerializedProperty c, string note, QuestDefinition quest, QuestCondition condition)
        {
            c.FindPropertyRelative("Note").stringValue = note;
            c.FindPropertyRelative("Quest").objectReferenceValue = quest;
            c.FindPropertyRelative("QuestIs").enumValueIndex = (int)condition;
            c.FindPropertyRelative("RequiresFlag").stringValue = "";
            c.FindPropertyRelative("UnlessFlag").stringValue = "";
        }

        [Test]
        public void DialogueScript_ParsesSpeakersCommentsAndLineBreaks()
        {
            var lines = new List<DialogueLine>();
            DialogueDefinition.ParseScript(
                "[Guard] Halt!\r\nWho goes there?\n# a note\n\n  [ Old Man ]  Hi\\nthere\n[Guard]\n", lines);

            Assert.AreEqual(3, lines.Count);
            Assert.AreEqual("Guard", lines[0].Speaker);
            Assert.AreEqual("Halt!", lines[0].Text);
            Assert.AreEqual("", lines[1].Speaker);
            Assert.AreEqual("Who goes there?", lines[1].Text);
            Assert.AreEqual("Old Man", lines[2].Speaker);
            Assert.AreEqual("Hi\nthere", lines[2].Text);
        }

        [Test]
        public void DialogueScript_SplitsExpressionFromSpeaker()
        {
            var lines = new List<DialogueLine>();
            DialogueDefinition.ParseScript("[Guard:angry] Halt!\n[ Old Man : sad ] Oh.\n[Guard] Fine.\nMe.", lines);

            Assert.AreEqual(4, lines.Count);
            Assert.AreEqual("Guard", lines[0].Speaker);
            Assert.AreEqual("angry", lines[0].Expression);
            Assert.AreEqual("Halt!", lines[0].Text);
            Assert.AreEqual("Old Man", lines[1].Speaker);
            Assert.AreEqual("sad", lines[1].Expression);
            Assert.AreEqual("", lines[2].Expression, "no colon = usual portrait");
            Assert.AreEqual("", lines[3].Speaker);
            Assert.AreEqual("", lines[3].Expression);
        }

        [Test]
        public void Speaker_PicksExpressionOrFallsBackToDefault()
        {
            var speaker = UnityEngine.ScriptableObject.CreateInstance<SpeakerDefinition>();
            var normal = UnityEngine.Sprite.Create(UnityEngine.Texture2D.whiteTexture, new UnityEngine.Rect(0, 0, 4, 4), UnityEngine.Vector2.zero);
            var angry = UnityEngine.Sprite.Create(UnityEngine.Texture2D.whiteTexture, new UnityEngine.Rect(0, 0, 2, 2), UnityEngine.Vector2.zero);
            try
            {
                speaker.EditorSetUp("Guard", "", normal);
                var so = new UnityEditor.SerializedObject(speaker);
                SerializedProperty list = so.FindProperty("expressions");
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).FindPropertyRelative("Name").stringValue = "Angry";
                list.GetArrayElementAtIndex(0).FindPropertyRelative("Portrait").objectReferenceValue = angry;
                so.ApplyModifiedPropertiesWithoutUndo();

                Assert.IsTrue(speaker.Matches("guard"), "tags ignore capitalisation");
                Assert.IsFalse(speaker.Matches("Guardian"));
                Assert.AreSame(angry, speaker.PortraitFor("angry"));
                Assert.AreSame(normal, speaker.PortraitFor(""));
                Assert.AreSame(normal, speaker.PortraitFor("confused"), "unknown expression = usual portrait");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(speaker);
                UnityEngine.Object.DestroyImmediate(normal);
                UnityEngine.Object.DestroyImmediate(angry);
            }
        }
    }
}
