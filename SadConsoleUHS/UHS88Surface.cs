using SadConsole.Components;
using SadConsole.Input;
using SadUHSReader.UHS88;

namespace SadUHS;

internal class UHS88Surface : Console
{
    private enum Flow
    {
        ShowSubjects,
        ShowQuestions,
        ShowAnswers
    }

    public class UHSHiddenHint : ITextItem
    {
        public UHSHint Hint { get; set; }

        public string Text
        {
            get
            {
                return Hint.IsRevealed switch
                {
                    true => Hint.Text,
                    false => "Hidden"
                };
            }
        }

        public UHSHiddenHint(UHSHint hint) =>
            Hint = hint;
    }

    public class UHSDummy : ITextItem
    {
        public bool ShowIcon { get; set; }
        public string Text { get; set; }
        public UHSDummy(string text) =>
            Text = text;
    }

    public class UHSHintHeader: ITextItem
    {
        public bool ShowIcon { get; set; }
        public string Text { get; set; }
        public UHSHintHeader(string text) =>
            Text = text;
    }

    private class PrintedItem
    {
        public ITextItem Text;
        public int StartingRow;
        public int Height;
        public bool ShowIcon = true;

        public PrintedItem(ITextItem text) =>
            Text = text;

        public override string ToString() =>
            Text.Text;
    }

    private Flow _flow = Flow.ShowSubjects;
    
    HighlighterSurface _uhsSurfaceHighlighter;
    Root _uhsDocument;
    UHSSubject? _uhsActiveSubject;
    UHSQuestion? _uhsActiveQuestion;
    int _uhs88ActiveHintCounter;

    int _highlighterIndex;
    int _highlighterMax;

    private List<PrintedItem> _printedItems = [];

    public UHS88Surface(Root uhsDocument, int width, int areaHeight) : base(width, areaHeight)
    {
        _uhsSurfaceHighlighter = new(GameSettings.GAME_WIDTH - 2, 1);
        _uhsDocument = uhsDocument;

        ExpandIfNeeded(CalculateHeight());

        Children.Add(_uhsSurfaceHighlighter);

        SadComponents.Add(new TitleComponent("UHS Document"));
    }

    internal void Draw()
    {
        // Draw all subjects
        if (_flow == Flow.ShowSubjects)
        {
            _printedItems.Clear();
            SetInstructionsSelectSubject();

            int i = 0;
            for (; i < _uhsDocument.Subjects.Count; i++)
            {
                _printedItems.Add(new PrintedItem(_uhsDocument.Subjects[i]));
            }

            _highlighterMax = i - 1;
        }
        else if (_flow == Flow.ShowQuestions)
        {
            _printedItems.Clear();
            SetInstructionsQuestions();

            int i = 0;
            for (; i < _uhsActiveSubject!.Questions.Count; i++)
            {
                _printedItems.Add(new PrintedItem(_uhsActiveSubject!.Questions[i]));
            }

            _highlighterMax = i - 1;
        }
        else if (_flow == Flow.ShowAnswers)
        {
            _printedItems.Clear();
            SetInstructionsRevealAnswers();

            _printedItems.Add(new PrintedItem(new UHSHintHeader(_uhsActiveQuestion!.Text)) { ShowIcon = false });

            int i = 0;
            for (; i < _uhsActiveQuestion!.Hints.Count; i++)
            {
                if (_uhsActiveQuestion.Hints[i].IsRevealed)
                    _printedItems.Add(new PrintedItem(_uhsActiveQuestion.Hints[i]));
                else
                    _printedItems.Add(new PrintedItem(new UHSHiddenHint(_uhsActiveQuestion.Hints[i])));
            }

            _highlighterMax = i - 1;
        }
        
        Surface.Clear();
        Cursor.Position = (0, 0);

        foreach (PrintedItem item in _printedItems)
        {
            item.StartingRow = Cursor.Position.Y;
            
            if (item.ShowIcon)
                Cursor.Print($"\x07 {item}");
            else
                Cursor.Print(item.ToString()!);

            if (Cursor.Position.X == 0)
            {
                item.Height = 1;
            }
            else
            {
                item.Height = Cursor.Position.Y - item.StartingRow + 1;
                Cursor.NewLine();
            }
        }
        ResetHighlightLine();
    }

    int CalculateHeight()
    {
        int calculatedHeight = 0;

        if (_uhsActiveSubject == null)
            calculatedHeight = _uhsDocument.Subjects.Count;
        else
        {
            calculatedHeight = _uhsActiveSubject.Questions.Count + 1;

            if (_uhsActiveQuestion != null)
                calculatedHeight += 1 + _uhs88ActiveHintCounter;
        }

        return calculatedHeight;
    }

