using Beatitude.Gameplay.Input;
using Beatitude.Systems.Save;
using Beatitude.Systems.Settings;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    /// <summary>The two tilt sensors share one choice. Touch has its own response.</summary>
    internal sealed class SteeringPanel
    {
        private readonly JourneyLanguage _words;
        private readonly InputRouter _input;
        private readonly SensorSettings _sensors;
        private readonly ISaveService _save;
        private readonly ISettingsService _settings;
        private readonly Slider _sensitivity, _zone;
        private readonly Button _choice;
        private readonly Label _description;

        public SteeringPanel(VisualElement shell, InputRouter input, SensorSettings sensors,
            ISaveService save, ISettingsService settings, JourneyLanguage words)
        {
            _words = words;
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
                _zone.label = $"{_words["deadZone"]}  {evt.newValue:P0}";
            });
            _sensitivity.RegisterValueChangedCallback(evt =>
            {
                _settings.GyroSensitivity = evt.newValue;
                _sensitivity.label = $"{_words["sensitivity"]}  {evt.newValue:0.0}×";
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
            _sensitivity.label = $"{_words["sensitivity"]}  {_settings.GyroSensitivity:0.0}×";
            _zone.EnableInClassList("hidden", !Tilt);
            _zone.SetValueWithoutNotify(_sensors.DeadZone);
            _zone.label = $"{_words["deadZone"]}  {_sensors.DeadZone:P0}";
            _choice.EnableInClassList("hidden", !Tilt && !Touch);
            _description.EnableInClassList("hidden", !Tilt && !Touch);
            if (!Tilt && !Touch) return;
            string family = Touch ? _words["touch"] : _words["tilt"];
            switch (Current)
            {
                case SteeringProfile.Precision:
                    _choice.text = family + "   ·   " + _words["precision"];
                    _description.text = _words["preciseHelp"];
                    break;
                case SteeringProfile.ShortReach:
                    _choice.text = family + "   ·   " + _words["shortReach"];
                    _description.text = Touch ? _words["shortTouch"] : _words["shortTilt"];
                    break;
                default:
                    _choice.text = family + "   ·   " + _words["classic"];
                    _description.text = _words["classicHelp"];
                    break;
            }
        }
    }
}
