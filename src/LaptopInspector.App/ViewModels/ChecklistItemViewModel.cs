using CommunityToolkit.Mvvm.ComponentModel;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.ViewModels;

/// <summary>Editable wrapper around a <see cref="ChecklistItem"/> that writes edits back to the model.</summary>
public sealed partial class ChecklistItemViewModel : ObservableObject
{
    private readonly ChecklistItem _model;

    public ChecklistItemViewModel(ChecklistItem model) => _model = model;

    public string Category => _model.Category;
    public string Title => _model.Title;

    public ChecklistRating Rating
    {
        get => _model.Rating;
        set
        {
            if (_model.Rating == value)
            {
                return;
            }

            _model.Rating = value;
            OnPropertyChanged();
        }
    }

    public string? Notes
    {
        get => _model.Notes;
        set
        {
            if (_model.Notes == value)
            {
                return;
            }

            _model.Notes = value;
            OnPropertyChanged();
        }
    }
}
