namespace DoubleSpace;

/// <summary>The two user-editable text files in %AppData%\DoubleSpace.</summary>
internal static class Lists
{
    public static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DoubleSpace");

    public static string ExcludedAppsFile => Path.Combine(Folder, "excluded-apps.txt");
    public static string ContractionsFile => Path.Combine(Folder, "contractions.txt");

    internal const string DefaultExcludedApps = """
        # One program name per line, without ".exe". DoubleSpace does nothing in these.
        WindowsTerminal
        cmd
        powershell
        pwsh
        conhost
        mintty
        alacritty
        wezterm-gui
        putty
        Code
        Code - Insiders
        Cursor
        Windsurf
        devenv
        rider64
        idea64
        pycharm64
        webstorm64
        clion64
        studio64
        sublime_text
        notepad++
        nvim-qt
        gvim
        """;

    internal const string DefaultContractions = """
        # without apostrophe = with apostrophe. Only add spellings that are not real words.
        arent=aren't
        cant=can't
        couldnt=couldn't
        couldve=could've
        didnt=didn't
        doesnt=doesn't
        dont=don't
        hadnt=hadn't
        hasnt=hasn't
        havent=haven't
        heres=here's
        hes=he's
        im=I'm
        isnt=isn't
        itll=it'll
        ive=I've
        mustnt=mustn't
        neednt=needn't
        shes=she's
        shouldnt=shouldn't
        shouldve=should've
        thats=that's
        theres=there's
        theyd=they'd
        theyll=they'll
        theyre=they're
        theyve=they've
        wasnt=wasn't
        werent=weren't
        weve=we've
        whats=what's
        wheres=where's
        whos=who's
        wont=won't
        wouldnt=wouldn't
        wouldve=would've
        youd=you'd
        youll=you'll
        youre=you're
        youve=you've
        """;

    public static void CreateDefaults()
    {
        Directory.CreateDirectory(Folder);
        if (!File.Exists(ExcludedAppsFile)) File.WriteAllText(ExcludedAppsFile, DefaultExcludedApps);
        if (!File.Exists(ContractionsFile)) File.WriteAllText(ContractionsFile, DefaultContractions);
    }

    internal static IEnumerable<string> Entries(string text) =>
        text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#');

    internal static HashSet<string> ParseApps(string text) =>
        new(Entries(text), StringComparer.OrdinalIgnoreCase);

    internal static Dictionary<string, string> ParseContractions(string text)
    {
        var map = new Dictionary<string, string>();
        foreach (var line in Entries(text))
        {
            var parts = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (parts is [{ Length: > 0 } from, { Length: > 0 } to]) map[from.ToLowerInvariant()] = to;
        }
        return map;
    }

    /// <summary>The file's text, or the default when it is missing or locked by an editor.</summary>
    public static string Read(string file, string fallback)
    {
        try { return File.ReadAllText(file); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return fallback; }
    }
}
