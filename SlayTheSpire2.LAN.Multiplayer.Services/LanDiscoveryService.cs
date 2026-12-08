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

namespace SlayTheSpire2.LAN.Multiplayer.Services;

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

	private static readonly Lazy<LanDiscoveryService> Lazy = new Lazy<LanDiscoveryService>(() => new LanDiscoveryService());

	public const int DiscoveryPort = 33770;

	private const byte ProtocolVersion = 1;

	private const ulong QueryIntervalMsec = 2000uL;

	private const ulong ForgetAfterMsec = 6000uL;

	private const int MaxNameBytes = 64;

	private static readonly byte[] QueryMagic = "STS2LAN?"u8.ToArray();

	private static readonly byte[] AnswerMagic = "STS2LAN!"u8.ToArray();

	private readonly byte[] _buffer = new byte[512];

	private readonly Dictionary<string, FoundGame> _found = new Dictionary<string, FoundGame>();

	private readonly HashSet<string> _answered = new HashSet<string>();

	private Socket? _responder;

	private ushort _hostPort;

	private Socket? _scanner;

	private ulong _lastQueryMsec;

	public static LanDiscoveryService Instance => Lazy.Value;

	private LanDiscoveryService()
	{
	}

	public void StartResponding(ushort hostPort)
	{
		StopResponding();
		_hostPort = hostPort;
		try
		{
			_responder = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
			{
				Blocking = false
			};
			_responder.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
			_responder.Bind(new IPEndPoint(IPAddress.Any, 33770));
			_answered.Clear();
			Log.Info($"Answering LAN game searches on UDP port {33770}; this device is at {DescribeLocalAddresses()}");
		}
		catch (SocketException ex)
		{
			Log.Warn($"LAN discovery is off, couldn't listen on UDP port {33770}: {ex.Message}");
			StopResponding();
		}
	}

	public void StopResponding()
	{
		_responder?.Dispose();
		_responder = null;
	}

	public void Respond()
	{
		if (_responder == null)
		{
			return;
		}
		try
		{
			while (_responder.Available > 0)
			{
				EndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
				if (_responder.ReceiveFrom(_buffer, ref remoteEP) >= QueryMagic.Length + 1 && _buffer.AsSpan(0, QueryMagic.Length).SequenceEqual(QueryMagic))
				{
					_responder.SendTo(BuildAnswer(), remoteEP);
					if (_answered.Add(((IPEndPoint)remoteEP).Address.ToString()))
					{
						Log.Info($"Answered a LAN game search from {remoteEP}");
					}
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
		if (_scanner == null)
		{
			try
			{
				_scanner = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
				{
					Blocking = false,
					EnableBroadcast = true
				};
				_scanner.Bind(new IPEndPoint(IPAddress.Any, 0));
				_lastQueryMsec = 0uL;
				Log.Info("Searching for LAN games via " + string.Join(", ", BroadcastAddresses()) + "; this device is at " + DescribeLocalAddresses());
			}
			catch (SocketException ex)
			{
				Log.Warn("LAN discovery couldn't open a socket to scan with: " + ex.Message);
				StopScanning();
				return _found.Values;
			}
		}
		if (_lastQueryMsec == 0L || ticksMsec - _lastQueryMsec >= 2000)
		{
			SendQueries();
			_lastQueryMsec = ticksMsec;
		}
		try
		{
			while (_scanner.Available > 0)
			{
				EndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
				int length = _scanner.ReceiveFrom(_buffer, ref remoteEP);
				if (TryReadAnswer(_buffer.AsSpan(0, length), ((IPEndPoint)remoteEP).Address.ToString(), out FoundGame game))
				{
					game.LastSeenMsec = ticksMsec;
					string text = $"{game.Address}:{game.Port}";
					if (!_found.TryGetValue(text, out FoundGame value) || value.InRun != game.InRun || value.HostName != game.HostName)
					{
						Log.Info($"Found LAN game \"{game.HostName}\" at {text}{(game.InRun ? ", run in progress" : "")}");
					}
					_found[text] = game;
				}
			}
		}
		catch (SocketException ex2)
		{
			Log.Warn("LAN discovery couldn't read an answer: " + ex2.Message);
		}
		foreach (var (text3, foundGame2) in _found.ToList())
		{
			if (ticksMsec - foundGame2.LastSeenMsec > 6000)
			{
				Log.Info("LAN game at " + text3 + " stopped answering");
				_found.Remove(text3);
			}
		}
		return _found.Values;
	}

	public void StopScanning()
	{
		_scanner?.Dispose();
		_scanner = null;
		_found.Clear();
	}

	private void SendQueries()
	{
		byte[] array = new byte[QueryMagic.Length + 1];
		QueryMagic.CopyTo(array, 0);
		array[^1] = 1;
		foreach (IPAddress item in BroadcastAddresses())
		{
			try
			{
				_scanner.SendTo(array, new IPEndPoint(item, 33770));
			}
			catch (SocketException)
			{
			}
		}
	}

	public static string DescribeLocalAddresses()
	{
		List<string> list = (from local in LocalAddresses()
			select $"{local.Interface} {local.Address.Address}/{local.Address.PrefixLength}").ToList();
		if (list.Count <= 0)
		{
			return "no network";
		}
		return string.Join(", ", list);
	}

	private static IEnumerable<IPAddress> BroadcastAddresses()
	{
		HashSet<IPAddress> hashSet = new HashSet<IPAddress> { IPAddress.Broadcast };
		foreach (var item2 in LocalAddresses())
		{
			UnicastIPAddressInformation item = item2.Address;
			byte[] addressBytes = item.Address.GetAddressBytes();
			byte[] addressBytes2 = item.IPv4Mask.GetAddressBytes();
			for (int i = 0; i < addressBytes.Length; i++)
			{
				addressBytes[i] |= (byte)(~addressBytes2[i]);
			}
			hashSet.Add(new IPAddress(addressBytes));
		}
		return hashSet;
	}

	private static List<(string Interface, UnicastIPAddressInformation Address)> LocalAddresses()
	{
		List<(string, UnicastIPAddressInformation)> list = new List<(string, UnicastIPAddressInformation)>();
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface nic in allNetworkInterfaces)
			{
				if (nic.OperationalStatus == OperationalStatus.Up && nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
				{
					list.AddRange(from unicast in nic.GetIPProperties().UnicastAddresses
						where unicast.Address.AddressFamily == AddressFamily.InterNetwork
						select (Name: nic.Name, unicast: unicast));
				}
			}
		}
		catch (Exception ex) when ((ex is NetworkInformationException || ex is PlatformNotSupportedException) ? true : false)
		{
			Log.Warn("LAN discovery couldn't list network interfaces: " + ex.Message);
		}
		return list;
	}

	private byte[] BuildAnswer()
	{
		byte[] bytes = Encoding.UTF8.GetBytes(HostName());
		if (bytes.Length > 64)
		{
			bytes = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes, 0, 64).TrimEnd('\ufffd'));
		}
		byte[] array = new byte[AnswerMagic.Length + 4 + bytes.Length];
		AnswerMagic.CopyTo(array, 0);
		array[AnswerMagic.Length] = 1;
		BinaryPrimitives.WriteUInt16BigEndian(array.AsSpan(AnswerMagic.Length + 1, 2), _hostPort);
		array[AnswerMagic.Length + 3] = (RunManager.Instance.IsInProgress ? ((byte)1) : ((byte)0));
		bytes.CopyTo(array, AnswerMagic.Length + 4);
		return array;
	}

	private static bool TryReadAnswer(ReadOnlySpan<byte> answer, string address, out FoundGame game)
	{
		game = null;
		if (answer.Length < AnswerMagic.Length + 4 || !answer.Slice(0, AnswerMagic.Length).SequenceEqual(AnswerMagic))
		{
			return false;
		}
		ushort port = BinaryPrimitives.ReadUInt16BigEndian(answer.Slice(AnswerMagic.Length + 1, 2));
		bool inRun = answer[AnswerMagic.Length + 3] == 1;
		Encoding uTF = Encoding.UTF8;
		int num = AnswerMagic.Length + 4;
		string hostName = uTF.GetString(answer.Slice(num, answer.Length - num));
		game = new FoundGame(address, port, hostName, inRun);
		return true;
	}

	private static string HostName()
	{
		return LanPlayerNameService.Instance.PlayerNames.GetValueOrDefault(1uL) ?? SettingsService.Instance.SettingsModel.PlayerName;
	}
}
