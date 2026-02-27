// Info from https://www.swolff.dk/uhs/ and 
// https://github.com/Vhati/OpenUHS/blob/master/core/src/main/java/net/vhati/openuhs/core/UHSParser.java
// The code in this app was written based on this repo's description of how a UHS file is put together
// as well as looking at the code examples. No code was copy\pasted and all of this code is my interpretation
// of the other code as well as trial and error. I really have NO idea if this is correct.

using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace SadUHSReader;

public static class UHSParser
{
    const int BUFFER_SIZE = 4096; //1024
    public const byte BINARY_DATA_MARKER = 0x1A;
    public const byte CHAR_CR = 0x0D;
    public const byte CHAR_LF = 0x0A;
    public const string NEWER_FORMAT_MARKER = "** END OF 88A FORMAT **";

    public static UHSFile Parse(Stream input)
    {
        // Read file. Read each byte as characters
        // If byte 0x1A is encountered, this signals the start of binary data. All data after this byte is read as binary.
        // File format 88 doesn't have binary data and 0x1A will NOT be present.

        using var bufferStream = new BufferedStream(input, BUFFER_SIZE);

        StringBuilder builder = new StringBuilder();
        byte[] bytes = new byte[BUFFER_SIZE];
        int byteCounter = 0;
        bool binaryMarkerFound = false;
        bool headerOK = false;

        while ((byteCounter = bufferStream.Read(bytes, 0, BUFFER_SIZE)) != 0)
        {
            for (int i = 0; i < byteCounter; i++)
            {
                if (bytes[i] == BINARY_DATA_MARKER)
                {
                    byteCounter = i + 1;
                    binaryMarkerFound = true;
                }
            }

            // Check for the header before reading anything: 0x55 0x48 0x53 == UHS
            if (!headerOK)
            {
                if (bytes[0..3].SequenceEqual("UHS"u8.ToArray()))
                    headerOK = true;
                else
                    throw new Exception("File is missing the UHS header");
            }

            builder.Append(Encoding.ASCII.GetString(bytes, 0, byteCounter));

            // Binary marker was found, this is a UHS9x file
            if (binaryMarkerFound)
            {
                // Process the reset of the file as binary data

                // Not supported yet, so just break
                break;
            }
        }

        List<string> lines = builder.ToString().Split(new string(new[] { (char)CHAR_CR, (char)CHAR_LF })).ToList();

        UHSFile parsedFile = new();
        parsedFile.ClassicUHS = UHS88.Root.Parse(ref lines, out bool isNewFormat);

        // Check for newer UHS format
        if (isNewFormat)
        {
            parsedFile.NewerUHS = new(lines, bufferStream);
            parsedFile.NewerUHS.BufferedStream = null;
        }
        
        return parsedFile;
    }
}

public class UHSFile
{
    public string Title => IsUHS88 ? ClassicUHS.Title : NewerUHS.Title;

    [MemberNotNullWhen(false, nameof(NewerUHS))]
    public bool IsUHS88 => NewerUHS is null;

    public UHS88.Root ClassicUHS { get; set; }

    public UHS9X.Root? NewerUHS { get; set; }
}