using SadUHSReader;
using UHS88 = SadUHSReader.UHS88;
using UHS9X = SadUHSReader.UHS9X;

const string HIDDEN_HINT_TEXT = "HIDDEN";

if (args.Length == 0)
{
    Console.WriteLine("Pass the file path of a UHS file as a single string.");
    return -1;
}
else if (args.Length > 1)
{
    Console.WriteLine("Too many arguments.");
    Console.WriteLine("Pass the file path of a UHS file as a single string.");
    return -2;
}

using FileStream inputStream = new(args[0], FileMode.Open);
//using var inputStream = new FileStream(".\\Space Quest 6.uhs", FileMode.Open);

var file = UHSParser.Parse(inputStream);

if (file.IsUHS88)
{
    UHS88.UHSSubject? activeSubject = null;
    UHS88.UHSQuestion? activeQuestion = null;
    UHS88.UHSHint? activeHSHint = null;

    do
    {
        Console.Clear();
        Console.WriteLine("Universal Hint System");
        Console.WriteLine(file.ClassicUHS.Title);
        Console.WriteLine();

        int subjectCounter = 0;
        bool hasActiveSubject = activeSubject != null; ;

        foreach (var subject in file.ClassicUHS.Subjects)
        {
            subjectCounter++;
            Console.WriteLine($"{subjectCounter}. {subject.Text}");

            // Selected subject, show questions
            if (activeSubject == subject)
            {
                int questionCounter = 0;
                bool hasActiveQuestion = activeQuestion != null;

                foreach (var question in subject.Questions)
                {
                    questionCounter++;
                    Console.WriteLine($"  Q{questionCounter}: {question.Text}");

                    // Selected question, show hints
                    if (activeQuestion == question)
                    {
                        bool hasHintsLeft = false;
                        int hintCounter = 0;
                        foreach (var hint in question.Hints)
                        {
                            hintCounter++;
                            Console.WriteLine($"    Hint: {(hint.IsRevealed ? hint.Text : HIDDEN_HINT_TEXT)}");

                            hasHintsLeft |= !hint.IsRevealed;
                        }

                        Console.WriteLine();
                        if (hasHintsLeft)
                            Console.WriteLine("Press ENTER to reveal next hint, or ESC to go back...");
                        else
                            Console.WriteLine("No more hints. Press ESC to go back...");

                        var key = Console.ReadKey();
                        if (hasHintsLeft && key.Key == ConsoleKey.Enter)
                        {
                            for (int i = 0; i < question.Hints.Count; i++)
                            {
                                UHS88.UHSHint hint = question.Hints[i];
                                if (!hint.IsRevealed)
                                {
                                    hint.IsRevealed = true;
                                    question.Hints[i] = hint;
                                    break;
                                }
                            }
                        }
                        else if (key.Key == ConsoleKey.Escape)
                            activeQuestion = null;
                    }

                }

                // No active question (there could have been one and they hit ESC but we count that next frame)
                if (!hasActiveQuestion)
                {
                    Console.WriteLine($"  0: Go back");
                    Console.WriteLine();
                    Console.WriteLine("Type ## and then press ENTER to select question.");

                    string inputString = Console.ReadLine() ?? "";
                    if (int.TryParse(inputString, out int value))
                    {
                        if (value == 0)
                            activeSubject = null;
                        else
                        {
                            if (activeSubject.Questions.Count >= value)
                                activeQuestion = activeSubject.Questions[value - 1];
                        }
                    }
                }
            }
        }

        // No active subject (there could have been one and they hit ESC but we count that next frame)
        if (!hasActiveSubject)
        {
            Console.WriteLine($"0: Quit");
            Console.WriteLine();
            Console.WriteLine("Type ## and then press ENTER to select subject.");

            string inputString = Console.ReadLine() ?? "";
            if (int.TryParse(inputString, out int value))
            {
                if (value == 0)
                    break;

                if (file.ClassicUHS.Subjects.Count >= value)
                    activeSubject = file.ClassicUHS.Subjects[value - 1];
            }
        }



    } while (true);
}
else
{

}


return 0;

// TODO:
// In the middle of figuring how to split the text into its own object/array
// and how to peek for the magic 0x1A byte and then split the rest into binary array.
//
// The source in java is reading things into "lines" which is the carvedLines variable.
// What designates a line? Found it. The cariage return 0x0D and line feed 0x0A designate
// a line. The characaters are read into a string builder and then split out into an array
// based on that sequence.
//
// ** Nulls
// The java source seems to detect null characters and flag the prunedNulls variable