using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SadRogue.Primitives;

namespace SadConsole;

internal static class NiceBorderBox
{
    public static void DrawNiceBorder(this ICellSurface surface, Rectangle area, Color? background = null)
    {
        Gradient longLineGradient = new Gradient(Color.Yellow, Color.Yellow, Color.White, Color.White, Color.Gray, Color.Gray, Color.DarkGray);
        Gradient shortLineGradient = new Gradient(Color.White, Color.Gray, Color.DarkGray);

        ColoredString longLine = ColoredString.FromGradient(longLineGradient,
                                                        new string((char)ICellSurface.ConnectedLineThin[(int)ICellSurface.ConnectedLineIndex.Top], area.Width / 2));

        longLine[0].Glyph = ICellSurface.ConnectedLineThin[(int)ICellSurface.ConnectedLineIndex.TopLeft];
        longLine[^1].GlyphCharacter = '-';
        longLine[^2].GlyphCharacter = '-';
        longLine[^3].GlyphCharacter = '-';

        if (background != null)
            longLine.SetBackground(background.Value);
        else
            longLine.IgnoreBackground = true;

        surface.Print(area.X, area.Y, longLine);

        longLine = ColoredString.FromGradient(new Gradient(longLineGradient.Select(s => s.Color).Reverse().ToArray()),
                                              new string((char)ICellSurface.ConnectedLineThin[(int)ICellSurface.ConnectedLineIndex.Bottom], area.Width / 2));

        longLine.SetGlyph(ICellSurface.ConnectedLineThin[(int)ICellSurface.ConnectedLineIndex.Top]);
        longLine[^1].Glyph = ICellSurface.ConnectedLineThin[(int)ICellSurface.ConnectedLineIndex.BottomRight];
        longLine[0].GlyphCharacter = '-';
        longLine[1].GlyphCharacter = '-';
        longLine[2].GlyphCharacter = '-';

        if (background != null)
            longLine.SetBackground(background.Value);
        else
            longLine.IgnoreBackground = true;

        surface.Print(area.Width - longLine.Length + area.X, area.Height + area.Y - 1, longLine);

        ColoredString shortLine = ColoredString.FromGradient(shortLineGradient,
                                                             new string((char)ICellSurface.ConnectedLineThin[(int)ICellSurface.ConnectedLineIndex.Left], area.Height / 2 + 1));
        shortLine[^1].GlyphCharacter = '.';
        shortLine[^1].Mirror = Mirror.Vertical;
        shortLine[^2].GlyphCharacter = '|';

        if (background != null)
            shortLine.SetBackground(background.Value);
        else
            shortLine.IgnoreBackground = true;

        for (int i = 0; i < shortLine.Length; i++)
        {
            int x = area.X;
            int y = i + 1 + area.Y;
            surface.Print(x, y, shortLine[i].GlyphCharacter.ToString(), shortLine[i].Foreground, background ?? surface[x, y].Background, shortLine[i].Mirror);
        }

        shortLine[^1].Mirror = Mirror.None;
        for (int i = 0; i < shortLine.Length; i++)
        {
            int x = area.Width - 1 + area.X;
            int y = area.Height - 2 - i + area.Y;
            surface.Print(x, y, shortLine[i].GlyphCharacter.ToString(), shortLine[i].Foreground, background ?? surface[x, y].Background, shortLine[i].Mirror);
        }
    }
}
