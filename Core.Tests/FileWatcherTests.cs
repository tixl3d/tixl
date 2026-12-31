using System.Diagnostics.CodeAnalysis;
using T3.Core.Compilation;
using T3.Core.Model;
using T3.Core.Resource;
using T3.Core.Resource.Assets;
using Xunit;

namespace Core.Tests;

[CollectionDefinition(nameof(FileWatcherTests), DisableParallelization = true)]
[Collection(nameof(FileWatcherTests))]
public sealed class FileWatcherTests : IDisposable
{
    [Fact]
    public void ExternalFileReloadsAtTheSelectedPath()
    {
        ResourcePackageManager.EnableExternalFileWatching();
        var path = CreateFile("./image.txt");
        using var resource = Open(path);
        AssertReloads(path, resource);
    }

    [Fact]
    public void MissingExternalFileReloadsWhenCreatedAndReplaced()
    {
        ResourcePackageManager.EnableExternalFileWatching();
        var path = InFolder("later.txt");
        using var resource = Open(path);
        Assert.False(FileResource.TryGetFileResource(path, null, out _));
        AssertReloads(path, resource, initial: null);
    }

    [Fact]
    public void TransientFilesDoNotPopulateTheAssetLibrary()
    {
        for (var i = 0; i < 3; i++)
        {
            var name = $"{Guid.NewGuid():N}.txt";
            var path = CreateFile(name).Replace('\\', '/');
            using (var resource = Open(path))
                Assert.Equal("one", resource.Value);

            Assert.False(AssetRegistry.TryGetAsset(path, out _));
            Assert.False(AssetRegistry.TryGetAssetsForFilename(name, out _));
        }
    }

