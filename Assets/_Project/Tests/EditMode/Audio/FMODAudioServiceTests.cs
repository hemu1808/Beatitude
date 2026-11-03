using Beatitude.Audio;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.Audio
{
    /// <summary>
    /// EditMode unit tests for FMODAudioService parameter tracking, clamping, and event history.
    /// </summary>
    [TestFixture]
    public sealed class FMODAudioServiceTests
    {
        private FMODAudioService _service;

        [SetUp]
        public void SetUp()
        {
            _service = new FMODAudioService();
        }

        [TearDown]
        public void TearDown()
        {
            _service.Dispose();
        }

        [Test]
        public void PlayOneShot_RecordsEventInHistory()
        {
            _service.PlayOneShot(AudioEvents.Collect_Orb);
            _service.PlayOneShot(AudioEvents.World_WallHit, 2f, 3f, 0f);

            Assert.AreEqual(2, _service.PlayedEventsHistory.Count);
            Assert.AreEqual(AudioEvents.Collect_Orb, _service.PlayedEventsHistory[0]);
            Assert.AreEqual(AudioEvents.World_WallHit, _service.PlayedEventsHistory[1]);
        }

        [Test]
        public void SetMusicParameters_ClampsToValidRanges()
        {
            _service.SetMusicTension(1.8f);
            _service.SetMusicProgress(-0.5f);
            _service.SetMusicSpeed(0.65f);
            _service.SetBiome(3);

            Assert.AreEqual(1.0f, _service.GetGlobalParameter(AudioEvents.Param_Tension), 0.001f);
            Assert.AreEqual(0.0f, _service.GetGlobalParameter(AudioEvents.Param_Progress), 0.001f);
            Assert.AreEqual(0.65f, _service.GetGlobalParameter(AudioEvents.Param_Speed), 0.001f);
            Assert.AreEqual(3.0f, _service.GetGlobalParameter(AudioEvents.Param_Biome), 0.001f);
        }

        [Test]
        public void SetVolumes_ClampsBetweenZeroAndOne()
        {
            _service.SetMasterVolume(1.5f);
            _service.SetMusicVolume(-0.2f);
            _service.SetSfxVolume(0.45f);

            Assert.AreEqual(1.0f, _service.MasterVolume, 0.001f);
            Assert.AreEqual(0.0f, _service.MusicVolume, 0.001f);
            Assert.AreEqual(0.45f, _service.SfxVolume, 0.001f);
        }

        [Test]
        public void Dispose_PreventsSubsequentPlayback()
        {
            _service.Dispose();
            _service.PlayOneShot(AudioEvents.Level_Complete);

            Assert.AreEqual(0, _service.PlayedEventsHistory.Count);
        }
    }
}
