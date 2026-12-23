using System.Collections.Generic;
using System.Linq;
using Beatitude.Core.MazeGeneration;
using Beatitude.Systems.Save;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Records a finished attempt in the same save transaction as the results screen.</summary>
    public sealed class MazeRace
    {
        private readonly ISaveService _save;
        // The raw 50 Hz input trace stays in memory for the most recent run only.
        private readonly byte[] _inputs = new byte[GhostTrack.MaxSeconds * RaceClock.StepsPerSecond * 8];
        private int _written;
        public bool CanVerify => Finished?.Ghost != null && Finished.CompletionTicks > 0 &&
            Finished.CompletionTicks * 8 == _written && _written <= _inputs.Length;
        public string Inputs => CanVerify ? System.Convert.ToBase64String(_inputs, 0, _written) : null;

        public void RecordInput(float x, float y)
        {
            if (_recording == null || Assisted || _written >= _inputs.Length) return;
            void Write(float value)
            {
                int bits = System.BitConverter.SingleToInt32Bits(value);
                for (int i = 0; i < 32; i += 8) _inputs[_written++] = (byte)(bits >> i);
            }
            Write(x);
            Write(y);
        }

        private GhostTrack _recording;
        private GhostTrack _playback;

        public MazeChallenge Board { get; private set; }
        public MazeBest Previous { get; private set; }
        public MazeBest Rival { get; set; }
        public MazeBest Target => Rival ?? Previous;
        public MazeBest Finished { get; private set; }
        public bool Assisted { get; set; }
        public bool Improved { get; private set; }
        public float Elapsed { get; private set; }
        public IReadOnlyList<MazeBest> Recent => _save.CurrentData.PersonalBests;
        public bool ShowingGhost => _playback != null && Elapsed < Target.Seconds &&
            _save.CurrentData.Settings.ShowGhost && !_save.CurrentData.Settings.ReducedMotion;

        public MazeRace(ISaveService save) => _save = save;

        public (MazeBest main, MazeBest comparison) Review(string code, bool bestOnly = false)
        {
            if (!bestOnly && Finished?.Code == code && Finished?.Ghost != null)
            {
                var other = Rival?.Ghost != null && Rival.Code == code ? Rival : Previous;
                return (Finished, other?.Ghost != null && other.Code == code ? other : null);
            }
            var saved = Recent.FirstOrDefault(item => item.Code == code && item.Ghost != null);
            return (saved, null);
        }

        public void Begin(LevelData level)
        {
            _written = 0;
            if (level.Authored)
            {
                // Authored puzzles have no B1 identity and must never read or replace a ranked ghost.
                Board = null;
                Previous = Rival = Finished = null;
                _recording = _playback = null;
                Assisted = Improved = false;
                Elapsed = 0;
                return;
            }
            Board = new MazeChallenge(level.Seed, (int)level.Biome, level.Width, level.CollectibleCount);
            Previous = Recent.FirstOrDefault(item => item.Code == Board.Code);
            if (Rival?.Code != Board.Code) Rival = null;
            Finished = null;
            Assisted = false;
            Improved = false;
            Elapsed = 0f;
            _playback = Target == null ? null : GhostTrack.Decode(Target.Ghost, Target.Seconds, Board.Size);
            _recording = new GhostTrack();
            _recording.Record(0f, 0f, 0f);
        }

        internal void BeginPractice()
        {
            Finished = null;
            Improved = false;
            Assisted = true;
            _recording = null;
            _playback = null;
        }

        public void Sample(float seconds, float x, float y)
        {
            Elapsed = seconds;
            _recording?.Record(seconds, x, y);
        }

        public (float x, float y) GhostPosition => _playback.At(Elapsed);
        public (float x, float y) GhostAt(float seconds) => _playback.At(seconds);

        public void FinishAtTick(int ticks, int moves, float x, float y) =>
            Finish(RaceClock.Seconds(ticks), moves, x, y, ticks);

        // Legacy callers may supply durations between ticks. Never invent timing metadata for them.
        public void Finish(float seconds, int moves, float x, float y) => Finish(seconds, moves, x, y, 0);

        private void Finish(float seconds, int moves, float x, float y, int ticks)
        {
            if (_recording == null || !(seconds > 0f && seconds < float.PositiveInfinity)) return;
            Sample(seconds, x, y);
            if (Assisted)
            {
                _recording = _playback = null;
                return;
            }
            var entries = _save.CurrentData.PersonalBests;
            if (Previous != null) entries.Remove(Previous);
            int comparison = Previous == null ? -1 : ticks > 0 && Previous.ClockVersion == RaceClock.Version &&
                Previous.CompletionTicks > 0 ? ticks.CompareTo(Previous.CompletionTicks) : seconds.CompareTo(Previous.Seconds);
            Improved = comparison < 0 || (comparison == 0 && moves < Previous.Moves);
            Finished = new MazeBest
            {
                Code = Board.Code,
                Seconds = seconds,
                CompletionTicks = ticks,
                ClockVersion = ticks > 0 ? RaceClock.Version : 0,
                Moves = moves,
                Ghost = seconds <= GhostTrack.MaxSeconds ? _recording.Finish(x, y) : null
            };
            entries.Insert(0, Improved ? Finished : Previous);
            if (entries.Count > MazeBest.Capacity)
                entries.RemoveRange(MazeBest.Capacity, entries.Count - MazeBest.Capacity);
            _recording = null;
            _playback = null;
        }
    }
}
