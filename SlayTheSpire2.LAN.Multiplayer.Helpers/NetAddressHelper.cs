using System;
using System.Net;
using System.Net.Sockets;

namespace SlayTheSpire2.LAN.Multiplayer.Helpers;

internal static class NetAddressHelper
{
	public readonly record struct ParsedAddress(string Host, ushort? Port);

	/// <summary>
	/// Accepts what people paste: "1.2.3.4", "1.2.3.4:33771", "2403::1", "[2403::1]", "[2403::1]:33771",
	/// "host", "host:33771", "http://host:33771". The host is returned without brackets, ready for ENet.
	/// </summary>
	public static bool TryParse(string? rawText, out ParsedAddress parsedAddress)
	{
		parsedAddress = default;
		string text = (rawText ?? string.Empty).Trim();
		if (text.Length == 0)
		{
			return false;
		}
		int schemeSeparatorIndex = text.IndexOf("://", StringComparison.Ordinal);
		if (schemeSeparatorIndex >= 0)
		{
			text = text.Substring(schemeSeparatorIndex + 3).TrimEnd('/');
		}
		if (IPEndPoint.TryParse(text, out IPEndPoint? endPoint))
		{
			// IPEndPoint.TryParse reports a missing port as 0.
			parsedAddress = new ParsedAddress(FormatHost(endPoint.Address), endPoint.Port > 0 ? (ushort)endPoint.Port : null);
			return true;
		}
		if (!Uri.TryCreate("http://" + text, UriKind.Absolute, out Uri? uri) || uri.HostNameType != UriHostNameType.Dns || uri.PathAndQuery != "/")
		{
			return false;
		}
		parsedAddress = new ParsedAddress(uri.DnsSafeHost, uri.IsDefaultPort ? null : (ushort)uri.Port);
		return true;
	}

	/// <summary>ENet wants a bare address: no brackets, and no zone, which Godot can't resolve.</summary>
	public static string FormatHost(IPAddress address)
	{
		if (address.IsIPv4MappedToIPv6)
		{
			address = address.MapToIPv4();
		}
		if (address.AddressFamily == AddressFamily.InterNetworkV6 && address.ScopeId != 0)
		{
			address = new IPAddress(address.GetAddressBytes());
		}
		return address.ToString();
	}

	/// <summary>"host:port", bracketing IPv6 so it parses back.</summary>
	public static string FormatEndPoint(string host, ushort port)
	{
		return host.Contains(':') ? $"[{host}]:{port}" : $"{host}:{port}";
	}

	/// <summary>What to put in the address box: the port is left off when it's the default.</summary>
	public static string FormatForAddressBox(string host, ushort port, ushort defaultPort)
	{
		if (port != defaultPort)
		{
			return FormatEndPoint(host, port);
		}
		return host.Contains(':') ? $"[{host}]" : host;
	}

	/// <summary>192.0.0.0/29: the address macOS/iOS give the IPv4 shim on an IPv6-only network (CLAT). Unreachable from peers.</summary>
	public static bool IsClat(IPAddress address)
	{
		byte[] bytes = address.GetAddressBytes();
		return address.AddressFamily == AddressFamily.InterNetwork && bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 0 && bytes[3] < 8;
	}

	public static bool IsIPv4LinkLocal(IPAddress address)
	{
		byte[] bytes = address.GetAddressBytes();
		return address.AddressFamily == AddressFamily.InterNetwork && bytes[0] == 169 && bytes[1] == 254;
	}

	/// <summary>An address a peer on the same network can connect to without a zone ID.</summary>
	public static bool IsUsableByPeers(IPAddress address)
	{
		if (IPAddress.IsLoopback(address))
		{
			return false;
		}
		if (address.AddressFamily == AddressFamily.InterNetwork)
		{
			return !IsClat(address) && !IsIPv4LinkLocal(address);
		}
		return address.AddressFamily == AddressFamily.InterNetworkV6 && !address.IsIPv6LinkLocal && !address.IsIPv6Multicast && !address.IsIPv6SiteLocal && !address.IsIPv4MappedToIPv6;
	}

	public static bool SharesPrefix(IPAddress first, IPAddress second, int prefixLength)
	{
		if (first.AddressFamily != second.AddressFamily)
		{
			return false;
		}
		byte[] firstBytes = first.GetAddressBytes();
		byte[] secondBytes = second.GetAddressBytes();
		int fullBytes = prefixLength / 8;
		for (int index = 0; index < fullBytes; index++)
		{
			if (firstBytes[index] != secondBytes[index])
			{
				return false;
			}
		}
		int remainingBits = prefixLength % 8;
		if (remainingBits == 0)
		{
			return true;
		}
		int mask = 0xFF << (8 - remainingBits) & 0xFF;
		return (firstBytes[fullBytes] & mask) == (secondBytes[fullBytes] & mask);
	}
}
