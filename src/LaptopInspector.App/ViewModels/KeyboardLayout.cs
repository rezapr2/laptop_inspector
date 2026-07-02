using System.Collections.ObjectModel;

namespace LaptopInspector.App.ViewModels;

/// <summary>
/// Builds a US ANSI keyboard layout. Each <see cref="KeyCap.KeyId"/> matches the
/// <see cref="System.Windows.Input.Key"/> enum name so the view can look keys up
/// directly from key events.
/// </summary>
internal static class KeyboardLayout
{
    public static IEnumerable<ObservableCollection<KeyCap>> Build()
    {
        yield return Row(
            K("Esc", "Escape"), K("F1", "F1"), K("F2", "F2"), K("F3", "F3"), K("F4", "F4"),
            K("F5", "F5"), K("F6", "F6"), K("F7", "F7"), K("F8", "F8"),
            K("F9", "F9"), K("F10", "F10"), K("F11", "F11"), K("F12", "F12"));

        yield return Row(
            K("`", "OemTilde"), K("1", "D1"), K("2", "D2"), K("3", "D3"), K("4", "D4"), K("5", "D5"),
            K("6", "D6"), K("7", "D7"), K("8", "D8"), K("9", "D9"), K("0", "D0"),
            K("-", "OemMinus"), K("=", "OemPlus"), K("Backspace", "Back", 2));

        yield return Row(
            K("Tab", "Tab", 1.5), K("Q", "Q"), K("W", "W"), K("E", "E"), K("R", "R"), K("T", "T"),
            K("Y", "Y"), K("U", "U"), K("I", "I"), K("O", "O"), K("P", "P"),
            K("[", "OemOpenBrackets"), K("]", "OemCloseBrackets"), K("\\", "Oem5", 1.5));

        yield return Row(
            K("Caps", "CapsLock", 1.8), K("A", "A"), K("S", "S"), K("D", "D"), K("F", "F"), K("G", "G"),
            K("H", "H"), K("J", "J"), K("K", "K"), K("L", "L"),
            K(";", "OemSemicolon"), K("'", "OemQuotes"), K("Enter", "Return", 2.2));

        yield return Row(
            K("Shift", "LeftShift", 2.4), K("Z", "Z"), K("X", "X"), K("C", "C"), K("V", "V"), K("B", "B"),
            K("N", "N"), K("M", "M"), K(",", "OemComma"), K(".", "OemPeriod"),
            K("/", "OemQuestion"), K("Shift", "RightShift", 2.4));

        yield return Row(
            K("Ctrl", "LeftCtrl", 1.4), K("Win", "LWin", 1.2), K("Alt", "LeftAlt", 1.2),
            K("Space", "Space", 6), K("Alt", "RightAlt", 1.2), K("Ctrl", "RightCtrl", 1.4),
            K("Left", "Left"), K("Up", "Up"), K("Down", "Down"), K("Right", "Right"));
    }

    private static KeyCap K(string label, string keyId, double width = 1.0) => new(label, keyId, width);

    private static ObservableCollection<KeyCap> Row(params KeyCap[] keys) => new(keys);
}
