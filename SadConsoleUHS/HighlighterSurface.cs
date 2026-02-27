using SadConsole.Components;
using SadConsole.Input;
using SadConsole.Instructions;
using SadUHSReader.UHS88;
using UHSRoot = SadUHSReader.UHS88.Root;

namespace SadUHS;

internal class HighlighterSurface: ScreenSurface
{
    UHSRoot _uhsDocument;
    UHSSubject? _uhsActiveSubject;
    UHSQuestion? _uhsActiveQuestion;
    int _uhs88ActiveHintCounter;

    int _highlighterIndex;
    int _highlighterMax;

    public HighlighterSurface(int width, int height) : base(width, height)
    {
        var instructionSet = new InstructionSet()
                               .Instruct(new FadeTextSurfaceTint(new Gradient(Color.White.SetAlpha(40), Color.White.SetAlpha(130)), TimeSpan.FromSeconds(1)))
                               .Instruct(new FadeTextSurfaceTint(new Gradient(Color.White.SetAlpha(130), Color.White.SetAlpha(40)), TimeSpan.FromSeconds(0.5)))
                               ;

        instructionSet.RepeatCount = -1;

        SadComponents.Add(instructionSet);

        SadComponents.Add(new TitleComponent("Highlighter Line"));
    }
}
