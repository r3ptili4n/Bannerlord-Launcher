using System;

namespace R3Launcher;

public class BackupInfo
{
	public BackupKind Kind;

	public string Path = "";

	public string Name = "";

	public DateTime Modified;

	public long Size;

	public string Notes = "";

	public string KindText => "存档备份";
}
