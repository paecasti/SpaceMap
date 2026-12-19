using System.Diagnostics;
using SpaceMap.Core.Domain;

namespace SpaceMap.Infrastructure.Scanning;

public sealed class FileSystemScanner(OmissionClassifier omissionClassifier)
{
    private const int DefaultBatchSize = 4096;

    public async Task<ScanExecutionResult> ScanAsync(
        string scanId,
        ScanScope scope,
        CancellationToken cancellationToken,
        Action<long>? onEntriesProcessed,
        Action<OmittedItem>? onOmission,
        Func<IReadOnlyList<PathNode>, CancellationToken, Task> onNodesBatchPersisted)
    {
        var stopwatch = Stopwatch.StartNew();
        var normalizedRoots = ResolveRoots(scope);
        if (normalizedRoots.Count == 0)
        {
            throw new InvalidOperationException("At least one readable root path is required.");
        }

        var pendingNodes = new List<PathNode>(DefaultBatchSize);
        var omissions = new List<OmittedItem>();
        long entriesProcessed = 0;

        async Task FlushPendingNodesAsync()
        {
            if (pendingNodes.Count == 0)
            {
                return;
            }

            var batch = pendingNodes.ToArray();
            pendingNodes.Clear();
            await onNodesBatchPersisted(batch, cancellationToken);
        }

        void RecordOmission(OmittedItem item)
        {
            omissions.Add(item);
            onOmission?.Invoke(item);
        }

        foreach (var root in normalizedRoots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!Directory.Exists(root))
            {
                RecordOmission(omissionClassifier.PathUnavailable(scanId, root, "The configured root path does not exist."));
                continue;
            }

            foreach (var node in WalkDirectory(scanId, root, cancellationToken, RecordOmission))
            {
                entriesProcessed++;
                onEntriesProcessed?.Invoke(entriesProcessed);
                pendingNodes.Add(node);
                if (pendingNodes.Count >= DefaultBatchSize)
                {
                    await FlushPendingNodesAsync();
                }
            }
        }

        await FlushPendingNodesAsync();
        stopwatch.Stop();

        return new ScanExecutionResult(
            omissions,
            entriesProcessed,
            stopwatch.ElapsedMilliseconds,
            omissions.Any(x => x.AffectsPartialResult));
    }

    private IEnumerable<PathNode> WalkDirectory(
        string scanId, string root, CancellationToken cancellationToken, Action<OmittedItem> recordOmission)
    {
        // Keep unfinished directories on the heap. Emit each parent after all its children.
        var stack = new Stack<DirectoryFrame>();
        stack.Push(new DirectoryFrame(root, null));
        try
        {
            while (stack.TryPeek(out var current))
            {
                cancellationToken.ThrowIfCancellationRequested();
                FileSystemInfo? entry = null;
                long size = 0;
                bool isLink = false;
                try
                {
                    current.Entries ??= new DirectoryInfo(current.Path).EnumerateFileSystemInfos().GetEnumerator();
                    if (current.Entries.MoveNext())
                    {
                        entry = current.Entries.Current;
                        isLink = entry.Attributes.HasFlag(FileAttributes.ReparsePoint);
                        if (!isLink && entry is FileInfo file && file.Exists)
                        {
                            size = file.Length;
                        }
                    }
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
                {
                    var path = entry?.FullName ?? current.Path;
                    recordOmission(ex is UnauthorizedAccessException
                        ? omissionClassifier.PermissionDenied(scanId, path, ex.Message)
                        : omissionClassifier.IoError(scanId, path, ex.Message));
                    current.Partial = true;
                    // A failed enumerator cannot be resumed. A failed entry can be skipped.
                    if (entry is not null)
                    {
                        continue;
                    }
                }

                if (entry is null)
                {
                    stack.Pop().Dispose();
                    var directory = current.ToNode(scanId, stack.Count);
                    if (stack.TryPeek(out var parent))
                    {
                        parent.AddChild(directory);
                    }

                    yield return directory;
                }
                else if (isLink)
                {
                    recordOmission(omissionClassifier.SymlinkSkipped(scanId, entry.FullName));
                    current.Partial = true;
                }
                else if (entry is DirectoryInfo)
                {
                    stack.Push(new DirectoryFrame(entry.FullName, current.NodeId));
                }
                else
                {
                    var node = new PathNode(
                        Guid.NewGuid().ToString("N"), scanId, current.NodeId, entry.FullName,
                        entry.Name, NodeKind.File, stack.Count, size, size, 0, 0, false);
                    current.AddChild(node);
                    yield return node;
                }
            }
        }
        finally
        {
            foreach (var frame in stack)
            {
                frame.Dispose();
            }
        }
    }

    private static IReadOnlyList<string> ResolveRoots(ScanScope scope)
    {
        if (scope.Mode != ScopeMode.AllLocalDrives)
        {
            return scope.RootPaths.Select(NormalizePath).ToArray();
        }

        return DriveInfo.GetDrives()
            .Where(drive => drive.DriveType is DriveType.Fixed or DriveType.Removable)
            .Select(drive => NormalizePath(drive.RootDirectory.FullName))
            .ToArray();
    }

    private static string NormalizePath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        return fullPath.EndsWith(Path.DirectorySeparatorChar) && fullPath.Length > Path.GetPathRoot(fullPath)!.Length
            ? fullPath.TrimEnd(Path.DirectorySeparatorChar)
            : fullPath;
    }

    private static string GetLabel(string path)
    {
        var root = Path.GetPathRoot(path);
        if (string.Equals(root, path, StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        return Path.GetFileName(path);
    }

    private sealed class DirectoryFrame(string path, string? parentNodeId) : IDisposable
    {
        private long realSize;
        private long logicalSize;
        private int directChildren;
        private int descendants;

        public string Path { get; } = path;
        public string NodeId { get; } = Guid.NewGuid().ToString("N");
        public IEnumerator<FileSystemInfo>? Entries { get; set; }
        public bool Partial { get; set; }

        public void AddChild(PathNode child)
        {
            directChildren++;
            descendants += 1 + child.DescendantCount;
            realSize += child.RealSizeBytes;
            logicalSize += child.LogicalSizeBytes;
            Partial |= child.Partial;
        }

        public PathNode ToNode(string scanId, int depth) =>
            new(NodeId, scanId, parentNodeId, Path, GetLabel(Path), NodeKind.Directory,
                depth, realSize, logicalSize, directChildren, descendants, Partial);

        public void Dispose() => Entries?.Dispose();
    }
}

public sealed record ScanExecutionResult(
    IReadOnlyList<OmittedItem> OmittedItems,
    long EntriesProcessed,
    long ElapsedMs,
    bool IsPartial);
