using SpaceMap.Core.Application.Navigation;

namespace SpaceMap.App.ViewModels;

public sealed class ResultsSummaryViewModel : ObservableObject
{
    private IReadOnlyList<ListChildItem> _topItems = [];

    public IReadOnlyList<ListChildItem> TopItems
    {
        get => _topItems;
        private set => SetProperty(ref _topItems, value);
    }

    public void Show(IEnumerable<ListChildItem> items)
    {
        TopItems = items.Where(item => item.RealSizeBytes > 0)
            .OrderByDescending(item => item.RealSizeBytes).ToArray();
    }
}
