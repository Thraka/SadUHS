using SadConsole.Components;
using SadConsole.Entities;
using SadConsole.Input;
using SadConsole.Instructions;

namespace SadUHS;

internal class RootScreen : ScreenSurface
{
    private int _headerBottom = 0;
    private int _headerRight = 0;

    Rectangle HeaderArea;
    SadUHSReader.UHSFile UHSFile;

    // UHS9x data
    List<SadUHSReader.UHS9X.Hunk>? _uhs9xNavigationHunks;
    int _uhs9xNavigationPosition;

    ScreenSurface UHSSurface;
    public ScreenSurface StatusBar;

    public RootScreen(): base(GameSettings.GAME_WIDTH, GameSettings.GAME_HEIGHT)
    {
        StatusBar = new(Width, 1);
        StatusBar.Surface.DefaultBackground = Color.AnsiWhite;
        StatusBar.Surface.DefaultForeground = Color.AnsiBlack;
        StatusBar.Position = (0, Height - 1);
        StatusBar.Surface.UsePrintProcessor = true;
        StatusBar.SadComponents.Add(new TitleComponent("StatusBar"));
        Children.Add(StatusBar);

        DrawHeader();

        using FileStream inputStream = new(GameSettings.CommandLine, FileMode.Open);
        UHSFile = SadUHSReader.UHSParser.Parse(inputStream);

        PrintUHSInfo();

        UHSSurface = new(Width, Height - HeaderArea.Height - 1);
        UHSSurface.Position = (0, HeaderArea.Position.Y + HeaderArea.Height);
        UHSSurface.SadComponents.Add(new TitleComponent("UHSSurface"));
        
        Children.Add(UHSSurface);

        if (UHSFile.IsUHS88)
        {
            UHSSurface = new UHS88Surface(UHSFile.ClassicUHS, UHSSurface.Width - 2, UHSSurface.Height - 2);
            UHSSurface.Position = (1, HeaderArea.Position.Y + 1 + HeaderArea.Height);
            Children.Add(UHSSurface);
            ((UHS88Surface)UHSSurface).Draw();
        }
        else
        {
            
        }
        UHSSurface.IsFocused = true;


    }

    private void DrawHeader()
    {
        //SadConsole.Readers.TheDrawFont tdf = SadConsole.Readers.TheDrawFont.ReadFonts("JUVENOCR.TDF").First();
        SadConsole.Readers.TheDrawFont tdf = SadConsole.Readers.TheDrawFont.ReadFonts("FONT50.TDF").First();

        int x = 2;
        var charSurface = tdf.GetSurface('U')!;
        charSurface.Copy(Surface, x, 1);
        x += charSurface.Width + tdf.LetterSpacing;
        charSurface = tdf.GetSurface('H')!;
        charSurface.Copy(Surface, x, 1);
        x += charSurface.Width + tdf.LetterSpacing;
        charSurface = tdf.GetSurface('S')!;
        charSurface.Copy(Surface, x, 1);

        _headerBottom = charSurface.Height;
        _headerRight = charSurface.Width + x;
    }

    private void PrintUHSInfo()
    {
        HeaderArea = new(_headerRight + 2, 1, Width - _headerRight - 3, _headerBottom);

        Console infoCon = new SadConsole.Console(Surface.GetSubSurface(HeaderArea));

        infoCon.Fill(null, Color.Yellow.SetAlpha(100));
        infoCon.Surface.DefaultBackground = Color.Yellow.SetAlpha(100);
        infoCon.Clear();
        NiceBorderBox.DrawNiceBorder(infoCon.Surface, infoCon.Surface.Area);
        
        // Title
        infoCon.Cursor.PrintAppearanceMatchesHost = false;
        infoCon.Cursor.SetPrintAppearanceToHost()
                      .Move(2, 1)
                      .Print(UHSFile.Title)
                      ;
        infoCon.AddDecorator(2, 1, UHSFile.Title.Length, Font.GetDecorator("underline", Color.White));

        // UHS88
        if (UHSFile.IsUHS88)
        {
            if (UHSFile.ClassicUHS.Credits.Length != 0)
            {
                int length = Math.Min(UHSFile.ClassicUHS.Credits.Length, infoCon.Surface.Height - 1 - infoCon.Cursor.Position.Y);
                for (int i = 0; i < length; i++)
                {
                    
                }
            }
        }

        // UHS9x
        else if (UHSFile.NewerUHS.Siblings.Where(a => a.HunkHeader.HunkType == SadUHSReader.UHS9X.Hunk.HUNK_TYPE_INFO).FirstOrDefault() is SadUHSReader.UHS9X.Info info)
        {
            infoCon.Cursor.NewLine();

            if (info.Metadata.TryGetValue("author", out string author))
            {
                infoCon.Cursor.DisableWordBreak = true;
                infoCon.Cursor.NewLine()
                              .Right(2)
                              .Print("    Author | ")
                              .Print(author);
            }

            if (info.Metadata.TryGetValue("date", out string date))
            {
                infoCon.Cursor.DisableWordBreak = true;
                infoCon.Cursor.NewLine()
                              .Right(2)
                              .Print("Created on | ")
                              .Print(date);
            }
        }
    }
}
