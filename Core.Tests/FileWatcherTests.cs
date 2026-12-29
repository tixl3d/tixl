using System.Diagnostics.CodeAnalysis;
using T3.Core.Model;
using T3.Core.Resource;
using T3.Core.Resource.Assets;
using Xunit;

namespace Core.Tests;

public sealed class FileWatcherTests : IDisposable
{
    [Fact]
    public void ExternalFileReloadsOnCreationAndReplacement()
    {
        var path = Path.Combine(_folder.FullName, "image.txt");
        using var resource = new Resource<string>(path, null, ReadText);
        Assert.Null(resource.Value);
        Assert.False(FileResource.TryGetFileResource(path, null, out _));

        File.WriteAllText(path, "one");
        WaitForValue(resource, "one");
        var replacement = Path.Combine(_folder.FullName, "temp.txt");
        File.WriteAllText(replacement, "two");
        File.Move(replacement, path, overwrite: true);
        WaitForValue(resource, "two");
        Assert.False(AssetRegistry.TryGetAsset(path.Replace('\\', '/'), out _));
    }

    [Fact]
    public void ExternalWatcherIsSharedUntilLastRelease()
    {
        var a = Path.Combine(_folder.FullName, "a.txt");
        var b = Path.Combine(_folder.FullName, "b.txt");
        using var first = new Resource<string>(a, null, ReadText);
        var watcher = ResourcePackageManager.GetExternalWatcher(a);
        Assert.NotNull(watcher);
        using var second = new Resource<string>(b, null, ReadText);
        first.Dispose();
        Assert.Same(watcher, ResourcePackageManager.GetExternalWatcher(b));
        second.Dispose();
        using var next = ResourcePackageManager.GetExternalWatcher(a);
        Assert.NotSame(watcher, next);
    }

    [Fact]
    public void MissingParentIsNotCreated()
    {
        var path = Path.Combine(_folder.FullName, "missing", "file.txt");
        using var resource = new Resource<string>(path, null, ReadText);
        Assert.Null(resource.Value);
        Assert.False(Directory.Exists(Path.GetDirectoryName(path)));
    }

    [Fact]
    public void LinkedResourceFollowsEditsAndRelinks()
    {
        var package = new Package(_folder.CreateSubdirectory("Assets").FullName);
        var a = _folder.CreateSubdirectory("First").FullName;
        var b = _folder.CreateSubdirectory("Second").FullName;
        File.WriteAllText(Path.Combine(a, "file.txt"), "first");
        File.WriteAllText(Path.Combine(b, "file.txt"), "second");
        var marker = AssetLinkFolders.Write(package, a, "Link");
        try
        {
            Assert.True(AssetLinkFolders.TryMount(marker, package));
            using var resource = new Resource<string>($"{package.Name}:Link/file.txt", null, ReadText);
            Assert.Equal("first", resource.Value);
            File.WriteAllText(Path.Combine(a, "file.txt"), "edited");
            WaitForValue(resource, "edited");
            Assert.True(AssetLinkFolders.TryGetMountForLinkFile(marker, out var mount));
            Assert.True(AssetLinkFolders.TryRelink(mount, b, out var error), error);
            Assert.Equal("second", resource.Value);
            File.WriteAllText(Path.Combine(b, "file.txt"), "relinked");
            WaitForValue(resource, "relinked");
        }
        finally
        {
            AssetLinkFolders.UnmountLinkFile(marker);
        }
    }

    private static bool ReadText(FileResource file, string? current, [NotNullWhen(true)] out string? value,
                                 [NotNullWhen(false)] out string? error)
    {
        value = File.ReadAllText(file.AbsolutePath);
        error = null;
        return true;
    }

    private static void WaitForValue(Resource<string> resource, string expected)
    {
        Assert.True(SpinWait.SpinUntil(() =>
                                      {
                                          Thread.Sleep(25);
                                          ResourcePackageManager.RaiseFileWatchingEvents();
                                          return resource.Value == expected;
                                      }, 5000), $"Expected '{expected}', got '{resource.Value}'.");
    }

    public void Dispose() => _folder.Delete(true);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory();

    private sealed class Package(string folder) : IResourcePackage
    {
        public string Name => "WatcherTests";
        public string DisplayName => Name;
        public Guid Id { get; } = Guid.NewGuid();
        public string AssetsFolder => folder;
        public string Folder => folder;
        public string? RootNamespace => null;
        public ResourceFileWatcher? FileWatcher => null;
        public bool IsReadOnly => false;
        public IReadOnlyCollection<DependencyCounter> Dependencies => [];
    }
}
