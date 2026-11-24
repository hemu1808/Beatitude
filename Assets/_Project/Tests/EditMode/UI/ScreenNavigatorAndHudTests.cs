using System.Threading.Tasks;
using Beatitude.Audio;
using Beatitude.Gameplay.Input;
using Beatitude.Infrastructure.Events;
using Beatitude.Infrastructure.Stubs;
using Beatitude.UI;
using Beatitude.UI.Screens;
using NUnit.Framework;
using UnityEngine;

namespace Beatitude.Tests.EditMode.UI
{
    /// <summary>
    /// EditMode unit tests for ScreenNavigator stack operations, GameplayHUDScreen auto-hide behavior,
    /// and CalibrationScreen 3-step gyroscope calibration flow.
    /// </summary>
    [TestFixture]
    public sealed class ScreenNavigatorAndHudTests
    {
        [Test]
        public async Task ScreenNavigator_PushPopReplace_ManagesVisibilityAndAudio()
        {
            using var audio = new FMODAudioService();
            var mainMenu = new MainMenuScreen();
            var settings = new SettingsScreen(new StubSettingsService());
            var pause = new PauseScreen();

            var navigator = new ScreenNavigator(new IScreen[] { mainMenu, settings, pause }, audio);

            await navigator.PushAsync<MainMenuScreen>();
            Assert.AreSame(mainMenu, navigator.CurrentScreen);
            Assert.IsTrue(mainMenu.IsVisible);
            Assert.IsFalse(navigator.CanGoBack);

            await navigator.PushAsync<SettingsScreen>();
            Assert.AreSame(settings, navigator.CurrentScreen);
            Assert.IsFalse(mainMenu.IsVisible); // Paused
            Assert.IsTrue(settings.IsVisible);
            Assert.IsTrue(navigator.CanGoBack);

            await navigator.PopAsync();
            Assert.AreSame(mainMenu, navigator.CurrentScreen);
            Assert.IsTrue(mainMenu.IsVisible); // Resumed

            await navigator.ReplaceAsync<PauseScreen>();
            Assert.AreSame(pause, navigator.CurrentScreen);
            Assert.AreEqual(1, navigator.StackDepth);
        }

        [Test]
        public async Task GameplayHUDScreen_AutoHidesWhenMovingAndFadesInWhenStationary()
        {
            using var hud = new GameplayHUDScreen();
            await hud.OnEnterAsync();

            Assert.AreEqual(1.0f, hud.CanvasGroupAlpha, 0.001f);

            // Simulate player rolling fast -> HUD fades out while movement events keep arriving
            for (int i = 0; i < 10; i++)
            {
                hud.OnPlayerPositionChanged(new PlayerPositionChangedEvent { Velocity = 3.5f });
                hud.Step(0.1f);
            }

            Assert.Less(hud.CanvasGroupAlpha, 0.2f);

            // Simulate player stopping -> after 0.6s delay, HUD fades back in to 1.0
            for (int i = 0; i < 20; i++)
            {
                hud.Step(0.1f);
            }

            Assert.AreEqual(1.0f, hud.CanvasGroupAlpha, 0.01f);

            // Collectible pickup illuminates glyph
            hud.OnCollectiblePickedUp(new CollectiblePickedUpEvent { CollectibleId = "orb_1" });
            Assert.AreEqual(1, hud.IlluminatedGlyphs);
        }

        [Test]
        public async Task CalibrationScreen_CompletesThreeStepCalibrationWorkflow()
        {
            var calibrator = new GyroCalibrator(requiredSamples: 3);
            var screen = new CalibrationScreen(calibrator);

            await screen.OnEnterAsync();
            Assert.AreEqual(CalibrationScreen.CalibrationPhase.HoldDeviceGuide, screen.CurrentPhase);

            // Step 1 -> Step 2
            screen.BeginSampling();
            Assert.AreEqual(CalibrationScreen.CalibrationPhase.SamplingCountdown, screen.CurrentPhase);

            // Feed 3 attitude samples -> automatically finishes calibration and advances to Step 3
            var refRot = Quaternion.Euler(15f, 0f, 5f);
            screen.SubmitAttitudeSample(refRot);
            screen.SubmitAttitudeSample(refRot);
            Assert.AreEqual(CalibrationScreen.CalibrationPhase.SamplingCountdown, screen.CurrentPhase);

            screen.SubmitAttitudeSample(refRot);
            Assert.AreEqual(CalibrationScreen.CalibrationPhase.Confirmed, screen.CurrentPhase);
            Assert.IsTrue(calibrator.IsCalibrated);
        }
    }
}
