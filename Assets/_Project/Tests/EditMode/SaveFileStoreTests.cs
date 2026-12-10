using System.IO;
using GarlicGame.Systems;
using NUnit.Framework;
using UnityEngine;

namespace GarlicGame.Tests
{
    /// <summary>Save files: swap-in writes, backup kept, backup used when the main file is broken.</summary>
    public class SaveFileStoreTests
    {
        private string folder;
        private string path;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "GarlicSaveTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }

        private static SaveData Parse(string text) => JsonUtility.FromJson<SaveData>(text);
        private static string Json(int coins) => JsonUtility.ToJson(new SaveData { Coins = coins });

        [Test]
        public void FirstWrite_NoBackupNoTemp()
        {
            SaveFileStore.Write(path, Json(1));
            Assert.IsTrue(File.Exists(path));
            Assert.IsFalse(File.Exists(SaveFileStore.BackupPathOf(path)));
            Assert.IsFalse(File.Exists(SaveFileStore.TempPathOf(path)));
        }

        [Test]
        public void SecondWrite_KeepsPreviousAsBackup()
        {
            SaveFileStore.Write(path, Json(1));
            SaveFileStore.Write(path, Json(2));
            Assert.AreEqual(2, Parse(File.ReadAllText(path)).Coins);
            Assert.AreEqual(1, Parse(File.ReadAllText(SaveFileStore.BackupPathOf(path))).Coins);
        }

        [Test]
        public void Read_GoodMainFile_NoBackupUsed()
        {
            SaveFileStore.Write(path, Json(1));
            SaveFileStore.Write(path, Json(2));
            SaveData data = SaveFileStore.Read(path, Parse, out bool usedBackup, out _);
            Assert.AreEqual(2, data.Coins);
            Assert.IsFalse(usedBackup);
        }

        [Test]
        public void Read_BrokenMainFile_FallsBackToBackup()
        {
            SaveFileStore.Write(path, Json(1));
            SaveFileStore.Write(path, Json(2));
            File.WriteAllText(path, "{ not json");
            SaveData data = SaveFileStore.Read(path, Parse, out bool usedBackup, out string error);
            Assert.AreEqual(1, data.Coins);
            Assert.IsTrue(usedBackup);
            Assert.IsNotNull(error);
        }

        [Test]
        public void Read_EmptyMainFile_FallsBackToBackup()
        {
            SaveFileStore.Write(path, Json(1));
            SaveFileStore.Write(path, Json(2));
            File.WriteAllText(path, "");
            SaveData data = SaveFileStore.Read(path, Parse, out bool usedBackup, out _);
            Assert.AreEqual(1, data.Coins);
            Assert.IsTrue(usedBackup);
        }

        [Test]
        public void Read_MissingMainButBackup_UsesBackup()
        {
            SaveFileStore.Write(path, Json(1));
            SaveFileStore.Write(path, Json(2));
            File.Delete(path);
            Assert.IsTrue(SaveFileStore.Exists(path));
            Assert.AreEqual(1, SaveFileStore.Read(path, Parse, out _, out _).Coins);
        }

        [Test]
        public void Read_BothBroken_ReturnsNull()
        {
            File.WriteAllText(path, "{ nope");
            File.WriteAllText(SaveFileStore.BackupPathOf(path), "{ nope");
            Assert.IsNull(SaveFileStore.Read(path, Parse, out bool usedBackup, out string error));
            Assert.IsFalse(usedBackup);
            Assert.IsNotNull(error);
        }

        [Test]
        public void StrayTempFile_DoesNotBlockWrite()
        {
            File.WriteAllText(SaveFileStore.TempPathOf(path), "half written");
            SaveFileStore.Write(path, Json(3));
            Assert.AreEqual(3, Parse(File.ReadAllText(path)).Coins);
        }

        [Test]
        public void Delete_RemovesEverything()
        {
            SaveFileStore.Write(path, Json(1));
            SaveFileStore.Write(path, Json(2));
            SaveFileStore.Delete(path);
            Assert.IsFalse(SaveFileStore.Exists(path));
        }
    }
}
