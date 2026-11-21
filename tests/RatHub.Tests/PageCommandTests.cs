using RatHub.Core;
using Xunit;

namespace RatHub.Tests;

public class PageCommandTests
{
    [Theory]
    [InlineData("toggle")]
    [InlineData("close")]
    [InlineData("fill")]
    [InlineData("ready")]
    [InlineData("noscript")]
    [InlineData("resend")]
    public void The_plain_verbs_parse(string verb)
    {
        Assert.IsNotType<PageCommand.Unknown>(PageCommand.Parse(PageCommand.Prefix + verb));
    }

    [Fact]
    public void Put_and_take_carry_their_ids()
    {
        Assert.Equal(new PageCommand.Put(55, 7), PageCommand.Parse(PageCommand.Prefix + "put|55|7"));
        Assert.Equal(new PageCommand.Take(7, 0), PageCommand.Parse(PageCommand.Prefix + "take|7|0"));
        Assert.Equal(new PageCommand.Fill(0), PageCommand.Parse(PageCommand.Prefix + "fill"));
        Assert.Equal(new PageCommand.Fill(30), PageCommand.Parse(PageCommand.Prefix + "fill|30"));
        Assert.Equal(new PageCommand.Note("hi|there"), PageCommand.Parse(PageCommand.Prefix + "diag|hi|there"));
    }

    [Theory]
    [InlineData("slmod|rathub|put|0|7")]
    [InlineData("slmod|rathub|put|-1|7")]
    [InlineData("slmod|rathub|put|5")]
    [InlineData("slmod|rathub|take|7|x")]
    [InlineData("slmod|rathub|fill|x")]
    [InlineData("slmod|traphub|toggle")]
    public void Anything_else_is_unknown_and_never_acted_on(string message)
    {
        Assert.IsType<PageCommand.Unknown>(PageCommand.Parse(message));
    }
}
