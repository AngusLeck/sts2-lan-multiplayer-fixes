using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using Godot;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Runs;
using SlayTheSpire2.LAN.Multiplayer.Helpers;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

/// <summary>
/// Finds LAN games without typing an address.
///
/// The scanner asks over every path that might reach the host: IPv4 broadcast, a unicast sweep of small IPv4
/// subnets (for networks that drop broadcast), and IPv6 link-local multicast. The last is the one that works on
/// IPv6-only networks such as many phone hotspots, where the only IPv4 address is the 192.0.0.2 CLAT shim.
///
/// Hosts answer with their name, port and (from protocol 2) every address a peer could connect to, so a client
/// that heard the answer over link-local IPv6 can still join through a routable address.
/// </summary>
internal class LanDiscoveryService
{
	public class FoundGame(string address, ushort port, string hostName, bool inRun)
	{
		public readonly string Address = address;

		public readonly ushort Port = port;

		public readonly string HostName = hostName;

		public readonly bool InRun = inRun;

		public ulong LastSeenMsec;
	}

	private sealed record LocalAddress(string InterfaceName, int InterfaceIndex, IPAddress Address, int PrefixLength);

	private static readonly Lazy<LanDiscoveryService> Lazy = new Lazy<LanDiscoveryService>(() => new LanDiscoveryService());

	public const int DiscoveryPort = 33770;

	private const byte ProtocolVersion = 2;

	private const ulong QueryIntervalMsec = 2000uL;

	private const ulong ForgetAfterMsec = 6000uL;

	private const int SweepEveryNthQuery = 3;

	private const int MinSweepPrefixLength = 23;

	private const int MaxNameBytes = 64;

	private const int MaxAdvertisedAddresses = 12;

	private static readonly byte[] QueryMagic = "STS2LAN?"u8.ToArray();

	private static readonly byte[] AnswerMagic = "STS2LAN!"u8.ToArray();

	/// <summary>All-nodes: every IPv6 host on the link is in it already, so nothing (switch, hotspot) filters it.</summary>
	private static readonly IPAddress AllNodesMulticast = IPAddress.Parse("ff02::1");

	private readonly byte[] _buffer = new byte[1024];

	private readonly Dictionary<string, FoundGame> _found = new Dictionary<string, FoundGame>();

	private readonly HashSet<string> _answered = new HashSet<string>();

	private readonly uint _instanceId = (uint)Random.Shared.Next();

	private Socket? _responder;

	private Socket? _responderV6;

	private ushort _hostPort;

	private Socket? _scanner;

	private Socket? _scannerV6;

	private ulong _lastQueryMsec;

	private int _queryCount;

	public static LanDiscoveryService Instance => Lazy.Value;

	private LanDiscoveryService()
	{
	}

