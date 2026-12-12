using Chhalawa.Save;
using NUnit.Framework;
using UnityEngine;

namespace Chhalawa.Tests
{
    public class SaveSystemTests
    {
        SaveSystem _save;

        [SetUp]
        public void SetUp()
        {
            _save = new SaveSystem();
            _save.Initialise();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i <= SaveSystem.ManualSlots; i++)
            {
                if (System.IO.File.Exists(_save.SlotPath(i))) System.IO.File.Delete(_save.SlotPath(i));
            }
        }

        [Test]
        public void RoundTrip_PreservesChapterAndWarmth()
        {
            var data = new SaveData { Chapter = ChapterId.Ch03, Warmth = 41.5f, ZoneId = "Ch03_Temple" };

            Assert.IsTrue(_save.Save(1, data));
            var loaded = _save.Load(1);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(ChapterId.Ch03, loaded.Chapter);
            Assert.AreEqual(41.5f, loaded.Warmth, 0.01f);
            Assert.AreEqual("Ch03_Temple", loaded.ZoneId);
        }

        [Test]
        public void CorruptPrimary_FallsBackToBackup()
        {
            var data = new SaveData { Chapter = ChapterId.Ch02, Warmth = 80f };
            _save.Save(2, data);
            _save.Save(2, new SaveData { Chapter = ChapterId.Ch04, Warmth = 30f });

            System.IO.File.WriteAllText(_save.SlotPath(2), "{ this is not json");

            var fresh = new SaveSystem();
            fresh.Initialise();
            var recovered = fresh.Load(2);

            Assert.IsNotNull(recovered, "Backup recovery failed.");
            Assert.AreEqual(ChapterId.Ch02, recovered.Chapter);
        }

        [Test]
        public void ExportImport_KeepsEvidence()
        {
            var data = new SaveData();
            data.EvidenceIds.Add("EV_SLIPPER");
            data.EvidenceIds.Add("EV_CASSETTE");

            string path = System.IO.Path.Combine(Application.persistentDataPath, "export_test.json");
            Assert.IsTrue(_save.Export(data, path));

            var imported = _save.Import(path, 3);
            Assert.IsNotNull(imported);
            Assert.AreEqual(2, imported.EvidenceIds.Count);

            System.IO.File.Delete(path);
        }
    }
}
