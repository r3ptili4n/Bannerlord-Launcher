namespace R3Launcher;

public class State
{
	public string GameFolder = "";

	public string ActivePreset = "";

	public string ModLibrarySelection = "auto";

	public bool MinimizeOnLaunch;

	public bool AutoBackupSaves = true;

	public int BackupRetention = 5;

	public bool AutoEnableDependencies = true;

	public bool CloseAfterLaunch = true;

	public int WindowWidth = 1360;

	public int WindowHeight = 820;

	public bool WindowMaximized;

	public int DetailPanelWidth = 200;

	// 玩家右键置顶的模块 ID，使用 | 分隔；框架前置始终置顶，不写入这里。
	public string PinnedModules = "";
}
