using Beatitude.Audio;
using Beatitude.Systems.Save;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    /// <summary>The map doubles as an instrument. A dot is a rest. An empty pattern restores the original score.</summary>
    internal sealed class IslandMusicBox
    {
        private static readonly string[] Keys = { "·", "Do", "Re", "Mi", "Sol", "La" };
        private readonly ISaveService _save;
        private readonly SanctuaryChimes _sound;
        private readonly Button _open, _theme, _finale;
        private readonly VisualElement _panel;
        private readonly ScrollView _scroll;
        private readonly Label _caption;
        private readonly Button[] _steps = new Button[8];
        private int _world, _lit = -1;
        private string _original;
        public bool IsOpen { get; private set; }

        private readonly JourneyLanguage _words;

        public IslandMusicBox(VisualElement root, JourneyLanguage words, ISaveService save, SanctuaryChimes sound)
        {
            _words = words;
            _save = save;
            _sound = sound;
            _open = root.Q<Button>("open-music");
            _panel = root.Q("music-box");
            _scroll = root.Q<ScrollView>("atlas-scroll");
            _caption = root.Q<Label>("music-message");
#if FMOD_LIVE
            _open.AddToClassList("hidden");
#endif
            _open.clicked += Toggle;
            var row = root.Q("beats");
            for (int i = 0; i < _steps.Length; i++)
            {
                int slot = i;
                var button = new Button(() => Cycle(slot)) { name = "beat-" + i };
                button.AddToClassList("note-pad");
                _steps[i] = button;
                row.Add(button);
            }
            _encore = root.Q<Button>("encore-theme");
            _encore.clicked += () => { if (Data.Encore(_world) is string notes) Change(notes); };
            _theme = root.Q<Button>("island-theme");
            _theme.clicked += () =>
            {
                string theme = Data.UnlockedTheme(_world);
                if (theme != null) Change(theme);
            };
            _finale = root.Q<Button>("finale-theme");
            _finale.clicked += () =>
            {
                string finale = Data.UnlockedFinale(_world);
                if (finale != null) Change(finale);
            };
            root.Q<Button>("clear-music").clicked += () => Change(null);
            root.Q<Button>("undo-music").clicked += () => Change(_original);
        }

        private readonly Button _encore;
        private Mastery Data => _save.CurrentData.Mastery;
        public void Select(int biome)
        {
            if (IsOpen) Toggle();
            _world = biome;
            Refresh();
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            _panel.EnableInClassList("hidden", !IsOpen);
            if (IsOpen)
            {
                _original = Data.Melody(_world);
                _scroll.schedule.Execute(() =>
                {
                    if (!IsOpen) return;
                    _steps[0].Focus();
                    _scroll.ScrollTo(_panel);
                });
            }
            _sound.Listen(IsOpen ? _world : -1);
            Refresh();
        }

        private void Cycle(int index)
        {
            char[] notes = (Data.Melody(_world) ?? "00000000").ToCharArray();
            int pitch = (notes[index] - '0' + 1) % Keys.Length;
            notes[index] = (char)('0' + pitch);
            Change(new string(notes), pitch);
        }

        private void Change(string melody, int pitch = 0)
        {
            Data.SetMelody(_world, melody);
            _sound.Listen(_world, pitch);
            Refresh();
        }

        private void Refresh()
        {
            string notes = Data.Melody(_world);
            _open.text = IsOpen ? _words["composeClose"] : notes == null ? _words["panel-open-music"] : _words["composeEdit"];
            if (!IsOpen) return;
            string theme = Data.UnlockedTheme(_world);
            _theme.SetEnabled(theme != null && theme != notes);
            _theme.text = theme == null ? _words["composeUnlock"]
                : theme == notes ? _words["composeLoaded"] : _words["panel-island-theme"];
            string finale = Data.UnlockedFinale(_world);
            _encore.SetEnabled(Data.Encore(_world) != null);
            _finale.SetEnabled(finale != null && finale != notes);
            _finale.text = finale == null ? _words["composeFinal"]
                : finale == notes ? _words["composeReady"] : _words["panel-finale-theme"];
            var settings = _save.CurrentData.Settings;
            _caption.text = settings.MusicVolume == 0 || settings.MasterVolume == 0
                ? _words["composeMuted"]
                : notes == null ? _words["composeOriginal"]
                : _words["composeTip"];
            for (int i = 0; i < _steps.Length; i++)
            {
                int key = notes == null ? 0 : notes[i] - '0';
                _steps[i].text = $"{i + 1}   {Keys[key]}";
                _steps[i].EnableInClassList("sounding", key > 0);
            }
            _lit = -1;
            foreach (var step in _steps) step.RemoveFromClassList("now");
            Tick();
        }

        public void Tick()
        {
            if (!IsOpen || _save.CurrentData.Settings.ReducedMotion || Data.Melody(_world) == null) return;
            int beat = _sound.CurrentStep;
            if (_lit == beat) return;
            if (_lit >= 0) _steps[_lit].RemoveFromClassList("now");
            if (beat >= 0) _steps[beat].AddToClassList("now");
            _lit = beat;
        }
    }
}
