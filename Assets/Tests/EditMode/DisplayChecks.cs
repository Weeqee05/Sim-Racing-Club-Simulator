using NUnit.Framework;
using UnityEngine;

namespace Club
{
    public class DisplayChecks
    {
        [Test]
        public void WindowChoicesAreSortedUniqueAndFitTheCurrentMonitor()
        {
            var desktop=new Vector2Int(1920,1200);
            Resolution Mode(int w,int h)=>new Resolution {width=w,height=h};
            var modes=ClubDisplay.Choices(desktop,new[]{
                Mode(1920,1200),Mode(1680,1050),Mode(1280,720),Mode(1680,1050),
                Mode(2560,1080),Mode(1920,1440),Mode(1280,600),Mode(900,1100),Mode(0,0)
            });
            CollectionAssert.AreEqual(new Vector2Int[]{
                new(1280,720),new(1600,900),new(1680,1050),new(1920,1080),desktop
            },modes);
        }

        [Test]
        public void MissingDriverModesStillAllowWindowedAndDesktopSizes()
        {
            var desktop=new Vector2Int(1366,768);
            CollectionAssert.AreEqual(new[]{new Vector2Int(1280,720),desktop},
                ClubDisplay.Choices(desktop,null));
            CollectionAssert.AreEqual(new[]{new Vector2Int(1280,720)},
                ClubDisplay.Choices(Vector2Int.zero,new Resolution[0]));
        }

        [Test]
        public void FrameCapsTranslateUnlimitedAndRejectUnexpectedValues()
        {
            Assert.AreEqual(-1,ClubDisplay.TargetRate(0));
            foreach(int rate in new[]{60,100,120}) Assert.AreEqual(rate,ClubDisplay.TargetRate(rate));
            Assert.AreEqual(60,ClubDisplay.TargetRate(-12));
            Assert.AreEqual(60,ClubDisplay.TargetRate(9000));
        }

        [Test]
        public void ApplyAndReleaseLeaveEditorAndGameViewAlone()
        {
            var size=new Vector2Int(Screen.width,Screen.height);
            var mode=Screen.fullScreenMode;
            int sync=QualitySettings.vSyncCount,rate=Application.targetFrameRate;
            var asset=QualitySettings.renderPipeline;
            void Unchanged()
            {
                Assert.AreEqual(size,new Vector2Int(Screen.width,Screen.height));
                Assert.AreEqual(mode,Screen.fullScreenMode);
                Assert.AreEqual(sync,QualitySettings.vSyncCount);
                Assert.AreEqual(rate,Application.targetFrameRate);
                Assert.AreSame(asset,QualitySettings.renderPipeline);
            }
            var modes=ClubDisplay.Modes();
            CollectionAssert.Contains(modes,new Vector2Int(1280,720));
            CollectionAssert.Contains(modes,new Vector2Int(1920,1080));
            ClubDisplay.Apply(modes[0],false,0,100);
            Unchanged();
            ClubDisplay.Apply(modes[modes.Length-1],true,2,0);
            Unchanged();
            ClubDisplay.Release();
            ClubDisplay.Release();
            Unchanged();
        }
    }
}
