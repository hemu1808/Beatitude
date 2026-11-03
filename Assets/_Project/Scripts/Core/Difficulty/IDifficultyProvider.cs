namespace Beatitude.Core.Difficulty
{
    /// <summary>
    /// Contract for providing adaptive difficulty parameters for the next procedural maze.
    /// Pure C# — zero UnityEngine dependencies.
    /// </summary>
    public interface IDifficultyProvider
    {
        /// <summary>Gets the current difficulty settings for the next maze.</summary>
        DifficultySettings GetNextMazeSettings();

        /// <summary>Records a completed level's performance metrics to adapt subsequent mazes.</summary>
        void RecordLevelResult(LevelResult result);
    }
}
