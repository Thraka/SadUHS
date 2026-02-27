using SadUHSReader.UHS88;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;

namespace SadUHSReader.UHS9X;

/// <summary>
/// The hunk header, which is made up of a number of lines followed by the hunk type.
/// </summary>
/// <param name="TotalLines">Number of lines.</param>
/// <param name="HunkType">The hunk type identifier.</param>
/// <remarks>
/// In a UHS file, it looks like:
/// 
/// ### type
/// </remarks>
public readonly record struct HunkInfo(int TotalLines, string HunkType)
{
    public static HunkInfo FromLine(string line)
    {
        Match match = Root.HunkHeaderRegex().Match(line);

        if (!match.Success)
            throw new Exception();

        return new(int.Parse(match.Groups[1].Value), match.Groups[2].Value);
    }
}

/// <summary>
/// The root of the UHS file, which is a subject.
/// </summary>
public sealed partial class Root : Subject
{
    public const char HINT_END_CHAR = '-';
    public const char NESTEDHINT_START_CHAR = '=';

    /// <summary>
    /// The decryption key used with NESTHINT and HINT hunk types.
    /// </summary>
    public int[] DecryptionKey { get; set; }

    /// <summary>
    /// Every line in the UHS file, without the UHS88 starting content.
    /// </summary>
    public List<string> Document { get; }

    public BufferedStream? BufferedStream { get; set; }

    public int BinaryOffset { get; set; }

    public List<Hunk> Siblings { get; } = new();

    /// <summary>
    /// A 1-based index key of the location of every hunk in the UHS file.
    /// </summary>
    public Dictionary<int, Hunk> HunksByIndex = new();

    public Root(List<string> lines, BufferedStream binaryStream) : base(new HunkInfo())
    {
        BufferedStream = binaryStream;
        Document = lines;
        HunkHeader = HunkInfo.FromLine(Document[0]);
        Lines = Document[0..HunkHeader.TotalLines].ToArray();
        Lines = Document.ToArray();
        DocumentIndex = 1;
        ParentHunkIndex = 1;
        HunksByIndex[1] = this;

        // Self, which is a subject and its children
        int lineCount = Parse(this);
        lineCount++;

        // Any siblings
        for (; lineCount < lines.Count;)
        {
            Hunk child = Root.CreateHunk(this, DocumentIndex + lineCount - 1, this, lineCount, out int linesProcessed);
            Siblings.Add(child);
            lineCount += linesProcessed;
        }

        if (lineCount != Lines.Length)
            throw new Exception();
    }

    [MemberNotNull(nameof(DecryptionKey))]
    public override int Parse(Root root)
    {
        HunkInfo hunkInfo = HunkInfo.FromLine(Lines[0]);

        if (hunkInfo != HunkHeader)
            throw new Exception("Hunk header mismatch.");

        if (hunkInfo.HunkType != Hunk.HUNK_TYPE_SUBJECT)
            throw new Exception("Expected root line to be a SUBJECT hunk.");

        Title = Lines[1];
        DecryptionKey = Decryption.GetEncryption9xKey(Title);

        // Line 2, but 1-based index
        return ProcessChildren(root, 2 + 1) + 2;
    }

    public static Hunk CreateHunk(Root root, int rootLine, Hunk parentHunk, int hunkLine, out int countLinesProcessed)
    {
        // Create the hunk from the type and line count
        HunkInfo hunkHeader = HunkInfo.FromLine(parentHunk.Lines[hunkLine - 1]);

        Hunk hunk = hunkHeader.HunkType switch
        {
            HUNK_TYPE_BLANK => new Blank(hunkHeader),
            HUNK_TYPE_SUBJECT => new Subject(hunkHeader),
            HUNK_TYPE_COMMENT => new Comment(hunkHeader),
            HUNK_TYPE_HINT => new Hint(hunkHeader),
            HUNK_TYPE_NESTHINT => new NestedHint(hunkHeader),
            HUNK_TYPE_TEXT => new Text(hunkHeader),
            HUNK_TYPE_VERSION => new Version(hunkHeader),
            HUNK_TYPE_INFO => new Info(hunkHeader),
            HUNK_TYPE_INCENTIVE => new Incentive(hunkHeader),
            HUNK_TYPE_CREDIT => new Credit(hunkHeader),
            HUNK_TYPE_LINK => new Link(hunkHeader),
            _ => new Unknown(hunkHeader)
        };

        int arrayOffsetIndex = hunkLine - 1;

        hunk.DocumentIndex = rootLine;
        hunk.ParentHunkIndex = hunkLine;
        hunk.Lines = parentHunk.Lines[arrayOffsetIndex..(arrayOffsetIndex + hunkHeader.TotalLines)].ToArray();

        root.HunksByIndex[rootLine] = hunk;

        // Check if length of content processed matches the size of the hunk
        countLinesProcessed = hunk.Parse(root);

        if (countLinesProcessed != hunk.HunkHeader.TotalLines)
            throw new Exception("Hunk length doesn't match the amount of lines processed.");

        return hunk;
    }

    [GeneratedRegex("([0-9]+) ([A-Za-z]+)$")]
    public static partial Regex HunkHeaderRegex();
}

