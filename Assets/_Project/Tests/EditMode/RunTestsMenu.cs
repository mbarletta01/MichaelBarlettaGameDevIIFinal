using System.Collections.Generic;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>GarlicGame > Run Tests: all edit-mode tests, one-line summary + one error per failure.</summary>
    public static class RunTestsMenu
    {
        [MenuItem("GarlicGame/Run Tests", priority = 24)]
        public static void Run()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            var callbacks = new Callbacks(api);
            api.RegisterCallbacks(callbacks);
            var filter = new Filter { testMode = TestMode.EditMode, assemblyNames = new[] { "GarlicGame.Tests.EditMode" } };
            api.Execute(new ExecutionSettings(filter) { runSynchronously = true });
        }

        private const string PlayModeTests = "GarlicGame.Tests.PlayMode";
        private const string FuzzFixture = "GarlicGame.Tests.AttackLockupFuzzTests";

        /// <summary>Quick play-mode tests: every one but the fuzz, listed by name. Result in the Console.</summary>
        [MenuItem("GarlicGame/Run Play Mode Tests", priority = 25)]
        public static void RunPlayMode()
        {
            // By name: selecting the whole assembly also runs [Explicit] tests, i.e. the 5-minute fuzz.
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RetrieveTestList(TestMode.PlayMode, root =>
            {
                var names = new List<string>();
                CollectQuickTests(root, names);
                RunPlayModeTests(names.ToArray());
            });
        }

        /// <summary>The lockup fuzz: 5 min of random button mashing. Keep the Unity window in front.</summary>
        [MenuItem("GarlicGame/Run Lockup Fuzz (5 min)", priority = 26)]
        public static void RunFuzz() => RunPlayModeTests(new[] { FuzzFixture + ".RandomPlay_XAlwaysStartsAnAttack" });

        private static void CollectQuickTests(ITestAdaptor test, List<string> into)
        {
            if (test.HasChildren)
            {
                foreach (ITestAdaptor child in test.Children) CollectQuickTests(child, into);
                return;
            }
            if (test.FullName.StartsWith("GarlicGame.Tests.") && !test.FullName.StartsWith(FuzzFixture)) into.Add(test.FullName);
        }

        private static void RunPlayModeTests(string[] testNames)
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Callbacks(api));
            var filter = new Filter
            {
                testMode = TestMode.PlayMode,
                assemblyNames = new[] { PlayModeTests },
                testNames = testNames,
            };
            api.Execute(new ExecutionSettings(filter));
        }

        private class Callbacks : ICallbacks
        {
            private readonly TestRunnerApi api;
            public Callbacks(TestRunnerApi api) => this.api = api;

            public void RunStarted(ITestAdaptor testsToRun) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                string summary = $"[Tests] {result.PassCount} passed, {result.FailCount} failed, {result.SkipCount} skipped.";
                if (result.FailCount > 0) Debug.LogError(summary);
                else Debug.Log(summary);
                api.UnregisterCallbacks(this);
            }

            public void TestStarted(ITestAdaptor test) { }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (!result.HasChildren && result.TestStatus == TestStatus.Failed)
                    Debug.LogError($"[Tests] FAILED {result.Test.FullName}\n{result.Message}");
            }
        }
    }
}
