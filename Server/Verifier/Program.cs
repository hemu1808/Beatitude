using System;
using System.IO;
using System.Text.Json;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Mechanisms;
using Beatitude.Gameplay.Player;
using Beatitude.Gameplay.Tiles.SpecialTiles;
using UnityEngine;

// Rules B1/1. The only accepted evidence is one post-camera world-space tilt per fixed step.
// Timing, movement count and every public ghost sample are derived on this host.
sealed class Replay : IPlayerController
{
    private readonly PlayerPhysicsBody body = new();
    public Vector3 WorldPosition => new(body.Position.x, 0, body.Position.y);
    public MazeCell CurrentCell { get; private set; }
    public float Speed => body.Speed;
    public void ApplyExternalForce(Vector2 force) => body.AddImpulse(force);
    public void SetSurfaceModifiers(float friction, float drag) => body.SetSurfaceModifiers(friction, drag);
    public void TeleportTo(Vector3 position, MazeCell cell)
    {
        CurrentCell = cell;
        body.ResetAt(new Vector2(position.x, position.z));
    }

    public static int Main(string[] args)
    {
        if (args.Length != 1 || !MazeChallenge.TryParse(args[0], out var maze)) return 2;
        string inputs = Console.ReadLine();
        if (string.IsNullOrEmpty(inputs) || inputs.Length > 96000) return 2;
        byte[] bytes;
        try { bytes = Convert.FromBase64String(inputs); }
        catch (FormatException) { return 2; }
        if (bytes.Length % 8 != 0 || bytes.Length > RaceClock.StepsPerSecond * GhostTrack.MaxSeconds * 8 ||
            Convert.ToBase64String(bytes) != inputs) return 2;
        return new Replay().Run(maze, bytes);
    }

    private int Run(MazeChallenge maze, byte[] bytes)
    {
        var level = LevelData.FromChallenge(maze);
        var grid = new LevelLoader().BuildMaze(level);
        var features = new MazeFeatures(grid, level.Biome);
        var wind = features.Wind is { } w ? RotatingPlatformMechanism.Wind(grid, w.pivot, w.direction) : null;
        var portal = features.Portal;
        var ghost = new GhostTrack();
        body.BindMazeGrid(grid);
        CurrentCell = grid.StartCell.GetOrElse(default);
        var exit = grid.EndCell.GetOrElse(default);
        ghost.Record(0, 0, 0);
        int moves = 0;
        using var reader = new BinaryReader(new MemoryStream(bytes));
        for (int tick = 1; tick <= bytes.Length / 8; tick++)
        {
            var input = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            if (!(input.sqrMagnitude <= 1.000002f)) return 2;
            wind?.Tick(RaceClock.StepSeconds, this);
            var next = body.Step(input, RaceClock.StepSeconds);
            var cell = new MazeCell(Mathf.RoundToInt(next.x), Mathf.RoundToInt(next.y));
            if (cell != CurrentCell)
            {
                if (!grid.IsConnected(CurrentCell, cell)) return 2;
                moves++;
                CurrentCell = cell;
                if (features.Gate is { } gate && gate.plate == cell) grid.Connect(gate.plate, gate.wall);
                if (features.Ice == cell) new IceTile().OnEnter(this);
                else if (features.Sand == cell) new SandTile().OnEnter(this);
                else SetSurfaceModifiers(1, 1);
                if (portal is { } jump && cell == jump.entry)
                {
                    TeleportTo(new Vector3(jump.landing.X, 0, jump.landing.Y), jump.landing);
                    portal = null;
                }
            }
            float seconds = RaceClock.Seconds(tick);
            var point = body.Position;
            ghost.Record(seconds, point.x, point.y);
            if (CurrentCell != exit) continue;
            if (tick != bytes.Length / 8) return 2;
            Console.WriteLine(JsonSerializer.Serialize(new { seconds, moves, ghost = ghost.Finish(point.x, point.y) }));
            return 0;
        }
        return 2;
    }
}
