using System.Globalization;
using System.Text;

namespace Uploads.Core.Uploads;

// Pure helpers. Browser and server must follow the same rules.
public static class BlockMath
{
    public static int BlockCount(long sizeBytes, int blockSize)
    {
        return (int)((sizeBytes + blockSize - 1) / blockSize);
    }

    // Every block is blockSize, only the last one can be smaller.
    public static long ExpectedBlockSize(long sizeBytes, int blockSize, int index)
    {
        var count = BlockCount(sizeBytes, blockSize);

        var size = (index < count - 1)
            ? blockSize
            : sizeBytes - ((long)blockSize * (count - 1));

        return size;
    }

    // All block ids of one blob must have the same length, so we pad to 6 digits.
    public static string BlockId(int index)
    {
        return Convert.ToBase64String(Encoding.ASCII.GetBytes(index.ToString("D6", CultureInfo.InvariantCulture)));
    }

    public static bool TryParseBlockId(string blockId, out int index)
    {
        index = -1;
        try
        {
            var text = Encoding.ASCII.GetString(Convert.FromBase64String(blockId));
            return text.Length == 6 && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out index);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
