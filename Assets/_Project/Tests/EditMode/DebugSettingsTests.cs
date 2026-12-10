using GarlicGame.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>GameLog categories: public builds drop the busy ones unless switched on.</summary>
    public class DebugSettingsTests
    {
        [Test]
        public void NoAsset_PublicBuild_BusyCategoriesOff()
        {
            Assert.IsFalse(DebugSettings.DefaultOn(LogCategory.Hits, publicBuild: true));
            Assert.IsFalse(DebugSettings.DefaultOn(LogCategory.Timing, publicBuild: true));
            Assert.IsFalse(DebugSettings.DefaultOn(LogCategory.Sound, publicBuild: true));
            Assert.IsTrue(DebugSettings.DefaultOn(LogCategory.State, publicBuild: true));
            Assert.IsTrue(DebugSettings.DefaultOn(LogCategory.World, publicBuild: true));
        }

        [Test]
        public void NoAsset_EditorAndInternal_AllOn()
        {
            foreach (LogCategory c in System.Enum.GetValues(typeof(LogCategory)))
                Assert.IsTrue(DebugSettings.DefaultOn(c, publicBuild: false), c.ToString());
        }

        [Test]
        public void Asset_PublicSwitchNeedsTheNormalSwitchToo()
        {
            var settings = ScriptableObject.CreateInstance<DebugSettings>();
            var so = new SerializedObject(settings);
            so.FindProperty("logHits").boolValue = true;
            so.FindProperty("publicLogHits").boolValue = false;
            so.FindProperty("logHealth").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.IsTrue(settings.IsOn(LogCategory.Hits, publicBuild: false));
            Assert.IsFalse(settings.IsOn(LogCategory.Hits, publicBuild: true), "busy: off in public builds");
            Assert.IsFalse(settings.IsOn(LogCategory.Health, publicBuild: true), "off everywhere stays off");

            so.FindProperty("publicLogHits").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(settings.IsOn(LogCategory.Hits, publicBuild: true));
        }
    }
}
