using Godot;
using MegaCrit.Sts2.Core.Logging;

namespace SlayTheSpire2.LAN.Multiplayer.Helpers;

internal class ThrottledErrorLog
{
	private const ulong IntervalMsec = 10000uL;

	private ulong? _lastLogMsec;

	private int _skipped;

	public void Error(MegaCrit.Sts2.Core.Logging.Logger logger, string message)
	{
		ulong ticksMsec = Time.GetTicksMsec();
		if (_lastLogMsec.HasValue && ticksMsec - _lastLogMsec.Value < 10000)
		{
			_skipped++;
			return;
		}
		logger.Error((_skipped > 0) ? $"{message} ({_skipped} more since the last one)" : message);
		_lastLogMsec = ticksMsec;
		_skipped = 0;
	}
}
