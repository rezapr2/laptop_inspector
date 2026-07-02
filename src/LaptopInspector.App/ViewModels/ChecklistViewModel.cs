using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using LaptopInspector.App.Infrastructure;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.ViewModels;

/// <summary>Manual cosmetic / physical inspection checklist, grouped by area.</summary>
public sealed partial class ChecklistViewModel : ViewModelBase
{
    public ChecklistViewModel(IInspectionSession session)
    {
        Items = new ObservableCollection<ChecklistItemViewModel>(
            session.Checklist.Select(i => new ChecklistItemViewModel(i)));

        GroupedView = CollectionViewSource.GetDefaultView(Items);
        GroupedView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ChecklistItemViewModel.Category)));
    }

    public override string Title => "Manual Checklist";
    public override string Glyph => "";

    public ObservableCollection<ChecklistItemViewModel> Items { get; }
    public ICollectionView GroupedView { get; }

    /// <summary>Rating options bound to each item's selector.</summary>
    public IReadOnlyList<ChecklistRating> Ratings { get; } =
        Enum.GetValues<ChecklistRating>();
}
