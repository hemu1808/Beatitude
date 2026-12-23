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
        public bool Applied => _applied != null;
        public string Next => _applied == "en" ? "es" : _applied == "es" ? "fr" : "en";

        public string Error(string message)
        {
            if (message == null) return "";
            if (message.StartsWith("Server declined the request", System.StringComparison.Ordinal))
                return this["rejectedError"] + (message.Contains("(") ? " " + message.Substring(message.IndexOf('(')) : "");
            return message switch
            {
                "This journey was saved by a newer version of Beatitude. Update the game to continue." => this["loadFuture"],
                "Your saved journey could not be opened. Check that your storage is available, then retry." => this["loadFail"],
                "Enter a trusted HTTPS server address." => this["addressError"],
                "Create a key or paste a 64-character private key." => this["keyError"],
                "The save changed or the race ended. Refresh and try again." => this["endedError"],
                "This journey exceeds the server’s 512 KB transfer limit. Keep the local copy until a larger backup is supported." => this["sizeError"],
                "Server declined the request." => this["rejectedError"],
                "This server has no replay verifier." => this["verifyOff"],
                "The replay could not be verified." => this["verifyInvalid"],
                "Finish this maze in under three minutes without hints." => this["postHint"],
                "No fixed-step recording." => this["verifyInvalid"],
                _ => this["connectionFail"]
            };
        }

        public void Apply(VisualElement root, string saved)
        {
            string locale = saved == "es" || saved == "fr" ? saved : "en";
            if (_applied == locale && _service.CurrentLocale == locale) return;
            _service.SetLocale(locale);
            _applied = locale;
            root.Q<Label>("caption-challenges").text = this["panel-caption-challenges"];
            root.Q<Button>("open-online").text = this["panel-open-online"];
            root.Q<Button>("sun-vault").text = this["panel-sun-vault"];
            root.Q<Button>("garden-duet").text = this["panel-garden-duet"];
            root.Q<Button>("reed-court").text = this["panel-reed-court"];
            root.Q<Button>("bell-garden").text = this["panel-bell-garden"];
            root.Q<Button>("prism-stair").text = this["panel-prism-stair"];
            root.Q<Button>("eclipse-well").text = this["panel-eclipse-well"];
            root.Q<Button>("sky-loom").text = this["panel-sky-loom"];
            root.Q<Button>("workshop").text = this["panel-workshop"];
            root.Q<Label>("caption-create-a-maze-or-enter").text = this["panel-caption-create-a-maze-or-enter"];
            root.Q<Button>("copy-challenge").text = this["panel-copy-challenge"];
            root.Q<Button>("watch-run").text = this["panel-watch-run"];
            root.Q<Button>("cycle-biome").text = this["panel-cycle-biome"];
            root.Q<Button>("cycle-size").text = this["panel-cycle-size"];
            root.Q<Button>("shuffle").text = this["panel-shuffle"];
            root.Q<Label>("recent-title").text = this["panel-recent-title"];
            root.Q<Label>("sample-title").text = this["panel-sample-title"];
            root.Q<Button>("close-challenges").text = this["panel-close-challenges"];
            root.Q<Button>("play-challenge").text = this["panel-play-challenge"];
            root.Q<Label>("caption-run-review").text = this["panel-caption-run-review"];
            root.Q<Button>("review-jump").text = this["panel-review-jump"];
            root.Q<Button>("review-next").text = this["panel-review-next"];
            root.Q<Button>("review-toggle").text = this["panel-review-toggle"];
            root.Q<Button>("review-back").text = this["panel-review-back"];
            root.Q<Label>("caption-weekly-race").text = this["panel-caption-weekly-race"];
            root.Q<Button>("weekly-play").text = this["panel-weekly-play"];
            root.Q<Label>("caption-online-play").text = this["panel-caption-online-play"];
            root.Q<Label>("caption-use-a-trusted-beatitud").text = this["panel-caption-use-a-trusted-beatitud"];
            root.Q<Label>("caption-casual-rankings-show-p").text = this["panel-caption-casual-rankings-show-p"];
            root.Q<Button>("weekly-list").text = this["panel-weekly-list"];
            root.Q<Button>("board-list").text = this["panel-board-list"];
            root.Q<Button>("verified-list").text = this["panel-verified-list"];
            root.Q<Label>("caption-private-key").text = this["panel-caption-private-key"];
            root.Q<Label>("caption-needed-to-post-or-tran").text = this["panel-caption-needed-to-post-or-tran"];
            root.Q<Button>("new-key").text = this["panel-new-key"];
            root.Q<Button>("copy-key").text = this["panel-copy-key"];
            root.Q<Label>("caption-share-your-last-run").text = this["panel-caption-share-your-last-run"];
            root.Q<Label>("verify-note").text = this["panel-verify-note"];
            root.Q<Button>("post-verified").text = this["panel-post-verified"];
            root.Q<Button>("post-board").text = this["panel-post-board"];
            root.Q<Button>("post-week").text = this["panel-post-week"];
            root.Q<Label>("caption-cloud-save").text = this["panel-caption-cloud-save"];
            root.Q<Label>("caption-transfer-progress-unlo").text = this["panel-caption-transfer-progress-unlo"];
            root.Q<Button>("inspect-save").text = this["panel-inspect-save"];
            root.Q<Button>("push-save").text = this["panel-push-save"];
            root.Q<Button>("pull-save").text = this["panel-pull-save"];
            root.Q<Button>("online-back").text = this["panel-online-back"];
            root.Q<Label>("caption-your-journey").text = this["panel-caption-your-journey"];
            root.Q<Label>("caption-drag-to-turn-or-tap-an").text = this["panel-caption-drag-to-turn-or-tap-an"];
            root.Q<Button>("open-music").text = this["panel-open-music"];
            root.Q<Label>("caption-eight-beats").text = this["panel-caption-eight-beats"];
            root.Q<Button>("encore-theme").text = this["panel-encore-theme"];
            root.Q<Button>("finale-theme").text = this["panel-finale-theme"];
            root.Q<Button>("island-theme").text = this["panel-island-theme"];
            root.Q<Button>("undo-music").text = this["panel-undo-music"];
            root.Q<Button>("clear-music").text = this["panel-clear-music"];
            root.Q<Label>("atlas-error").text = this["panel-atlas-error"];
            root.Q<Button>("close-map").text = this["panel-close-map"];
            root.Q<Label>("caption-journey-unavailable").text = this["panel-caption-journey-unavailable"];
            root.Q<Button>("retry-load").text = this["panel-retry-load"];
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
            root.Q<Button>("recovery-language").text = this["language"];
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
