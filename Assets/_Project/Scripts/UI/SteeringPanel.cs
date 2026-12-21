using Beatitude.Gameplay.Input;
using Beatitude.Systems.Save;
using Beatitude.Systems.Settings;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    /// <summary>The two tilt sensors share one choice. Touch has its own response.</summary>
    internal sealed class SteeringPanel
    {
        private readonly InputRouter _input;
        private readonly SensorSettings _sensors;
        private readonly ISaveService _save;
        private readonly ISettingsService _settings;
        private readonly Slider _sensitivity, _zone;
        private readonly Button _choice;
        private readonly Label _description;

        public SteeringPanel(VisualElement shell, InputRouter input, SensorSettings sensors,
            ISaveService save, ISettingsService settings)
        {
            _input = input;
            _sensors = sensors;
            _save = save;
            _settings = settings;
            _choice = shell.Q<Button>("steering-profile");
            _description = shell.Q<Label>("steering-guide");
            _sensitivity = shell.Q<Slider>("sensitivity");
            _zone = shell.Q<Slider>("dead-zone");
            _choice.clicked += ChangeProfile;
            _zone.RegisterValueChangedCallback(evt =>
            {
                _sensors.DeadZone = evt.newValue;
                _save.CurrentData.Settings.DeadZone = evt.newValue;
                _zone.label = $"Tilt dead zone  {evt.newValue:P0}";
            });
            _sensitivity.RegisterValueChangedCallback(evt =>
            {
                _settings.GyroSensitivity = evt.newValue;
                _sensitivity.label = $"Sensitivity  {evt.newValue:0.0}×";
            });
        }

        private bool Tilt => _input.ActiveProvider is GyroscopeInputProvider ||
            _input.ActiveProvider is AccelerometerInputProvider;
        private bool Touch => _input.ActiveProvider is TouchJoystickInputProvider;
        private SteeringProfile Current => Touch ? _sensors.TouchProfile : _sensors.TiltProfile;

        private void ChangeProfile()
        {
            var next = Current switch
            {
                SteeringProfile.Classic => SteeringProfile.Precision,
                SteeringProfile.Precision => SteeringProfile.ShortReach,
                _ => SteeringProfile.Classic
            };
            if (Touch) _sensors.TouchProfile = _save.CurrentData.Settings.TouchProfile = next;
            else if (Tilt) _sensors.TiltProfile = _save.CurrentData.Settings.TiltProfile = next;
            Refresh();
        }

        public void Refresh()
        {
            _sensitivity.SetValueWithoutNotify(_settings.GyroSensitivity);
            _sensitivity.label = $"Sensitivity  {_settings.GyroSensitivity:0.0}×";
            _zone.EnableInClassList("hidden", !Tilt);
            _zone.SetValueWithoutNotify(_sensors.DeadZone);
            _zone.label = $"Tilt dead zone  {_sensors.DeadZone:P0}";
            _choice.EnableInClassList("hidden", !Tilt && !Touch);
            _description.EnableInClassList("hidden", !Tilt && !Touch);
            if (!Tilt && !Touch) return;
            string family = Touch ? "Touch" : "Tilt";
            switch (Current)
            {
                case SteeringProfile.Precision:
                    _choice.text = family + "   ·   Precision";
                    _description.text = "Small movements steer more gently. Use the full range for fast turns.";
                    break;
                case SteeringProfile.ShortReach:
                    _choice.text = family + "   ·   Short reach";
                    _description.text = Touch ? "Steer fully with a shorter thumb drag." : "Steer fully with less tilt.";
                    break;
                default:
                    _choice.text = family + "   ·   Classic";
                    _description.text = "Tap to try Precision or Short reach. Touch and tilt remember separate choices.";
                    break;
            }
        }
    }
}
