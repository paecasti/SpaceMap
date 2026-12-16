using System.IO;
using FluentAssertions;
using SpaceMap.App.Services;
using SpaceMap.App.ViewModels;
using SpaceMap.Core.Application.Contracts;
using SpaceMap.Core.Application.Navigation;
using SpaceMap.Core.Application.Scanning;
using SpaceMap.Core.Domain;
using SpaceMap.Infrastructure.Persistence;

namespace SpaceMap.Desktop.Tests.Navigation;

#pragma warning disable CS0067

public sealed class TreemapNavigationTests
{
    [Fact]
    public async Task SelectingAndClearingRows_UpdatesBothPathCommands()
    {
        var service = new FakeNavigationDiskScanService();
        var vm = new MainWindowViewModel(service, CreateCoordinator(service));
        await vm.InitializeAsync();
        var openStates = new List<bool>();
        var copyStates = new List<bool>();
        vm.OpenSelectedPathCommand.CanExecuteChanged += (_, _) => openStates.Add(vm.OpenSelectedPathCommand.CanExecute(null));
        vm.CopySelectedPathCommand.CanExecuteChanged += (_, _) => copyStates.Add(vm.CopySelectedPathCommand.CanExecute(null));

        var row = vm.DirectoryBreakdown.Items.Single();
        row.Name.Should().Be("child");
        vm.Results.SelectedItem = row;
        vm.Results.SelectedItem = null;

        openStates.Should().Equal(true, false);
        copyStates.Should().Equal(true, false);
    }

    [Fact]
    public async Task PagingAndFiltering_ReachLastRowAndResetOffset()
    {
        var service = new FakeNavigationDiskScanService { ItemCount = 501 };
        var vm = new MainWindowViewModel(service, CreateCoordinator(service));
        await vm.InitializeAsync();
        vm.DirectoryBreakdown.Items.Should().HaveCount(500);
        vm.PreviousPageCommand.CanExecute(null).Should().BeFalse();
        vm.NextPageCommand.CanExecute(null).Should().BeTrue();

        vm.Results.SelectedItem = vm.DirectoryBreakdown.Items.First();
        vm.NextPageCommand.Execute(null);
        vm.DirectoryBreakdown.Items.Single().RealSizeBytes.Should().Be(1);
        vm.Results.SelectedItem.Should().BeNull();
        vm.NextPageCommand.CanExecute(null).Should().BeFalse();
        vm.PreviousPageCommand.CanExecute(null).Should().BeTrue();

        vm.DirectoryBreakdown.MinimumSizeBytes = 500;
        vm.DirectoryBreakdown.Offset.Should().Be(0);
        vm.DirectoryBreakdown.Items.Select(x => x.RealSizeBytes).Should().Equal(501L, 500L);
        vm.DirectoryBreakdown.MinimumSizeBytes = null;
        vm.DirectoryBreakdown.Total.Should().Be(501);
    }

    [Fact]
    public async Task NavigateCommand_LoadsListingIntoViewModel()
    {
        var service = new FakeNavigationDiskScanService();
        var viewModel = new MainWindowViewModel(service, CreateCoordinator(service));

        await viewModel.InitializeAsync();
        viewModel.NavigateCommand.Execute(@"C:\demo\folder");
        await Task.Delay(300);

        viewModel.DirectoryBreakdown.Items.Should().NotBeEmpty();
        viewModel.Navigation.BreadcrumbItems.Should().HaveCountGreaterThan(0);
    }

    private static StartupRestoreCoordinator CreateCoordinator(IDiskScanService service)
    {
        var paths = new AppDataPaths(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        var factory = new SqliteConnectionFactory(paths);
        var initializer = new SchemaInitializer(factory);
        initializer.InitializeAsync().GetAwaiter().GetResult();
        return new StartupRestoreCoordinator(service, new ViewStateRepository(factory));
    }
}

internal sealed class FakeNavigationDiskScanService : IDiskScanService
{
    public int ItemCount { get; init; } = 1;
    public event EventHandler<ScanProgressEvent>? ScanProgressChanged;
    public event EventHandler<PartialBreakdownEvent>? PartialBreakdownPublished;
    public event EventHandler<ScanIssueEvent>? ScanIssueReported;

    public Task<CancelScanResponse> CancelScanAsync(string scanId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new CancelScanResponse(ScanStatus.Cancelled));

    public Task<SpaceMap.Core.Application.Actions.NativeActionResult> CopyPathAsync(string path, CancellationToken cancellationToken = default) =>
        Task.FromResult(new SpaceMap.Core.Application.Actions.NativeActionResult(true, null, "ok"));

    public Task<ChildListingResult> ListChildrenAsync(string scanId, string path, SortMode sort, long? minimumSizeBytes, int limit, int offset, CancellationToken cancellationToken = default)
    {
        var rows = Enumerable.Range(1, ItemCount).Reverse()
            .Where(size => size >= (minimumSizeBytes ?? 0))
            .Select(size => new ListChildItem(Path.Combine(path, ItemCount == 1 ? "child" : $"child-{size}"),
                NodeKind.Directory, size, size, false)).ToArray();
        return Task.FromResult(new ChildListingResult(path, rows.Skip(offset).Take(limit).ToArray(),
            rows.Length, false, 0, [new BreadcrumbItem(@"C:\demo", "demo"), new BreadcrumbItem(path, "child")]));
    }

    public Task<SpaceMap.Core.Application.Actions.NativeActionResult> OpenPathAsync(string path, CancellationToken cancellationToken = default) =>
        Task.FromResult(new SpaceMap.Core.Application.Actions.NativeActionResult(true, null, "ok"));

    public Task<RestoreSnapshotResult?> RestoreLastSnapshotAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<RestoreSnapshotResult?>(new RestoreSnapshotResult("scan-nav", true, ScanStatus.Completed, [@"C:\demo"], new ViewStateDto("scan-nav", @"C:\demo", [@"C:\demo"], SortMode.RealDesc, null, null, DateTimeOffset.UtcNow), []));

    public Task<StartScanResponse> StartScanAsync(ScanScope scope, CancellationToken cancellationToken = default) =>
        Task.FromResult(new StartScanResponse("scan-nav", DateTimeOffset.UtcNow));
}

#pragma warning restore CS0067
