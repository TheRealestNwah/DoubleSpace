using System.Text;

namespace DoubleSpace;

/// <summary>Replace the last <see cref="Delete"/> characters with <see cref="Insert"/>.</summary>
/// <param name="PassKey">When false the pressed key is swallowed; when true it is sent after the edit.</param>
internal readonly record struct Edit(int Delete, string Insert, bool PassKey);

/// <summary>
/// Decides what to change, from nothing but what has been typed since the cursor was last moved.
/// Has no Windows dependencies.
/// </summary>
internal sealed class Engine
{
    // shortcut: a guess at the macOS timing, adjust after the Mac parity test.
    internal const long DoubleSpaceMs = 700;

    private static readonly string[] Abbreviations = ["e.g", "i.e", "etc", "vs"];

    private readonly StringBuilder _text = new();
    private readonly HashSet<int> _capitalized = [];   // positions we capitalized
    private readonly HashSet<int> _overridden = [];    // positions the user deleted a capital from
    private bool _atStart;                             // _text[0] is the start of the text box
    private long _spaceAt;
    private (string Original, string Fixed)? _revert;

    public IReadOnlyDictionary<string, string> Contractions { get; set; } =
        new Dictionary<string, string>();

    /// <summary>The cursor moved or the focus changed: forget everything.</summary>
    public void Reset(bool atStart = false)
    {
        _text.Clear();
        _capitalized.Clear();
        _overridden.Clear();
        _atStart = atStart;
        _revert = null;
    }

    /// <summary>The focused box turned out to be empty.</summary>
    public void MarkEmpty()
    {
        if (_text.Length == 0) _atStart = true;
    }

    public Edit? Type(char c, long now)
    {
        _revert = null;
        if (c == ' ') return Space(now);

        if (c is ',' or '.' or '!' or '?' or ';' or ':' or ')' or '\n')
        {
            var fix = FixWord(c);
            _text.Append(c);
            return fix;
        }

        if (char.IsLower(c) && ShouldCapitalize())
        {
            _capitalized.Add(_text.Length);
            var upper = char.ToUpperInvariant(c);
            _text.Append(upper);
            return new Edit(0, upper.ToString(), false);
        }

        _text.Append(c);
        return null;
    }

    /// <returns>An edit when Backspace should revert a contraction fix, otherwise null.</returns>
    public Edit? Backspace()
    {
        if (_revert is var (original, replacement))
        {
            _revert = null;
            _text.Remove(_text.Length - replacement.Length, replacement.Length).Append(original);
            return new Edit(replacement.Length, original, false);
        }

        if (_text.Length == 0)
        {
            _atStart = false;
            return null;
        }

        _text.Length--;
        if (_capitalized.Remove(_text.Length)) _overridden.Add(_text.Length);
        return null;
    }

    private Edit? Space(long now)
    {
        int n = _text.Length;
        if (n >= 2 && _text[n - 1] == ' ' && now - _spaceAt <= DoubleSpaceMs && EndsWord(n - 2))
        {
            _text[n - 1] = '.';
            _text.Append(' ');
            _spaceAt = 0;
            return new Edit(1, ". ", false);
        }

        _spaceAt = now;
        var fix = FixWord(' ');
        _text.Append(' ');
        return fix;
    }

    private bool EndsWord(int i) =>
        char.IsLetterOrDigit(_text[i]) ||
        (_text[i] is ')' or ']' or '"' or '\'' && i > 0 && char.IsLetterOrDigit(_text[i - 1]));

    // Fixes the word just finished by the terminator: lone "i" or a safe contraction.
    private Edit? FixWord(char terminator)
    {
        int start = _text.Length;
        while (start > 0 && (char.IsLetter(_text[start - 1]) || _text[start - 1] is '\'' or '’')) start--;
        if (start == _text.Length) return null;
        // The word must be known to be whole, not the tail of one the cursor landed in.
        if (start == 0 ? !_atStart : !char.IsWhiteSpace(_text[start - 1])) return null;

        var word = _text.ToString(start, _text.Length - start);
        var lower = word.ToLowerInvariant().Replace('’', '\'');
        string fixedWord;

        if (lower is "i" or "i'm" or "i'll" or "i've" or "i'd")
        {
            // "i." is usually the start of "i.e."
            if (word[0] != 'i' || terminator == '.' || _overridden.Contains(start)) return null;
            fixedWord = "I" + word[1..];
            _capitalized.Add(start);
        }
        else if (Contractions.TryGetValue(lower, out var replacement))
        {
            fixedWord = MatchCase(word, replacement);
        }
        else
        {
            return null;
        }

        _text.Remove(start, word.Length).Append(fixedWord);
        var tail = terminator == '\n' ? "" : terminator.ToString();
        // Enter may have sent the message, so it cannot be reverted; "I" is not a contraction fix.
        if (tail.Length > 0 && Contractions.ContainsKey(lower))
            _revert = (word + tail, fixedWord + tail);
        return new Edit(word.Length, fixedWord + tail, tail.Length == 0);
    }

    private static string MatchCase(string typed, string replacement)
    {
        if (typed.Length > 1 && typed.All(char.IsUpper)) return replacement.ToUpperInvariant();
        return char.IsUpper(typed[0])
            ? char.ToUpperInvariant(replacement[0]) + replacement[1..]
            : replacement;
    }

    private bool ShouldCapitalize()
    {
        int n = _text.Length;
        if (_overridden.Contains(n)) return false;
        if (n == 0) return _atStart;
        if (_text[n - 1] == '\n') return true;
        if (!char.IsWhiteSpace(_text[n - 1])) return false;

        int i = n - 1;
        while (i >= 0 && _text[i] == ' ') i--;
        if (i < 0) return _atStart;
        if (_text[i] == '\n') return true;
        while (i >= 0 && _text[i] is '"' or '\'' or ')' or ']') i--;
        if (i < 0 || _text[i] is not ('.' or '!' or '?')) return false;

        var before = _text.ToString(0, i);
        var last = before[(before.LastIndexOfAny([' ', '\n', '(']) + 1)..];
        return !Abbreviations.Contains(last, StringComparer.OrdinalIgnoreCase);
    }
}
