namespace DoubleSpace.Tests;

public class ListsTests
{
    [Fact]
    public void ParsingSkipsCommentsAndBadLines()
    {
        var map = Lists.ParseContractions("# x\r\nDont = don't\r\nbroken\r\n=x\r\n");
        Assert.Equal(["dont"], map.Keys);
        Assert.Contains("code", Lists.ParseApps(Lists.DefaultExcludedApps));
    }

    [Theory]
    [InlineData("Email", true)]
    [InlineData("Address and search bar", true)]
    [InlineData("User name", true)]
    [InlineData("Message", false)]
    [InlineData("Street address", false)]
    public void RecognizesProtectedFieldNames(string name, bool expected) =>
        Assert.Equal(expected, FieldInspector.IsProtectedName(name));
}
