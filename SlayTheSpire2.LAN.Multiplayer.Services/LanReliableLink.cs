using System.Collections.Generic;
using System.Linq;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class LanReliableLink
{
	private const int MaxUnackedBytes = 16777216;

	private const ulong AckIntervalMsec = 500uL;

	private const ulong AckRepeatMsec = 5000uL;

	private readonly Queue<byte[]> _unacked = new Queue<byte[]>();

	private int _unackedBytes;

	private ulong _sentCount;

	private ulong _lastAckedCount;

	private ulong _lastAckMsec;

	public ulong ReceivedCount { get; private set; }

	public bool Overflowed { get; private set; }

	private ulong FirstUnacked => _sentCount - (ulong)_unacked.Count;

	public void RecordSent(byte[] packet)
	{
		_sentCount++;
		if (!Overflowed)
		{
			_unacked.Enqueue(packet);
			_unackedBytes += packet.Length;
			if (_unackedBytes > 16777216)
			{
				Overflowed = true;
				_unacked.Clear();
				_unackedBytes = 0;
			}
		}
	}

	public void RecordReceived()
	{
		ReceivedCount++;
	}

	public void Acknowledge(ulong peerReceivedCount)
	{
		while (_unacked.Count > 0 && FirstUnacked < peerReceivedCount)
		{
			_unackedBytes -= _unacked.Dequeue().Length;
		}
	}

	public bool CanResumeFrom(ulong peerReceivedCount)
	{
		if (!Overflowed && peerReceivedCount >= FirstUnacked)
		{
			return peerReceivedCount <= _sentCount;
		}
		return false;
	}

	public List<byte[]> Resume(ulong peerReceivedCount)
	{
		Acknowledge(peerReceivedCount);
		return _unacked.ToList();
	}

	public bool ShouldSendAck(ulong nowMsec)
	{
		ulong num = nowMsec - _lastAckMsec;
		if (num < 500 || (ReceivedCount == _lastAckedCount && num < 5000))
		{
			return false;
		}
		_lastAckedCount = ReceivedCount;
		_lastAckMsec = nowMsec;
		return true;
	}
}
