using SadConsole.Configuration;

Settings.WindowTitle = "SadUHS";

GameSettings.CommandLine = args.Length != 0 ? args[0] : string.Empty;

Builder gameStartup = new Builder()
    .SetWindowSizeInCells(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT)
    .SetStartingScreen<SadUHS.RootScreen>()
    .IsStartingScreenFocused(false)
    .ConfigureFonts(true)
    .EnableImGuiDebugger(SadConsole.Input.Keys.F12)
    ;

Game.Create(gameStartup);
Game.Instance.Run();
Game.Instance.Dispose();