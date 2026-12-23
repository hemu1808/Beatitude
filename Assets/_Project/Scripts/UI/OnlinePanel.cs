using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Level;
using Beatitude.Systems.Save;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    internal sealed class OnlinePanel : IDisposable
    {
        private readonly VisualElement _root, _rows;
        private readonly ScrollView _scroll;
        private readonly TextField _address, _key;
        private readonly Label _status;
        private readonly ISaveService _save;
        private readonly MazeRace _race;
        private readonly string[] _names;
        private readonly Action<MazeChallenge, MazeBest> _play;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private MazeChallenge _selected, _week;
        private SaveData _remote;
        private int _revision;
        private bool _restore;
        public bool Busy { get; private set; }

        private readonly JourneyLanguage _words;

        public OnlinePanel(VisualElement root, JourneyLanguage words, ISaveService save, MazeRace race, string[] names,
            Action<MazeChallenge, MazeBest> play)
        {
            _words = words;
            _root = root;
            _save = save;
            _race = race;
            _names = names;
            _play = play;
            _scroll = root.Q<ScrollView>("online-scroll");
            _rows = root.Q("rankings");
            _status = root.Q<Label>("online-status");
            _address = root.Q<TextField>("server-address");
            _key = root.Q<TextField>("private-key");
            _key.isPasswordField = true;
            _address.value = PlayerPrefs.GetString("journey-server", "http://127.0.0.1:8787");
            _address.RegisterValueChangedCallback(_ =>
            {
                _key.value = "";
                _rows.Clear();
                ResetTransfer();
            });
            _key.RegisterValueChangedCallback(_ => ResetTransfer());
            root.Q<Button>("weekly-play").clicked += () => _play(WeeklyMaze.For(DateTime.UtcNow), null);
            root.Q<Button>("new-key").clicked += () =>
            {
                if (!string.IsNullOrEmpty(_key.value))
                {
                    _status.text = _words["keyKeep"];
                    return;
                }
                _key.value = JourneyClient.NewKey();
                _status.text = _words["keyCopy"];
            };
            root.Q<Button>("copy-key").clicked += () =>
            {
                if (!JourneyClient.ValidKey(_key.value)) { _status.text = _words["keyFirst"]; return; }
                GUIUtility.systemCopyBuffer = _key.value;
                _status.text = _words["keyCopied"];
            };
            root.Q<Button>("verified-list").clicked += () => Run(client => Rank(client, true, false, true));
            root.Q<Button>("post-verified").clicked += () => Run(client => Rank(client, true, true, true));
            root.Q<Button>("weekly-list").clicked += () => Run(client => Rank(client, true, false));
            root.Q<Button>("board-list").clicked += () => Run(client => Rank(client, false, false));
            root.Q<Button>("post-board").clicked += () => Run(client => Rank(client, false, true));
            root.Q<Button>("post-week").clicked += () => Run(client => Rank(client, true, true));
            root.Q<Button>("inspect-save").clicked += () => Run(Compare);
            root.Q<Button>("push-save").clicked += () => Confirm(false);
            root.Q<Button>("pull-save").clicked += () => Confirm(true);
            root.Q<Button>("confirm-save").clicked += () => Run(Transfer);
        }

        public void Open(MazeChallenge selected)
        {
            _scroll.scrollOffset = Vector2.zero;
            _rows.Clear();
            ResetTransfer();
            _status.text = "";
            _selected = selected;
            var today = DateTime.UtcNow.Date;
            _week = WeeklyMaze.For(today);
            var until = today.AddDays(7 - ((int)today.DayOfWeek + 6) % 7);
            _root.Q<Label>("weekly-name").text = $"{_names[_week.Biome]}   ·   {_week.Size} × {_week.Size}";
            _root.Q<Label>("weekly-date").text = $"{_week.Code}\n{_words.Format("weeklyEnd", until.ToString("dd/MM"))}";
            _root.Q<Button>("board-list").SetEnabled(selected != null);
            _root.Q<Label>("board-code").text = selected == null ? _words["selectCode"] : _words["chosen"] + selected.Code;
            var last = _race.Finished;
            bool ready = last?.Ghost != null;
            _root.Q<Label>("share-details").text = ready
                ? $"{last.Code}   ·   {last.Seconds:0.00} s\n{_words["publicPost"]}"
                : _words["postHint"];
            _root.Q<Button>("post-board").SetEnabled(ready);
            _root.Q<Button>("post-verified").SetEnabled(ready && last.Code == _week.Code && _race.CanVerify);
            _root.Q<Button>("post-week").SetEnabled(ready && last.Code == _week.Code);
        }

        private void ResetTransfer()
        {
            _remote = null;
            _revision = -1;
            _root.Q<Label>("cloud-details").text = "";
            _root.Q<Button>("push-save").AddToClassList("hidden");
            _root.Q<Button>("pull-save").AddToClassList("hidden");
            _root.Q<Button>("confirm-save").AddToClassList("hidden");
        }

        private async void Run(Func<JourneyClient, Task> action)
        {
            if (Busy) return;
            Busy = true;
            _scroll.SetEnabled(false);
            _root.Q<Button>("online-back").SetEnabled(false);
            _status.text = _words["connecting"];
            try
            {
                var client = new JourneyClient(_address.value, _key.value);
                await action(client);
                if (!_lifetime.IsCancellationRequested) PlayerPrefs.SetString("journey-server", _address.value.Trim());
            }
            catch (ArgumentException ex) { _status.text = _words.Error(ex.Message); }
            catch (InvalidDataException) { _status.text = _words["invalidServer"]; }
            catch (IOException ex) { _status.text = _words.Error(ex.Message); }
            catch (Exception) { _status.text = _words["connectionFail"]; }
            finally
            {
                Busy = false;
                if (!_lifetime.IsCancellationRequested)
                {
                    _scroll.SetEnabled(true);
                    _root.Q<Button>("online-back").SetEnabled(true);
                }
            }
        }

        private async Task Rank(JourneyClient client, bool weekly, bool post, bool verified = false)
        {
            MazeChallenge maze = weekly ? _week : _selected;
            var run = post ? _race.Finished : null;
            if (post && !weekly && !MazeChallenge.TryParse(run?.Code, out maze)) return;
            var entries = await client.Standings(maze, weekly, run, _lifetime.Token, verified, verified && post ? _race.Inputs : null);
            if (_lifetime.IsCancellationRequested) return;
            _rows.Clear();
            var heading = new Label((verified ? _words["verifiedName"] : weekly ? _words["weeklyName"] : _words["mazeName"]) + maze.Code);
            heading.AddToClassList("record");
            _rows.Add(heading);
            int rank = 1;
            foreach (var entry in entries)
            {
                var rival = entry.run;
                var button = new Button(() => _play(maze, rival))
                {
                    text = $"{rank++:00}    {entry.player}   ·   {rival.Seconds:0.00} s    {_words["raceAction"]}"
                };
                button.AddToClassList("recent-run");
                _rows.Add(button);
            }
            _status.text = entries.Count == 0 ? _words["noRuns"] :
                post ? _words["submitted"] : _words["pickRival"];
            _scroll.schedule.Execute(() => _scroll.ScrollTo(heading));
        }

        private async Task Compare(JourneyClient client)
        {
            ResetTransfer();
            (_revision, _remote) = await client.Inspect(_lifetime.Token);
            if (_lifetime.IsCancellationRequested) return;
            string cloud = _remote == null ? _words["cloudEmpty"] : _words.Format("cloudVersion", _remote.Progression.CurrentLevel + 1, _revision);
            _root.Q<Label>("cloud-details").text = _words.Format("cloudDevices", _save.CurrentData.Progression.CurrentLevel + 1, cloud);
            _root.Q<Button>("push-save").RemoveFromClassList("hidden");
            _root.Q<Button>("pull-save").EnableInClassList("hidden", _remote == null);
            _status.text = _words["cloudWhich"];
            _scroll.schedule.Execute(() => _scroll.ScrollTo(_root.Q<Button>(_remote == null ? "push-save" : "pull-save")));
        }

        private void Confirm(bool restore)
        {
            _restore = restore;
            var confirm = _root.Q<Button>("confirm-save");
            confirm.text = restore ? _words["cloudReload"] : _words["cloudWrite"];
            confirm.RemoveFromClassList("hidden");
            _status.text = restore ? _words["cloudConfirmLocal"] : _words["cloudConfirmRemote"];
            _scroll.schedule.Execute(() => _scroll.ScrollTo(confirm));
        }

        private async Task Transfer(JourneyClient client)
        {
            if (_revision < 0) return;
            _root.Q<Button>("confirm-save").AddToClassList("hidden");
            if (!_restore)
            {
                await client.Backup(_save.CurrentData, _revision, _lifetime.Token);
                ResetTransfer();
                _status.text = _words["cloudSaved"];
                return;
            }
            var latest = await client.Inspect(_lifetime.Token);
            if (_lifetime.IsCancellationRequested) return;
            if (_remote == null || latest.revision != _revision)
            {
                ResetTransfer();
                _status.text = _words["cloudChanged"];
                return;
            }
            JourneyClient.PreserveDeviceData(_remote, _save.CurrentData);
            var saved = await _save.SaveResultAsync(_remote);
            if (!saved.IsSuccess) { _status.text = _words["cloudDisk"]; return; }
            SceneManager.LoadScene("Main");
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
    }
}
