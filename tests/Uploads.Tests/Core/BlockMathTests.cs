using System.Text;
using Uploads.Core.Uploads;
using Xunit;

namespace Uploads.Tests.Core;

public class BlockMathTests
{
    private const int FourMb = 4 * 1024 * 1024;

    [Theory]
    [InlineData(0, 4, 0)]
    [InlineData(1, 4, 1)]
    [InlineData(4, 4, 1)]
    [InlineData(5, 4, 2)]
    [InlineData(8, 4, 2)]
    [InlineData(10, 4, 3)]
    public void BlockCount_RoundsUp(long size, int blockSize, int expected)
    {
        Assert.Equal(expected, BlockMath.BlockCount(size, blockSize));
    }

    [Fact]
    public void BlockCount_FiveGbFile_Is1280Blocks()
    {
        Assert.Equal(1280, BlockMath.BlockCount(5L * 1024 * 1024 * 1024, FourMb));
    }

    [Theory]
    [InlineData(10, 4, 0, 4)]
    [InlineData(10, 4, 1, 4)]
    [InlineData(10, 4, 2, 2)]   // last block is smaller
    [InlineData(8, 4, 1, 4)]    // exact multiple: last block is full
    [InlineData(3, 4, 0, 3)]    // file smaller than one block
    [InlineData(4, 4, 0, 4)]
    public void ExpectedBlockSize_OnlyLastBlockCanBeSmaller(long size, int blockSize, int index, long expected)
    {
        Assert.Equal(expected, BlockMath.ExpectedBlockSize(size, blockSize, index));
    }

    [Theory]
    [InlineData(10, 4)]
    [InlineData(8, 4)]
    [InlineData(1, 4)]
    [InlineData(5L * 1024 * 1024 * 1024 + 123, FourMb)]
    public void ExpectedBlockSize_AllBlocksTogether_EqualFileSize(long size, int blockSize)
    {
        var count = BlockMath.BlockCount(size, blockSize);
        long total = 0;

        for (var i = 0; i < count; i++)
        {
            total += BlockMath.ExpectedBlockSize(size, blockSize, i);
        }

        Assert.Equal(size, total);
    }

    [Fact]
    public void BlockId_FirstIndex_IsBase64OfSixDigits()
    {
        Assert.Equal("MDAwMDAw", BlockMath.BlockId(0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(1279)]
    [InlineData(999999)]
    public void BlockId_AlwaysHasSameLength(int index)
    {
        Assert.Equal(BlockMath.BlockId(0).Length, BlockMath.BlockId(index).Length);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(1279)]
    [InlineData(999999)]
    public void TryParseBlockId_RoundTrip_ReturnsSameIndex(int index)
    {
        var ok = BlockMath.TryParseBlockId(BlockMath.BlockId(index), out var parsed);

        Assert.True(ok);
        Assert.Equal(index, parsed);
    }

    [Theory]
    [InlineData("123")]       // too short
    [InlineData("1234567")]   // too long
    [InlineData("12345a")]    // not a number
    [InlineData("-00001")]    // sign not allowed
    [InlineData("+00001")]
    [InlineData(" 00001")]    // space not allowed
    [InlineData("")]
    public void TryParseBlockId_WrongText_ReturnsFalse(string text)
    {
        var id = Convert.ToBase64String(Encoding.ASCII.GetBytes(text));

        Assert.False(BlockMath.TryParseBlockId(id, out _));
    }

    [Fact]
    public void TryParseBlockId_NotBase64_ReturnsFalse()
    {
        Assert.False(BlockMath.TryParseBlockId("not-base64!", out _));
    }
}