public abstract class Hunk
{
    public const string HUNK_TYPE_BLANK = "blank";
    public const string HUNK_TYPE_COMMENT = "comment";
    public const string HUNK_TYPE_CREDIT = "credit";
    public const string HUNK_TYPE_GIFA = "gifa";
    public const string HUNK_TYPE_HINT = "hint";
    public const string HUNK_TYPE_HYPERPNG = "hyperpng";
    public const string HUNK_TYPE_INFO = "info";
    public const string HUNK_TYPE_INCENTIVE = "incentive";
    public const string HUNK_TYPE_LINK = "link";
    public const string HUNK_TYPE_NESTHINT = "nesthint";
    public const string HUNK_TYPE_SOUND = "sound";
    public const string HUNK_TYPE_SUBJECT = "subject";
    public const string HUNK_TYPE_TEXT = "text";
    public const string HUNK_TYPE_VERSION = "version";

    public string Title { get; set; }

    public int DocumentIndex { get; set; }

    public int ParentHunkIndex { get; set; }

    public string[] Lines { get; set; }

    public bool IsHiddenToRegisteredUsers { get; set; }

    public bool IsRestrictedToRegisteredUsers { get; set; }

    public List<Hunk> Children { get; } = new();

    public HunkInfo HunkHeader { get; set; }

    public Hunk(HunkInfo header) =>
        HunkHeader = header;

    public abstract int Parse(Root root);

    protected int ProcessChildren(Root root, int startingLine)
    {
        int i = 0;
        for (i = startingLine; i < HunkHeader.TotalLines;)
        {
            Hunk child = Root.CreateHunk(root, DocumentIndex + i - 1, this, i, out int linesProcessed);
            Children.Add(child);
            i += linesProcessed;
        }

        return i - startingLine;
    }
}

public sealed class Unknown : Hunk
{
    public Unknown(HunkInfo header) : base(header) { }

    public override int Parse(Root root)
    {
        Title = Lines[1];

        return HunkHeader.TotalLines;
    }
}

public sealed class Link : Hunk
{
    public Link(HunkInfo header) : base(header) { }

    public override int Parse(Root root)
    {
        Title = Lines[1];

        return HunkHeader.TotalLines;
    }
}

public class Subject : Hunk
{
    public Subject(HunkInfo header) : base(header) { }

    public override int Parse(Root root)
    {
        Title = Lines[1];

        // Line 2, but 1-based index
        return ProcessChildren(root, 2 + 1) + 2;
    }
}

public sealed class Comment : Hunk
{
    public string Text { get; set; }

    public Comment(HunkInfo header) : base(header) { }

    public override int Parse(Root root)
    {
        Title = Lines[1];
        StringBuilder text = new();
        int i;
        for (i = 2; i < HunkHeader.TotalLines; i++)
        {
            text.AppendLine(Lines[i]);
        }

        Text = text.ToString();

        return i;
    }
}

public sealed class Credit : Hunk
{
    public string Text { get; set; }

    public Credit(HunkInfo header) : base(header) { }

    public override int Parse(Root root)
    {
        Title = Lines[1];
        StringBuilder text = new();
        int i;
        for (i = 2; i < HunkHeader.TotalLines; i++)
        {
            text.AppendLine(Lines[i]);
        }

        Text = text.ToString();

        return i;
    }
}

public sealed class Incentive : Hunk
{
    public string Text { get; set; }

    public Incentive(HunkInfo header) : base(header) { }

    public override int Parse(Root root)
    {
        Title = Lines[1];
        StringBuilder text = new();
        int i;
        for (i = 2; i < HunkHeader.TotalLines; i++)
        {
            text.Append(Decryption.Decrypt9xNestHint(Lines[i], root.DecryptionKey)).Append(' ');
        }

        Text = text.ToString().Trim();

        string[] items = Text.Split(' ');

        foreach (var item in items)
        {
            char type = item[^1];
            int id = int.Parse(item[0..^1]);
            if (type == 'Z')
                root.HunksByIndex[id].IsHiddenToRegisteredUsers = true;
            else if (type == 'A')
                root.HunksByIndex[id].IsRestrictedToRegisteredUsers = true;
        }

        return i;
    }
}

public sealed class Version : Hunk
{
    public string Text { get; set; }

    public Version(HunkInfo header) : base(header) { }

    public override int Parse(Root root)
    {
        Title = Lines[1];
        StringBuilder text = new();
        int i;
        for (i = 2; i < HunkHeader.TotalLines; i++)
        {
            text.AppendLine(Lines[i]);
        }

        Text = text.ToString();

        return i;
    }
}

public sealed class Info : Hunk
{
    public Dictionary<string, string> Metadata { get; set; } = new();

    public string Comment { get; set; }

    public Info(HunkInfo header) : base(header) { }

