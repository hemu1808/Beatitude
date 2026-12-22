using Beatitude.Systems.Localization;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    internal sealed class JourneyLanguage
    {
        private readonly ILocalizationService _service;
        private string _applied;

        public JourneyLanguage(ILocalizationService service) => _service = service;
        public string this[string key] => _service.GetLocalizedString("journey." + key);
        public string Format(string key, params object[] args) => _service.GetLocalizedString("journey." + key, args);
        public string Next => _applied == "en" ? "es" : _applied == "es" ? "fr" : "en";

        public void Apply(VisualElement root, string saved)
        {
            string locale = saved == "es" || saved == "fr" ? saved : "en";
            if (_applied == locale && _service.CurrentLocale == locale) return;
            _service.SetLocale(locale);
            _applied = locale;
            root.Q<Button>("menu-controls").text = this["menu-controls"];
            root.Q<Button>("challenges").text = this["challenges"];
            root.Q<Button>("path").text = this["path"];
            root.Q<Button>("pause").text = this["pause"];
            root.Q<Label>("paused").text = this["paused"];
            root.Q<Button>("resume").text = this["resume"];
            root.Q<Button>("practice-retry").text = this["practice-retry"];
            root.Q<Button>("restart").text = this["restart"];
            root.Q<Button>("leave").text = this["leave"];
            root.Q<Label>("live").text = this["live"];
            root.Q<Label>("ghostGuide").text = this["ghostGuide"];
            root.Q<Label>("voidGuide").text = this["voidGuide"];
            root.Q<Label>("routeGuide").text = this["routeGuide"];
            root.Q<Label>("reached").text = this["reached"];
            root.Q<Button>("review-result").text = this["review-result"];
            root.Q<Button>("language").text = this["language"];
            root.Q<Button>("pause-controls").text = this["menu-controls"];
            root.Q<Label>("controlsHeading").text = this["menu-controls"];
            root.Q<Button>("home").text = this["leave"];
            root.Q<Button>("cancel-journey").text = this["leave"];
            root.Q<Toggle>("haptics").label = this["haptics"];
            root.Q<Toggle>("larger-text").label = this["larger-text"];
            root.Q<Toggle>("high-contrast").label = this["high-contrast"];
            root.Q<Toggle>("reduce-motion").label = this["reduce-motion"];
            root.Q<Toggle>("show-ghost").label = this["show-ghost"];
            root.Q<Toggle>("show-full-void").label = this["show-full-void"];
            root.Q<Toggle>("hint-via-crystals").label = this["hint-via-crystals"];
            root.Q<Toggle>("diagnostics").label = this["diagnostics"];
        }
    }
}
