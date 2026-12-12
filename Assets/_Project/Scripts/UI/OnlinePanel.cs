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

        public OnlinePanel(VisualElement root, ISaveService save, MazeRace race, string[] names,
            Action<MazeChallenge, MazeBest> play)
        {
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
                    _status.text = "Save your current key privately, then clear the field to create a new one.";
                    return;
                }
                _key.value = JourneyClient.NewKey();
                _status.text = "Copy this key and keep it somewhere private.";
            };
            root.Q<Button>("copy-key").clicked += () =>
            {
                if (!JourneyClient.ValidKey(_key.value)) { _status.text = "Create or paste your private key first."; return; }
                GUIUtility.systemCopyBuffer = _key.value;
                _status.text = "Private key copied. Clear the clipboard once stored.";
            };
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
            _root.Q<Label>("weekly-date").text = $"{_week.Code}\nEnds {until:dd MMM} at 00:00 UTC";
            _root.Q<Button>("board-list").SetEnabled(selected != null);
            _root.Q<Label>("board-code").text = selected == null ? "Choose a valid maze first." : "Selected   ·   " + selected.Code;
            var last = _race.Finished;
            bool ready = last?.Ghost != null;
            _root.Q<Label>("share-details").text = ready
                ? $"{last.Code}   ·   {last.Seconds:0.00} s\nPosting makes the time, move count and ghost public."
                : "Finish in under three minutes without a hint to post your ghost.";
            _root.Q<Button>("post-board").SetEnabled(ready);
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
            _status.text = "Connecting…";
            try
            {
                var client = new JourneyClient(_address.value, _key.value);
                await action(client);
                if (!_lifetime.IsCancellationRequested) PlayerPrefs.SetString("journey-server", _address.value.Trim());
            }
            catch (ArgumentException ex) { _status.text = ex.Message; }
            catch (InvalidDataException) { _status.text = "Invalid or incompatible server data. Local progress is unchanged."; }
            catch (IOException ex) { _status.text = ex.Message; }
            catch (Exception) { _status.text = "Could not complete the request. Check your server and connection."; }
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

        private async Task Rank(JourneyClient client, bool weekly, bool post)
        {
            MazeChallenge maze = weekly ? _week : _selected;
            var run = post ? _race.Finished : null;
            if (post && !weekly && !MazeChallenge.TryParse(run?.Code, out maze)) return;
            var entries = await client.Standings(maze, weekly, run, _lifetime.Token);
            if (_lifetime.IsCancellationRequested) return;
            _rows.Clear();
            var heading = new Label((weekly ? "Weekly   ·   " : "Maze   ·   ") + maze.Code);
            heading.AddToClassList("record");
            _rows.Add(heading);
            int rank = 1;
            foreach (var entry in entries)
            {
                var rival = entry.run;
                var button = new Button(() => _play(maze, rival))
                {
                    text = $"{rank++:00}    {entry.player}   ·   {rival.Seconds:0.00} s    Race"
                };
                button.AddToClassList("recent-run");
                _rows.Add(button);
            }
            _status.text = entries.Count == 0 ? "No runs yet. Set the first time." :
                post ? "Run submitted. Showing the top 50." : "Select a rival to race.";
            _scroll.schedule.Execute(() => _scroll.ScrollTo(heading));
        }

        private async Task Compare(JourneyClient client)
        {
            ResetTransfer();
            (_revision, _remote) = await client.Inspect(_lifetime.Token);
            if (_lifetime.IsCancellationRequested) return;
            string cloud = _remote == null ? "Empty" : $"Maze {_remote.Progression.CurrentLevel + 1}   ·   Revision {_revision}";
            _root.Q<Label>("cloud-details").text = $"Device   ·   Maze {_save.CurrentData.Progression.CurrentLevel + 1}\nCloud   ·   {cloud}";
            _root.Q<Button>("push-save").RemoveFromClassList("hidden");
            _root.Q<Button>("pull-save").EnableInClassList("hidden", _remote == null);
            _status.text = "Choose which save to keep.";
            _scroll.schedule.Execute(() => _scroll.ScrollTo(_root.Q<Button>(_remote == null ? "push-save" : "pull-save")));
        }

        private void Confirm(bool restore)
        {
            _restore = restore;
            var confirm = _root.Q<Button>("confirm-save");
            confirm.text = restore ? "Replace device & reload" : "Write cloud save";
            confirm.RemoveFromClassList("hidden");
            _status.text = restore ? "Replace local progress with the cloud copy?" : "Replace the cloud copy with this device’s progress?";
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
                _status.text = "Backup saved. Use the same server and key on your second device.";
                return;
            }
            var latest = await client.Inspect(_lifetime.Token);
            if (_lifetime.IsCancellationRequested) return;
            if (_remote == null || latest.revision != _revision)
            {
                ResetTransfer();
                _status.text = "Cloud progress changed. Compare again before restoring.";
                return;
            }
            JourneyClient.PreserveDeviceData(_remote, _save.CurrentData);
            var saved = await _save.SaveResultAsync(_remote);
            if (!saved.IsSuccess) { _status.text = "Unable to save locally. Check free space."; return; }
            SceneManager.LoadScene("Main");
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
    }
}
