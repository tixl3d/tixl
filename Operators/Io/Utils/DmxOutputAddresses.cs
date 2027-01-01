#nullable enable
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Lib.Utils;

internal static class DmxOutputAddresses
{
    public static string? GetAnyError(IPAddress? localIp, bool sendUnicast, IPAddress? targetIp, string interfaceError)
    {
        if (!IPAddress.Any.Equals(localIp))
            return null;

        if (!sendUnicast)
            return interfaceError;

        // A missing target would let sACN fall back to multicast. Parsing alone also accepts group addresses.
        if (targetIp?.AddressFamily != AddressFamily.InterNetwork || targetIp.GetAddressBytes()[0] is 0 or >= 224)
            return "Set a valid unicast target address.";

        return null;
    }

    // Reconnect must use the current mask, not the last dropdown snapshot.
    public static IPAddress? GetSubnetMask(IPAddress localIp)
        => GetNetworkInterfaces().FirstOrDefault(adapter => adapter.IpAddress.Equals(localIp))?.SubnetMask;

    public static List<NetworkAdapterInfo> GetNetworkInterfaces()
    {
        var list = new List<NetworkAdapterInfo>
                       {
                           new(IPAddress.Any, null, "Any"),
                           new(IPAddress.Loopback, IPAddress.Parse("255.0.0.0"), "Localhost (127.0.0.1)"),
                       };
        try
        {
            list.AddRange(from ni in NetworkInterface.GetAllNetworkInterfaces()
                          where ni.OperationalStatus == OperationalStatus.Up && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback
                          from ip in ni.GetIPProperties().UnicastAddresses
                          where ip.Address.AddressFamily == AddressFamily.InterNetwork
                          select new NetworkAdapterInfo(ip.Address, ip.IPv4Mask, ni.Name));
        }
        catch
        {
            // Any and Localhost remain available if adapter enumeration fails.
        }

        return list;
    }

    public sealed record NetworkAdapterInfo(IPAddress IpAddress, IPAddress? SubnetMask, string Name)
    {
        public string DisplayName => $"{Name}: {IpAddress}";
    }
}
