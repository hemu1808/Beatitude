using System.Text.Json;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Sound;
using Beatitude.Gameplay.Level;

// Render a self-contained, cell-by-cell walkthrough. All routes come from the game's solver.
var output = Path.GetFullPath(args.FirstOrDefault() ?? "artifacts/Beatitude.html");
if (!Path.GetExtension(output).Equals(".html", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("Usage: MazePreview [output.html [B1-code ... | --gardens [layout.txt] | --finales]]");
    return 1;
}
bool gardensOnly = args.Length > 1 && args[1] == "--gardens";
bool finalesOnly = args.Length == 2 && args[1] == "--finales";
var codes = gardensOnly || finalesOnly ? Array.Empty<string>() : args.Length > 1 ? args.Skip(1) : MazeChallenge.Samples;
var gardens = new List<object>();
if (gardensOnly && args.Length > 2)
{
    try
    {
        if (args.Length != 3 || !File.Exists(args[2]) || new FileInfo(args[2]).Length > 2048)
            throw new InvalidDataException("Expected one small BG1 garden file.");
        if (!GardenBoard.TryRead(File.ReadAllText(args[2]), out var custom, out var error))
            throw new InvalidDataException(error);
        gardens.Add(BuildGarden(custom, "Workshop"));
    }
    catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
    {
        Console.Error.WriteLine(ex.Message);
        return 1;
    }
}
else if (gardensOnly || args.Length <= 1)
{
    foreach (var puzzle in CampaignPuzzle.Gardens)
        gardens.Add(BuildGarden(GardenBoard.FromPuzzle(puzzle), puzzle.Title, puzzle));
}
var finales = new List<object>();
if (finalesOnly || args.Length <= 1)
    foreach (var puzzle in CampaignPuzzle.Finales)
    {
        if (puzzle == CampaignPuzzle.Bells)
        {
            if (finalesOnly) finales.Add(BuildGarden(GardenBoard.Bells(), puzzle.Title, puzzle));
        }
        else finales.Add(BuildBoard(FinaleLayout.Level(puzzle, true), null));
    }
var boards = new List<object>();
foreach (var code in codes)
{
    if (!MazeChallenge.TryParse(code, out var challenge))
    {
        Console.Error.WriteLine($"Invalid B1 code {code}");
        return 1;
    }
    boards.Add(BuildBoard(LevelData.FromChallenge(challenge), challenge.Code));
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
    .Replace("/*BOARD_DATA*/", JsonSerializer.Serialize(new { boards, gardens, finales, sounds }));
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllText(output, html);
Console.WriteLine($"Exported {boards.Count + gardens.Count + finales.Count} offline maze(s) to {output}");
return 0;

static object BuildGarden(GardenBoard board, string title, CampaignPuzzle? puzzle = null)
{
    var report = board.Analyze();
    if (!report.Valid) throw new InvalidDataException(report.Error);
    var grid = board.BuildGrid();
    var cells = grid.GetAllCells().ToArray();
    var neighbors = cells.Select(c => grid.GetConnectedNeighbors(c).Select(n => board.Id(n.neighbor)).ToArray()).ToArray();
    int states = 1 << board.Notes.Count;
    // A browser only looks up the next cell. Precompute each mask with the same solver used by Unity.
    int[][] Routes(bool all) => Enumerable.Range(0, board.Switch >= 0 ? states * 2 : states)
        .Select(state => cells.Select(c =>
        {
            if (!board.OnBank(board.Id(c)) && board.Id(c) != board.Pivot) return -1;
            var path = GardenReport.Solve(board, c, state % states, state >= states, all);
            return path.Count > 1 ? board.Id(path[1]) : -1;
        }).ToArray()).ToArray();
    return new
    {
        title, mazeNumber = puzzle?.Index + 1, finale = puzzle?.Finale ?? false, biome = 1, size = board.Size, start = board.Start, goal = board.Exit, crystals = board.Notes,
        neighbors, gate = board.Switch < 0 ? null : new[] { board.GateA, board.GateB },
        trigger = board.Switch, bridge = new[] { board.Plate, board.Pivot, board.Landing },
        lilies = Enumerable.Range(0, board.Notes.Count).Select(i =>
        {
            var lily = board.Lily(i);
            return new[] { lily.x, lily.y };
        }).ToArray(),
        gateTicks = GardenDuet.GateTicks, bridgeTicks = GardenDuet.TurnTicks, tickRate = RaceClock.StepsPerSecond,
        direct = Routes(false), collection = Routes(true),
        par = report.Direct.Count - 1, collectionPar = report.Collection.Count - 1
    };
}

static object BuildBoard(LevelData level, string? code)
{
    var story = level.Finale?.Puzzle;
    var loader = new LevelLoader();
    var grid = loader.BuildMaze(level);
    var layout = level.Finale?.Features ?? new MazeFeatures(grid, level.Biome);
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
            ?? throw new InvalidDataException($"Disconnected cell on {code ?? story?.Title}");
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
        code, biome = (int)level.Biome, size = grid.Width, start = Id(start), goal = Id(goal),
        title = story?.Title, guide = story?.Guide, mazeNumber = story?.Index + 1,
        par = new CrystalRoute(grid, Array.Empty<ICollectible>(), layout.Gate, layout.Portal).FullCollectionMoves,
        collectionPar = collect.FullCollectionMoves, iceCells = layout.IceCells.Select(Id).ToArray(),
        sandCells = layout.SandCells.Select(Id).ToArray(), forks = layout.Forks.Select(Id).ToArray(),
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