    public override int Parse(Root root)
    {
        Title = Lines[1]; // Should be -
        StringBuilder text = new();

        int i;
        for (i = 2; i < HunkHeader.TotalLines; i++)
        {
            if (Lines[i][0] == '>')
            {
                if (text.Length == 0)
                    text.Append(Lines[i].Substring(1));
                else
                    text.AppendLine(Lines[i].Substring(1));
            }
            else if (Lines[i].Contains('='))
            {
                string[] data = Lines[i].Split('=');

                if (Metadata.ContainsKey(data[0]))
                    Metadata[data[0]] = Metadata[data[0]] + "\r\n" + data[1];
                else
                    Metadata[data[0]] = data[1];
            }
            else
                throw new Exception($"Unknown line in info chunk: {Lines[i]}"); 
        }

        Comment = text.Length != 0 ? text.ToString() : string.Empty;

        return i;
    }
}

public sealed class Blank : Hunk
{
    public Blank(HunkInfo header) : base(header) { }

    public override int Parse(Root root)
    {
        Title = Lines[1];

        return HunkHeader.TotalLines;
    }
}

public sealed class Text : Hunk
{
    public string Content { get; set; }

    public Text(HunkInfo header) : base(header) { }

    public override int Parse(Root root)
    {
        Title = Lines[1];

        string[] data = Lines[2].Split(' ');

        try
        {
            long offset = long.Parse(data[2]);
            long length = long.Parse(data[3]);

            byte[] characters = new byte[length];

            root.BufferedStream!.Position = offset;
            root.BufferedStream.Read(characters, 0, (int)length);

            string result = Encoding.ASCII.GetString(characters, 0, characters.Length);
            string[] items = result.Split(new string(new[] { (char)UHSParser.CHAR_CR, (char)UHSParser.CHAR_LF }));
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = Decryption.Decrypt9xText(items[i], root.DecryptionKey);
            }
            Content = string.Join("\r\n", items);

            return 3;
        }
        catch (Exception)
        {
            throw new Exception("Failed to parse text block");
        }
    }
}

public sealed class Hint : Hunk
{
    public Hint(HunkInfo header) : base(header) { }

    public string[] Hints { get; set; }

    public override int Parse(Root root)
    {
        Title = Lines[1];

        List<string> hints = new(HunkHeader.TotalLines / 2);
        StringBuilder hintText = new();
        int i;

        for (i = 2; i < HunkHeader.TotalLines; i++)
        {
            if (Lines[i].Length == 1 && Lines[i][0] == Root.HINT_END_CHAR)
            {
                hints.Add(hintText.ToString());
                hintText.Clear();
            }
            else
                hintText.AppendLine(Decryption.Decrypt88String(Lines[i]));
        }

        if (hintText.Length > 0)
            hints.Add(hintText.ToString());

        Hints = hints.ToArray();

        return i;
    }
}

public sealed class NestedHint : Hunk
{
    public NestedHint(HunkInfo header) : base(header) { }

    public NestedHintItem[] Hints { get; set; }

    public override int Parse(Root root)
    {
        Title = Lines[1];

        List<NestedHintItem> hints = new(HunkHeader.TotalLines / 2);
        StringBuilder hintText = new();
        int i;
        bool inNestedHint = false;
        NestedHintItem? activeHint = null;
        List<Hunk> activeHintChildren = new();

        for (i = 2; i < HunkHeader.TotalLines; i++)
        {
            if (inNestedHint)
            {
                HunkInfo childHeader = HunkInfo.FromLine(Lines[i]);
                List<Hunk> hintChildren = new();

                int inner = 0;
                for (inner = 0; inner < childHeader.TotalLines;)
                {
                    Hunk child = Root.CreateHunk(root, DocumentIndex + i + inner, this, inner + i + 1, out int linesProcessed);
                    inner += linesProcessed;
                    hintChildren.Add(child);
                }

                i += inner - 1;
                activeHint!.Children = hintChildren.ToArray();
                inNestedHint = false;
            }
            else
            {
                if (Lines[i].Length == 1 && Lines[i][0] == Root.HINT_END_CHAR)
                {
                    if (activeHint != null)
                    {
                        activeHint!.Text = hintText.Length != 0 ? hintText.ToString() : string.Empty;
                        activeHint.Children = activeHintChildren.Count != 0 ? activeHintChildren.ToArray() : [];
                        hints.Add(activeHint);
                        activeHint = null;
                        hintText.Clear();
                    }
                }

                else if (Lines[i].Length == 1 && Lines[i][0] == Root.NESTEDHINT_START_CHAR)
                {
                    if (activeHint == null)
                    {
                        activeHint = new NestedHintItem() { Text = string.Empty };
                        activeHintChildren = new();
                    }

                    inNestedHint = true;
                }

                else
                {
                    activeHint = new NestedHintItem();
                    activeHintChildren = new();
                    hintText.AppendLine(Decryption.Decrypt9xNestHint(Lines[i], root.DecryptionKey));
                }
            }
        }

        if (hintText.Length > 0)
        {
            activeHint!.Text = hintText.ToString();
            activeHint.Children = activeHintChildren.Count != 0 ? [.. activeHintChildren] : [];
        }

        if (activeHint != null)
            hints.Add(activeHint);

        Hints = hints.ToArray();

        return i;
    }

    public sealed class NestedHintItem
    {
        public string Text { get; set; }

        public Hunk[] Children { get; set; }
    }
}

