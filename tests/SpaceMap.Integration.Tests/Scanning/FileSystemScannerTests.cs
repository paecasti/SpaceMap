using SpaceMap.Core.Domain;
using SpaceMap.Infrastructure.Scanning;

namespace SpaceMap.Integration.Tests.Scanning;

public sealed class FileSystemScannerTests
{
    [Fact]
    public async Task ScanAsync_TraversesDeepTreeAndAggregatesChildrenInPostOrder()
    {
        const int levels = 950;
        var root = Directory.CreateTempSubdirectory("sm-").FullName;
        var paths = new List<string> { root };
        for (var i = 0; i < levels; i++)
        {
            paths.Add(Path.Combine(paths[^1], "d"));
        }

        var leaf = Path.Combine(paths[^1], "leaf");
        try
        {
            Directory.CreateDirectory(paths[^1]);
            File.WriteAllBytes(leaf, [1, 2, 3]);
            var scanner = new FileSystemScanner(new OmissionClassifier());
            var nodes = new List<PathNode>();
            long progress = 0;
            var result = await scanner.ScanAsync(
                "deep", new ScanScope(ScopeMode.SinglePath, [root]), CancellationToken.None,
                count => progress = count, null, (batch, _) =>
                {
                    nodes.AddRange(batch);
                    return Task.CompletedTask;
                });

            Assert.Empty(result.OmittedItems);
            Assert.Equal(levels + 2, nodes.Count);
            Assert.Equal(nodes.Count, result.EntriesProcessed);
            Assert.Equal(result.EntriesProcessed, progress);
            Assert.Equal(NodeKind.File, nodes[0].Kind);
            Assert.Equal(levels + 1, nodes[0].Depth);
            Assert.Null(nodes[^1].ParentNodeId);
            Assert.Equal(root, nodes[^1].FullPath);
            for (var i = 1; i < nodes.Count; i++)
            {
                var directory = nodes[i];
                Assert.Equal(nodes[i - 1].ParentNodeId, directory.NodeId);
                Assert.Equal(levels + 1 - i, directory.Depth);
                Assert.Equal(1, directory.DirectChildCount);
                Assert.Equal(i, directory.DescendantCount);
                Assert.Equal(3, directory.RealSizeBytes);
                Assert.Equal(3, directory.LogicalSizeBytes);
            }
        }
        finally
        {
            if (File.Exists(leaf))
            {
                File.Delete(leaf);
            }

            for (var i = paths.Count - 1; i >= 0; i--)
            {
                if (Directory.Exists(paths[i]))
                {
                    Directory.Delete(paths[i]);
                }
            }
        }
    }
}
