/// <summary>
/// High-level game flow states. Append-only — never reorder existing values (serialized ints).
/// </summary>
public enum GameState
{
    MainMenu = 0,
    Loading = 1,
    Hub = 2,
    InRun = 3,
    Paused = 4,
    Victory = 5,
    GameOver = 6,
    /// <summary>Level-Up Draft overlay; pairs with <see cref="TheLastSasak.Core.TimeScalePauseSource.LevelUpDraft"/>.</summary>
    LevelUpDraft = 7
}
