using System.Collections.Generic;

namespace R3Launcher;

public class Preset
{
	public string Name = "";

	public string Path = "";

	public string GameVersion = "";

	public string ModLibrary = "";

	public List<PresetEntry> Entries = new List<PresetEntry>();
}
