namespace DoubleSpace.Tests;

public class EngineTests
{
    private static Engine NewEngine(bool atStart = false)
    {
        var engine = new Engine
        {
            Contractions = Lists.ParseContractions(Lists.DefaultContractions),
        };
        engine.Reset(atStart);
        return engine;
    }

    // Plays keystrokes into a fake text box. '<' is Backspace. Keys are 100 ms apart.
    private static string Play(string keys, bool atStart = false, string before = "")
    {
        var engine = NewEngine(atStart);
        var box = before;
        long now = 0;
        foreach (var key in keys)
        {
            now += 100;
            var edit = key == '<' ? engine.Backspace() : engine.Type(key, now);
            if (edit is { } e) box = box[..^e.Delete] + e.Insert;
            if (edit is null or { PassKey: true })
                box = key == '<' ? box[..^1] : box + key;
        }
        return box;
    }

    [Theory]
    // double-space period
    [InlineData("hello  ", "hello. ")]
    [InlineData("done (ok)  ", "done (ok). ")]
    [InlineData("hello,  ", "hello,  ")]
    [InlineData("hello.  ", "hello.  ")]
    [InlineData("hello   ", "hello.  ")]
    [InlineData("  ", "  ")]
    // capitalization
    [InlineData("hi. there! you? yes", "hi. There! You? Yes")]
    [InlineData("one  two", "one. Two")]
    [InlineData("a\nb", "a\nB")]
    [InlineData("fruit, e.g. apples", "fruit, e.g. apples")]
    [InlineData("see example.com", "see example.com")]
    // lone "i"
    [InlineData("so i think i'm ok", "so I think I'm ok")]
    [InlineData("so i.e. this", "so i.e. this")]
    // contractions
    [InlineData("we dont, ", "we don't, ")]
    [InlineData("we Dont ", "we Don't ")]
    [InlineData("we DONT ", "we DON'T ")]
    [InlineData("so im here", "so I'm here")]
    [InlineData("its well ill ", "its well ill ")]
    [InlineData("we dont\n", "we don't\n")]
    // revert and override
    [InlineData("we dont <", "we dont ")]
    [InlineData("we dont <<", "we dont")]
    [InlineData("so i <<i ", "so i ")]
    [InlineData("a. b<b", "a. b")]
    public void Typing(string keys, string expected) => Assert.Equal(expected, Play(keys));

    [Fact]
    public void CapitalizesAtStartOfEmptyBoxOnly()
    {
        Assert.Equal("Hello", Play("hello", atStart: true));
        Assert.Equal("hello", Play("hello"));
        Assert.Equal("h", Play("h<h", atStart: true));
    }

    [Fact]
    public void LeavesTailOfAWordAloneAfterTheCursorMoved() =>
        Assert.Equal("ski ", Play("i ", before: "sk"));

    [Fact]
    public void SlowSecondSpaceIsJustASpace()
    {
        var engine = NewEngine();
        engine.Type('a', 0);
        engine.Type(' ', 100);
        Assert.Null(engine.Type(' ', 100 + Engine.DoubleSpaceMs + 1));
    }

    [Fact]
    public void ResetForgetsWhatWasTyped()
    {
        var engine = NewEngine();
        engine.Type('a', 0);
        engine.Type(' ', 100);
        engine.Reset();
        Assert.Null(engine.Type(' ', 200));
    }
}