	public void StartResponding(ushort hostPort)
	{
		StopResponding();
		_hostPort = hostPort;
		_answered.Clear();
		try
		{
			_responder = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
			{
				Blocking = false
			};
			_responder.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
			_responder.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
		}
		catch (SocketException ex)
		{
			Log.Warn($"LAN discovery over IPv4 is off, couldn't listen on UDP port {DiscoveryPort}: {ex.Message}");
			_responder?.Dispose();
			_responder = null;
		}
		try
		{
			_responderV6 = new Socket(AddressFamily.InterNetworkV6, SocketType.Dgram, ProtocolType.Udp)
			{
				Blocking = false
			};
			_responderV6.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.IPv6Only, optionValue: true);
			_responderV6.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
			_responderV6.Bind(new IPEndPoint(IPAddress.IPv6Any, DiscoveryPort));
			foreach (int interfaceIndex in MulticastInterfaceIndexes())
			{
				try
				{
					_responderV6.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.AddMembership, new IPv6MulticastOption(AllNodesMulticast, interfaceIndex));
				}
				catch (SocketException)
				{
					// Already a member, or the interface can't multicast. All-nodes traffic still arrives either way on most stacks.
				}
			}
		}
		catch (SocketException ex2)
		{
			Log.Warn($"LAN discovery over IPv6 is off, couldn't listen on UDP port {DiscoveryPort}: {ex2.Message}");
			_responderV6?.Dispose();
			_responderV6 = null;
		}
		if (_responder != null || _responderV6 != null)
		{
			Log.Info($"Answering LAN game searches on UDP port {DiscoveryPort}; this device is at {DescribeLocalAddresses()}");
		}
	}

	public void StopResponding()
	{
		_responder?.Dispose();
		_responder = null;
		_responderV6?.Dispose();
		_responderV6 = null;
	}

	public void Respond()
	{
		RespondOn(_responder, IPAddress.Any);
		RespondOn(_responderV6, IPAddress.IPv6Any);
	}

	private void RespondOn(Socket? socket, IPAddress anyAddress)
	{
		if (socket == null)
		{
			return;
		}
		try
		{
			while (socket.Available > 0)
			{
				EndPoint remoteEndPoint = new IPEndPoint(anyAddress, 0);
				int length = socket.ReceiveFrom(_buffer, ref remoteEndPoint);
				if (length < QueryMagic.Length + 1 || !_buffer.AsSpan(0, QueryMagic.Length).SequenceEqual(QueryMagic))
				{
					continue;
				}
				byte queryVersion = _buffer[QueryMagic.Length];
				socket.SendTo(BuildAnswer(queryVersion), remoteEndPoint);
				if (_answered.Add(((IPEndPoint)remoteEndPoint).Address.ToString()))
				{
					Log.Info($"Answered a LAN game search from {remoteEndPoint}");
				}
			}
		}
		catch (SocketException ex)
		{
			Log.Warn("LAN discovery couldn't answer a query: " + ex.Message);
		}
	}

	public IReadOnlyCollection<FoundGame> Scan()
	{
		ulong ticksMsec = Time.GetTicksMsec();
		if (_scanner == null && _scannerV6 == null)
		{
			OpenScanners();
			_lastQueryMsec = 0uL;
			_queryCount = 0;
		}
		if (_lastQueryMsec == 0L || ticksMsec - _lastQueryMsec >= QueryIntervalMsec)
		{
			SendQueries();
			_lastQueryMsec = ticksMsec;
			_queryCount++;
		}
		ReadAnswers(_scanner, IPAddress.Any, ticksMsec);
		ReadAnswers(_scannerV6, IPAddress.IPv6Any, ticksMsec);
		foreach (var (key, foundGame) in _found.ToList())
		{
			if (ticksMsec - foundGame.LastSeenMsec > ForgetAfterMsec)
			{
				Log.Info($"LAN game \"{foundGame.HostName}\" at {NetAddressHelper.FormatEndPoint(foundGame.Address, foundGame.Port)} stopped answering");
				_found.Remove(key);
			}
		}
		return _found.Values;
	}

	public void StopScanning()
	{
		_scanner?.Dispose();
		_scanner = null;
		_scannerV6?.Dispose();
		_scannerV6 = null;
		_found.Clear();
	}

	private void OpenScanners()
	{
		try
		{
			_scanner = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
			{
				Blocking = false,
				EnableBroadcast = true
			};
			_scanner.Bind(new IPEndPoint(IPAddress.Any, 0));
		}
		catch (SocketException ex)
		{
			Log.Warn("LAN discovery couldn't open an IPv4 socket to scan with: " + ex.Message);
			_scanner?.Dispose();
			_scanner = null;
		}
		try
		{
			_scannerV6 = new Socket(AddressFamily.InterNetworkV6, SocketType.Dgram, ProtocolType.Udp)
			{
				Blocking = false
			};
			_scannerV6.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.IPv6Only, optionValue: true);
			_scannerV6.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.MulticastTimeToLive, 1);
			_scannerV6.Bind(new IPEndPoint(IPAddress.IPv6Any, 0));
		}
		catch (SocketException ex2)
		{
			Log.Warn("LAN discovery couldn't open an IPv6 socket to scan with: " + ex2.Message);
			_scannerV6?.Dispose();
			_scannerV6 = null;
		}
		List<string> paths = BroadcastAddresses().Select((IPAddress address) => address.ToString()).ToList();
		paths.AddRange(MulticastInterfaceIndexes().Select((int interfaceIndex) => $"ff02::1%{InterfaceName(interfaceIndex)}"));
		Log.Info("Searching for LAN games via " + string.Join(", ", paths) + "; this device is at " + DescribeLocalAddresses());
	}

	private void SendQueries()
	{
		byte[] query = new byte[QueryMagic.Length + 1];
		QueryMagic.CopyTo(query, 0);
		query[^1] = ProtocolVersion;
		if (_scanner != null)
		{
			foreach (IPAddress broadcastAddress in BroadcastAddresses())
			{
				TrySend(_scanner, query, new IPEndPoint(broadcastAddress, DiscoveryPort));
			}
			if (_queryCount % SweepEveryNthQuery == 0)
			{
				foreach (IPAddress neighbour in SweepAddresses())
				{
					TrySend(_scanner, query, new IPEndPoint(neighbour, DiscoveryPort));
				}
			}
		}
		if (_scannerV6 != null)
		{
			foreach (int interfaceIndex in MulticastInterfaceIndexes())
			{
				try
				{
					_scannerV6.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.MulticastInterface, interfaceIndex);
				}
				catch (SocketException)
				{
					continue;
				}
				TrySend(_scannerV6, query, new IPEndPoint(new IPAddress(AllNodesMulticast.GetAddressBytes(), interfaceIndex), DiscoveryPort));
			}
		}
	}

	private static void TrySend(Socket socket, byte[] payload, IPEndPoint destination)
	{
		try
		{
			socket.SendTo(payload, destination);
		}
		catch (SocketException)
		{
			// Unreachable destinations are normal here: we're shouting into every network we're on.
		}
	}

	private void ReadAnswers(Socket? socket, IPAddress anyAddress, ulong ticksMsec)
	{
		if (socket == null)
		{
			return;
		}
		try
		{
			while (socket.Available > 0)
			{
				EndPoint remoteEndPoint = new IPEndPoint(anyAddress, 0);
				int length = socket.ReceiveFrom(_buffer, ref remoteEndPoint);
				if (!TryReadAnswer(_buffer.AsSpan(0, length), ((IPEndPoint)remoteEndPoint).Address, out FoundGame game, out string key))
				{
					continue;
				}
				game.LastSeenMsec = ticksMsec;
				if (!_found.TryGetValue(key, out FoundGame? previous) || previous.InRun != game.InRun || previous.HostName != game.HostName || previous.Address != game.Address)
				{
					Log.Info($"Found LAN game \"{game.HostName}\" at {NetAddressHelper.FormatEndPoint(game.Address, game.Port)} (answered from {remoteEndPoint}){(game.InRun ? ", run in progress" : "")}");
				}
				_found[key] = game;
			}
		}
		catch (SocketException ex)
		{
			Log.Warn("LAN discovery couldn't read an answer: " + ex.Message);
		}
	}

	public static string DescribeLocalAddresses()
	{
		List<string> descriptions = (from local in LocalAddresses()
			where !local.Address.IsIPv6LinkLocal
			select $"{local.InterfaceName} {NetAddressHelper.FormatHost(local.Address)}/{local.PrefixLength}").ToList();
		if (descriptions.Count <= 0)
		{
			return "no network";
		}
		return string.Join(", ", descriptions);
	}

	private static IEnumerable<IPAddress> BroadcastAddresses()
	{
		HashSet<IPAddress> broadcastAddresses = new HashSet<IPAddress> { IPAddress.Broadcast };
		foreach (LocalAddress local in LocalAddresses())
		{
			if (local.Address.AddressFamily != AddressFamily.InterNetwork || local.PrefixLength >= 31 || !NetAddressHelper.IsUsableByPeers(local.Address))
			{
				continue;
			}
			byte[] addressBytes = local.Address.GetAddressBytes();
			uint hostMask = uint.MaxValue >> local.PrefixLength;
			uint broadcast = BinaryPrimitives.ReadUInt32BigEndian(addressBytes) | hostMask;
			BinaryPrimitives.WriteUInt32BigEndian(addressBytes, broadcast);
			broadcastAddresses.Add(new IPAddress(addressBytes));
		}
		return broadcastAddresses;
	}

	/// <summary>Every other host on small IPv4 subnets, for access points that drop broadcast but pass unicast.</summary>
	private static IEnumerable<IPAddress> SweepAddresses()
	{
		foreach (LocalAddress local in LocalAddresses())
		{
			if (local.Address.AddressFamily != AddressFamily.InterNetwork || local.PrefixLength < MinSweepPrefixLength || local.PrefixLength >= 31 || !NetAddressHelper.IsUsableByPeers(local.Address))
			{
				continue;
			}
			uint ownAddress = BinaryPrimitives.ReadUInt32BigEndian(local.Address.GetAddressBytes());
			uint hostMask = uint.MaxValue >> local.PrefixLength;
			uint network = ownAddress & ~hostMask;
			for (uint host = 1; host < hostMask; host++)
			{
				uint candidate = network | host;
				if (candidate == ownAddress)
				{
					continue;
				}
				byte[] candidateBytes = new byte[4];
				BinaryPrimitives.WriteUInt32BigEndian(candidateBytes, candidate);
				yield return new IPAddress(candidateBytes);
			}
		}
	}

	private static List<int> MulticastInterfaceIndexes()
	{
		return (from local in LocalAddresses()
			where local.Address.AddressFamily == AddressFamily.InterNetworkV6 && local.Address.IsIPv6LinkLocal && local.InterfaceIndex > 0
			select local.InterfaceIndex).Distinct().ToList();
	}

	private static string InterfaceName(int interfaceIndex)
	{
		return LocalAddresses().FirstOrDefault((LocalAddress local) => local.InterfaceIndex == interfaceIndex)?.InterfaceName ?? interfaceIndex.ToString();
	}

	private static List<LocalAddress> LocalAddresses()
	{
		List<LocalAddress> localAddresses = new List<LocalAddress>();
		try
		{
			foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces())
			{
				if (networkInterface.OperationalStatus != OperationalStatus.Up || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
				{
					continue;
				}
				IPInterfaceProperties properties = networkInterface.GetIPProperties();
				int interfaceIndexV6 = 0;
				try
				{
					interfaceIndexV6 = properties.GetIPv6Properties()?.Index ?? 0;
				}
				catch (NetworkInformationException)
				{
				}
				// Tunnels (VPNs) can't carry link-local multicast and their peers aren't on this LAN.
				bool isTunnel = networkInterface.NetworkInterfaceType == NetworkInterfaceType.Tunnel || networkInterface.Name.StartsWith("utun", StringComparison.Ordinal);
				foreach (UnicastIPAddressInformation unicast in properties.UnicastAddresses)
				{
					AddressFamily family = unicast.Address.AddressFamily;
					if (family == AddressFamily.InterNetworkV6 && isTunnel)
					{
						continue;
					}
					if (family == AddressFamily.InterNetwork || family == AddressFamily.InterNetworkV6)
					{
						localAddresses.Add(new LocalAddress(networkInterface.Name, family == AddressFamily.InterNetworkV6 ? interfaceIndexV6 : 0, unicast.Address, unicast.PrefixLength));
					}
				}
			}
		}
		catch (Exception ex) when (ex is NetworkInformationException || ex is PlatformNotSupportedException)
		{
			Log.Warn("LAN discovery couldn't list network interfaces: " + ex.Message);
		}
		return localAddresses;
	}

	/// <summary>
	/// v1: magic, 1, port(2), inRun(1), name(rest).
	/// v2: magic, 2, port(2), inRun(1), instanceId(4), nameLength(1), name, addressCount(1), [family(1) 4|6, bytes]...
	/// </summary>
	private byte[] BuildAnswer(byte queryVersion)
	{
		byte[] nameBytes = Encoding.UTF8.GetBytes(HostName());
		if (nameBytes.Length > MaxNameBytes)
		{
			nameBytes = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(nameBytes, 0, MaxNameBytes).TrimEnd('�'));
		}
		byte inRun = RunManager.Instance.IsInProgress ? (byte)1 : (byte)0;
		List<byte> answer = new List<byte>(AnswerMagic);
		byte[] portBytes = new byte[2];
		BinaryPrimitives.WriteUInt16BigEndian(portBytes, _hostPort);
		if (queryVersion < 2)
		{
			answer.Add(1);
			answer.AddRange(portBytes);
			answer.Add(inRun);
			answer.AddRange(nameBytes);
			return answer.ToArray();
		}
		answer.Add(ProtocolVersion);
		answer.AddRange(portBytes);
		answer.Add(inRun);
		byte[] instanceIdBytes = new byte[4];
		BinaryPrimitives.WriteUInt32BigEndian(instanceIdBytes, _instanceId);
		answer.AddRange(instanceIdBytes);
		answer.Add((byte)nameBytes.Length);
		answer.AddRange(nameBytes);
		List<IPAddress> advertisedAddresses = (from local in LocalAddresses()
			where NetAddressHelper.IsUsableByPeers(local.Address)
			select local.Address).Distinct().Take(MaxAdvertisedAddresses).ToList();
		answer.Add((byte)advertisedAddresses.Count);
		foreach (IPAddress advertisedAddress in advertisedAddresses)
		{
			answer.Add(advertisedAddress.AddressFamily == AddressFamily.InterNetwork ? (byte)4 : (byte)6);
			answer.AddRange(advertisedAddress.GetAddressBytes());
		}
		return answer.ToArray();
	}

	private static bool TryReadAnswer(ReadOnlySpan<byte> answer, IPAddress sender, out FoundGame game, out string key)
	{
		game = null!;
		key = string.Empty;
		int headerLength = AnswerMagic.Length + 4;
		if (answer.Length < headerLength || !answer.Slice(0, AnswerMagic.Length).SequenceEqual(AnswerMagic))
		{
			return false;
		}
		byte version = answer[AnswerMagic.Length];
		ushort port = BinaryPrimitives.ReadUInt16BigEndian(answer.Slice(AnswerMagic.Length + 1, 2));
		bool inRun = answer[AnswerMagic.Length + 3] == 1;
		if (sender.IsIPv4MappedToIPv6)
		{
			sender = sender.MapToIPv4();
		}
		if (version < 2)
		{
			string legacyName = Encoding.UTF8.GetString(answer.Slice(headerLength));
			string legacyAddress = NetAddressHelper.FormatHost(sender);
			game = new FoundGame(legacyAddress, port, legacyName, inRun);
			key = $"{legacyAddress}:{port}";
			return true;
		}
		try
		{
			int offset = headerLength;
			uint instanceId = BinaryPrimitives.ReadUInt32BigEndian(answer.Slice(offset, 4));
			offset += 4;
			int nameLength = answer[offset++];
			string hostName = Encoding.UTF8.GetString(answer.Slice(offset, nameLength));
			offset += nameLength;
			int addressCount = answer[offset++];
			List<IPAddress> advertisedAddresses = new List<IPAddress>();
			for (int index = 0; index < addressCount; index++)
			{
				int addressLength = answer[offset++] == 4 ? 4 : 16;
				advertisedAddresses.Add(new IPAddress(answer.Slice(offset, addressLength)));
				offset += addressLength;
			}
			IPAddress bestAddress = ChooseAddress(sender, advertisedAddresses);
			game = new FoundGame(NetAddressHelper.FormatHost(bestAddress), port, hostName, inRun);
			key = $"{instanceId:x8}:{port}";
			return true;
		}
		catch (ArgumentOutOfRangeException)
		{
			return false;
		}
		catch (IndexOutOfRangeException)
		{
			return false;
		}
	}

	/// <summary>
	/// Prefer an address on one of our own subnets, then wherever the answer came from if that's routable,
	/// then any routable address the host has.
	/// </summary>
	private static IPAddress ChooseAddress(IPAddress sender, List<IPAddress> advertisedAddresses)
	{
		List<LocalAddress> ownAddresses = LocalAddresses().Where((LocalAddress local) => NetAddressHelper.IsUsableByPeers(local.Address)).ToList();
		IPAddress? sameSubnetIPv4 = advertisedAddresses.FirstOrDefault((IPAddress candidate) => candidate.AddressFamily == AddressFamily.InterNetwork && ownAddresses.Any((LocalAddress own) => own.Address.AddressFamily == AddressFamily.InterNetwork && own.PrefixLength < 31 && NetAddressHelper.SharesPrefix(own.Address, candidate, own.PrefixLength)));
		if (sameSubnetIPv4 != null)
		{
			return sameSubnetIPv4;
		}
		if (NetAddressHelper.IsUsableByPeers(sender) && sender.AddressFamily == AddressFamily.InterNetwork)
		{
			return sender;
		}
		IPAddress? sameSubnetIPv6 = advertisedAddresses.FirstOrDefault((IPAddress candidate) => candidate.AddressFamily == AddressFamily.InterNetworkV6 && ownAddresses.Any((LocalAddress own) => own.Address.AddressFamily == AddressFamily.InterNetworkV6 && NetAddressHelper.SharesPrefix(own.Address, candidate, 64)));
		if (sameSubnetIPv6 != null)
		{
			return sameSubnetIPv6;
		}
		if (NetAddressHelper.IsUsableByPeers(sender))
		{
			return sender;
		}
		return advertisedAddresses.FirstOrDefault() ?? sender;
	}

	private static string HostName()
	{
		return LanPlayerNameService.Instance.PlayerNames.GetValueOrDefault(1uL) ?? SettingsService.Instance.SettingsModel.PlayerName;
	}
}
