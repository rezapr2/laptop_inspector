namespace LaptopInspector.App.Infrastructure;

/// <summary>Abstracts Win32 file dialogs and message boxes so view-models stay testable.</summary>
public interface IDialogService
{
    /// <summary>Shows a Save dialog and returns the chosen path, or null if cancelled.</summary>
    string? SaveFile(string title, string defaultFileName, string filter);

    /// <summary>Shows an Open dialog and returns the chosen path, or null if cancelled.</summary>
    string? OpenFile(string title, string filter);

    void ShowInformation(string message, string title = "Laptop Inspector");
    void ShowError(string message, string title = "Laptop Inspector");
    bool Confirm(string message, string title = "Laptop Inspector");
}
