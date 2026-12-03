using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using T3.Core.Model;
using T3.Core.Resource;
using Xunit;

namespace Core.Tests;

public sealed class FileWatcherTests : IDisposable
{
    [Fact]
    public void ExternalFileChangeReloadsResource()
    {
        var path = NewPath("external.txt");
        File.WriteAllText(path, "one");

        var consumer = new TestConsumer();
        using var resource = new Resource<string>(path, consumer, TryReadText);
        Assert.Equal("one", resource.Value);

        File.WriteAllText(path, "two-after-edit");

        Assert.True(PumpUntil(() => resource.Value == "two-after-edit"),
                    "the resource did not pick up the rewritten file");
    }

    [Fact]
    public void RenamedFileKeepsReloading()
    {
        var path = NewPath("before-rename.txt");
        File.WriteAllText(path, "one");

        var consumer = new TestConsumer();
        using var resource = new Resource<string>(path, consumer, TryReadText);
        Assert.Equal("one", resource.Value);

        var renamedPath = NewPath("after-rename.txt");
        File.Move(path, renamedPath);
        Pump(600);

        // The hook has to follow the file: changes at the new path must still reload the resource.
        File.WriteAllText(renamedPath, "two-after-rename");
        Assert.True(PumpUntil(() => resource.Value == "two-after-rename"),
                    "changes to the renamed file were no longer watched");
    }

    [Fact]
    public void WatcherContainmentRespectsFolderBoundaries()
    {
        var siblingFolder = _folder + "-sibling";
        Directory.CreateDirectory(siblingFolder);

        try
        {
            using var watcher = new ResourceFileWatcher(_folder, includeSubdirectories: false, createDirectory: false);

            Assert.True(watcher.CanWatch(Path.Combine(_folder, "child.txt")));
            Assert.True(watcher.CanWatch(Path.Combine(_folder, "nested", "child.txt")));
            Assert.False(watcher.CanWatch(Path.Combine(siblingFolder, "child.txt")));
        }
        finally
        {
            Directory.Delete(siblingFolder, true);
        }
    }

    [Fact]
    public void WatcherOnlyCreatesItsFolderWhenAskedTo()
    {
        var missingFolder = Path.Combine(_folder, "missing");

        // The registry watches folders that already contain a file; creating them must stay opt-in.
        Assert.Throws<ArgumentException>(() =>
                                             new ResourceFileWatcher(missingFolder, includeSubdirectories: false, createDirectory: false));
        Assert.False(Directory.Exists(missingFolder));

        using var created = new ResourceFileWatcher(missingFolder, includeSubdirectories: false, createDirectory: true);
        Assert.True(Directory.Exists(missingFolder));
    }

    private static bool TryReadText(FileResource file, string? currentValue,
                                    [NotNullWhen(true)] out string? newValue,
                                    [NotNullWhen(false)] out string? failureReason)
    {
        try
        {
            newValue = File.ReadAllText(file.AbsolutePath);
            failureReason = null;
            return true;
        }
        catch (Exception e)
        {
            newValue = null;
            failureReason = e.Message;
            return false;
        }
    }

    private static bool PumpUntil(Func<bool> condition)
    {
        var timeout = Stopwatch.StartNew();
        while (timeout.ElapsedMilliseconds < 4000)
        {
            if (condition())
                return true;

            Pump(25);
        }

        return condition();
    }

    private static void Pump(int milliseconds)
    {
        ResourcePackageManager.RaiseFileWatchingEvents();
        Thread.Sleep(milliseconds);
        ResourcePackageManager.RaiseFileWatchingEvents();
    }

    private string NewPath(string fileName) => Path.Combine(_folder, fileName);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, true);
        }
        catch (Exception)
        {
            // Best effort: a watcher may still hold a handle on some platforms.
        }
    }

    private sealed class TestConsumer : IResourceConsumer
    {
        public IReadOnlyList<IResourcePackage> AvailableResourcePackages => [];
        public SymbolPackage? Package => null;
        public event Action<IResourceConsumer>? Disposing
        {
            add { }
            remove { }
        }
    }

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "tixl-file-watch-" + Guid.NewGuid().ToString("N"));

    public FileWatcherTests() => Directory.CreateDirectory(_folder);
}
