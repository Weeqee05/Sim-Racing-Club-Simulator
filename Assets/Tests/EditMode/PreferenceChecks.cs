using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Club.Tests
{
    public sealed class PreferenceChecks
    {
        string file;
        static readonly Vector2Int[] Modes={new Vector2Int(1280,720),new Vector2Int(1920,1080)};

        [SetUp] public void CreatePath() => file=Path.Combine(Path.GetTempPath(),"club-"+Guid.NewGuid().ToString("N")+".json");

        [TearDown]
        public void Clean()
        {
            File.Delete(file);
            File.Delete(file+".bak");
        }

        [Test]
        public void RecommendedDefaultsAndBadValuesNeverReplaceTheLastGoodFile()
        {
            var p=ClubPreferences.Read(file,Modes);
            Assert.AreEqual(120,p.fps);
            Assert.AreEqual(Modes[1],p.Size);
            Assert.AreEqual(2,p.quality);
            p.Save(file);
            p.fps=35;
            Assert.Throws<InvalidDataException>(()=>p.Save(file));
            p.fps=0;
            p.sensitivity=201;
            Assert.Throws<InvalidDataException>(()=>p.Save(file));
            p.sensitivity=100;
            p.music=-1;
            Assert.Throws<InvalidDataException>(()=>p.Save(file));
            Assert.AreEqual(120,ClubPreferences.Read(file,Modes).fps);
        }

        [Test]
        public void CorruptionRecoversThePreviousSettingsAndMissingMonitorUsesSafeWindow()
        {
            var p=new ClubPreferences(0,61,130,Modes[1],true,1,100);
            p.Save(file);
            p.fps=0;
            p.Save(file);
            Assert.AreEqual(0,ClubPreferences.Read(file,Modes).fps);
            File.WriteAllText(file,"{");
            var restored=ClubPreferences.Read(file,new[]{Modes[0]});
            Assert.AreEqual(100,restored.fps);
            Assert.AreEqual(61,restored.effects);
            Assert.AreEqual(130,restored.sensitivity);
            Assert.AreEqual(Modes[0],restored.Size);
            Assert.IsFalse(restored.fullscreen);
        }
    }
}
