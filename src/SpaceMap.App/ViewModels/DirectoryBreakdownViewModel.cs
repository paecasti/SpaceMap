using System.Collections.ObjectModel;
using SpaceMap.Core.Application.Navigation;
using SpaceMap.Core.Domain;

namespace SpaceMap.App.ViewModels;

public sealed class DirectoryBreakdownViewModel : ObservableObject
{
    private long? _minimumSizeBytes;
    private SortMode _sortMode = SortMode.RealDesc;

    public ObservableCollection<ListChildItem> Items { get; } = [];

    public const int PageSize = 500;
    public int Offset { get; private set; }
    public int Total { get; private set; }
    public string Range => Total == 0 ? "0 items" : $"{Offset + 1:N0}–{Offset + Items.Count:N0} of {Total:N0}";

    public void SetPage(ChildListingResult page, int offset)
    {
        Offset = offset;
        Total = page.Total;
        Items.Clear();
        foreach (var item in page.Items)
        {
            Items.Add(item);
        }
        RaisePropertyChanged(nameof(Range));
    }

    public long? MinimumSizeBytes
    {
        get => _minimumSizeBytes;
        set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            SetProperty(ref _minimumSizeBytes, value);
        }
    }

    public SortMode SortMode
    {
        get => _sortMode;
        set => SetProperty(ref _sortMode, value);
    }
}
