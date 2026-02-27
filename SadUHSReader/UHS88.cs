using SadUHSReader.UHS9X;
using System.Transactions;

namespace SadUHSReader.UHS88;

public class Root: ITextItem
{
    string ITextItem.Text => Title;

    public string Title { get; set; }
    public int FirstHintIndex { get; set; }
    public int LastHintIndex { get; set; }

    public string[] Credits { get; set; } = [];

    public List<UHSSubject> Subjects { get; } = new List<UHSSubject>();

    public string[] FileContent { get; set; }

    public static Root Parse(ref List<string> lines, out bool foundNewFormatMarker)
    {
        Root data = new();

        // First line should be UHS followed by the title, then two integer strings, the first and last index of hints
        data.Title = lines[1];
        data.FirstHintIndex = int.Parse(lines[2]);
        data.LastHintIndex = int.Parse(lines[3]);

        // Cull the header information so that index references (1-based in the file) lines up
        lines.RemoveRange(0, 3);

        int currentIndex = 1;

        // Start reading through the lines, starting with subjects until we hit a question
        do
        {
            UHSSubject subject = new()
            {
                Text = Decryption.Decrypt88String(lines[currentIndex]),
                FirstQuestionIndex = int.Parse(lines[currentIndex + 1])
            };
            data.Subjects.Add(subject);

            currentIndex += 2;
        } while (data.Subjects.Where(s => s.FirstQuestionIndex == currentIndex).FirstOrDefault() is null);

        // Start reading through the questions for each subject
        foreach (var subject in data.Subjects)
        {
            if (subject.FirstQuestionIndex != currentIndex)
                throw new Exception("Out of sync");

            do
            {
                UHSQuestion question = new()
                {
                    Text = Decryption.Decrypt88String(lines[currentIndex]),
                    FirstHintIndex = int.Parse(lines[currentIndex + 1]),
                };

                subject.Questions.Add(question);
                currentIndex += 2;
            } while (!data.Subjects.Select(s => s.FirstQuestionIndex).Contains(currentIndex) && data.FirstHintIndex != currentIndex);
        }

        var allHintIndex = data.Subjects.Select(s => s.Questions).SelectMany(q => q).Select(q => q.FirstHintIndex).ToArray();

        // Start reading hints
        foreach (var question in data.Subjects.Select(s => s.Questions).SelectMany(q => q))
        {
            if (question.FirstHintIndex != currentIndex)
                throw new Exception("Out of sync");

            do
            {
                UHSHint hint = new(Decryption.Decrypt88String(lines[currentIndex]), currentIndex);

                question.Hints.Add(hint);
                currentIndex++;

            } while (!allHintIndex.Contains(currentIndex) && data.LastHintIndex >= currentIndex);
        }

        if (lines[currentIndex] == UHSParser.NEWER_FORMAT_MARKER)
        {
            foundNewFormatMarker = true;
            lines.RemoveRange(0, currentIndex + 1);
        }
        else
        {
            foundNewFormatMarker = false;
            data.Credits = lines[currentIndex..^0].ToArray();
        }

        return data;
    }
}

public class UHSSubject: ITextItem
{
    public string Text { get; set; }

    public int FirstQuestionIndex { get; set; }

    public List<UHSQuestion> Questions { get; } = new List<UHSQuestion>();
}

public class UHSQuestion: ITextItem
{
    public string Text { get; set; }
    public int FirstHintIndex { get; set; }
    public List<UHSHint> Hints { get; } = new List<UHSHint>();
}

public class UHSHint: ITextItem
{
    public string Text { get; init; }
    public int Index { get; init; }
    public bool IsRevealed { get; set; }

    public UHSHint(string text, int index)
    {
        Text = text;
        Index = index;
    }
}

