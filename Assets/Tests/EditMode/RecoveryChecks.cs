using System;
using System.IO;
using NUnit.Framework;

namespace Club.Tests
{
    public class RecoveryChecks
    {
        string slot;
        static readonly DateTime Epoch=new DateTime(2025,1,1,0,0,0,DateTimeKind.Utc);

        [SetUp]
        public void SetUp()
        {
            slot=Path.Combine(Path.GetTempPath(),"club-recovery-"+Guid.NewGuid().ToString("N")+".xml");
        }

        [TearDown]
        public void TearDown()
        {
            foreach(string suffix in new[]{"",".bak",".auto",".auto.bak"}) File.Delete(slot+suffix);
        }

        static ClubState OnDay(int day)
        {
            var state=ClubState.NewGame();
            while(state.Day<day) Assert.IsTrue(state.EndAdmissions() && state.StartNextDay());
            return state;
        }

        [Test]
        public void AutosaveOfNewGameLeavesBothManualFilesIntact()
        {
            SaveSlot.Store(slot,OnDay(4));
            SaveSlot.Store(slot,OnDay(5));
            var manual=File.ReadAllBytes(slot);
            var backup=File.ReadAllBytes(slot+".bak");
            ClubRecovery.Store(slot,OnDay(1));
            ClubRecovery.Store(slot,OnDay(2));
            CollectionAssert.AreEqual(manual,File.ReadAllBytes(slot));
            CollectionAssert.AreEqual(backup,File.ReadAllBytes(slot+".bak"));
            Assert.AreEqual(1,SaveSlot.Load(slot+".auto.bak").Day);
            Assert.AreEqual(2,SaveSlot.Load(slot+".auto").Day);
        }

        [Test]
        public void NewestValidGenerationWinsWithManualPriorityOnTies()
        {
            SaveSlot.Store(slot,OnDay(4));
            SaveSlot.Store(slot,OnDay(5));
            ClubRecovery.Store(slot,OnDay(1));
            ClubRecovery.Store(slot,OnDay(2));
            foreach(string suffix in new[]{"",".bak",".auto",".auto.bak"})
                File.SetLastWriteTimeUtc(slot+suffix,Epoch);
            Assert.AreEqual(5,ClubRecovery.Resume(slot).Day);
            File.SetLastWriteTimeUtc(slot+".auto",Epoch.AddMinutes(1));
            Assert.AreEqual(2,ClubRecovery.Resume(slot).Day);
            File.SetLastWriteTimeUtc(slot+".bak",Epoch.AddMinutes(2));
            Assert.AreEqual(4,ClubRecovery.Resume(slot).Day);
            File.SetLastWriteTimeUtc(slot+".auto.bak",Epoch.AddMinutes(3));
            Assert.AreEqual(1,ClubRecovery.Resume(slot).Day);
        }

        [Test]
        public void CorruptFilesStillRequireConfirmationAndFallbackIsReadOnly()
        {
            Assert.IsFalse(ClubRecovery.HasAny(slot));
            Assert.IsFalse(ClubRecovery.Available(slot));
            SaveSlot.Store(slot+".auto.bak",OnDay(3));
            Assert.IsTrue(ClubRecovery.HasAny(slot));
            File.WriteAllText(slot,"<truncated");
            File.WriteAllText(slot+".auto","<ClubState><version>1</version><money>42</money></ClubState>");
            Assert.IsTrue(ClubRecovery.Available(slot));
            Assert.AreEqual(3,ClubRecovery.Resume(slot).Day);
            Assert.AreEqual("<truncated",File.ReadAllText(slot));
            File.Delete(slot+".auto.bak");
            Assert.IsTrue(ClubRecovery.HasAny(slot));
            Assert.IsFalse(ClubRecovery.Available(slot));
            Assert.Throws<InvalidDataException>(()=>ClubRecovery.Resume(slot));
        }

        [Test]
        public void FailedAutosaveIsReportedAndDoesNotRotateGenerations()
        {
            ClubRecovery.Store(slot,OnDay(1));
            ClubRecovery.Store(slot,OnDay(2));
            var bad=OnDay(3);
            bad.money++;
            Assert.Throws<InvalidDataException>(()=>ClubRecovery.Store(slot,bad));
            Assert.AreEqual(1,SaveSlot.Load(slot+".auto.bak").Day);
            Assert.AreEqual(2,SaveSlot.Load(slot+".auto").Day);
            Assert.IsFalse(File.Exists(slot));
        }
    }
}
