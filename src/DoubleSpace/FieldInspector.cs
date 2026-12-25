using System.Text.RegularExpressions;
using System.Windows.Automation;

namespace DoubleSpace;

internal enum Field { Unknown, Protected, Empty, HasText }

/// <summary>
/// Reads the focused box through UI Automation on a worker thread (never inside the keyboard hook).
/// Until the answer for the current focus is in, the state is Unknown and nothing is changed.
/// </summary>
internal sealed partial class FieldInspector
{
    private volatile Field _field = Field.Unknown;
    private int _generation;

    public Field Current => _field;

    public FieldInspector()
    {
        // Catches focus moved by the app itself, such as a password dialog opening.
        Task.Run(() => Automation.AddAutomationFocusChangedEventHandler((_, _) => Refresh()));
    }

    public void Refresh()
    {
        _field = Field.Unknown;
        var mine = Interlocked.Increment(ref _generation);
        Task.Run(async () =>
        {
            await Task.Delay(30); // let the click or Tab land first
            var result = Inspect();
            if (mine == Volatile.Read(ref _generation)) _field = result;
        });
    }

    private static Field Inspect()
    {
        try
        {
            var element = AutomationElement.FocusedElement;
            if (element is null) return Field.Unknown;
            var info = element.Current;
            if (info.IsPassword) return Field.Protected;
            if (info.ControlType == ControlType.Edit && IsProtectedName($"{info.Name} {info.AutomationId}"))
                return Field.Protected;

            if (info.ControlType != ControlType.Edit && info.ControlType != ControlType.Document)
                return Field.HasText;
            if (element.TryGetCurrentPattern(TextPattern.Pattern, out var text))
                return ((TextPattern)text).DocumentRange.GetText(2).Trim('\r', '\n').Length == 0
                    ? Field.Empty : Field.HasText;
            if (element.TryGetCurrentPattern(ValuePattern.Pattern, out var value))
                return ((ValuePattern)value).Current.Value.Length == 0 ? Field.Empty : Field.HasText;
            return Field.HasText;
        }
        catch (Exception) // UIA providers in other apps throw many things; any failure means "don't touch"
        {
            return Field.Unknown;
        }
    }

    internal static bool IsProtectedName(string name) => ProtectedName().IsMatch(name);

    [GeneratedRegex(@"e-?mail|password|passwd|passcode|user ?name|user ?id|log ?in|\burl\b|web ?address|address and search|enter address",
        RegexOptions.IgnoreCase)]
    private static partial Regex ProtectedName();
}
