using MegaCrit.Sts2.Core.Multiplayer.Transport;

namespace SlayTheSpire2.LAN.Multiplayer.Helpers;

internal readonly record struct SteamReceivedMessage(ulong Sender, byte[] Data, NetTransferMode Mode, int Channel);
