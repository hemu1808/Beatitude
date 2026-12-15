using System.Text.Json;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Sound;
using Beatitude.Gameplay.Level;

// Render a self-contained, cell-by-cell walkthrough. All routes come from the game's solver.
var output = Path.GetFullPath(args.FirstOrDefault() ?? "artifacts/Beatitude.html");
if (!Path.GetExtension(output).Equals(".html", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("Usage: MazePreview [output.html [B1-code ...]]");
    return 1;
}
var codes = args.Length > 1 ? args.Skip(1) : MazeChallenge.Samples;
var boards = new List<object>();
foreach (var code in codes)
{
    if (!MazeChallenge.TryParse(code, out var challenge))
    {
        Console.Error.WriteLine($"Invalid B1 code {code}");
        return 1;
    }
    boards.Add(BuildBoard(challenge));
}
var sounds = new Dictionary<string, string>
{
    ["gem"] = Chime(Strike.Gem, .8f),
    ["full"] = Chime(Strike.FullSet, 1.25f),
    ["gate"] = Chime(Strike.Turn, .85f),
    ["jump"] = Chime(Strike.Passage, 1.3f),
    ["finish"] = Chime(Strike.Resolve, 2.5f)
};
string Read(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file));
var script = Read("walkthrough.mjs") + "\n" + Read("board.js");
var html = Read("preview.html").Replace("/*BOARD_SCRIPT*/", script)
    .Replace("/*BOARD_DATA*/", JsonSerializer.Serialize(new { boards, sounds }));
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllText(output, html);
Console.WriteLine($"Exported {boards.Count} offline maze(s) to {output}");
return 0;

static object BuildBoard(MazeChallenge challenge)
{
    var level = LevelData.FromChallenge(challenge);
    var loader = new LevelLoader();
    var grid = loader.BuildMaze(level);
    var layout = new MazeFeatures(grid, level.Biome);
    var solver = new MazeSolver();
    var cells = grid.GetAllCells().ToArray();
    int Id(MazeCell cell) => cell.Y * grid.Width + cell.X;
    int? Marker(MazeCell? cell) => cell.HasValue ? Id(cell.Value) : null;
    var start = grid.StartCell.GetOrElse(default);
    var goal = grid.EndCell.GetOrElse(default);
    var items = loader.PlaceCrystals(grid, level, new CollectibleRegistry(), layout);
    var crystals = items.Select(item => Id(item.Cell)).ToArray();
    var collect = new CrystalRoute(grid, items, layout.Gate, layout.Portal);
    int[][] Detours(bool activated) => Enumerable.Range(0, 1 << crystals.Length)
        .Select(mask => cells.Select(c => Marker(collect.Next(c, mask, activated)) ?? -1).ToArray()).ToArray();
    var neighbors = cells.Select(c => grid.GetConnectedNeighbors(c).Select(n => Id(n.neighbor)).ToArray()).ToArray();

    int[] Routes() => cells.Select(cell =>
    {
        var path = solver.SolveFrom(grid, cell, goal).GetOrElse(null)
            ?? throw new InvalidDataException($"Disconnected cell on {challenge.Code}");
        return Id(path[Math.Min(1, path.Count - 1)]);
    }).ToArray();

    var next = Routes();
    int[]? afterGate = null;
    if (layout.Gate is { } door)
    {
        grid.Connect(door.plate, door.wall);
        afterGate = Routes();
    }
    int[]? gate = layout.Gate is { } pair ? new[] { Id(pair.plate), Id(pair.wall) } : null;
    int[]? portal = layout.Portal is { } jump ? new[] { Id(jump.entry), Id(jump.landing) } : null;
    int[][]? light = null;
    if (portal != null)
    {
        var field = new LanternField(grid);
        light = cells.Select(origin =>
        {
            field.MoveTo(origin);
            return cells.Where(cell => field[cell] == LanternField.Light.Lit).Select(Id).ToArray();
        }).ToArray();
    }

    return new
    {
        code = challenge.Code, biome = challenge.Biome, size = grid.Width, start = Id(start), goal = Id(goal),
        crystals, neighbors, next, afterGate, gate, portal, light,
        detours = Detours(false), afterTrigger = gate != null || portal != null ? Detours(true) : null,
        ice = Marker(layout.Ice), wind = Marker(layout.Wind?.pivot), sand = Marker(layout.Sand)
    };
}

// Short mono clips use the same score as Unity. The browser never needs to fetch an audio file.
static string Chime(Strike strike, float seconds)
{
    const int rate = 24000;
    var synth = new SanctuaryScore(rate) { Music = 0, Presence = 1 };
    var samples = new float[(int)(rate * seconds)];
    synth.Play(strike);
    synth.Render(samples, 1);
    using var memory = new MemoryStream();
    using var writer = new BinaryWriter(memory);
    for (int i = 0; i < samples.Length; i++)
    {
        float fade = Math.Min(1, (samples.Length - 1 - i) / (rate * .12f));
        writer.Write((short)(Math.Clamp(samples[i] * fade, -1, 1) * 32767));
    }
    return Convert.ToBase64String(memory.ToArray());
}