    void ExpandIfNeeded(int height)
    {
        if (height > Height)
            Resize(Width, height, Width, ViewHeight, false);
    }

    void ResetHighlightLine()
    {
        if (_highlighterIndex > _highlighterMax)
            _highlighterIndex = 0;

        SyncHighlighterPosition();
    }

    void SyncHighlighterPosition()
    {
        _uhsSurfaceHighlighter.Resize(_uhsSurfaceHighlighter.Width, _printedItems[_highlighterIndex].Height, false);
        _uhsSurfaceHighlighter.Position = (0, _printedItems[_highlighterIndex].StartingRow - _uhsSurfaceHighlighter.ViewPosition.Y);
    }

    void MoveHighlightDown()
    { 
        _highlighterIndex++;

        if (_highlighterIndex > _highlighterMax)
            _highlighterIndex = _highlighterMax;

        SyncHighlighterPosition();
    }

    void MoveHighlightUp()
    {
        _highlighterIndex--;

        if (_highlighterIndex < 0)
            _highlighterIndex = 0;

        SyncHighlighterPosition();
    }

    void InvokeItem()
    {
        switch (_printedItems[_highlighterIndex].Text)
        {
            case UHSSubject:
                _uhsActiveSubject = (UHSSubject)_printedItems[_highlighterIndex].Text;
                _flow = Flow.ShowQuestions;
                break;
            case UHSQuestion:
                _uhsActiveQuestion = (UHSQuestion)_printedItems[_highlighterIndex].Text;
                _flow = Flow.ShowAnswers;
                break;
            case UHSHint:
            case UHSHiddenHint:
            case UHSHintHeader:
                foreach (UHSHiddenHint hint in _printedItems.Select(item => item.Text).OfType<UHSHiddenHint>())
                {
                    if (!hint.Hint.IsRevealed)
                    {
                        hint.Hint.IsRevealed = true;
                        break;
                    }
                }
                break;
        }

        Draw();
    }

    void GoPreviousFlow()
    {
        switch (_flow)
        {
            case Flow.ShowQuestions:
                _flow = Flow.ShowSubjects;
                break;
            case Flow.ShowAnswers:
                _flow = Flow.ShowQuestions;
                break;
            default:
                break;
        }
    }

    public override bool ProcessKeyboard(Keyboard keyboard)
    {
        if (keyboard.IsKeyPressed(Keys.Down))
        {
            MoveHighlightDown();
        }
        else if (keyboard.IsKeyPressed(Keys.Up))
        {
            MoveHighlightUp();
        }
        else if (keyboard.IsKeyReleased(Keys.Enter))
        {
            InvokeItem();
        }
        else if (keyboard.IsKeyReleased(Keys.Escape) || keyboard.IsKeyReleased(Keys.Back))
        {
            GoPreviousFlow();
            Draw();
        }

        return true;
    }

    private void SetInstructionsSelectSubject()
    {
        ScreenSurface statusBar = ((RootScreen)Parent!).StatusBar;
        statusBar.Clear();
        
        //Color command to work around bug in SadConsole
        string colorCommand = $"[c:r b:{statusBar.Surface[0].Background.ToParser()}][c:r f:{statusBar.Surface[0].Foreground.ToParser()}]";
        statusBar.Print(0, 0, $"{colorCommand} [[c:r f:AnsiYellowBright]Up/Down[c:u]] Select Subject  [[c:r f:AnsiYellowBright]Enter[c:u]] View Questions");
    }

    private void SetInstructionsRevealAnswers()
    {
        ScreenSurface statusBar = ((RootScreen)Parent!).StatusBar;
        statusBar.Clear();

        //Color command to work around bug in SadConsole
        string colorCommand = $"[c:r b:{statusBar.Surface[0].Background.ToParser()}][c:r f:{statusBar.Surface[0].Foreground.ToParser()}]";
        statusBar.Print(0, 0, $"{colorCommand} [[c:r f:AnsiYellowBright]Enter[c:u]] Reveal Next Answer  [[c:r f:AnsiYellowBright]Esc/Backspace[c:u]] Back");
    }

    private void SetInstructionsQuestions()
    {
        ScreenSurface statusBar = ((RootScreen)Parent!).StatusBar;
        statusBar.Clear();

        //Color command to work around bug in SadConsole
        string colorCommand = $"[c:r b:{statusBar.Surface[0].Background.ToParser()}][c:r f:{statusBar.Surface[0].Foreground.ToParser()}]";
        statusBar.Print(0, 0, $"{colorCommand} [[c:r f:AnsiYellowBright]Up/Down[c:u]] Select Subject  [[c:r f:AnsiYellowBright]Enter[c:u]] View Answer List  [[c:r f:AnsiYellowBright]Esc/Backspace[c:u]] Back");
    }

}
