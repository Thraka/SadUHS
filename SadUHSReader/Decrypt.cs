// Info from https://www.swolff.dk/uhs/ and 
// https://github.com/Vhati/OpenUHS/blob/master/core/src/main/java/net/vhati/openuhs/core/UHSParser.java
// The code in this app was written based on this repo's description of how a UHS file is put together
// as well as looking at the code examples. No code was copy\pasted and all of this code is my interpretation
// of the other code as well as trial and error. I really have NO idea if this is correct.

using System.Text;

namespace SadUHSReader;

internal static class Decryption
{
    /// <summary>
    /// Decrypts a 88a text item or a 9x standalone hint hunk.
    /// </summary>
    /// <param name="input">The string to decrypt.</param>
    /// <returns>The decrypted string.</returns>
    public static string Decrypt88String(string input)
    {
        const int ASCII_LOWERBOUND = 32;
        const int ASCII_UPPERBOUND = 80;

        char[] output = new char[input.Length];

        for (int i = 0; i < input.Length; i++)
        {
            int characterPart = input[i];

            if (characterPart >= ASCII_UPPERBOUND)
                output[i] = (char)(characterPart * 2 - 127);

            else if (characterPart >= ASCII_LOWERBOUND)
                output[i] = (char)(characterPart * 2 - 32);

            else
                // Ignore anything under ASCII_LOWERBOUND as they're control characters and they'll be ported directly
                output[i] = (char)characterPart;
        }

        return new string(output);
    }

    /// <summary>
    /// Generates the decryption key for a 9x chunk based on the 9x title.
    /// </summary>
    /// <param name="title">The ASCII title of the UHS.</param>
    /// <returns>The key.</returns>
    public static int[] GetEncryption9xKey(string title)
    {
        if (string.IsNullOrEmpty(title))
            throw new Exception("Invalid title provided.");

        int[] key = new int[title.Length];
        int[] cypher = ['k', 'e', 'y'];

        for (int i = 0; i < title.Length; i++)
        {
            key[i] = (int)title[i] + (cypher[i % 3] ^ (i + 40));

            while (key[i] > 127)
                key[i] -= 96;
        }

        return key;
    }

    public static string Decrypt9xText(string text, int[] key)
    {
        StringBuilder output = new(text.Length);

        for (int i = 0; i < text.Length; i++)
        {
            int offset = i % key.Length;
            int temp = text[i] - (key[offset] ^ (offset + 40));

            while (temp < 32)
                temp += 96;

            output.Append((char)temp);
        }

        return output.ToString();
    }

    public static string Decrypt9xNestHint(string text, int[] key)
    {
        StringBuilder output = new(text.Length);

        for (int i = 0; i < text.Length; i++)
        {
            int offset = i % key.Length;
            int temp = text[i] - (key[offset] ^ (i + 40));

            while (temp < 32)
                temp += 96;

            output.Append((char)temp);
        }
        
        return output.ToString();
    }
}
