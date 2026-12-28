using T3.Core.Output;
using T3.Core.Output.Streaming;

namespace Lib.Utils;

/// <summary>Offers Spout senders to the output setup; discovered by type when this package loads.</summary>
internal sealed class SpoutStreamProvider : IOutputStreamProvider
{
    public string Kind => "Spout";

    /// <summary>Spout carries the texture as it is, so an alpha-enabled plug gets the output's transparent composite.</summary>
    public OutputStreamOptions Supported => OutputStreamOptions.Alpha;

    public IOutputStreamSender CreateSender(string name) => new SpoutSender(name);
}
