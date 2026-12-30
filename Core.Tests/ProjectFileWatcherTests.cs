using T3.Core.Resource;
using T3.Core.Utils;
using Xunit;

namespace Core.Tests;

public sealed class ProjectFileWatcherTests : IDisposable
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RenameNotifiesBothPathsWithoutMovingHooks(bool moveFolder)
    {
        var source = _root + "/art";
        var destination = _root + "/saved";
        var suffix = moveFolder ? "/nested/image.png" : "";
        var target = destination + suffix;
        var replacement = _root + "/replacement.tmp";
        if (moveFolder)
            Directory.CreateDirectory(source + "/nested");
        else
            File.WriteAllText(target, "original");
        File.WriteAllText(source + suffix, "first");
        File.WriteAllText(replacement, "second");

        using var watcher = new ResourceFileWatcher(_root);
        string? from = null, to = null;
        var sibling = false;
        FileWatcherAction hook = (_, path) => from = path;
        watcher.AddFileHook(source + suffix, hook);
        watcher.AddFileHook(target, (_, path) => to = path);
        watcher.AddFileHook(_root + "/artist/image.png", (_, _) => sibling = true);

        if (moveFolder)
            Directory.Move(source, destination);
        else
            File.Move(source, destination, true);
        WaitForRename(watcher, source);
        Assert.Equal(target, from);
        Assert.Equal(target, to);
        Assert.False(sibling);

        watcher.RemoveFileHook(source + suffix, hook);
        from = to = null;
        File.Move(replacement, target, true);
        WaitForRename(watcher, replacement);
        Assert.Null(from);
        Assert.Equal(target, to);
    }

    private static void WaitForRename(ResourceFileWatcher watcher, string source)
    {
        var renamed = false;
        watcher.FileRenamed += (oldPath, _) => renamed |= oldPath == source;
        Assert.True(SpinWait.SpinUntil(() =>
        {
            watcher.RaiseQueuedFileChanges();
            return renamed;
        }, 5000), "No rename event for " + source);
    }

    public void Dispose() => Directory.Delete(_root, true);

    private readonly string _root = Directory.CreateTempSubdirectory().FullName.ToForwardSlashes();
}
