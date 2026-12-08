namespace SlayTheSpire2.LAN.Multiplayer.Helpers;

internal enum LanResumePacketType : byte
{
	Hello = 64,
	Ack,
	ResumeRequest,
	ResumeResponse
}
