// Our version plays entirely on this computer: no sign-in, no save upload, no content downloads, no tracking.
// Every place in the port that would open a connection asks here first. To play against a server of our own one
// day: set On to false and put its address in StreamingAssets/server_settings.json. Tracking stays off then too.
public static class Offline
{
	public static readonly bool On = true;
}