    [Fact]
    public void LinkedFileKeepsReloadingWhenAnotherMountOfTheSameFolderIsRemoved()
    {
        using var package = new Package(_folder);
        var path = CreateFile("Footage/image.txt");
        var first = package.Link("Footage", "First");
        package.Link("Footage", "Second");
        using var resource = Open($"{package.Name}:Second/image.txt");
        AssetLinkFolders.UnmountLinkFile(first.LinkFilePath);
        AssertReloads(path, resource);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RelinkRebindsSharedResourcesAndStopsWatchingTheOldTarget(bool recreateMarker)
    {
        using var package = new Package(_folder);
        var oldPath = CreateFile("Original/image.txt", "old");
        var mount = package.Link("Original");
        var address = $"{package.Name}:Link/image.txt";
        using var first = Open(address);
        using var second = Open(address);
        Assert.Equal("old", first.Value);
        Assert.Equal("old", second.Value);
        string? observed = null;
        first.Changed += () => observed = first.Value;
        var changes = 0;
        second.Changed += () => changes++;

        var newPath = CreateFile("Replacement/image.txt");
        if (recreateMarker)
        {
            File.Delete(mount.LinkFilePath);
            AssetLinkFolders.UnmountLinkFile(mount.LinkFilePath);
            package.Link("Replacement");
        }
        else
        {
            Assert.True(AssetLinkFolders.TryRelink(mount, InFolder("Replacement"), out var error), error);
        }

        Assert.Equal("one", observed);
        Assert.Equal("one", second.Value);
        first.Dispose();

        // A live control confirms the old directory's events have been dispatched.
        ResourcePackageManager.EnableExternalFileWatching();
        using var control = Open(oldPath);
        Assert.Equal("old", control.Value);
        changes = 0;
        File.WriteAllText(oldPath, "stale");
        PumpUntil(() => control.Value == "stale");
        Assert.Equal(0, changes);
        AssertReloads(newPath, second);
    }

    [Fact]
    public void RelinkingRecreatedFolderAtSamePathRestoresWatching()
    {
        using var package = new Package(_folder);
        var path = CreateFile("Footage/image.txt", "old");
        var mount = package.Link("Footage");
        using var resource = Open($"{package.Name}:Link/image.txt");
        Assert.Equal("old", resource.Value);

        Directory.Move(InFolder("Footage"), InFolder("Moved"));
        CreateFile("Footage/image.txt");
        Assert.True(AssetLinkFolders.TryRelink(mount, InFolder("Footage"), out var error), error);
        AssertReloads(path, resource);
    }

    [Fact]
    public void RelinkingMissingFolderRecoversAnAlreadyEvaluatedFile()
    {
        using var package = new Package(_folder);
        var mount = package.Link("Missing", resolved: false);
        var address = $"{package.Name}:Link/nested/image.txt";
        using var resource = Open(address);
        Assert.Null(resource.Value);
        Assert.False(FileResource.TryGetFileResource(address, null, out _));

        var path = CreateFile("Replacement/nested/image.txt");
        Assert.True(AssetLinkFolders.TryRelink(mount, InFolder("Replacement"), out var error), error);
        AssertReloads(path, resource);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingChildAfterRelinkRecovers(bool relinkAgain)
    {
        using var package = new Package(_folder);
        CreateFile("Original/image.txt");
        var mount = package.Link("Original");
        using var resource = Open($"{package.Name}:Link/image.txt");
        Assert.Equal("one", resource.Value);

        Directory.CreateDirectory(InFolder("Empty"));
        Assert.True(AssetLinkFolders.TryRelink(mount, InFolder("Empty"), out var error), error);
        Assert.Null(resource.Value);

        CreateFile(relinkAgain ? "Next/image.txt" : "Empty/image.txt", "two");
        if (relinkAgain)
            Assert.True(AssetLinkFolders.TryRelink(mount, InFolder("Next"), out error), error);
        PumpUntil(() => resource.Value == "two");
    }

    [Fact]
    public void ThrowingConsumerDoesNotPreventSharedResourceFromRebinding()
    {
        using var package = new Package(_folder);
        CreateFile("Original/image.txt");
        var mount = package.Link("Original");
        var address = $"{package.Name}:Link/image.txt";
        using var first = Open(address);
        using var second = Open(address);
        Assert.Equal("one", first.Value);
        Assert.Equal("one", second.Value);
        first.Changed += () => throw new InvalidOperationException("Consumer failed");

        var path = CreateFile("Next/image.txt", "two");
        Assert.True(AssetLinkFolders.TryRelink(mount, InFolder("Next"), out var error), error);
        Assert.Equal("two", first.Value);
        Assert.Equal("two", second.Value);

        File.WriteAllText(path, "three");
        PumpUntil(() => second.Value == "three");
        Assert.Equal("three", first.Value);
    }

    [Fact]
    public void MissingExternalSiblingDoesNotBindToAProjectFile()
    {
        using var package = new Package(_folder);
        var projectFile = CreateFile("Assets/Backup/image.txt", "project");
        AssetRegistry.RegisterPackageEntry(new FileInfo(projectFile), package, false);

        ResourcePackageManager.EnableExternalFileWatching();
        var sibling = Directory.CreateDirectory(InFolder("AssetsBackup"));
        var path = Path.Combine(sibling.FullName, "image.txt");
        using var resource = Open(path);
        Assert.Null(resource.Value);
        File.WriteAllText(path, "external");
        PumpUntil(() => resource.Value == "external");
    }

    private static void AssertReloads(string path, Resource<string> resource, string? initial = "one")
    {
        Assert.Equal(initial, resource.Value);

        File.WriteAllText(path, "two");
        PumpUntil(() => resource.Value == "two");
        var temp = path + ".tmp";
        File.WriteAllText(temp, "replacement");
        File.Move(temp, path, true);
        PumpUntil(() => resource.Value == "replacement");

        File.Move(path, temp);
        File.WriteAllText(path, "new");
        PumpUntil(() => resource.Value == "new");

        File.Move(path, temp, true);
        PumpUntil(() => resource.Value == null);
    }

    [Fact]
    public void ExternalWatcherIsSharedUntilLastRelease()
    {
        ResourcePackageManager.EnableExternalFileWatching();
        var path = CreateFile("a.txt");
        using var first = Open(path);
        var watcher = ResourcePackageManager.GetOrCreateExternalWatcher(path);
        Assert.NotNull(watcher);
        Assert.False(watcher.CanWatch(InFolder("nested/child.txt")));
        using var second = Open(CreateFile("b.txt"));
        first.Dispose();
        Assert.Same(watcher, ResourcePackageManager.GetOrCreateExternalWatcher(path));
        second.Dispose();
        using var next = ResourcePackageManager.GetOrCreateExternalWatcher(path);
        Assert.NotNull(next);
        Assert.NotSame(watcher, next);
    }

    [Fact]
    public void ReopeningAfterWatcherLossRefreshesExistingConsumers()
    {
        ResourcePackageManager.EnableExternalFileWatching();
        var path = CreateFile("image.txt");
        using var first = Open(path);
        Assert.Equal("one", first.Value);
        ResourcePackageManager.GetOrCreateExternalWatcher(path)!.Dispose();
        File.WriteAllText(path, "missed");

        using var second = Open(path);
        PumpUntil(() => first.Value == "missed");
        Assert.Equal("missed", second.Value);
        second.Dispose();
        File.WriteAllText(path, "three");
        PumpUntil(() => first.Value == "three");
    }

    [Fact]
    public void PackageWatcherCoversDescendantsButNotSiblings()
    {
        using var watcher = new ResourceFileWatcher(_folder);
        Assert.True(watcher.CanWatch(InFolder("nested/child.txt")));
        Assert.False(watcher.CanWatch(_folder + "-sibling/child.txt"));
    }

    [Fact]
    public void HostWithoutEventPumpLoadsWithoutWatching()
    {
        var path = CreateFile("player.txt");
        using var resource = Open(path);
        Assert.Equal("one", resource.Value);
        Assert.Null(ResourcePackageManager.GetOrCreateExternalWatcher(path));
    }

    [Fact]
    public void ReadableFileInUnwatchableDirectoryStillLoads()
    {
        if (!OperatingSystem.IsLinux() || Environment.UserName == "root")
            return;

        ResourcePackageManager.EnableExternalFileWatching();
        var path = CreateFile("readable.txt");
        var mode = File.GetUnixFileMode(_folder);
        try
        {
            File.SetUnixFileMode(_folder, UnixFileMode.UserExecute);
            using var resource = Open(path);
            Assert.Equal("one", resource.Value);
            Assert.Null(ResourcePackageManager.GetOrCreateExternalWatcher(path));
        }
        finally
        {
            File.SetUnixFileMode(_folder, mode);
        }
    }

    [Fact]
    public void OnlyPackageWatchersCreateMissingFolders()
    {
        ResourcePackageManager.EnableExternalFileWatching();
        var path = InFolder("missing/file.txt");
        using var resource = Open(path);
        Assert.Null(resource.Value);
        Assert.Null(ResourcePackageManager.GetOrCreateExternalWatcher(path));
        Assert.False(Directory.Exists(InFolder("missing")));
        using var watcher = new ResourceFileWatcher(InFolder("missing"));
        Assert.True(Directory.Exists(InFolder("missing")));
    }

    private static Resource<string> Open(string address) => new(address, null, ReadText);

    private string CreateFile(string relativePath, string content = "one")
    {
        var path = InFolder(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    private static bool ReadText(FileResource file, string? current, [NotNullWhen(true)] out string? value,
                                 [NotNullWhen(false)] out string? error)
    {
        value = File.ReadAllText(file.AbsolutePath);
        error = null;
        return true;
    }

    private static void PumpUntil(Func<bool> condition) => Assert.True(SpinWait.SpinUntil(() =>
    {
        ResourcePackageManager.RaiseFileWatchingEvents();
        return condition();
    }, 4000));

    private string InFolder(string name) => Path.Combine(_folder, name);
    public void Dispose()
    {
        ResourcePackageManager.DisableExternalFileWatching();
        Directory.Delete(_folder, true);
    }
    private readonly string _folder = Directory.CreateTempSubdirectory().FullName;

    private sealed class Package : SymbolPackage, IDisposable
    {
        public Package(string folder) : base(AssemblyInformation.CreateUninitialized(), folder, initializeResources: false)
        {
            InitializeAssets();
        }

        public override bool IsReadOnly => false;
        protected override ReleaseInfo ReleaseInfo { get; } = new("WatcherTests", Guid.Empty, Guid.NewGuid(), "WatcherTests",
                                                                 new Version(1, 0), new Version(1, 0), false, []);

        public AssetLinkFolder Link(string target, string name = "Link", bool resolved = true)
        {
            var path = AssetLinkFolders.Write(this, Path.Combine(Folder, target), name);
            Assert.Equal(resolved, AssetLinkFolders.TryMount(path, this));
            Assert.True(AssetLinkFolders.TryGetMountForLinkFile(path, out var mount));
            return mount;
        }
    }
}
