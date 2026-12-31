using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;

namespace R3Launcher;

public static class Core
{
	private class ModuleFolderCandidate
	{
		public string Folder = "";

		public bool IsWorkshop;

		public string WorkshopId = "";

		public bool IsVersionLibrary;

		public string LibraryVersion = "";
	}

	private class ManagedModuleLink
	{
		public string ModuleId = "";

		public string LibraryVersion = "";

		public string LinkPath = "";

		public string TargetPath = "";

		public string StashPath = "";

		public string CreatedAt = "";

		// junction = 旧版目录联接；hardlink = 硬链接镜像（真实目录，不含 reparse point）
		public string Mode = "junction";
	}

	public const string AppVersion = "2.2.0";

	public const int SaveBackupRetention = 5;

	public const string AutoModLibrary = "auto";

	public const string TraditionalModLibrary = "";

	private const string YoudaoDecodeKey = "ydsecret://query/key/B*RGygVywfNBwpmBaZg*WT7SIOUP2T0C9WHMZN39j^DAdaZhAnxvGcCY6VYFwnHl";

	private const string YoudaoDecodeIv = "ydsecret://query/iv/C@lZe2YzHtZ2CYgaXKSVfsb7Y4QWHjITPPZ0nQp87fBeJ!Iv6v^6fvi2WN@bYpJ4";

	private const string YoudaoKeyGetterId = "webfanyi-key-getter-2025";

	private const string YoudaoKeyGetterSecret = "yU5nT5dK3eZ1pI4j";

	private const string OfflineDictData = "\r\n# 官方模块\r\nNative|原生\r\nSandbox|沙盒\r\nSandbox Core|沙盒核心\r\nStoryMode|剧情模式\r\nCustomBattle|自定义战斗\r\nBirth and Death|出生与死亡\r\nBirthAndDeath|出生与死亡\r\nBirth and Aging Options|出生与老化选项\r\nMultiplayer|多人游戏\r\n# 常用前置 / 框架\r\nBannerlord.Harmony|Harmony 前置库\r\nHarmony|Harmony 前置库\r\nButterLib|黄油库\r\nBannerlord.ButterLib|黄油库\r\nUIExtenderEx|UI 扩展\r\nBannerlord.UIExtenderEx|UI 扩展\r\nMod Configuration Menu|模组配置菜单（MCM）\r\nMod Configuration Menu v5|模组配置菜单（MCM）\r\nMCM|模组配置菜单（MCM）\r\nBannerlord.MCM|模组配置菜单（MCM）\r\nMBOptionScreen|模组配置菜单（MCM）\r\nBannerlord.MBOptionScreen|模组配置菜单（MCM）\r\nModLib|模组设置库\r\n# 热门 Mod\r\nBannerlord Tweaks|综合调整\r\nDiplomacy|外交\r\nDiplomacy Reworked|外交重构\r\nRealistic Battle Mod|真实战斗（RBM）\r\nRBM|真实战斗（RBM）\r\n(RBM) Realistic Battle Mod Bannerlord|真实战斗（RBM）\r\nRBM_WS|真实战斗：战帆子模组\r\n(RBM WS) Realistic Battle Mod War Sails Submod|真实战斗：战帆子模组\r\nDismemberment|断肢\r\nDetailed Character Creation|详细角色创建（捏脸）\r\nDCC|详细角色创建（捏脸）\r\nCharacter Reload|角色重载\r\nCharacter Reloaded|角色重载\r\nRTS Camera|RTS 镜头\r\nRTS Camera Command System|RTS 镜头指令系统\r\nDeveloper Console|开发者控制台\r\nBannerlord.DeveloperConsole|开发者控制台\r\nImproved Garrisons|驻军改进\r\nParty Screen Rework|部队界面重制\r\nParty Screen Tweaks|部队界面优化\r\nSettlement Icons|定居点图标\r\nDistinguished Service|卓越战功\r\nServe as Soldier|从军服役\r\n# 大型内容 / 地图\r\nCalradia Expanded|卡拉迪亚扩展\r\nCalradia Expanded Kingdoms|卡拉迪亚扩展：王国\r\nBanner Kings|旗帜之王\r\nProphesy of Pendor|潘德预言\r\nKingdoms of Arda|魔戒：阿尔达王国\r\nBannerlord Coop|联机合作（Coop）\r\nCoopNightly|联机合作（Coop）\r\n# 常见功能 Mod（通用英文直译）\r\nArena Overhaul|竞技场大修\r\nBandit Black Hole|土匪黑洞\r\nCulture Locked Armies|文化锁定军队\r\nElite Warfare|精英战争\r\nEmpires at War|帝国战争\r\nFast Mode|快速模式\r\nGovernors Handle Issues|总督处理事务\r\nHistorical Banner Icons|历史旗帜图标\r\nMeeting Everyone|遇见所有人\r\nMeetingEveryone(1.1.0-1.2.3)|遇见所有人\r\nPenetrating Javelin|穿透标枪\r\nSoldier Behavior Tweaks|士兵行为调整\r\n";

	public static readonly Icon AppIcon = CreateAppIcon();

	public static readonly string ExeDir = AppDomain.CurrentDomain.BaseDirectory;

	public static readonly string PresetsDir = Path.Combine(ExeDir, "presets");

	public static readonly string BackupsDir = Path.Combine(ExeDir, "backups");

	public static readonly string LogsDir = Path.Combine(ExeDir, "logs");

	public static readonly string StateFile = Path.Combine(ExeDir, "state.json");

	public static readonly string CnNamesFile = Path.Combine(ExeDir, "cn-names.json");

	public static readonly string ManagedLinksFile = Path.Combine(ExeDir, "managed-links.json");

	private static readonly HashSet<string> OfficialIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Native", "SandBoxCore", "Sandbox", "StoryMode", "CustomBattle", "BirthAndDeath", "Multiplayer", "NavalDLC", "FastMode" };

	private static readonly Dictionary<string, string> TranslationCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static readonly object TranslationLock = new object();

	private static string YoudaoCookie = "";

	private static Dictionary<string, string> offlineDict;

	private static bool tlsReady;

	public static Icon CreateAppIcon()
	{
		Bitmap bitmap = new Bitmap(64, 64);
		IntPtr intPtr = IntPtr.Zero;
		try
		{
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.SmoothingMode = SmoothingMode.AntiAlias;
				graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
				graphics.Clear(Color.Transparent);
				graphics.ScaleTransform(2f, 2f);
				Rectangle rect = new Rectangle(2, 2, 28, 28);
				using (GraphicsPath path = RoundedRect(rect, 8))
				{
					using LinearGradientBrush brush = new LinearGradientBrush(rect, ColorTranslator.FromHtml("#F4E0AF"), ColorTranslator.FromHtml("#C7953F"), LinearGradientMode.Vertical);
					using Pen pen = new Pen(ColorTranslator.FromHtml("#7A521F"), 1.4f);
					graphics.FillPath(brush, path);
					graphics.DrawPath(pen, path);
				}
				using Font font = new Font("Georgia", 19f, FontStyle.Bold, GraphicsUnit.Pixel);
				using SolidBrush brush2 = new SolidBrush(ColorTranslator.FromHtml("#3E2A10"));
				graphics.DrawString("R", font, brush2, new RectangleF(2f, 1f, 28f, 28f), new StringFormat
				{
					Alignment = StringAlignment.Center,
					LineAlignment = StringAlignment.Center
				});
			}
			intPtr = bitmap.GetHicon();
			using Icon icon = Icon.FromHandle(intPtr);
			return (Icon)icon.Clone();
		}
		finally
		{
			if (intPtr != IntPtr.Zero)
			{
				DestroyIcon(intPtr);
			}
			bitmap.Dispose();
		}
	}

	private static GraphicsPath RoundedRect(Rectangle rect, int radius)
	{
		int num = radius * 2;
		GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.StartFigure();
		graphicsPath.AddArc(rect.X, rect.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(rect.Right - num, rect.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(rect.Right - num, rect.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(rect.X, rect.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	[DllImport("user32.dll")]
	private static extern bool DestroyIcon(IntPtr handle);

	public static bool IsGameFolder(string folder)
	{
		if (string.IsNullOrEmpty(folder))
		{
			return false;
		}
		try
		{
			return File.Exists(Path.Combine(folder, "bin", "Win64_Shipping_Client", "Bannerlord.exe"));
		}
		catch
		{
			return false;
		}
	}

	public static string FindGameFolder()
	{
		string text;
		try
		{
			text = Path.GetFullPath(ExeDir);
		}
		catch
		{
			return null;
		}
		while (!string.IsNullOrEmpty(text))
		{
			if (IsGameFolder(text))
			{
				return text;
			}
			string directoryName = Path.GetDirectoryName(text);
			if (string.IsNullOrEmpty(directoryName) || string.Equals(directoryName, text, StringComparison.OrdinalIgnoreCase))
			{
				break;
			}
			text = directoryName;
		}
		return null;
	}

	public static string GetGameVersion(string gameFolder)
	{
		try
		{
			string path = Path.Combine(gameFolder, "bin", "Win64_Shipping_Client", "Version.xml");
			if (File.Exists(path))
			{
				string text = AttributeValue(LoadXml(path)?.SelectSingleNode("Version/Singleplayer"), "Value", "value");
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text;
				}
			}
			string path2 = Path.Combine(gameFolder, "Modules", "Native", "SubModule.xml");
			if (File.Exists(path2))
			{
				string text2 = ChildValue(LoadXml(path2)?.SelectSingleNode("Module"), "Version");
				if (!string.IsNullOrWhiteSpace(text2))
				{
					return text2;
				}
			}
			string text3 = Path.Combine(gameFolder, "bin", "Win64_Shipping_Client", "Bannerlord.exe");
			if (!File.Exists(text3))
			{
				return "未知版本";
			}
			string fileVersion = FileVersionInfo.GetVersionInfo(text3).FileVersion;
			return string.IsNullOrEmpty(fileVersion) ? "未知版本" : fileVersion;
		}
		catch
		{
			return "未知版本";
		}
	}

	public static string LauncherDataPath()
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "Mount and Blade II Bannerlord", "Configs", "LauncherData.xml");
	}

	private static string AttributeValue(XmlNode node, params string[] names)
	{
		if (node == null || node.Attributes == null)
		{
			return "";
		}
		foreach (string name in names)
		{
			XmlAttribute xmlAttribute = node.Attributes[name];
			if (xmlAttribute != null)
			{
				return xmlAttribute.Value ?? "";
			}
		}
		return "";
	}

	private static string ChildValue(XmlNode root, string path)
	{
		if (root == null)
		{
			return "";
		}
		return AttributeValue(root.SelectSingleNode(path), "value", "Value");
	}

	private static void AddUnique(List<string> target, string value)
	{
		if (!string.IsNullOrEmpty(value) && !target.Contains(value, StringComparer.OrdinalIgnoreCase))
		{
			target.Add(value);
		}
	}

	private static XmlDocument LoadSecureXml(string path)
	{
		XmlReaderSettings settings = new XmlReaderSettings
		{
			DtdProcessing = DtdProcessing.Prohibit,
			XmlResolver = null,
			IgnoreComments = false,
			IgnoreWhitespace = false
		};
		using XmlReader reader = XmlReader.Create(path, settings);
		XmlDocument xmlDocument = new XmlDocument();
		xmlDocument.XmlResolver = null;
		xmlDocument.Load(reader);
		return xmlDocument;
	}

	private static bool AnyBinaryExists(string moduleFolder, string gameFolder, string fileName)
	{
		if (string.IsNullOrEmpty(fileName))
		{
			return false;
		}
		string text = fileName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
		string[] array = new string[3]
		{
			Path.Combine(moduleFolder, text),
			Path.Combine(moduleFolder, "bin", "Win64_Shipping_Client", text),
			Path.Combine(gameFolder, "bin", "Win64_Shipping_Client", text)
		};
		for (int i = 0; i < array.Length; i++)
		{
			if (File.Exists(array[i]))
			{
				return true;
			}
		}
		return false;
	}

	public static List<ModuleInfo> ScanModules(string gameFolder)
	{
		return ScanModules(gameFolder, "");
	}

	public static List<ModuleInfo> ScanModules(string gameFolder, string modLibrarySelection)
	{
		List<ModuleInfo> list = new List<ModuleInfo>();
		if (!IsGameFolder(gameFolder))
		{
			return list;
		}
		List<ModuleFolderCandidate> list2 = new List<ModuleFolderCandidate>();
		string text = ResolveModLibrarySelection(gameFolder, modLibrarySelection);
		if (Process.GetProcessesByName("Bannerlord").Length == 0)
		{
			CleanupManagedModuleLinks(gameFolder, removeManifestWhenEmpty: false);
		}
		if (string.IsNullOrEmpty(text))
		{
			AddLocalModuleFolders(list2, gameFolder, officialOnly: false);
			AddWorkshopModuleFolders(list2, gameFolder);
		}
		else
		{
			// 版本库模式下，传统模式的根目录 Mod（含社区 Mod）也作为可勾选项显示；
			// 版本库 Mod 仍通过 NTFS 目录联接（junction）部署，根目录/工坊 Mod 从原位置加载。
			AddLocalModuleFolders(list2, gameFolder, officialOnly: false);
			AddVersionLibraryModuleFolders(list2, gameFolder, text);
			AddWorkshopModuleFolders(list2, gameFolder);
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (ModuleFolderCandidate item in list2)
		{
			if (item == null || string.IsNullOrEmpty(item.Folder))
			{
				continue;
			}
			string text2;
			try
			{
				text2 = Path.GetFullPath(item.Folder);
			}
			catch
			{
				text2 = item.Folder;
			}
			if (hashSet.Add(text2) && File.Exists(Path.Combine(text2, "SubModule.xml")))
			{
				ModuleInfo moduleInfo = ReadModuleFolder(text2, gameFolder, item.IsWorkshop, item.WorkshopId, item.IsVersionLibrary, item.LibraryVersion);
				if (!moduleInfo.IsWorkshop || string.IsNullOrEmpty(text) || ModuleVersionMatchesLibrary(moduleInfo.Version, text))
				{
					list.Add(moduleInfo);
				}
			}
		}
		// 版本库优先：根目录/工坊里与版本库同 ID 的模块只是传统安装或部署备份，
		// 不能让它们和版本库模块同时进入列表，否则会被误判为重复 ID。
		if (!string.IsNullOrEmpty(text))
		{
			HashSet<string> versionLibraryIds = new HashSet<string>(from m in list
				where m.IsVersionLibrary && !string.IsNullOrWhiteSpace(m.Id)
				select m.Id, StringComparer.OrdinalIgnoreCase);
			if (versionLibraryIds.Count > 0)
			{
				list = list.Where((ModuleInfo m) => m.IsVersionLibrary || string.IsNullOrWhiteSpace(m.Id) || !versionLibraryIds.Contains(m.Id)).ToList();
			}
		}
		Dictionary<string, List<ModuleInfo>> dictionary = new Dictionary<string, List<ModuleInfo>>(StringComparer.OrdinalIgnoreCase);
		foreach (ModuleInfo item2 in list)
		{
			if (!dictionary.ContainsKey(item2.Id))
			{
				dictionary[item2.Id] = new List<ModuleInfo>();
			}
			dictionary[item2.Id].Add(item2);
		}
		foreach (KeyValuePair<string, List<ModuleInfo>> item3 in dictionary)
		{
			if (item3.Value.Count <= 1)
			{
				continue;
			}
			foreach (ModuleInfo item4 in item3.Value)
			{
				item4.IsDuplicate = true;
				if (string.IsNullOrEmpty(item4.ParseError))
				{
					item4.ParseError = "检测到重复模块 ID（可能同时安装了本地版和创意工坊版）";
				}
			}
		}
		return StableModuleOrder(list);
	}

	private static void AddLocalModuleFolders(List<ModuleFolderCandidate> candidates, string gameFolder, bool officialOnly)
	{
		string path = Path.Combine(gameFolder, "Modules");
		if (!Directory.Exists(path))
		{
			return;
		}
		string[] directories;
		try
		{
			directories = Directory.GetDirectories(path);
		}
		catch
		{
			return;
		}
		HashSet<string> managedPaths = new HashSet<string>(ReadManagedLinks().Select((ManagedModuleLink l) => l.LinkPath), StringComparer.OrdinalIgnoreCase);
		foreach (string item in directories.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
		{
			string fileName = Path.GetFileName(item);
			if (ShouldSkipRootModuleFolder(fileName))
			{
				continue;
			}
			// 只跳过启动器自己创建的版本库镜像/链接，避免与版本库条目重复；
			// 用户自己创建的 junction/符号链接仍然保留（它们属于传统 Mod）。
			if (IsHardlinkMirrorRoot(item) || managedPaths.Any((string p) => IsSamePath(p, item)))
			{
				continue;
			}
			if (officialOnly && !IsOfficialModuleFolder(item, gameFolder))
			{
				continue;
			}
			candidates.Add(new ModuleFolderCandidate
			{
				Folder = item,
				IsWorkshop = false
			});
		}
	}

	private static void AddOfficialRootModuleFolders(List<ModuleFolderCandidate> candidates, string gameFolder)
	{
		AddLocalModuleFolders(candidates, gameFolder, officialOnly: true);
	}

	private static bool ShouldSkipRootModuleFolder(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return true;
		}
		if (IsVersionLibraryName(name))
		{
			return true;
		}
		if (!string.Equals(name, "r3ptili4nLauncher", StringComparison.OrdinalIgnoreCase) && !string.Equals(name, ".r3launcher-root-stash", StringComparison.OrdinalIgnoreCase) && !string.Equals(name, "BannerlordSage-main", StringComparison.OrdinalIgnoreCase) && !string.Equals(name, "_shelf", StringComparison.OrdinalIgnoreCase) && !string.Equals(name, "部队行为微调Dev", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(name, "ponytail-tmp", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static bool IsVersionLibraryName(string name)
	{
		if (!string.IsNullOrWhiteSpace(name))
		{
			return Regex.IsMatch(name.Trim(), "^v?\\d+\\.\\d+(\\.\\d+)?([\\-_][A-Za-z0-9]+)?$", RegexOptions.IgnoreCase);
		}
		return false;
	}

	public static List<string> DiscoverModLibraries(string gameFolder)
	{
		List<string> list = new List<string>();
		string path = Path.Combine(gameFolder ?? "", "Modules");
		if (!Directory.Exists(path))
		{
			return list;
		}
		string[] directories;
		try
		{
			directories = Directory.GetDirectories(path);
		}
		catch
		{
			return list;
		}
		string[] array = directories;
		foreach (string text in array)
		{
			string fileName = Path.GetFileName(text);
			if (IsVersionLibraryName(fileName) && VersionLibraryHasModules(text))
			{
				list.Add(fileName);
			}
		}
		list.Sort(CompareVersionLibraryNames);
		return list;
	}

	private static bool VersionLibraryHasModules(string libraryRoot)
	{
		if (string.IsNullOrWhiteSpace(libraryRoot) || !Directory.Exists(libraryRoot))
		{
			return false;
		}
		string[] directories;
		try
		{
			directories = Directory.GetDirectories(libraryRoot);
		}
		catch
		{
			return false;
		}
		string[] array = directories;
		foreach (string text in array)
		{
			if (File.Exists(Path.Combine(text, "SubModule.xml")))
			{
				return true;
			}
			string[] directories2;
			try
			{
				directories2 = Directory.GetDirectories(text);
			}
			catch
			{
				continue;
			}
			string[] array2 = directories2;
			for (int j = 0; j < array2.Length; j++)
			{
				if (File.Exists(Path.Combine(array2[j], "SubModule.xml")))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static int CompareVersionLibraryNames(string a, string b)
	{
		Version version;
		bool flag = TryParseVersionLibrary(a, out version);
		Version version2;
		bool flag2 = TryParseVersionLibrary(b, out version2);
		if (flag && flag2)
		{
			return version2.CompareTo(version);
		}
		if (flag)
		{
			return -1;
		}
		if (flag2)
		{
			return 1;
		}
		return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
	}

	private static bool TryParseVersionLibrary(string text, out Version version)
	{
		version = null;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		Match match = Regex.Match(text.Trim().TrimStart('v', 'V'), "^(\\d+\\.\\d+(?:\\.\\d+)?)");
		if (!match.Success)
		{
			return false;
		}
		string text2 = match.Groups[1].Value;
		if (text2.Count((char c) => c == '.') == 1)
		{
			text2 += ".0";
		}
		return Version.TryParse(text2, out version);
	}

	private static bool ModuleVersionMatchesLibrary(string moduleVersion, string libraryVersion)
	{
		if (string.IsNullOrWhiteSpace(moduleVersion) || string.IsNullOrWhiteSpace(libraryVersion))
		{
			return false;
		}
		if (TryParseVersionLibrary(moduleVersion, out var version) && TryParseVersionLibrary(libraryVersion, out var version2))
		{
			if (version.Major != version2.Major || version.Minor != version2.Minor)
			{
				return false;
			}
			if (version2.Build <= 0 || version.Build <= 0)
			{
				return true;
			}
			return version.Build == version2.Build;
		}
		return false;
	}

	public static string ResolveModLibrarySelection(string gameFolder, string selection)
	{
		string value = (selection ?? "").Trim();
		if (value.Length == 0 || string.Equals(value, "traditional", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "root", StringComparison.OrdinalIgnoreCase))
		{
			return "";
		}
		List<string> list = DiscoverModLibraries(gameFolder);
		if (string.Equals(value, "auto", StringComparison.OrdinalIgnoreCase))
		{
			string gameVersion = GetGameVersion(gameFolder);
			Match match = Regex.Match(gameVersion ?? "", "\\d+\\.\\d+\\.\\d+");
			if (match.Success)
			{
				string text = list.FirstOrDefault((string x) => string.Equals(x, match.Value, StringComparison.OrdinalIgnoreCase));
				if (!string.IsNullOrEmpty(text))
				{
					return text;
				}
				if (TryParseVersionLibrary(match.Value, out var version))
				{
					foreach (string item in list)
					{
						if (TryParseVersionLibrary(item, out var version2) && version2.CompareTo(version) == 0)
						{
							return item;
						}
					}
				}
			}
			return "";
		}
		return list.FirstOrDefault((string x) => string.Equals(x, value, StringComparison.OrdinalIgnoreCase)) ?? "";
	}

	private static void AddVersionLibraryModuleFolders(List<ModuleFolderCandidate> candidates, string gameFolder, string libraryVersion)
	{
		if (string.IsNullOrWhiteSpace(libraryVersion))
		{
			return;
		}
		string path = Path.Combine(gameFolder, "Modules", libraryVersion);
		if (!Directory.Exists(path))
		{
			return;
		}
		string[] directories;
		try
		{
			directories = Directory.GetDirectories(path);
		}
		catch
		{
			return;
		}
		foreach (string item in directories.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
		{
			if (File.Exists(Path.Combine(item, "SubModule.xml")))
			{
				candidates.Add(new ModuleFolderCandidate
				{
					Folder = item,
					IsWorkshop = false,
					IsVersionLibrary = true,
					LibraryVersion = libraryVersion
				});
				continue;
			}
			string[] directories2;
			try
			{
				directories2 = Directory.GetDirectories(item);
			}
			catch
			{
				continue;
			}
			foreach (string item2 in directories2.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
			{
				if (File.Exists(Path.Combine(item2, "SubModule.xml")))
				{
					candidates.Add(new ModuleFolderCandidate
					{
						Folder = item2,
						IsWorkshop = false,
						IsVersionLibrary = true,
						LibraryVersion = libraryVersion
					});
				}
			}
		}
	}

	private static bool IsOfficialModuleFolder(string folder, string gameFolder)
	{
		try
		{
			return ReadModuleFolder(folder, gameFolder, isWorkshop: false, "", isVersionLibrary: false, "").IsOfficial;
		}
		catch
		{
			return false;
		}
	}

	private static void AddWorkshopModuleFolders(List<ModuleFolderCandidate> candidates, string gameFolder)
	{
		foreach (string steamAppsFolder in GetSteamAppsFolders(gameFolder))
		{
			string path = Path.Combine(steamAppsFolder, "workshop", "content", "261550");
			if (!Directory.Exists(path))
			{
				continue;
			}
			string[] directories;
			try
			{
				directories = Directory.GetDirectories(path);
			}
			catch
			{
				continue;
			}
			foreach (string item in directories.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
			{
				string fileName = Path.GetFileName(item);
				if (File.Exists(Path.Combine(item, "SubModule.xml")))
				{
					candidates.Add(new ModuleFolderCandidate
					{
						Folder = item,
						IsWorkshop = true,
						WorkshopId = fileName
					});
					continue;
				}
				string[] directories2;
				try
				{
					directories2 = Directory.GetDirectories(item);
				}
				catch
				{
					continue;
				}
				foreach (string item2 in directories2.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
				{
					if (File.Exists(Path.Combine(item2, "SubModule.xml")))
					{
						candidates.Add(new ModuleFolderCandidate
						{
							Folder = item2,
							IsWorkshop = true,
							WorkshopId = fileName
						});
					}
				}
			}
		}
	}

	private static IEnumerable<string> GetSteamAppsFolders(string gameFolder)
	{
		List<string> list = new List<string>();
		string text = FindSteamAppsFolder(gameFolder);
		if (!string.IsNullOrEmpty(text))
		{
			AddUnique(list, text);
		}
		string text2 = (string.IsNullOrEmpty(text) ? null : Path.Combine(text, "libraryfolders.vdf"));
		if (!string.IsNullOrEmpty(text2) && File.Exists(text2))
		{
			try
			{
				foreach (Match item in Regex.Matches(File.ReadAllText(text2, Encoding.UTF8), "\\\"path\\\"\\s+\\\"([^\\\"]+)\\\""))
				{
					string text3 = Path.Combine(Regex.Unescape(item.Groups[1].Value).Replace("\\\\", "\\"), "steamapps");
					if (Directory.Exists(text3))
					{
						AddUnique(list, text3);
					}
				}
			}
			catch
			{
			}
		}
		return list;
	}

	private static string FindSteamAppsFolder(string gameFolder)
	{
		try
		{
			for (DirectoryInfo directoryInfo = new DirectoryInfo(gameFolder); directoryInfo != null; directoryInfo = directoryInfo.Parent)
			{
				if (string.Equals(directoryInfo.Name, "steamapps", StringComparison.OrdinalIgnoreCase))
				{
					return directoryInfo.FullName;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static ModuleInfo ReadModuleFolder(string folder, string gameFolder, bool isWorkshop, string workshopId)
	{
		return ReadModuleFolder(folder, gameFolder, isWorkshop, workshopId, isVersionLibrary: false, "");
	}

	private static ModuleInfo ReadModuleFolder(string folder, string gameFolder, bool isWorkshop, string workshopId, bool isVersionLibrary, string libraryVersion)
	{
		string path = Path.Combine(folder, "SubModule.xml");
		ModuleInfo moduleInfo = new ModuleInfo
		{
			Folder = Path.GetFileName(folder),
			FolderPath = folder,
			Id = Path.GetFileName(folder),
			Name = Path.GetFileName(folder),
			IsWorkshop = isWorkshop,
			WorkshopId = (workshopId ?? ""),
			IsVersionLibrary = isVersionLibrary,
			LibraryVersion = (libraryVersion ?? "")
		};
		try
		{
			XmlNode documentElement = LoadSecureXml(path).DocumentElement;
			if (documentElement == null || !string.Equals(documentElement.Name, "Module", StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidDataException("根节点不是 Module");
			}
			moduleInfo.Id = ChildValue(documentElement, "Id");
			moduleInfo.Name = ChildValue(documentElement, "Name");
			moduleInfo.Version = ChildValue(documentElement, "Version");
			moduleInfo.ModuleType = ChildValue(documentElement, "ModuleType");
			moduleInfo.Url = ChildValue(documentElement, "Url");
			moduleInfo.UpdateInfo = ChildValue(documentElement, "UpdateInfo");
			moduleInfo.Description = ChildValue(documentElement, "Description");
			moduleInfo.IsDefault = string.Equals(ChildValue(documentElement, "DefaultModule"), "true", StringComparison.OrdinalIgnoreCase);
			moduleInfo.IsOfficial = !isWorkshop && (OfficialIds.Contains(moduleInfo.Id) || string.Equals(moduleInfo.ModuleType, "Official", StringComparison.OrdinalIgnoreCase));
			XmlNode xmlNode = documentElement.SelectSingleNode("DependedModules");
			if (xmlNode != null)
			{
				foreach (XmlNode item in xmlNode.SelectNodes("DependedModule"))
				{
					string value = AttributeValue(item, "Id", "id", "value");
					if (string.Equals(AttributeValue(item, "Optional", "optional"), "true", StringComparison.OrdinalIgnoreCase))
					{
						AddUnique(moduleInfo.LoadAfter, value);
					}
					else
					{
						AddUnique(moduleInfo.Dependencies, value);
					}
				}
			}
			XmlNode xmlNode2 = documentElement.SelectSingleNode("ModulesToLoadAfterThis");
			if (xmlNode2 != null)
			{
				foreach (XmlNode item2 in xmlNode2.SelectNodes("Module"))
				{
					AddUnique(moduleInfo.LoadBefore, AttributeValue(item2, "Id", "id", "value"));
				}
			}
			XmlNode xmlNode3 = documentElement.SelectSingleNode("DependedModuleMetadatas");
			if (xmlNode3 != null)
			{
				foreach (XmlNode item3 in xmlNode3.SelectNodes("DependedModuleMetadata"))
				{
					string value2 = AttributeValue(item3, "Id", "id", "value");
					string a = AttributeValue(item3, "Order", "order");
					if (string.Equals(a, "LoadBeforeThis", StringComparison.OrdinalIgnoreCase))
					{
						AddUnique(moduleInfo.LoadAfter, value2);
					}
					else if (string.Equals(a, "LoadAfterThis", StringComparison.OrdinalIgnoreCase))
					{
						AddUnique(moduleInfo.LoadBefore, value2);
					}
				}
			}
			XmlNode xmlNode4 = documentElement.SelectSingleNode("IncompatibleModules");
			if (xmlNode4 != null)
			{
				foreach (XmlNode item4 in xmlNode4.SelectNodes("Module"))
				{
					AddUnique(moduleInfo.IncompatibleModules, AttributeValue(item4, "Id", "id", "value"));
				}
			}
			foreach (XmlNode item5 in documentElement.SelectNodes("SubModules/SubModule/DLLName"))
			{
				AddUnique(moduleInfo.DeclaredBinaries, AttributeValue(item5, "value", "Value"));
			}
			foreach (XmlNode item6 in documentElement.SelectNodes("Assemblies/Assembly"))
			{
				AddUnique(moduleInfo.DeclaredBinaries, AttributeValue(item6, "value", "Value"));
			}
			if (string.IsNullOrEmpty(moduleInfo.Id))
			{
				throw new InvalidDataException("缺少 Module/Id");
			}
			if (string.IsNullOrEmpty(moduleInfo.Name))
			{
				moduleInfo.Name = moduleInfo.Id;
			}
			if (string.IsNullOrEmpty(moduleInfo.ModuleType))
			{
				moduleInfo.ModuleType = (moduleInfo.IsOfficial ? "Official" : (isWorkshop ? "Workshop" : "Community"));
			}
			moduleInfo.HasManagedBinary = moduleInfo.DeclaredBinaries.Any((string x) => AnyBinaryExists(folder, gameFolder, x));
			if (!moduleInfo.IsOfficial && moduleInfo.DeclaredBinaries.Count > 0 && !moduleInfo.HasManagedBinary)
			{
				foreach (string declaredBinary in moduleInfo.DeclaredBinaries)
				{
					if (!AnyBinaryExists(folder, gameFolder, declaredBinary))
					{
						AddUnique(moduleInfo.MissingBinaries, declaredBinary);
					}
				}
			}
		}
		catch (Exception ex)
		{
			moduleInfo.IsValid = false;
			moduleInfo.ParseError = ex.Message;
			moduleInfo.ModuleType = "异常";
		}
		return moduleInfo;
	}

	private static List<ModuleInfo> StableModuleOrder(List<ModuleInfo> modules)
	{
		Dictionary<string, int> index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		int num = 0;
		foreach (ModuleInfo module in modules)
		{
			if (!index.ContainsKey(module.Id))
			{
				index[module.Id] = num++;
			}
		}
		return modules.OrderBy(GetPriority).ThenBy((ModuleInfo m) => (!index.ContainsKey(m.Id)) ? int.MaxValue : index[m.Id]).ThenBy((ModuleInfo m) => m.DisplayName, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	private static int GetPriority(ModuleInfo module)
	{
		if (module == null)
		{
			return 1000;
		}
		return module.Id switch
		{
			"Bannerlord.Harmony" => 0, 
			"Bannerlord.ButterLib" => 1, 
			"Bannerlord.UIExtenderEx" => 2, 
			"Bannerlord.MBOptionScreen" => 3, 
			"Native" => 10, 
			"SandBoxCore" => 11, 
			"CustomBattle" => 12, 
			"Sandbox" => 13, 
			"StoryMode" => 14, 
			"BirthAndDeath" => 15, 
			"Multiplayer" => 16, 
			"NavalDLC" => 17, 
			"FastMode" => 18, 
			_ => 100, 
		};
	}

	public static XmlDocument LoadXml(string path)
	{
		if (!File.Exists(path))
		{
			return null;
		}
		try
		{
			return LoadSecureXml(path);
		}
		catch
		{
			return null;
		}
	}

	private static string ChildText(XmlNode node, string name)
	{
		if (node == null)
		{
			return "";
		}
		XmlNode xmlNode = node.SelectSingleNode(name);
		if (xmlNode != null)
		{
			return (xmlNode.InnerText ?? "").Trim();
		}
		return "";
	}

	public static List<string> ReadLauncherOrder()
	{
		List<string> list = new List<string>();
		XmlDocument xmlDocument = LoadXml(LauncherDataPath());
		if (xmlDocument == null)
		{
			return list;
		}
		XmlNode xmlNode = xmlDocument.SelectSingleNode("UserData/SingleplayerData/ModDatas");
		if (xmlNode == null)
		{
			return list;
		}
		foreach (XmlNode item in xmlNode.SelectNodes("UserModData"))
		{
			string text = ChildText(item, "Id");
			if (!string.IsNullOrEmpty(text) && !list.Contains(text, StringComparer.OrdinalIgnoreCase))
			{
				list.Add(text);
			}
		}
		return list;
	}

	public static HashSet<string> ReadLauncherSelected()
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		XmlDocument xmlDocument = LoadXml(LauncherDataPath());
		if (xmlDocument == null)
		{
			return hashSet;
		}
		XmlNode xmlNode = xmlDocument.SelectSingleNode("UserData/SingleplayerData/ModDatas");
		if (xmlNode == null)
		{
			return hashSet;
		}
		foreach (XmlNode item in xmlNode.SelectNodes("UserModData"))
		{
			string text = ChildText(item, "Id");
			if (!string.IsNullOrEmpty(text) && !string.Equals(text, "Multiplayer", StringComparison.OrdinalIgnoreCase) && string.Equals(ChildText(item, "IsSelected"), "true", StringComparison.OrdinalIgnoreCase))
			{
				hashSet.Add(text);
			}
		}
		return hashSet;
	}

	private static List<string> NormalizeOrder(IEnumerable<string> order, List<ModuleInfo> modules)
	{
		List<string> list = new List<string>();
		HashSet<string> hashSet = new HashSet<string>(modules.Select((ModuleInfo m) => m.Id), StringComparer.OrdinalIgnoreCase);
		if (order != null)
		{
			foreach (string item in order)
			{
				if (!string.IsNullOrEmpty(item) && hashSet.Contains(item) && !list.Contains(item, StringComparer.OrdinalIgnoreCase))
				{
					list.Add(item);
				}
			}
		}
		foreach (ModuleInfo module in modules)
		{
			if (!list.Contains(module.Id, StringComparer.OrdinalIgnoreCase))
			{
				list.Add(module.Id);
			}
		}
		return list;
	}

	public static void WriteLauncherData(List<string> order, HashSet<string> enabled, List<ModuleInfo> modules)
	{
		if (modules == null)
		{
			throw new ArgumentNullException("modules");
		}
		string path = LauncherDataPath();
		string directoryName = Path.GetDirectoryName(path);
		if (!Directory.Exists(directoryName))
		{
			Directory.CreateDirectory(directoryName);
		}
		XmlDocument xmlDocument = LoadXml(path);
		if (xmlDocument == null)
		{
			xmlDocument = new XmlDocument
			{
				XmlResolver = null
			};
			xmlDocument.LoadXml("<?xml version=\"1.0\" encoding=\"utf-8\"?><UserData xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"/>");
		}
		XmlNode documentElement = xmlDocument.DocumentElement;
		XmlNode xmlNode = documentElement.SelectSingleNode("GameType");
		if (xmlNode == null)
		{
			xmlNode = xmlDocument.CreateElement("GameType");
			documentElement.InsertBefore(xmlNode, documentElement.FirstChild);
		}
		xmlNode.InnerText = "Singleplayer";
		XmlNode xmlNode2 = documentElement.SelectSingleNode("SingleplayerData");
		if (xmlNode2 == null)
		{
			xmlNode2 = xmlDocument.CreateElement("SingleplayerData");
			documentElement.AppendChild(xmlNode2);
		}
		XmlNode xmlNode3 = xmlNode2.SelectSingleNode("ModDatas");
		if (xmlNode3 == null)
		{
			xmlNode3 = xmlDocument.CreateElement("ModDatas");
			xmlNode2.AppendChild(xmlNode3);
		}
		while (xmlNode3.FirstChild != null)
		{
			xmlNode3.RemoveChild(xmlNode3.FirstChild);
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (ModuleInfo module in modules)
		{
			dictionary[module.Id] = module.Version;
		}
		HashSet<string> hashSet = enabled ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in NormalizeOrder(order, modules))
		{
			AddUserModData(xmlDocument, xmlNode3, item, dictionary.ContainsKey(item) ? dictionary[item] : "", !string.Equals(item, "Multiplayer", StringComparison.OrdinalIgnoreCase) && hashSet.Contains(item));
		}
		SafeSaveXml(xmlDocument, path);
	}

	private static void AddUserModData(XmlDocument doc, XmlNode parent, string id, string version, bool enabled)
	{
		XmlNode xmlNode = doc.CreateElement("UserModData");
		XmlNode xmlNode2 = doc.CreateElement("Id");
		xmlNode2.InnerText = id ?? "";
		xmlNode.AppendChild(xmlNode2);
		XmlNode xmlNode3 = doc.CreateElement("LastKnownVersion");
		xmlNode3.InnerText = version ?? "";
		xmlNode.AppendChild(xmlNode3);
		XmlNode xmlNode4 = doc.CreateElement("IsSelected");
		xmlNode4.InnerText = (enabled ? "true" : "false");
		xmlNode.AppendChild(xmlNode4);
		parent.AppendChild(xmlNode);
	}

	private static void SafeSaveXml(XmlDocument doc, string path)
	{
		string text = path + ".tmp-" + Guid.NewGuid().ToString("N");
		try
		{
			doc.Save(text);
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			File.Move(text, path);
		}
		finally
		{
			try
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
			catch
			{
			}
		}
	}

	public static List<BackupInfo> ListBackups()
	{
		List<BackupInfo> list = new List<BackupInfo>();
		Directory.CreateDirectory(BackupsDir);
		CleanupFiles(BackupsDir, "saves-*.zip", 5);
		string[] files = Directory.GetFiles(BackupsDir, "saves-*.zip");
		foreach (string fileName in files)
		{
			try
			{
				FileInfo fileInfo = new FileInfo(fileName);
				list.Add(new BackupInfo
				{
					Kind = BackupKind.SaveArchive,
					Path = fileInfo.FullName,
					Name = fileInfo.Name,
					Modified = fileInfo.LastWriteTime,
					Size = fileInfo.Length,
					Notes = "存档压缩包"
				});
			}
			catch
			{
			}
		}
		return (from x in list
			orderby x.Modified descending, x.Kind
			select x).ToList();
	}

	public static void DeleteBackup(string backupPath)
	{
		if (string.IsNullOrWhiteSpace(backupPath))
		{
			throw new ArgumentException("backupPath");
		}
		string value = Path.GetFullPath(BackupsDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
		string fullPath = Path.GetFullPath(backupPath);
		string fileName = Path.GetFileName(fullPath);
		if (!fullPath.StartsWith(value, StringComparison.OrdinalIgnoreCase) || !fileName.StartsWith("saves-", StringComparison.OrdinalIgnoreCase) || !string.Equals(Path.GetExtension(fileName), ".zip", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("只能删除启动器生成的存档备份。");
		}
		if (!File.Exists(fullPath))
		{
			throw new FileNotFoundException("找不到备份文件", fullPath);
		}
		File.Delete(fullPath);
		Log("backup.log", "saves delete=" + fullPath);
	}

	public static string FormatBytes(long bytes)
	{
		if (bytes < 1024)
		{
			return bytes + " B";
		}
		double num = (double)bytes / 1024.0;
		string[] array = new string[4] { "KB", "MB", "GB", "TB" };
		int num2 = 0;
		while (num >= 1024.0 && num2 < array.Length - 1)
		{
			num /= 1024.0;
			num2++;
		}
		return num.ToString((num >= 10.0) ? "0" : "0.0") + " " + array[num2];
	}

	public static string NormalizePresetLibrary(string library)
	{
		string text = (library ?? "").Trim();
		if (!string.Equals(text, "traditional", StringComparison.OrdinalIgnoreCase) && !string.Equals(text, "root", StringComparison.OrdinalIgnoreCase))
		{
			return text;
		}
		return "";
	}

	public static bool PresetMatchesScope(Preset preset, string gameVersion, string modLibrary)
	{
		if (preset == null)
		{
			return false;
		}
		string text = (preset.GameVersion ?? "").Trim();
		string text2 = (gameVersion ?? "").Trim();
		string text3 = NormalizePresetLibrary(preset.ModLibrary);
		string text4 = NormalizePresetLibrary(modLibrary);
		if (text.Length == 0 && text3.Length == 0)
		{
			return text4.Length == 0;
		}
		if (text.Length > 0 && text2.Length > 0 && !string.Equals(text, text2, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (!string.Equals(text3, text4, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return true;
	}

	public static List<string> ListPresetNames()
	{
		return ListPresetNames(null, "");
	}

	public static List<string> ListPresetNames(string gameVersion, string modLibrary)
	{
		List<string> list = new List<string>();
		Directory.CreateDirectory(PresetsDir);
		string[] files = Directory.GetFiles(PresetsDir, "*.xml");
		foreach (string text in files)
		{
			try
			{
				Preset preset = ReadPreset(text);
				if (PresetMatchesScope(preset, gameVersion, modLibrary) && !string.IsNullOrEmpty(preset.Name) && !list.Contains(preset.Name, StringComparer.OrdinalIgnoreCase))
				{
					list.Add(preset.Name);
				}
			}
			catch (Exception ex)
			{
				Log("error.log", "读取预设失败 " + text + ": " + ex.Message);
			}
		}
		list.Sort(StringComparer.OrdinalIgnoreCase);
		return list;
	}

	public static Preset ReadPreset(string path)
	{
		Preset preset = new Preset
		{
			Path = path,
			Name = Path.GetFileNameWithoutExtension(path)
		};
		XmlNode xmlNode = LoadSecureXml(path).SelectSingleNode("Preset");
		if (xmlNode == null)
		{
			return preset;
		}
		string text = AttributeValue(xmlNode, "name", "Name");
		if (!string.IsNullOrEmpty(text))
		{
			preset.Name = text;
		}
		preset.GameVersion = AttributeValue(xmlNode, "gameVersion", "GameVersion");
		preset.ModLibrary = NormalizePresetLibrary(AttributeValue(xmlNode, "modLibrary", "ModLibrary"));
		XmlNode xmlNode2 = xmlNode.SelectSingleNode("Mods");
		if (xmlNode2 != null)
		{
			foreach (XmlNode item in xmlNode2.SelectNodes("Mod"))
			{
				string text2 = AttributeValue(item, "id", "Id");
				if (!string.IsNullOrEmpty(text2))
				{
					preset.Entries.Add(new PresetEntry
					{
						Id = text2,
						Enabled = string.Equals(AttributeValue(item, "enabled", "Enabled"), "true", StringComparison.OrdinalIgnoreCase),
						Version = AttributeValue(item, "version", "Version")
					});
				}
			}
		}
		return preset;
	}

	public static string FindPresetPath(string name)
	{
		return FindPresetPath(name, null, "");
	}

	public static string FindPresetPath(string name, string gameVersion, string modLibrary)
	{
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		Directory.CreateDirectory(PresetsDir);
		string[] files = Directory.GetFiles(PresetsDir, "*.xml");
		foreach (string text in files)
		{
			try
			{
				Preset preset = ReadPreset(text);
				if (string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase) && PresetMatchesScope(preset, gameVersion, modLibrary))
				{
					return text;
				}
			}
			catch
			{
			}
		}
		return null;
	}

	public static string WritePreset(string name, List<string> order, HashSet<string> enabled, List<ModuleInfo> modules)
	{
		return WritePreset(name, order, enabled, modules, null, "");
	}

	public static string WritePreset(string name, List<string> order, HashSet<string> enabled, List<ModuleInfo> modules, string gameVersion, string modLibrary)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("预设名称不能为空", "name");
		}
		Directory.CreateDirectory(PresetsDir);
		XmlDocument xmlDocument = new XmlDocument
		{
			XmlResolver = null
		};
		xmlDocument.LoadXml("<?xml version=\"1.0\" encoding=\"utf-8\"?><Preset/>");
		XmlNode documentElement = xmlDocument.DocumentElement;
		XmlAttribute xmlAttribute = xmlDocument.CreateAttribute("name");
		xmlAttribute.Value = name.Trim();
		documentElement.Attributes.Append(xmlAttribute);
		XmlAttribute xmlAttribute2 = xmlDocument.CreateAttribute("gameVersion");
		xmlAttribute2.Value = (gameVersion ?? "").Trim();
		documentElement.Attributes.Append(xmlAttribute2);
		XmlAttribute xmlAttribute3 = xmlDocument.CreateAttribute("modLibrary");
		xmlAttribute3.Value = NormalizePresetLibrary(modLibrary);
		documentElement.Attributes.Append(xmlAttribute3);
		XmlAttribute xmlAttribute4 = xmlDocument.CreateAttribute("createdAt");
		xmlAttribute4.Value = DateTime.UtcNow.ToString("o");
		documentElement.Attributes.Append(xmlAttribute4);
		XmlNode xmlNode = xmlDocument.CreateElement("Mods");
		documentElement.AppendChild(xmlNode);
		Dictionary<string, ModuleInfo> dictionary = new Dictionary<string, ModuleInfo>(StringComparer.OrdinalIgnoreCase);
		ModuleInfo value;
		foreach (ModuleInfo module in modules)
		{
			value = module;
			dictionary[value.Id] = value;
		}
		foreach (string item in NormalizeOrder(order, modules))
		{
			if (dictionary.TryGetValue(item, out value))
			{
				XmlNode xmlNode2 = xmlDocument.CreateElement("Mod");
				XmlAttribute xmlAttribute5 = xmlDocument.CreateAttribute("id");
				xmlAttribute5.Value = value.Id;
				xmlNode2.Attributes.Append(xmlAttribute5);
				XmlAttribute xmlAttribute6 = xmlDocument.CreateAttribute("enabled");
				xmlAttribute6.Value = ((enabled != null && enabled.Contains(value.Id)) ? "true" : "false");
				xmlNode2.Attributes.Append(xmlAttribute6);
				XmlAttribute xmlAttribute7 = xmlDocument.CreateAttribute("version");
				xmlAttribute7.Value = value.Version ?? "";
				xmlNode2.Attributes.Append(xmlAttribute7);
				xmlNode.AppendChild(xmlNode2);
			}
		}
		string text = Regex.Replace((string.IsNullOrWhiteSpace(gameVersion) ? "global" : gameVersion.Trim()) + (string.IsNullOrWhiteSpace(NormalizePresetLibrary(modLibrary)) ? "-traditional" : ("-" + NormalizePresetLibrary(modLibrary))), "[\\\\/:*?\"<>|]", "_");
		string text2 = Regex.Replace(name.Trim(), "[\\\\/:*?\"<>|]", "_");
		string text3 = Path.Combine(PresetsDir, text2 + ".xml");
		if (!string.Equals(text, "global-traditional", StringComparison.OrdinalIgnoreCase))
		{
			text3 = Path.Combine(PresetsDir, text + "__" + text2 + ".xml");
		}
		string text4 = FindPresetPath(name.Trim(), gameVersion, modLibrary);
		if (!string.IsNullOrEmpty(text4) && !string.Equals(text4, text3, StringComparison.OrdinalIgnoreCase))
		{
			text3 = text4;
		}
		SafeSaveXml(xmlDocument, text3);
		return text3;
	}

	public static void DeletePreset(string name)
	{
		DeletePreset(name, null, "");
	}

	public static void DeletePreset(string name, string gameVersion, string modLibrary)
	{
		string text = FindPresetPath(name, gameVersion, modLibrary);
		if (!string.IsNullOrEmpty(text) && File.Exists(text))
		{
			File.Delete(text);
		}
	}

	public static string GetLaunchModeText(State state, string gameFolder)
	{
		return "独立直启（内置 Starter）";
	}

	public static string GetLaunchExe(State state, string gameFolder)
	{
		return Path.Combine(Path.Combine(gameFolder, "bin", "Win64_Shipping_Client"), "Bannerlord.exe");
	}

	public static string BuildGameArguments(List<string> order, HashSet<string> enabled)
	{
		return "/singleplayer " + BuildModuleListCode(order, enabled) + " /anticheat";
	}

	private static bool IsSingleplayerModule(string id)
	{
		return !string.Equals(id, "Multiplayer", StringComparison.OrdinalIgnoreCase);
	}

	private static List<ManagedModuleLink> ReadManagedLinks()
	{
		List<ManagedModuleLink> list = new List<ManagedModuleLink>();
		if (!File.Exists(ManagedLinksFile))
		{
			return list;
		}
		try
		{
			foreach (Match item in Regex.Matches(File.ReadAllText(ManagedLinksFile, Encoding.UTF8), "\\{([^{}]*)\\}", RegexOptions.Singleline))
			{
				string value = item.Groups[1].Value;
				string text = JsonGetString(value, "LinkPath");
				string text2 = JsonGetString(value, "TargetPath");
				if (!string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(text2))
				{
					string mode = JsonGetString(value, "Mode");
					list.Add(new ManagedModuleLink
					{
						ModuleId = JsonGetString(value, "ModuleId"),
						LibraryVersion = JsonGetString(value, "LibraryVersion"),
						LinkPath = text,
						TargetPath = text2,
						StashPath = JsonGetString(value, "StashPath"),
						CreatedAt = JsonGetString(value, "CreatedAt"),
						Mode = (string.IsNullOrWhiteSpace(mode) ? "junction" : mode)
					});
				}
			}
		}
		catch (Exception ex)
		{
			Log("error.log", "读取 managed-links.json 失败: " + ex.Message);
		}
		return list;
	}

	private static void WriteManagedLinks(List<ManagedModuleLink> links)
	{
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("[");
			List<ManagedModuleLink> list = links ?? new List<ManagedModuleLink>();
			for (int i = 0; i < list.Count; i++)
			{
				ManagedModuleLink managedModuleLink = list[i];
				stringBuilder.AppendLine("  {");
				stringBuilder.AppendLine("    \"ModuleId\": \"" + JsonEscape(managedModuleLink.ModuleId) + "\",");
				stringBuilder.AppendLine("    \"LibraryVersion\": \"" + JsonEscape(managedModuleLink.LibraryVersion) + "\",");
				stringBuilder.AppendLine("    \"LinkPath\": \"" + JsonEscape(managedModuleLink.LinkPath) + "\",");
				stringBuilder.AppendLine("    \"TargetPath\": \"" + JsonEscape(managedModuleLink.TargetPath) + "\",");
				stringBuilder.AppendLine("    \"StashPath\": \"" + JsonEscape(managedModuleLink.StashPath) + "\",");
				stringBuilder.AppendLine("    \"CreatedAt\": \"" + JsonEscape(managedModuleLink.CreatedAt) + "\",");
				stringBuilder.AppendLine("    \"Mode\": \"" + JsonEscape(managedModuleLink.Mode) + "\"");
				stringBuilder.Append("  }");
				stringBuilder.AppendLine((i == list.Count - 1) ? "" : ",");
			}
			stringBuilder.AppendLine("]");
			SafeWriteText(ManagedLinksFile, stringBuilder.ToString());
		}
		catch (Exception ex)
		{
			Log("error.log", "写入 managed-links.json 失败: " + ex.Message);
		}
	}

	private static bool IsDirectoryReparsePoint(string path)
	{
		try
		{
			if (!Directory.Exists(path))
			{
				return false;
			}
			return (File.GetAttributes(path) & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint;
		}
		catch
		{
			return false;
		}
	}

	private static void DeleteDirectoryReparsePoint(string path)
	{
		if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
		{
			return;
		}
		if (!IsDirectoryReparsePoint(path))
		{
			throw new IOException("目标不是版本库链接，拒绝删除：" + path);
		}
		using Process process = Process.Start(new ProcessStartInfo
		{
			FileName = "cmd.exe",
			Arguments = "/c rmdir \"" + path + "\"",
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			CreateNoWindow = true
		});
		string text = process.StandardOutput.ReadToEnd();
		string text2 = process.StandardError.ReadToEnd();
		process.WaitForExit();
		if (process.ExitCode != 0 || Directory.Exists(path))
		{
			throw new IOException("删除版本库链接失败：" + path + "\r\n" + (string.IsNullOrWhiteSpace(text2) ? text : text2));
		}
	}

	private const string HardlinkMirrorMarker = ".r3launcher-mirror";
	private const string HardlinkMirrorManifest = ".r3launcher-mirror-files";
	private const uint NativeGenericRead = 0x80000000u;
	private const uint NativeFileShareRead = 0x1u;
	private const uint NativeFileShareWrite = 0x2u;
	private const uint NativeFileShareDelete = 0x4u;
	private const uint NativeOpenExisting = 3u;
	private const uint NativeFileAttributeNormal = 0x80u;

	[StructLayout(LayoutKind.Sequential)]
	private struct NativeFileTime
	{
		public uint Low;
		public uint High;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct ByHandleFileInformation
	{
		public uint FileAttributes;
		public NativeFileTime CreationTime;
		public NativeFileTime LastAccessTime;
		public NativeFileTime LastWriteTime;
		public uint VolumeSerialNumber;
		public uint FileSizeHigh;
		public uint FileSizeLow;
		public uint NumberOfLinks;
		public uint FileIndexHigh;
		public uint FileIndexLow;
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool CreateHardLink(string lpFileName, string lpExistingFileName, IntPtr lpSecurityAttributes);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GetFileInformationByHandle(IntPtr hFile, out ByHandleFileInformation lpFileInformation);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool CloseHandle(IntPtr hObject);

	private static string LongPath(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return path;
		}
		try
		{
			string fullPath = Path.GetFullPath(path);
			if (fullPath.StartsWith("\\\\?\\", StringComparison.Ordinal))
			{
				return fullPath;
			}
			return (fullPath.Length >= 240) ? ("\\\\?\\" + fullPath) : fullPath;
		}
		catch
		{
			return path;
		}
	}

	private static string GetRelativePath(string root, string path)
	{
		string text = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
		if (!path.StartsWith(text, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("路径不在预期目录内：" + path);
		}
		return path.Substring(text.Length);
	}

	private static bool TryGetFileIdentity(string path, out uint volume, out uint indexHigh, out uint indexLow)
	{
		volume = 0u;
		indexHigh = 0u;
		indexLow = 0u;
		IntPtr intPtr = CreateFile(LongPath(path), NativeGenericRead, NativeFileShareRead | NativeFileShareWrite | NativeFileShareDelete, IntPtr.Zero, NativeOpenExisting, NativeFileAttributeNormal, IntPtr.Zero);
		if (intPtr == new IntPtr(-1))
		{
			return false;
		}
		try
		{
			ByHandleFileInformation byHandleFileInformation;
			if (!GetFileInformationByHandle(intPtr, out byHandleFileInformation))
			{
				return false;
			}
			volume = byHandleFileInformation.VolumeSerialNumber;
			indexHigh = byHandleFileInformation.FileIndexHigh;
			indexLow = byHandleFileInformation.FileIndexLow;
			return true;
		}
		finally
		{
			CloseHandle(intPtr);
		}
	}

	private static bool AreSameFile(string a, string b)
	{
		uint volume;
		uint indexHigh;
		uint indexLow;
		uint volume2;
		uint indexHigh2;
		uint indexLow2;
		if (!TryGetFileIdentity(a, out volume, out indexHigh, out indexLow))
		{
			return false;
		}
		if (!TryGetFileIdentity(b, out volume2, out indexHigh2, out indexLow2))
		{
			return false;
		}
		return volume == volume2 && indexHigh == indexHigh2 && indexLow == indexLow2;
	}

	private static bool IsHardlinkMirrorRoot(string path)
	{
		try
		{
			return Directory.Exists(path) && File.Exists(Path.Combine(path, HardlinkMirrorMarker));
		}
		catch
		{
			return false;
		}
	}

	private static void ClearReadOnly(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
			}
		}
		catch
		{
		}
	}

	private static void ClearReadOnlyTree(string root)
	{
		try
		{
			string[] files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
			foreach (string path in files)
			{
				ClearReadOnly(path);
			}
		}
		catch
		{
		}
	}

	private static void CreateHardlinkMirror(string sourceRoot, string destRoot, string moduleId, string libraryVersion)
	{
		string source = Path.GetFullPath(sourceRoot);
		string dest = Path.GetFullPath(destRoot);
		if (Directory.Exists(dest) || File.Exists(dest))
		{
			throw new IOException("镜像目录已存在，拒绝覆盖：" + dest);
		}
		Directory.CreateDirectory(dest);
		StringBuilder manifest = new StringBuilder();
		int linked = 0;
		int copied = 0;
		try
		{
			string[] directories = Directory.GetDirectories(source, "*", SearchOption.AllDirectories);
			foreach (string directory in directories)
			{
				if (IsDirectoryReparsePoint(directory))
				{
					continue;
				}
				Directory.CreateDirectory(Path.Combine(dest, GetRelativePath(source, directory)));
			}
			string[] files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
			foreach (string file in files)
			{
				string relativePath = GetRelativePath(source, file);
				string text = Path.Combine(dest, relativePath);
				string directoryName = Path.GetDirectoryName(text);
				if (!Directory.Exists(directoryName))
				{
					Directory.CreateDirectory(directoryName);
				}
				if (CreateHardLink(LongPath(text), LongPath(file), IntPtr.Zero))
				{
					linked++;
				}
				else
				{
					File.Copy(file, text, overwrite: true);
					copied++;
					Log("launch.log", "hardlink failed, fallback copy: " + relativePath + " err=" + Marshal.GetLastWin32Error());
				}
				manifest.AppendLine(relativePath);
			}
			string markerPath = Path.Combine(dest, HardlinkMirrorMarker);
			File.WriteAllText(markerPath, "module=" + moduleId + "\r\nlibrary=" + libraryVersion + "\r\nsource=" + source + "\r\ncreated=" + DateTime.UtcNow.ToString("o"), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			string manifestPath = Path.Combine(dest, HardlinkMirrorManifest);
			File.WriteAllText(manifestPath, manifest.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			try
			{
				File.SetAttributes(markerPath, File.GetAttributes(markerPath) | FileAttributes.Hidden);
				File.SetAttributes(manifestPath, File.GetAttributes(manifestPath) | FileAttributes.Hidden);
			}
			catch
			{
			}
			Log("launch.log", "hardlink mirror " + dest + " <- " + source + " linked=" + linked + " copied=" + copied);
		}
		catch
		{
			try
			{
				Directory.Delete(dest, recursive: true);
			}
			catch
			{
			}
			throw;
		}
	}

	private static void DeleteHardlinkMirror(string linkPath, string targetPath)
	{
		if (string.IsNullOrWhiteSpace(linkPath) || !Directory.Exists(linkPath))
		{
			return;
		}
		if (!IsHardlinkMirrorRoot(linkPath))
		{
			throw new IOException("目标不是启动器创建的硬链接镜像，拒绝删除：" + linkPath);
		}
		string targetRoot = Path.GetFullPath(targetPath);
		HashSet<string> mirrored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string manifestPath = Path.Combine(linkPath, HardlinkMirrorManifest);
		if (File.Exists(manifestPath))
		{
			string[] lines = File.ReadAllLines(manifestPath, Encoding.UTF8);
			foreach (string line in lines)
			{
				string text = line.Trim();
				if (text.Length > 0)
				{
					mirrored.Add(text);
				}
			}
		}
		int merged = 0;
		int removed = 0;
		foreach (string relativePath in mirrored)
		{
			string path = Path.Combine(linkPath, relativePath);
			string text2 = Path.Combine(targetRoot, relativePath);
			if (File.Exists(path))
			{
				if (!File.Exists(text2) || !AreSameFile(path, text2))
				{
					string directoryName = Path.GetDirectoryName(text2);
					if (!Directory.Exists(directoryName))
					{
						Directory.CreateDirectory(directoryName);
					}
					ClearReadOnly(text2);
					File.Copy(path, text2, overwrite: true);
					merged++;
				}
			}
			else if (File.Exists(text2))
			{
				ClearReadOnly(text2);
				File.Delete(text2);
				removed++;
			}
		}
		string[] files = Directory.GetFiles(linkPath, "*", SearchOption.AllDirectories);
		foreach (string file in files)
		{
			string relativePath2 = GetRelativePath(linkPath, file);
			if (string.Equals(relativePath2, HardlinkMirrorMarker, StringComparison.OrdinalIgnoreCase) || string.Equals(relativePath2, HardlinkMirrorManifest, StringComparison.OrdinalIgnoreCase) || mirrored.Contains(relativePath2))
			{
				continue;
			}
			string text3 = Path.Combine(targetRoot, relativePath2);
			string directoryName2 = Path.GetDirectoryName(text3);
			if (!Directory.Exists(directoryName2))
			{
				Directory.CreateDirectory(directoryName2);
			}
			ClearReadOnly(text3);
			File.Copy(file, text3, overwrite: true);
			merged++;
		}
		ClearReadOnlyTree(linkPath);
		Directory.Delete(linkPath, recursive: true);
		Log("launch.log", "removed hardlink mirror " + linkPath + " merged=" + merged + " removed=" + removed);
	}

	private static bool IsSamePath(string a, string b)
	{
		if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
		{
			return false;
		}
		try
		{
			string a2 = Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			string b2 = Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			return string.Equals(a2, b2, StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
		}
	}

	private static bool IsUnderDirectory(string path, string root)
	{
		try
		{
			string text = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
			string value = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
			return text.StartsWith(value, StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	private static string ManagedStashRoot(string gameFolder)
	{
		return Path.Combine(gameFolder ?? "", "Modules", ".r3launcher-root-stash");
	}

	private static string SafeFolderName(string name)
	{
		string text = (name ?? "").Trim();
		if (text.Length == 0)
		{
			text = "module";
		}
		return Regex.Replace(text, "[\\\\/:*?\"<>|]", "_");
	}

	private static bool IsSafeManagedStashPath(string stashPath, string gameFolder)
	{
		if (!string.IsNullOrWhiteSpace(stashPath))
		{
			return IsUnderDirectory(stashPath, ManagedStashRoot(gameFolder));
		}
		return false;
	}

	private static string StashConflictingRootModule(string gameFolder, string linkPath, string library, string moduleFolder)
	{
		if (string.IsNullOrWhiteSpace(linkPath) || !Directory.Exists(linkPath))
		{
			return "";
		}
		if (IsDirectoryReparsePoint(linkPath))
		{
			return "";
		}
		string root = Path.Combine(gameFolder ?? "", "Modules");
		if (!IsUnderDirectory(linkPath, root))
		{
			throw new InvalidOperationException("拒绝暂存 Modules 外部目录：" + linkPath);
		}
		if (IsOfficialModuleFolder(linkPath, gameFolder))
		{
			throw new InvalidOperationException("版本库模块不能覆盖官方模块：" + Path.GetFileName(linkPath));
		}
		string text = ManagedStashRoot(gameFolder);
		Directory.CreateDirectory(text);
		try
		{
			File.SetAttributes(text, File.GetAttributes(text) | FileAttributes.Hidden);
		}
		catch
		{
		}
		string text2 = SafeFolderName(library);
		string text3 = SafeFolderName(moduleFolder);
		string text4 = Path.Combine(text, text2 + "-" + text3);
		string text5 = text4;
		int num = 1;
		while (Directory.Exists(text5) || File.Exists(text5))
		{
			text5 = text4 + "-" + num;
			num++;
			if (num > 1000)
			{
				throw new IOException("暂存区同名目录过多，已停止：" + text4);
			}
		}
		Directory.Move(linkPath, text5);
		Log("launch.log", "stashed root module " + linkPath + " -> " + text5);
		return text5;
	}

	private static bool RestoreStashedRootModule(ManagedModuleLink link, string gameFolder)
	{
		if (link == null || string.IsNullOrWhiteSpace(link.StashPath))
		{
			return true;
		}
		try
		{
			if (!IsSafeManagedStashPath(link.StashPath, gameFolder))
			{
				Log("error.log", "拒绝恢复异常暂存路径: " + link.StashPath);
				return false;
			}
			if (!Directory.Exists(link.StashPath))
			{
				return true;
			}
			if (Directory.Exists(link.LinkPath) && IsDirectoryReparsePoint(link.LinkPath))
			{
				DeleteDirectoryReparsePoint(link.LinkPath);
			}
			if (Directory.Exists(link.LinkPath) || File.Exists(link.LinkPath))
			{
				Log("error.log", "恢复暂存模块失败，根目录路径已被占用: " + link.LinkPath + " stash=" + link.StashPath);
				return false;
			}
			Directory.Move(link.StashPath, link.LinkPath);
			Log("launch.log", "restored root module " + link.StashPath + " -> " + link.LinkPath);
			return true;
		}
		catch (Exception ex)
		{
			Log("error.log", "恢复暂存模块失败 " + link.StashPath + ": " + ex.Message);
			return false;
		}
	}

	public static void CleanupManagedModuleLinks(string gameFolder, bool removeManifestWhenEmpty)
	{
		string root = Path.Combine(gameFolder ?? "", "Modules");
		List<ManagedModuleLink> list = ReadManagedLinks();
		if (list.Count == 0)
		{
			return;
		}
		List<ManagedModuleLink> kept = new List<ManagedModuleLink>();
		foreach (ManagedModuleLink item in list)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(item.LinkPath) || !IsUnderDirectory(item.LinkPath, root))
				{
					continue;
				}
				bool removed = false;
				if (Directory.Exists(item.LinkPath))
				{
					if (IsDirectoryReparsePoint(item.LinkPath))
					{
						// 旧版 junction，兼容清理。
						DeleteDirectoryReparsePoint(item.LinkPath);
						removed = true;
					}
					else if (IsHardlinkMirrorRoot(item.LinkPath))
					{
						// 新版硬链接镜像：先合并回 Mod 运行期间新增/修改的文件，再删除镜像目录。
						DeleteHardlinkMirror(item.LinkPath, item.TargetPath);
						removed = true;
					}
					else
					{
						kept.Add(item);
						Log("error.log", "清理版本库镜像时发现非启动器创建的真实目录，已保留不动: " + item.LinkPath);
						continue;
					}
				}
				else if (File.Exists(item.LinkPath))
				{
					kept.Add(item);
					Log("error.log", "清理版本库镜像时发现同名文件，已保留不动: " + item.LinkPath);
					continue;
				}
				else
				{
					removed = true;
				}
				if (removed && !RestoreStashedRootModule(item, gameFolder))
				{
					kept.Add(item);
				}
			}
			catch (Exception ex)
			{
				kept.Add(item);
				Log("error.log", "清理版本库镜像失败 " + item.LinkPath + ": " + ex.Message);
			}
		}
		if (kept.Count > 0)
		{
			WriteManagedLinks(kept);
			return;
		}
		if (removeManifestWhenEmpty)
		{
			try
			{
				if (File.Exists(ManagedLinksFile))
				{
					File.Delete(ManagedLinksFile);
				}
				return;
			}
			catch
			{
				return;
			}
		}
		WriteManagedLinks(kept);
	}

	public static void PrepareVersionLibraryLinks(string gameFolder, string selection, List<ModuleInfo> modules)
	{
		string text = ResolveModLibrarySelection(gameFolder, selection);
		CleanupManagedModuleLinks(gameFolder, removeManifestWhenEmpty: false);
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		string path = Path.Combine(gameFolder, "Modules");
		string text2 = Path.Combine(path, text);
		if (!Directory.Exists(text2))
		{
			throw new DirectoryNotFoundException("找不到版本 Mod 文件夹：" + text2);
		}
		List<ManagedModuleLink> list = new List<ManagedModuleLink>();
		try
		{
			foreach (ModuleInfo item2 in modules ?? new List<ModuleInfo>())
			{
				if (item2 == null || !item2.IsVersionLibrary || !string.Equals(item2.LibraryVersion, text, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				string fullPath = Path.GetFullPath(item2.FolderPath);
				if (!IsUnderDirectory(fullPath, text2))
				{
					throw new InvalidOperationException("版本库模块路径异常，已拒绝创建链接：" + fullPath);
				}
				string text3 = Path.Combine(path, item2.Folder);
				string stashPath = "";
				if (Directory.Exists(text3) || File.Exists(text3))
				{
					if (IsDirectoryReparsePoint(text3))
					{
						DeleteDirectoryReparsePoint(text3);
					}
					else if (IsHardlinkMirrorRoot(text3))
					{
						DeleteHardlinkMirror(text3, fullPath);
					}
					else
					{
						if (File.Exists(text3))
						{
							throw new InvalidOperationException("根目录已存在同名文件，无法创建版本库镜像：" + text3);
						}
						if (!IsSamePath(text3, fullPath))
						{
							stashPath = StashConflictingRootModule(gameFolder, text3, text, item2.Folder);
						}
					}
				}
				ManagedModuleLink item = new ManagedModuleLink
				{
					ModuleId = item2.Id,
					LibraryVersion = text,
					LinkPath = text3,
					TargetPath = fullPath,
					StashPath = stashPath,
					CreatedAt = DateTime.UtcNow.ToString("o"),
					Mode = "junction"
				};
				list.Add(item);
				WriteManagedLinks(list);
				CreateJunction(text3, fullPath);
			}
			WriteManagedLinks(list);
			Log("launch.log", "prepared version library=" + text + " links=" + list.Count);
		}
		catch
		{
			try
			{
				WriteManagedLinks(list);
				CleanupManagedModuleLinks(gameFolder, removeManifestWhenEmpty: false);
			}
			catch
			{
			}
			throw;
		}
	}

	private static string QuoteArgument(string value)
	{
		return "\"" + (value ?? "").Replace("\"", "\\\"") + "\"";
	}

	private static void StartManagedLinkCleanupHelper(string gameFolder, int processId)
	{
		try
		{
			if (processId > 0 && ReadManagedLinks().Count != 0)
			{
				string text = Assembly.GetExecutingAssembly().Location;
				if (string.IsNullOrWhiteSpace(text) || !File.Exists(text))
				{
					text = Path.Combine(ExeDir, "r3ptili4nLauncher.exe");
				}
				if (File.Exists(text))
				{
					Process.Start(new ProcessStartInfo
					{
						FileName = text,
						WorkingDirectory = ExeDir,
						Arguments = "--cleanup-links --wait-pid " + processId + " --game-folder " + QuoteArgument(gameFolder),
						UseShellExecute = false,
						CreateNoWindow = true
					});
				}
			}
		}
		catch (Exception ex)
		{
			Log("error.log", "启动版本库清理助手失败: " + ex.Message);
		}
	}

	public static void CleanupLinksCli(string gameFolder, int waitPid)
	{
		string text = (IsGameFolder(gameFolder) ? gameFolder : FindGameFolder());
		if (!IsGameFolder(text))
		{
			return;
		}
		if (waitPid > 0)
		{
			try
			{
				Process.GetProcessById(waitPid).WaitForExit();
			}
			catch
			{
			}
		}
		CleanupManagedModuleLinks(text, removeManifestWhenEmpty: true);
	}

	private static void CreateJunction(string linkPath, string targetPath)
	{
		if (string.IsNullOrWhiteSpace(linkPath) || string.IsNullOrWhiteSpace(targetPath))
		{
			throw new ArgumentException("链接路径不能为空");
		}
		if (!Directory.Exists(targetPath))
		{
			throw new DirectoryNotFoundException(targetPath);
		}
		string directoryName = Path.GetDirectoryName(linkPath);
		if (!Directory.Exists(directoryName))
		{
			Directory.CreateDirectory(directoryName);
		}
		ProcessStartInfo processStartInfo = new ProcessStartInfo();
		processStartInfo.FileName = "cmd.exe";
		processStartInfo.Arguments = "/c mklink /J \"" + linkPath + "\" \"" + targetPath + "\"";
		processStartInfo.UseShellExecute = false;
		processStartInfo.RedirectStandardOutput = true;
		processStartInfo.RedirectStandardError = true;
		processStartInfo.CreateNoWindow = true;
		using Process process = Process.Start(processStartInfo);
		string text = process.StandardOutput.ReadToEnd();
		string text2 = process.StandardError.ReadToEnd();
		process.WaitForExit();
		if (process.ExitCode != 0 || !Directory.Exists(linkPath))
		{
			throw new InvalidOperationException("创建版本库链接失败：" + linkPath + " -> " + targetPath + "\r\n" + (string.IsNullOrWhiteSpace(text2) ? text : text2));
		}
	}

	public static string BuildModuleListCode(List<string> order, HashSet<string> enabled)
	{
		StringBuilder stringBuilder = new StringBuilder("_MODULES_");
		HashSet<string> hashSet = enabled ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in order ?? new List<string>())
		{
			if (IsSingleplayerModule(item) && hashSet.Contains(item))
			{
				stringBuilder.Append('*');
				stringBuilder.Append(item);
			}
		}
		stringBuilder.Append("*_MODULES_");
		return stringBuilder.ToString();
	}

	public static string BuildModuleListCode(List<ModuleInfo> modules, List<string> enabled)
	{
		return BuildModuleListCode((modules == null) ? new List<string>() : modules.Select((ModuleInfo m) => m.Id).ToList(), new HashSet<string>(enabled ?? new List<string>(), StringComparer.OrdinalIgnoreCase));
	}

	public static LaunchPlan BuildLaunchPlan(List<string> requestedOrder, HashSet<string> requestedEnabled, List<ModuleInfo> modules, bool autoEnableDependencies)
	{
		LaunchPlan launchPlan = new LaunchPlan();
		Dictionary<string, ModuleInfo> dictionary = new Dictionary<string, ModuleInfo>(StringComparer.OrdinalIgnoreCase);
		ModuleInfo value;
		foreach (ModuleInfo item in modules ?? new List<ModuleInfo>())
		{
			value = item;
			if (dictionary.ContainsKey(value.Id))
			{
				launchPlan.Report.Add(IssueSeverity.Error, "DUPLICATE_ID", "模块 ID 重复，无法安全启动。", value.Id);
			}
			else
			{
				dictionary[value.Id] = value;
			}
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item2 in requestedEnabled ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase))
		{
			if (IsSingleplayerModule(item2))
			{
				if (!dictionary.TryGetValue(item2, out value))
				{
					launchPlan.Report.Add(IssueSeverity.Warning, "UNKNOWN_ENABLED", "已选中的模块不在当前 Mod 版本，已忽略。", item2);
				}
				else if (!value.IsValid)
				{
					launchPlan.Report.Add(IssueSeverity.Error, "INVALID_XML", "SubModule.xml 无法解析：" + value.ParseError, value.Id);
				}
				else
				{
					hashSet.Add(value.Id);
				}
			}
		}
		Queue<string> queue = new Queue<string>(hashSet.ToList());
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		while (queue.Count > 0)
		{
			string text = queue.Dequeue();
			if (!hashSet2.Add(text) || !dictionary.TryGetValue(text, out value))
			{
				continue;
			}
			foreach (string dependency in value.Dependencies)
			{
				if (!dictionary.TryGetValue(dependency, out var value2))
				{
					launchPlan.Report.Add(IssueSeverity.Error, "MISSING_DEPENDENCY", "缺少必需依赖。", value.Id + " -> " + dependency);
				}
				else if (!value2.IsValid)
				{
					launchPlan.Report.Add(IssueSeverity.Error, "INVALID_DEPENDENCY", "依赖的 SubModule.xml 无法解析。", value2.Id);
				}
				else if (!hashSet.Contains(value2.Id))
				{
					if (autoEnableDependencies)
					{
						hashSet.Add(value2.Id);
						launchPlan.AutoEnabled.Add(value2.Id);
						queue.Enqueue(value2.Id);
					}
					else
					{
						launchPlan.Report.Add(IssueSeverity.Error, "DISABLED_DEPENDENCY", "必需依赖未启用。", value.Id + " -> " + value2.Id);
					}
				}
				else
				{
					queue.Enqueue(value2.Id);
				}
			}
		}
		foreach (string item3 in hashSet.ToList())
		{
			if (!dictionary.TryGetValue(item3, out value))
			{
				continue;
			}
			if (value.MissingBinaries.Count > 0)
			{
				launchPlan.Report.Add(IssueSeverity.Error, "MISSING_DLL", "找不到声明的程序集：" + string.Join(", ", value.MissingBinaries.ToArray()), value.Id);
			}
			foreach (string incompatibleModule in value.IncompatibleModules)
			{
				if (hashSet.Contains(incompatibleModule))
				{
					launchPlan.Report.Add(IssueSeverity.Error, "INCOMPATIBLE", "与 " + incompatibleModule + " 互斥，不能同时启用。", value.Id);
				}
			}
		}
		launchPlan.Order = StableTopologicalOrder(requestedOrder, hashSet, dictionary, launchPlan.Report);
		foreach (string item4 in hashSet)
		{
			launchPlan.Enabled.Add(item4);
		}
		return launchPlan;
	}

	private static List<string> StableTopologicalOrder(List<string> preferredOrder, HashSet<string> target, Dictionary<string, ModuleInfo> map, DiagnosticReport report)
	{
		Dictionary<string, int> preference = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		int num = 0;
		foreach (string item in preferredOrder ?? new List<string>())
		{
			if (!preference.ContainsKey(item))
			{
				preference[item] = num++;
			}
		}
		foreach (string item2 in target)
		{
			if (!preference.ContainsKey(item2))
			{
				preference[item2] = num++;
			}
		}
		Dictionary<string, HashSet<string>> dictionary = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, int> indegree = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (string item3 in target)
		{
			dictionary[item3] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			indegree[item3] = 0;
		}
		foreach (string item4 in target)
		{
			ModuleInfo moduleInfo = map[item4];
			foreach (string dependency in moduleInfo.Dependencies)
			{
				AddEdge(dependency, item4, target, dictionary, indegree);
			}
			foreach (string item5 in moduleInfo.LoadAfter)
			{
				AddEdge(item5, item4, target, dictionary, indegree);
			}
			if (!string.Equals(moduleInfo.Id, "ExceptionSentry", StringComparison.OrdinalIgnoreCase))
			{
				foreach (string item6 in moduleInfo.LoadBefore)
				{
					AddEdge(item4, item6, target, dictionary, indegree);
				}
			}
			if (string.Equals(moduleInfo.Id, "ExceptionSentry", StringComparison.OrdinalIgnoreCase))
			{
				string[] array = new string[9] { "Bannerlord.ButterLib", "Bannerlord.UIExtenderEx", "Bannerlord.MBOptionScreen", "Native", "SandBoxCore", "CustomBattle", "Sandbox", "StoryMode", "BirthAndDeath" };
				for (int i = 0; i < array.Length; i++)
				{
					AddEdge(array[i], item4, target, dictionary, indegree);
				}
			}
		}
		List<string> list = new List<string>();
		HashSet<string> placed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		while (placed.Count < target.Count)
		{
			List<string> list2 = target.Where((string id) => !placed.Contains(id) && indegree[id] == 0).ToList();
			if (list2.Count == 0)
			{
				List<string> list3 = (from id in target
					where !placed.Contains(id)
					orderby preference[id]
					select id).ToList();
				report.Add(IssueSeverity.Error, "LOAD_ORDER_CYCLE", "检测到加载顺序循环：" + string.Join(", ", list3.ToArray()), "");
				list.AddRange(list3);
				break;
			}
			string text = (from id in list2
				orderby GetPriority(map[id]), preference[id]
				select id).First();
			list.Add(text);
			placed.Add(text);
			foreach (string item7 in dictionary[text])
			{
				indegree[item7]--;
			}
		}
		return list;
	}

	public static List<string> BuildDependencyAwareOrder(List<ModuleInfo> modules)
	{
		return BuildDependencyAwareOrder(modules, null);
	}

	public static List<string> BuildDependencyAwareOrder(List<ModuleInfo> modules, List<string> preferredOrder)
	{
		Dictionary<string, ModuleInfo> dictionary = new Dictionary<string, ModuleInfo>(StringComparer.OrdinalIgnoreCase);
		foreach (ModuleInfo item in modules ?? new List<ModuleInfo>())
		{
			if (item != null && !string.IsNullOrEmpty(item.Id) && !dictionary.ContainsKey(item.Id))
			{
				dictionary[item.Id] = item;
			}
		}
		HashSet<string> target = new HashSet<string>(dictionary.Keys, StringComparer.OrdinalIgnoreCase);
		return StableTopologicalOrder(preferredOrder ?? (modules ?? new List<ModuleInfo>()).Select((ModuleInfo m) => m.Id).ToList(), target, dictionary, new DiagnosticReport());
	}

	private static List<string> BuildDependencyPreference(Dictionary<string, ModuleInfo> map)
	{
		Dictionary<string, HashSet<string>> reverse = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
		foreach (string key in map.Keys)
		{
			reverse[key] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		}
		foreach (ModuleInfo value3 in map.Values)
		{
			foreach (string dependency in value3.Dependencies)
			{
				if (map.ContainsKey(dependency))
				{
					reverse[dependency].Add(value3.Id);
				}
			}
		}
		Dictionary<string, int> depthCache = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		Func<string, HashSet<string>, int> depthOf = null;
		depthOf = delegate(string id, HashSet<string> stack)
		{
			if (depthCache.TryGetValue(id, out var value))
			{
				return value;
			}
			if (stack.Contains(id))
			{
				return 0;
			}
			stack.Add(id);
			int num = 0;
			if (map.TryGetValue(id, out var value2))
			{
				foreach (string dependency2 in value2.Dependencies)
				{
					if (map.ContainsKey(dependency2))
					{
						int num2 = 1 + depthOf(dependency2, stack);
						if (num2 > num)
						{
							num = num2;
						}
					}
				}
			}
			stack.Remove(id);
			depthCache[id] = num;
			return num;
		};
		return (from module in (from module in map.Values
				orderby GetPriority(module), depthOf(module.Id, new HashSet<string>(StringComparer.OrdinalIgnoreCase)), reverse[module.Id].Count descending, module.Dependencies.Count((string dep) => map.ContainsKey(dep))
				select module).ThenBy((ModuleInfo module) => module.DisplayName, StringComparer.OrdinalIgnoreCase).ThenBy((ModuleInfo module) => module.Id, StringComparer.OrdinalIgnoreCase)
			select module.Id).ToList();
	}

	private static void AddEdge(string from, string to, HashSet<string> target, Dictionary<string, HashSet<string>> outgoing, Dictionary<string, int> indegree)
	{
		if (!string.IsNullOrEmpty(from) && !string.Equals(from, to, StringComparison.OrdinalIgnoreCase) && target.Contains(from) && target.Contains(to) && outgoing[from].Add(to))
		{
			indegree[to]++;
		}
	}

	public static DiagnosticReport ValidateConfiguration(List<string> order, HashSet<string> enabled, List<ModuleInfo> modules)
	{
		return BuildLaunchPlan(order, enabled, modules, autoEnableDependencies: false).Report;
	}

	public static List<string> GetDependencyClosure(string rootId, List<ModuleInfo> modules)
	{
		List<string> list = new List<string>();
		Dictionary<string, ModuleInfo> dictionary = (modules ?? new List<ModuleInfo>()).GroupBy((ModuleInfo x) => x.Id, StringComparer.OrdinalIgnoreCase).ToDictionary((IGrouping<string, ModuleInfo> x) => x.Key, (IGrouping<string, ModuleInfo> x) => x.First(), StringComparer.OrdinalIgnoreCase);
		Stack<string> stack = new Stack<string>();
		stack.Push(rootId);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		while (stack.Count > 0)
		{
			string text = stack.Pop();
			if (!hashSet.Add(text) || !dictionary.TryGetValue(text, out var value))
			{
				continue;
			}
			foreach (string dependency in value.Dependencies)
			{
				if (dictionary.ContainsKey(dependency))
				{
					if (!list.Contains(dependency, StringComparer.OrdinalIgnoreCase))
					{
						list.Add(dependency);
					}
					stack.Push(dependency);
				}
			}
		}
		return list;
	}

	public static List<string> GetDependentClosure(string rootId, List<ModuleInfo> modules)
	{
		List<string> list = new List<string>();
		List<ModuleInfo> list2 = modules ?? new List<ModuleInfo>();
		Stack<string> stack = new Stack<string>();
		stack.Push(rootId);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		while (stack.Count > 0)
		{
			string text = stack.Pop();
			if (!hashSet.Add(text))
			{
				continue;
			}
			foreach (ModuleInfo item in list2)
			{
				if (!item.Id.Equals(rootId, StringComparison.OrdinalIgnoreCase) && item.Dependencies.Contains(text, StringComparer.OrdinalIgnoreCase) && !list.Contains(item.Id, StringComparer.OrdinalIgnoreCase))
				{
					list.Add(item.Id);
					stack.Push(item.Id);
				}
			}
		}
		return list;
	}

	public static Process Launch(State state, List<string> order, HashSet<string> enabled, List<ModuleInfo> modules)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		if (!IsGameFolder(state.GameFolder))
		{
			throw new InvalidOperationException("游戏目录无效，找不到 Bannerlord.exe。");
		}
		LaunchPlan launchPlan = BuildLaunchPlan(order, enabled, modules, state.AutoEnableDependencies);
		if (launchPlan.Report.HasErrors)
		{
			throw new InvalidOperationException(launchPlan.Report.ToText());
		}
		if (state.AutoBackupSaves)
		{
			BackupSaves();
		}
		PrepareVersionLibraryLinks(state.GameFolder, state.ModLibrarySelection, modules);
		WriteLauncherData(launchPlan.Order, launchPlan.Enabled, modules);
		string launchExe = GetLaunchExe(state, state.GameFolder);
		if (!File.Exists(launchExe))
		{
			throw new FileNotFoundException("找不到 Bannerlord.exe", launchExe);
		}
		string directoryName = Path.GetDirectoryName(launchExe);
		ProcessStartInfo processStartInfo = new ProcessStartInfo
		{
			FileName = launchExe,
			WorkingDirectory = directoryName,
			Arguments = BuildGameArguments(launchPlan.Order, launchPlan.Enabled),
			UseShellExecute = false,
			CreateNoWindow = false
		};
		Process process = Process.Start(processStartInfo);
		StartManagedLinkCleanupHelper(state.GameFolder, process?.Id ?? 0);
		Log("launch.log", "launched mode=" + GetLaunchModeText(state, state.GameFolder) + " enabled=" + launchPlan.Enabled.Count + " game=" + launchExe + " args=" + processStartInfo.Arguments);
		return process;
	}

	public static void RunGameHost(string[] args)
	{
		string text = Path.Combine(Environment.CurrentDirectory, "TaleWorlds.Starter.Library.dll");
		if (!File.Exists(text))
		{
			throw new FileNotFoundException("找不到游戏 Starter 组件", text);
		}
		try
		{
			MethodInfo method = Assembly.LoadFrom(text).GetType("TaleWorlds.Starter.Library.Program", throwOnError: true).GetMethod("Main", BindingFlags.Static | BindingFlags.Public);
			if (method == null)
			{
				throw new MissingMethodException("TaleWorlds.Starter.Library.Program.Main");
			}
			object obj = method.Invoke(null, new object[1] { args ?? new string[0] });
			int num = ((obj is int) ? ((int)obj) : 0);
			if (num != 0)
			{
				Environment.ExitCode = num;
			}
		}
		catch (TargetInvocationException ex)
		{
			Exception ex2 = ex.InnerException ?? ex;
			Log("error.log", "内置 Starter 启动失败: " + ex2);
			throw ex2;
		}
		catch (Exception ex3)
		{
			Log("error.log", "内置 Starter 启动失败: " + ex3);
			throw;
		}
	}

	public static string SavesPath()
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "Mount and Blade II Bannerlord", "Game Saves");
	}

	public static string BackupSaves()
	{
		string text = SavesPath();
		if (!Directory.Exists(text))
		{
			return null;
		}
		Directory.CreateDirectory(BackupsDir);
		string text2 = Path.Combine(BackupsDir, "saves-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".zip");
		ZipFile.CreateFromDirectory(text, text2, CompressionLevel.Fastest, includeBaseDirectory: false);
		CleanupFiles(BackupsDir, "saves-*.zip", 5);
		Log("backup.log", "saves backup=" + text2 + " retention=" + 5);
		return text2;
	}

	public static string BackupSaves(int retention)
	{
		return BackupSaves();
	}

	public static string RestoreSaveArchive(string zipPath)
	{
		if (string.IsNullOrEmpty(zipPath) || !File.Exists(zipPath))
		{
			throw new FileNotFoundException("找不到存档备份", zipPath);
		}
		if (!string.Equals(Path.GetExtension(zipPath), ".zip", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidDataException("所选文件不是存档 ZIP 备份。");
		}
		string text = SavesPath();
		string text2 = Path.Combine(Path.GetTempPath(), "r3launcher-restore-" + Guid.NewGuid().ToString("N"));
		string text3 = Path.GetFullPath(text2).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
		int num = 0;
		try
		{
			Directory.CreateDirectory(text2);
			ZipArchive val = ZipFile.OpenRead(zipPath);
			try
			{
				foreach (ZipArchiveEntry entry in val.Entries)
				{
					string text4 = (entry.FullName ?? "").Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
					if (string.IsNullOrEmpty(text4) || text4.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
					{
						continue;
					}
					if (Path.IsPathRooted(text4))
					{
						throw new InvalidDataException("备份包含不安全路径，已拒绝恢复。");
					}
					if (text4.Split(new char[1] { Path.DirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries).Any((string part) => part == ".."))
					{
						throw new InvalidDataException("备份包含不安全路径，已拒绝恢复。");
					}
					string fullPath = Path.GetFullPath(Path.Combine(text2, text4));
					if (!fullPath.StartsWith(text3, StringComparison.OrdinalIgnoreCase))
					{
						throw new InvalidDataException("备份包含不安全路径，已拒绝恢复。");
					}
					string directoryName = Path.GetDirectoryName(fullPath);
					if (!Directory.Exists(directoryName))
					{
						Directory.CreateDirectory(directoryName);
					}
					using Stream stream = entry.Open();
					using FileStream destination = File.Create(fullPath);
					stream.CopyTo(destination);
				}
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
			BackupSaves();
			Directory.CreateDirectory(text);
			string[] files = Directory.GetFiles(text2, "*", SearchOption.AllDirectories);
			foreach (string obj in files)
			{
				string path = obj.Substring(text3.Length);
				string text5 = Path.Combine(text, path);
				string directoryName2 = Path.GetDirectoryName(text5);
				if (!Directory.Exists(directoryName2))
				{
					Directory.CreateDirectory(directoryName2);
				}
				File.Copy(obj, text5, overwrite: true);
				num++;
			}
			Log("backup.log", "saves restore=" + zipPath + " files=" + num);
			return text;
		}
		finally
		{
			try
			{
				if (Directory.Exists(text2))
				{
					Directory.Delete(text2, recursive: true);
				}
			}
			catch
			{
			}
		}
	}

	private static void CleanupFiles(string directory, string pattern, int keep)
	{
		if (keep < 1)
		{
			keep = 1;
		}
		try
		{
			foreach (FileInfo item in (from f in new DirectoryInfo(directory).GetFiles(pattern)
				orderby f.LastWriteTimeUtc descending
				select f).ToList().Skip(keep))
			{
				try
				{
					item.Delete();
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	public static void Log(string file, string text)
	{
		try
		{
			Directory.CreateDirectory(LogsDir);
			File.AppendAllText(Path.Combine(LogsDir, file), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + text + Environment.NewLine, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		}
		catch
		{
		}
	}

	private static void SafeWriteText(string path, string text)
	{
		string directoryName = Path.GetDirectoryName(path);
		if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
		{
			Directory.CreateDirectory(directoryName);
		}
		string text2 = path + ".tmp-" + Guid.NewGuid().ToString("N");
		File.WriteAllText(text2, text ?? "", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		if (File.Exists(path))
		{
			File.Delete(path);
		}
		File.Move(text2, path);
	}

	private static string JsonEscape(string value)
	{
		if (value == null)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (char c in value)
		{
			switch (c)
			{
			case '\\':
				stringBuilder.Append("\\\\");
				break;
			case '"':
				stringBuilder.Append("\\\"");
				break;
			case '\r':
				stringBuilder.Append("\\r");
				break;
			case '\n':
				stringBuilder.Append("\\n");
				break;
			case '\t':
				stringBuilder.Append("\\t");
				break;
			default:
				stringBuilder.Append(c);
				break;
			}
		}
		return stringBuilder.ToString();
	}

	private static string JsonUnescape(string value)
	{
		return UnescapeJsonString(value);
	}

	private static string EscapeJsonString(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(value.Length + 8);
		foreach (char c in value)
		{
			switch (c)
			{
			case '\\':
				stringBuilder.Append("\\\\");
				continue;
			case '"':
				stringBuilder.Append("\\\"");
				continue;
			case '\b':
				stringBuilder.Append("\\b");
				continue;
			case '\f':
				stringBuilder.Append("\\f");
				continue;
			case '\n':
				stringBuilder.Append("\\n");
				continue;
			case '\r':
				stringBuilder.Append("\\r");
				continue;
			case '\t':
				stringBuilder.Append("\\t");
				continue;
			}
			if (c < ' ')
			{
				StringBuilder stringBuilder2 = stringBuilder.Append("\\u");
				int num = c;
				stringBuilder2.Append(num.ToString("x4"));
			}
			else
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}

	private static string UnescapeJsonString(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(value.Length);
		for (int i = 0; i < value.Length; i++)
		{
			char c = value[i];
			if (c != '\\' || i + 1 >= value.Length)
			{
				stringBuilder.Append(c);
				continue;
			}
			char c2 = value[++i];
			switch (c2)
			{
			case '"':
				stringBuilder.Append('"');
				break;
			case '\\':
				stringBuilder.Append('\\');
				break;
			case '/':
				stringBuilder.Append('/');
				break;
			case 'b':
				stringBuilder.Append('\b');
				break;
			case 'f':
				stringBuilder.Append('\f');
				break;
			case 'n':
				stringBuilder.Append('\n');
				break;
			case 'r':
				stringBuilder.Append('\r');
				break;
			case 't':
				stringBuilder.Append('\t');
				break;
			case 'u':
				if (i + 4 < value.Length)
				{
					try
					{
						stringBuilder.Append((char)Convert.ToInt32(value.Substring(i + 1, 4), 16));
						i += 4;
					}
					catch
					{
						stringBuilder.Append('u');
					}
				}
				else
				{
					stringBuilder.Append('u');
				}
				break;
			default:
				stringBuilder.Append(c2);
				break;
			}
		}
		return stringBuilder.ToString();
	}

	private static void BackupExistingFile(string path)
	{
		try
		{
			if (!string.IsNullOrEmpty(path) && File.Exists(path))
			{
				File.Copy(path, path + ".bak", overwrite: true);
			}
		}
		catch
		{
		}
	}

	private static string JsonGetString(string json, string key)
	{
		Match match = Regex.Match(json ?? "", "\\\"" + Regex.Escape(key) + "\\\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"");
		if (!match.Success)
		{
			return "";
		}
		return JsonUnescape(match.Groups[1].Value);
	}

	private static bool JsonGetBool(string json, string key, bool defaultValue)
	{
		Match match = Regex.Match(json ?? "", "\\\"" + Regex.Escape(key) + "\\\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
		if (!match.Success)
		{
			return defaultValue;
		}
		return string.Equals(match.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
	}

	private static int JsonGetInt(string json, string key, int defaultValue)
	{
		Match match = Regex.Match(json ?? "", "\\\"" + Regex.Escape(key) + "\\\"\\s*:\\s*(-?\\d+)");
		if (!match.Success || !int.TryParse(match.Groups[1].Value, out var result))
		{
			return defaultValue;
		}
		return result;
	}

	public static State LoadState()
	{
		State state = new State();
		if (!File.Exists(StateFile))
		{
			return state;
		}
		try
		{
			string json = File.ReadAllText(StateFile, Encoding.UTF8);
			state.GameFolder = JsonGetString(json, "GameFolder");
			state.ActivePreset = JsonGetString(json, "ActivePreset");
			state.ModLibrarySelection = JsonGetString(json, "ModLibrarySelection");
			if (string.IsNullOrWhiteSpace(state.ModLibrarySelection))
			{
				state.ModLibrarySelection = "auto";
			}
			state.MinimizeOnLaunch = JsonGetBool(json, "MinimizeOnLaunch", defaultValue: false);
			state.AutoBackupSaves = JsonGetBool(json, "AutoBackupSaves", defaultValue: true);
			state.BackupRetention = 5;
			state.AutoEnableDependencies = JsonGetBool(json, "AutoEnableDependencies", defaultValue: true);
			state.CloseAfterLaunch = JsonGetBool(json, "CloseAfterLaunch", defaultValue: true);
			state.WindowWidth = JsonGetInt(json, "WindowWidth", 1360);
			state.WindowHeight = JsonGetInt(json, "WindowHeight", 820);
			state.WindowMaximized = JsonGetBool(json, "WindowMaximized", defaultValue: false);
			state.DetailPanelWidth = JsonGetInt(json, "DetailPanelWidth", 200);
			state.PinnedModules = JsonGetString(json, "PinnedModules");
		}
		catch (Exception ex)
		{
			Log("error.log", "读取 state.json 失败: " + ex);
		}
		return state;
	}

	public static void SaveState(State state)
	{
		if (state == null)
		{
			return;
		}
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("{");
			stringBuilder.AppendLine("  \"GameFolder\": \"" + JsonEscape(state.GameFolder) + "\",");
			stringBuilder.AppendLine("  \"ActivePreset\": \"" + JsonEscape(state.ActivePreset) + "\",");
			stringBuilder.AppendLine("  \"ModLibrarySelection\": \"" + JsonEscape(string.IsNullOrWhiteSpace(state.ModLibrarySelection) ? "auto" : state.ModLibrarySelection) + "\",");
			stringBuilder.AppendLine("  \"MinimizeOnLaunch\": " + (state.MinimizeOnLaunch ? "true" : "false") + ",");
			stringBuilder.AppendLine("  \"AutoBackupSaves\": " + (state.AutoBackupSaves ? "true" : "false") + ",");
			stringBuilder.AppendLine("  \"BackupRetention\": " + 5 + ",");
			stringBuilder.AppendLine("  \"AutoEnableDependencies\": " + (state.AutoEnableDependencies ? "true" : "false") + ",");
			stringBuilder.AppendLine("  \"CloseAfterLaunch\": " + (state.CloseAfterLaunch ? "true" : "false") + ",");
			stringBuilder.AppendLine("  \"WindowWidth\": " + Math.Max(1200, state.WindowWidth) + ",");
			stringBuilder.AppendLine("  \"WindowHeight\": " + Math.Max(760, state.WindowHeight) + ",");
			stringBuilder.AppendLine("  \"WindowMaximized\": " + (state.WindowMaximized ? "true" : "false") + ",");
			stringBuilder.AppendLine("  \"DetailPanelWidth\": " + Math.Max(170, state.DetailPanelWidth) + ",");
			stringBuilder.AppendLine("  \"PinnedModules\": \"" + JsonEscape(state.PinnedModules) + "\"");
			stringBuilder.AppendLine("}");
			SafeWriteText(StateFile, stringBuilder.ToString());
		}
		catch (Exception ex)
		{
			Log("error.log", "写入 state.json 失败: " + ex);
		}
	}

	public static string StripLocalizationToken(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		return Regex.Replace(text, "^\\{=[^}]+\\}", "");
	}

	private static bool HasCjk(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		foreach (char c in text)
		{
			if ((c >= '一' && c <= '鿿') || (c >= '㐀' && c <= '䶿'))
			{
				return true;
			}
		}
		return false;
	}

	public static Dictionary<string, string> LoadCnNames()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (!File.Exists(CnNamesFile))
		{
			return dictionary;
		}
		try
		{
			foreach (Match item in Regex.Matches(File.ReadAllText(CnNamesFile, Encoding.UTF8), "\"((?:\\\\.|[^\"\\\\])*)\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\""))
			{
				string text = UnescapeJsonString(item.Groups[1].Value);
				string value = UnescapeJsonString(item.Groups[2].Value);
				if (!string.IsNullOrEmpty(text) && !dictionary.ContainsKey(text))
				{
					dictionary[text] = value;
				}
			}
		}
		catch (Exception ex)
		{
			Log("error.log", "读取中文名失败: " + ex);
		}
		return dictionary;
	}

	public static void SaveCnName(string id, string name)
	{
		if (string.IsNullOrEmpty(id))
		{
			return;
		}
		Dictionary<string, string> dictionary = LoadCnNames();
		string text = (string.IsNullOrWhiteSpace(name) ? null : name.Trim());
		string value;
		bool flag = dictionary.TryGetValue(id, out value);
		if (text == null)
		{
			if (!flag)
			{
				return;
			}
			dictionary.Remove(id);
		}
		else
		{
			if (flag && string.Equals(value, text, StringComparison.Ordinal))
			{
				return;
			}
			dictionary[id] = text;
		}
		StringBuilder stringBuilder = new StringBuilder("{\n");
		int num = 0;
		foreach (KeyValuePair<string, string> item in dictionary.OrderBy((KeyValuePair<string, string> x) => x.Key, StringComparer.OrdinalIgnoreCase))
		{
			stringBuilder.Append("  \"").Append(EscapeJsonString(item.Key)).Append("\": \"")
				.Append(EscapeJsonString(item.Value))
				.Append("\"");
			stringBuilder.Append((num++ == dictionary.Count - 1) ? "\n" : ",\n");
		}
		stringBuilder.Append("}\n");
		try
		{
			BackupExistingFile(CnNamesFile);
			SafeWriteText(CnNamesFile, stringBuilder.ToString());
		}
		catch (Exception ex)
		{
			Log("error.log", "保存中文名失败: " + ex);
		}
	}

	private static string NormalizeDictKey(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		string text2 = StripLocalizationToken(text);
		foreach (char c in text2)
		{
			if (char.IsLetterOrDigit(c))
			{
				stringBuilder.Append(char.ToLowerInvariant(c));
			}
		}
		return stringBuilder.ToString();
	}

	private static Dictionary<string, string> OfflineDict()
	{
		if (offlineDict == null)
		{
			offlineDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			string[] array = "\r\n# 官方模块\r\nNative|原生\r\nSandbox|沙盒\r\nSandbox Core|沙盒核心\r\nStoryMode|剧情模式\r\nCustomBattle|自定义战斗\r\nBirth and Death|出生与死亡\r\nBirthAndDeath|出生与死亡\r\nBirth and Aging Options|出生与老化选项\r\nMultiplayer|多人游戏\r\n# 常用前置 / 框架\r\nBannerlord.Harmony|Harmony 前置库\r\nHarmony|Harmony 前置库\r\nButterLib|黄油库\r\nBannerlord.ButterLib|黄油库\r\nUIExtenderEx|UI 扩展\r\nBannerlord.UIExtenderEx|UI 扩展\r\nMod Configuration Menu|模组配置菜单（MCM）\r\nMod Configuration Menu v5|模组配置菜单（MCM）\r\nMCM|模组配置菜单（MCM）\r\nBannerlord.MCM|模组配置菜单（MCM）\r\nMBOptionScreen|模组配置菜单（MCM）\r\nBannerlord.MBOptionScreen|模组配置菜单（MCM）\r\nModLib|模组设置库\r\n# 热门 Mod\r\nBannerlord Tweaks|综合调整\r\nDiplomacy|外交\r\nDiplomacy Reworked|外交重构\r\nRealistic Battle Mod|真实战斗（RBM）\r\nRBM|真实战斗（RBM）\r\n(RBM) Realistic Battle Mod Bannerlord|真实战斗（RBM）\r\nRBM_WS|真实战斗：战帆子模组\r\n(RBM WS) Realistic Battle Mod War Sails Submod|真实战斗：战帆子模组\r\nDismemberment|断肢\r\nDetailed Character Creation|详细角色创建（捏脸）\r\nDCC|详细角色创建（捏脸）\r\nCharacter Reload|角色重载\r\nCharacter Reloaded|角色重载\r\nRTS Camera|RTS 镜头\r\nRTS Camera Command System|RTS 镜头指令系统\r\nDeveloper Console|开发者控制台\r\nBannerlord.DeveloperConsole|开发者控制台\r\nImproved Garrisons|驻军改进\r\nParty Screen Rework|部队界面重制\r\nParty Screen Tweaks|部队界面优化\r\nSettlement Icons|定居点图标\r\nDistinguished Service|卓越战功\r\nServe as Soldier|从军服役\r\n# 大型内容 / 地图\r\nCalradia Expanded|卡拉迪亚扩展\r\nCalradia Expanded Kingdoms|卡拉迪亚扩展：王国\r\nBanner Kings|旗帜之王\r\nProphesy of Pendor|潘德预言\r\nKingdoms of Arda|魔戒：阿尔达王国\r\nBannerlord Coop|联机合作（Coop）\r\nCoopNightly|联机合作（Coop）\r\n# 常见功能 Mod（通用英文直译）\r\nArena Overhaul|竞技场大修\r\nBandit Black Hole|土匪黑洞\r\nCulture Locked Armies|文化锁定军队\r\nElite Warfare|精英战争\r\nEmpires at War|帝国战争\r\nFast Mode|快速模式\r\nGovernors Handle Issues|总督处理事务\r\nHistorical Banner Icons|历史旗帜图标\r\nMeeting Everyone|遇见所有人\r\nMeetingEveryone(1.1.0-1.2.3)|遇见所有人\r\nPenetrating Javelin|穿透标枪\r\nSoldier Behavior Tweaks|士兵行为调整\r\n".Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i].Trim();
				if (text.Length == 0 || text.StartsWith("#"))
				{
					continue;
				}
				int num = text.IndexOf('|');
				if (num > 0 && num < text.Length - 1)
				{
					string text2 = NormalizeDictKey(text.Substring(0, num));
					string text3 = text.Substring(num + 1).Trim();
					if (text2.Length > 0 && text3.Length > 0 && !offlineDict.ContainsKey(text2))
					{
						offlineDict[text2] = text3;
					}
				}
			}
		}
		return offlineDict;
	}

	public static string LookupOfflineZh(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		string text2 = NormalizeDictKey(text);
		if (text2.Length == 0)
		{
			return null;
		}
		if (!OfflineDict().TryGetValue(text2, out var value))
		{
			return null;
		}
		return value;
	}

	private static string ExtractToken(string name)
	{
		Match match = Regex.Match(name ?? "", "\\{=([^}]+)\\}");
		if (!match.Success)
		{
			return null;
		}
		return match.Groups[1].Value;
	}

	private static string FindTokenTranslation(string moduleFolder, string token)
	{
		if (string.IsNullOrEmpty(moduleFolder) || string.IsNullOrEmpty(token))
		{
			return null;
		}
		string key = moduleFolder + "|" + token;
		bool lockTaken = false;
		object obj = null;
		try
		{
			Monitor.Enter(obj = TranslationLock, ref lockTaken);
			if (TranslationCache.ContainsKey(key))
			{
				return TranslationCache[key];
			}
		}
		finally
		{
			if (lockTaken)
			{
				Monitor.Exit(obj);
			}
		}
		string text = null;
		try
		{
			string path = Path.Combine(moduleFolder, "ModuleData", "Languages");
			if (Directory.Exists(path))
			{
				string[] files = Directory.GetFiles(path, "*.xml", SearchOption.AllDirectories);
				foreach (string path2 in files)
				{
					string text2 = Path.GetFileName(Path.GetDirectoryName(path2)).ToLowerInvariant();
					if (!text2.Contains("cn") && !text2.Contains("zh") && !text2.Contains("chinese") && !text2.Contains("hans") && !text2.Contains("sc"))
					{
						continue;
					}
					XmlDocument xmlDocument = LoadXml(path2);
					if (xmlDocument == null)
					{
						continue;
					}
					foreach (XmlNode item in xmlDocument.SelectNodes("//string"))
					{
						if (AttributeValue(item, "id", "Id") == token)
						{
							string text3 = AttributeValue(item, "text", "Text");
							if (HasCjk(text3))
							{
								text = text3;
								break;
							}
						}
					}
					if (text != null)
					{
						break;
					}
				}
			}
		}
		catch
		{
		}
		bool lockTaken2 = false;
		try
		{
			Monitor.Enter(obj = TranslationLock, ref lockTaken2);
			TranslationCache[key] = text ?? "";
			return text;
		}
		finally
		{
			if (lockTaken2)
			{
				Monitor.Exit(obj);
			}
		}
	}

	public static string DetectChineseName(ModuleInfo module, Dictionary<string, string> overrides)
	{
		if (module == null)
		{
			return "";
		}
		if (overrides != null && overrides.TryGetValue(module.Id, out var value) && !string.IsNullOrWhiteSpace(value))
		{
			return value;
		}
		if (HasCjk(module.Name))
		{
			return StripLocalizationToken(module.Name);
		}
		string text = FindTokenTranslation(module.FolderPath, ExtractToken(module.Name));
		if (text != null)
		{
			return text;
		}
		string text2 = LookupOfflineZh(module.DisplayName) ?? LookupOfflineZh(module.Id);
		if (text2 != null)
		{
			return text2;
		}
		return "";
	}

	public static string TranslateToZh(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		string text2 = StripLocalizationToken(text).Trim();
		if (text2.Length == 0)
		{
			return null;
		}
		string[] array = new string[3] { "有道", "Bing", "MyMemory" };
		foreach (string text3 in array)
		{
			string text4 = null;
			try
			{
				switch (text3)
				{
				case "有道":
					text4 = TranslateToZhYoudao(text2);
					break;
				case "Bing":
					text4 = TranslateToZhBing(text2);
					break;
				case "MyMemory":
					text4 = TranslateToZhMyMemory(text2);
					break;
				}
			}
			catch (Exception ex)
			{
				Log("translation.log", text3 + " 翻译异常 " + text2 + ": " + ex.Message);
			}
			if (!string.IsNullOrWhiteSpace(text4))
			{
				Log("translation.log", "翻译成功[" + text3 + "] " + text2 + " -> " + text4);
				return text4;
			}
		}
		Log("translation.log", "翻译失败 " + text + ": 所有在线翻译源都没有返回可用结果");
		return null;
	}

	private static string TranslateToZhMyMemory(string clean)
	{
		try
		{
			string responseCookie;
			string text = HttpGet("https://api.mymemory.translated.net/get?q=" + Uri.EscapeDataString(clean) + "&langpair=" + Uri.EscapeDataString("en|zh-CN"), "https://mymemory.translated.net/", null, out responseCookie);
			Match match = Regex.Match(text, "\"translatedText\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"");
			if (!match.Success)
			{
				throw new InvalidOperationException("MyMemory 结果解析失败: " + text);
			}
			string text2 = WebUtility.HtmlDecode(UnescapeJsonString(match.Groups[1].Value)).Trim();
			if (text2.Length == 0)
			{
				return null;
			}
			if (string.Equals(text2, clean, StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			if (text2.IndexOf("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return null;
			}
			if (text2.IndexOf("PLEASE SELECT TWO DISTINCT LANGUAGES", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return null;
			}
			if (text2.IndexOf("QUERY LENGTH LIMIT", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return null;
			}
			return text2;
		}
		catch (Exception ex)
		{
			Log("translation.log", "MyMemory 翻译失败 " + clean + ": " + ex.Message);
		}
		return null;
	}

	private static string TranslateToZhYoudao(string clean)
	{
		try
		{
			EnsureYoudaoCookie();
			string responseCookie;
			string text = HttpGet("https://dict.youdao.com/webtranslate/key?" + BuildQuery(new Dictionary<string, string> { { "keyid", "webfanyi-key-getter-2025" } }.Concat(YoudaoCommonParams("yU5nT5dK3eZ1pI4j")).ToDictionary((KeyValuePair<string, string> x) => x.Key, (KeyValuePair<string, string> x) => x.Value)), "https://fanyi.youdao.com/", YoudaoCookie, out responseCookie);
			string text2 = JsonGetString(text, "secretKey");
			string text3 = JsonGetString(text, "aesKey");
			string text4 = JsonGetString(text, "aesIv");
			if (string.IsNullOrWhiteSpace(text2))
			{
				throw new InvalidOperationException("有道密钥获取失败: " + text);
			}
			if (string.IsNullOrWhiteSpace(text3))
			{
				text3 = "ydsecret://query/key/B*RGygVywfNBwpmBaZg*WT7SIOUP2T0C9WHMZN39j^DAdaZhAnxvGcCY6VYFwnHl";
			}
			if (string.IsNullOrWhiteSpace(text4))
			{
				text4 = "ydsecret://query/iv/C@lZe2YzHtZ2CYgaXKSVfsb7Y4QWHjITPPZ0nQp87fBeJ!Iv6v^6fvi2WN@bYpJ4";
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>
			{
				{ "i", clean },
				{ "from", "auto" },
				{ "to", "zh-CHS" },
				{ "useTerm", "false" },
				{ "dictResult", "true" },
				{ "keyid", "webfanyi" },
				{ "noCheckPrivate", "false" }
			};
			foreach (KeyValuePair<string, string> item in YoudaoCommonParams(text2))
			{
				dictionary[item.Key] = item.Value;
			}
			string text5 = YoudaoDecrypt(HttpPostForm("https://dict.youdao.com/webtranslate", dictionary, "https://fanyi.youdao.com/", YoudaoCookie, out responseCookie), text3, text4);
			if (!Regex.IsMatch(text5, "\"code\"\\s*:\\s*0"))
			{
				throw new InvalidOperationException("有道返回失败: " + text5);
			}
			Match match = Regex.Match(text5, "\"tgt\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"");
			if (!match.Success)
			{
				throw new InvalidOperationException("有道翻译结果解析失败: " + text5);
			}
			string input = JsonUnescape(match.Groups[1].Value);
			input = Regex.Replace(input, "\\\\u([0-9a-fA-F]{4})", (Match m) => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
			input = WebUtility.HtmlDecode(input).Trim();
			return string.Equals(input, clean, StringComparison.OrdinalIgnoreCase) ? null : input;
		}
		catch (Exception ex)
		{
			Log("translation.log", "有道翻译失败 " + clean + ": " + ex.Message);
		}
		return null;
	}

	private static string TranslateToZhBing(string clean)
	{
		try
		{
			string text = "https://cn.bing.com/translator?text=" + Uri.EscapeDataString(clean) + "&from=&to=zh-Hans";
			string responseCookie;
			string input = HttpGet(text, null, null, out responseCookie);
			string value = Regex.Match(input, "IG:\\s*\"([A-Z0-9]+)\"").Groups[1].Value;
			string value2 = Regex.Match(input, "data-iid=\"(translator\\.[^\"]+)\"").Groups[1].Value;
			Match match = Regex.Match(input, "params_AbusePreventionHelper\\s*=\\s*\\[(\\d+),\"([^\"]+)\",(\\d+)\\]");
			if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(value2) || !match.Success)
			{
				throw new InvalidOperationException("Bing 翻译参数解析失败");
			}
			string url = "https://cn.bing.com/ttranslatev3?isVertical=1&IG=" + Uri.EscapeDataString(value) + "&IID=" + Uri.EscapeDataString(value2);
			Dictionary<string, string> form = new Dictionary<string, string>
			{
				{ "fromLang", "auto-detect" },
				{ "text", clean },
				{ "to", "zh-Hans" },
				{
					"token",
					match.Groups[2].Value
				},
				{
					"key",
					match.Groups[1].Value
				}
			};
			string input2 = HttpPostForm(url, form, text, null, out responseCookie);
			Match match2 = Regex.Match(input2, "\"text\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"\\s*,\\s*\"to\"\\s*:\\s*\"zh-Hans\"");
			if (!match2.Success)
			{
				match2 = Regex.Match(input2, "\"text\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"");
			}
			if (!match2.Success)
			{
				throw new InvalidOperationException("Bing 翻译结果解析失败");
			}
			return WebUtility.HtmlDecode(Regex.Replace(JsonUnescape(match2.Groups[1].Value), "\\\\u([0-9a-fA-F]{4})", (Match m) => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString())).Trim();
		}
		catch (Exception ex)
		{
			Log("translation.log", "Bing 翻译失败 " + clean + ": " + ex.Message);
		}
		return null;
	}

	private static Dictionary<string, string> YoudaoCommonParams(string secretKey)
	{
		string text = ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds).ToString();
		return new Dictionary<string, string>
		{
			{
				"sign",
				Md5Hex("client=fanyideskweb&mysticTime=" + text + "&product=webfanyi&key=" + secretKey)
			},
			{ "client", "fanyideskweb" },
			{ "product", "webfanyi" },
			{ "appVersion", "12.0.0" },
			{ "vendor", "web" },
			{ "pointParam", "client,mysticTime,product" },
			{ "mysticTime", text },
			{ "keyfrom", "fanyi.web" },
			{ "mid", "1" },
			{ "screen", "1" },
			{ "model", "1" },
			{ "network", "wifi" },
			{ "abtest", "0" },
			{ "yduuid", "abcdefg" }
		};
	}

	private static void EnsureYoudaoCookie()
	{
		if (string.IsNullOrWhiteSpace(YoudaoCookie))
		{
			HttpGet("https://fanyi.youdao.com/#/TextTranslate", null, null, out var responseCookie);
			YoudaoCookie = responseCookie ?? "";
		}
	}

	private static string YoudaoDecrypt(string base64, string keyText, string ivText)
	{
		byte[] key = Md5Bytes(keyText).Take(16).ToArray();
		byte[] iV = Md5Bytes(ivText).Take(16).ToArray();
		using Aes aes = Aes.Create();
		aes.KeySize = 128;
		aes.BlockSize = 128;
		aes.Mode = CipherMode.CBC;
		aes.Padding = PaddingMode.PKCS7;
		aes.Key = key;
		aes.IV = iV;
		using ICryptoTransform cryptoTransform = aes.CreateDecryptor();
		byte[] array = Convert.FromBase64String(base64.Replace('-', '+').Replace('_', '/'));
		byte[] bytes = cryptoTransform.TransformFinalBlock(array, 0, array.Length);
		return Encoding.UTF8.GetString(bytes);
	}

	private static void EnsureModernTls()
	{
		if (tlsReady)
		{
			return;
		}
		tlsReady = true;
		try
		{
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
		}
		catch
		{
		}
	}

	private static string HttpGet(string url, string referer, string cookie, out string responseCookie)
	{
		EnsureModernTls();
		responseCookie = "";
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
		httpWebRequest.Timeout = 8000;
		httpWebRequest.ReadWriteTimeout = 8000;
		httpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) r3ptili4nLauncher/2.2.0";
		httpWebRequest.Accept = "*/*";
		if (!string.IsNullOrWhiteSpace(referer))
		{
			httpWebRequest.Referer = referer;
		}
		if (!string.IsNullOrWhiteSpace(cookie))
		{
			httpWebRequest.Headers[HttpRequestHeader.Cookie] = cookie;
		}
		using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
		using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8);
		responseCookie = ExtractCookie(httpWebResponse.Headers[HttpResponseHeader.SetCookie]);
		return streamReader.ReadToEnd();
	}

	private static string HttpPostForm(string url, Dictionary<string, string> form, string referer, string cookie, out string responseCookie)
	{
		EnsureModernTls();
		responseCookie = "";
		string s = BuildQuery(form);
		byte[] bytes = Encoding.UTF8.GetBytes(s);
		HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
		httpWebRequest.Method = "POST";
		httpWebRequest.Timeout = 8000;
		httpWebRequest.ReadWriteTimeout = 8000;
		httpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) r3ptili4nLauncher/2.2.0";
		httpWebRequest.Accept = "*/*";
		if (!string.IsNullOrWhiteSpace(referer))
		{
			httpWebRequest.Referer = referer;
		}
		if (!string.IsNullOrWhiteSpace(cookie))
		{
			httpWebRequest.Headers[HttpRequestHeader.Cookie] = cookie;
		}
		httpWebRequest.ContentType = "application/x-www-form-urlencoded; charset=UTF-8";
		httpWebRequest.ContentLength = bytes.Length;
		using (Stream stream = httpWebRequest.GetRequestStream())
		{
			stream.Write(bytes, 0, bytes.Length);
		}
		using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
		using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8);
		responseCookie = ExtractCookie(httpWebResponse.Headers[HttpResponseHeader.SetCookie]);
		return streamReader.ReadToEnd();
	}

	private static string BuildQuery(Dictionary<string, string> form)
	{
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, string> item in form)
		{
			list.Add(Uri.EscapeDataString(item.Key) + "=" + Uri.EscapeDataString(item.Value ?? ""));
		}
		return string.Join("&", list.ToArray());
	}

	private static string ExtractCookie(string setCookie)
	{
		if (string.IsNullOrWhiteSpace(setCookie))
		{
			return "";
		}
		List<string> list = new List<string>();
		string[] array = setCookie.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Split(';')[0].Trim();
			if (text.Contains("="))
			{
				list.Add(text);
			}
		}
		return string.Join("; ", list.ToArray());
	}

	private static string Md5Hex(string text)
	{
		byte[] array = Md5Bytes(text);
		StringBuilder stringBuilder = new StringBuilder(array.Length * 2);
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			stringBuilder.Append(b.ToString("x2"));
		}
		return stringBuilder.ToString();
	}

	private static byte[] Md5Bytes(string text)
	{
		using MD5 mD = MD5.Create();
		return mD.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
	}

	public static void Selftest()
	{
		StringBuilder stringBuilder = new StringBuilder();
		string text = FindGameFolder();
		State state = LoadState();
		if (string.IsNullOrWhiteSpace(state.ModLibrarySelection))
		{
			state.ModLibrarySelection = "auto";
		}
		string text2 = ((text == null) ? "" : ResolveModLibrarySelection(text, state.ModLibrarySelection));
		stringBuilder.AppendLine("app=2.2.0");
		stringBuilder.AppendLine("game=" + text);
		stringBuilder.AppendLine("game_version=" + GetGameVersion(text));
		stringBuilder.AppendLine("mod_libraries=" + ((text == null) ? "" : string.Join(",", DiscoverModLibraries(text).ToArray())));
		stringBuilder.AppendLine("mod_library_selection=" + state.ModLibrarySelection);
		stringBuilder.AppendLine("mod_library_active=" + (string.IsNullOrEmpty(text2) ? "traditional" : text2));
		List<ModuleInfo> list = ((text == null) ? new List<ModuleInfo>() : ScanModules(text, state.ModLibrarySelection));
		stringBuilder.AppendLine("modules=" + list.Count);
		stringBuilder.AppendLine("modules_official=" + list.Count((ModuleInfo m) => m.IsOfficial));
		stringBuilder.AppendLine("modules_version_library=" + list.Count((ModuleInfo m) => m.IsVersionLibrary));
		stringBuilder.AppendLine("modules_workshop=" + list.Count((ModuleInfo m) => m.IsWorkshop));
		stringBuilder.AppendLine("offline_dict=" + OfflineDict().Count + " probe=" + (LookupOfflineZh("ButterLib") ?? "<miss>") + "/" + (LookupOfflineZh("Bannerlord.Harmony") ?? "<miss>"));
		try
		{
			List<string> list2 = list.Select((ModuleInfo m) => m.Id).ToList();
			HashSet<string> requestedEnabled = new HashSet<string>(list2, StringComparer.OrdinalIgnoreCase);
			LaunchPlan launchPlan = BuildLaunchPlan(list2, requestedEnabled, list, autoEnableDependencies: true);
			stringBuilder.AppendLine("plan_enabled=" + launchPlan.Enabled.Count);
			stringBuilder.AppendLine("plan_errors=" + launchPlan.Report.ErrorCount);
			stringBuilder.AppendLine("plan_warnings=" + launchPlan.Report.WarningCount);
			if (launchPlan.Report.ErrorCount > 0 || launchPlan.Report.WarningCount > 0)
			{
				stringBuilder.AppendLine("plan_report_begin");
				stringBuilder.AppendLine(launchPlan.Report.ToText());
				stringBuilder.AppendLine("plan_report_end");
			}
			stringBuilder.AppendLine("sorted_head=" + string.Join(",", BuildDependencyAwareOrder(list, list2).Take(12).ToArray()));
			string text3 = Path.Combine(Path.GetTempPath(), "r3-selftest-" + Guid.NewGuid().ToString("N") + ".xml");
			XmlDocument xmlDocument = new XmlDocument
			{
				XmlResolver = null
			};
			xmlDocument.LoadXml("<?xml version=\"1.0\" encoding=\"utf-8\"?><UserData/>");
			XmlNode xmlNode = xmlDocument.CreateElement("ModDatas");
			xmlDocument.DocumentElement.AppendChild(xmlNode);
			foreach (ModuleInfo item in list)
			{
				AddUserModData(xmlDocument, xmlNode, item.Id, item.Version, enabled: true);
			}
			xmlDocument.Save(text3);
			XmlDocument xmlDocument2 = LoadSecureXml(text3);
			stringBuilder.AppendLine("launcherdata_ok=" + xmlDocument2.SelectNodes("//UserModData").Count);
			try
			{
				File.Delete(text3);
			}
			catch
			{
			}
		}
		catch (Exception ex)
		{
			stringBuilder.AppendLine("launcherdata_err=" + ex.Message);
		}
		stringBuilder.AppendLine("presets=" + string.Join(",", ListPresetNames().ToArray()));
		Directory.CreateDirectory(LogsDir);
		File.WriteAllText(Path.Combine(LogsDir, "selftest.log"), stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		Console.WriteLine(stringBuilder.ToString());
	}

	public static void SelftestLinks()
	{
		string text = Path.Combine(Path.GetTempPath(), "r3launcher-linktest-" + Guid.NewGuid().ToString("N"));
		string text2 = null;
		bool flag = false;
		try
		{
			if (File.Exists(ManagedLinksFile))
			{
				text2 = File.ReadAllText(ManagedLinksFile, Encoding.UTF8);
				flag = true;
			}
			string text3 = Path.Combine(text, "bin", "Win64_Shipping_Client");
			string text4 = Path.Combine(text, "Modules");
			Directory.CreateDirectory(text3);
			Directory.CreateDirectory(text4);
			File.WriteAllText(Path.Combine(text3, "Bannerlord.exe"), "", Encoding.UTF8);
			string text5 = Path.Combine(text4, "Native");
			Directory.CreateDirectory(text5);
			File.WriteAllText(Path.Combine(text5, "SubModule.xml"), "<Module><Id value=\"Native\"/><Name value=\"Native\"/><Version value=\"v1.3.15\"/><ModuleType value=\"Official\"/></Module>", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			string text6 = Path.Combine(text4, "TestMod");
			Directory.CreateDirectory(text6);
			File.WriteAllText(Path.Combine(text6, "SubModule.xml"), "<Module><Id value=\"TestMod\"/><Name value=\"Root Test\"/><Version value=\"v0\"/><ModuleType value=\"Community\"/></Module>", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			File.WriteAllText(Path.Combine(text6, "root.txt"), "root-original", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			string text7 = Path.Combine(text4, "1.3.15", "TestMod");
			Directory.CreateDirectory(text7);
			File.WriteAllText(Path.Combine(text7, "SubModule.xml"), "<Module><Id value=\"TestMod\"/><Name value=\"Library Test\"/><Version value=\"v1\"/><ModuleType value=\"Community\"/></Module>", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			File.WriteAllText(Path.Combine(text7, "lib.txt"), "library-target", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			List<ModuleInfo> modules = ScanModules(text, "1.3.15");
			PrepareVersionLibraryLinks(text, "1.3.15", modules);
			bool flag2 = Directory.Exists(text6);
			bool flag3 = flag2 && IsDirectoryReparsePoint(text6);
			bool flag4 = File.Exists(Path.Combine(text6, "lib.txt"));
			CleanupManagedModuleLinks(text, removeManifestWhenEmpty: true);
			bool flag5 = Directory.Exists(text6);
			bool flag6 = flag5 && IsDirectoryReparsePoint(text6);
			bool flag7 = File.Exists(Path.Combine(text6, "root.txt"));
			if (!flag2 || !flag3 || !flag4 || !flag5 || flag6 || !flag7)
			{
				throw new InvalidOperationException("版本库 junction 沙盒自测失败 prepared=" + flag2 + "/" + flag3 + "/" + flag4 + " restored=" + flag5 + "/" + flag6 + "/" + flag7);
			}
			Console.WriteLine("selftest_links=ok");
		}
		finally
		{
			try
			{
				if (Directory.Exists(text))
				{
					Directory.Delete(text, recursive: true);
				}
			}
			catch
			{
			}
			try
			{
				if (flag)
				{
					File.WriteAllText(ManagedLinksFile, text2 ?? "", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				}
				else if (File.Exists(ManagedLinksFile))
				{
					File.Delete(ManagedLinksFile);
				}
			}
			catch
			{
			}
		}
	}

	public static void ListToFile()
	{
		string text = FindGameFolder();
		State state = LoadState();
		if (string.IsNullOrWhiteSpace(state.ModLibrarySelection))
		{
			state.ModLibrarySelection = "auto";
		}
		string text2 = ((text == null) ? "" : ResolveModLibrarySelection(text, state.ModLibrarySelection));
		List<ModuleInfo> list = ((text == null) ? new List<ModuleInfo>() : ScanModules(text, state.ModLibrarySelection));
		HashSet<string> hashSet = ReadLauncherSelected();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("app=2.2.0");
		stringBuilder.AppendLine("game=" + text);
		stringBuilder.AppendLine("game_version=" + GetGameVersion(text));
		stringBuilder.AppendLine("mod_libraries=" + ((text == null) ? "" : string.Join(",", DiscoverModLibraries(text).ToArray())));
		stringBuilder.AppendLine("mod_library_selection=" + state.ModLibrarySelection);
		stringBuilder.AppendLine("mod_library_active=" + (string.IsNullOrEmpty(text2) ? "traditional" : text2));
		stringBuilder.AppendLine("modules=" + list.Count);
		foreach (ModuleInfo item in list)
		{
			string text3 = ((!item.IsValid) ? "INVALID" : (hashSet.Contains(item.Id) ? "ENABLED" : "DISABLED"));
			stringBuilder.AppendLine("[" + text3 + "] " + item.Id + "  " + item.DisplayName + "  " + item.Version + "  " + item.Category);
		}
		Directory.CreateDirectory(LogsDir);
		File.WriteAllText(Path.Combine(LogsDir, "list.log"), stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		Console.WriteLine(stringBuilder.ToString());
	}

	public static void LaunchCli(string presetName, bool dryrun, string modLibrarySelection)
	{
		string text = FindGameFolder();
		if (!IsGameFolder(text))
		{
			Log("launch.log", "game not found");
			Console.Error.WriteLine("game not found");
			return;
		}
		State state = LoadState();
		state.GameFolder = text;
		if (!string.IsNullOrWhiteSpace(modLibrarySelection))
		{
			state.ModLibrarySelection = modLibrarySelection;
		}
		if (string.IsNullOrWhiteSpace(state.ModLibrarySelection))
		{
			state.ModLibrarySelection = "auto";
		}
		List<ModuleInfo> modules = ScanModules(text, state.ModLibrarySelection);
		string text2 = ResolveModLibrarySelection(text, state.ModLibrarySelection);
		HashSet<string> requestedEnabled;
		List<string> order;
		if (!string.IsNullOrEmpty(presetName))
		{
			string text3 = FindPresetPath(presetName, GetGameVersion(text), text2);
			if (text3 == null)
			{
				Log("launch.log", "preset not found: " + presetName);
				Console.Error.WriteLine("preset not found: " + presetName);
				return;
			}
			Preset preset = ReadPreset(text3);
			order = preset.Entries.Select((PresetEntry e) => e.Id).ToList();
			requestedEnabled = new HashSet<string>(from e in preset.Entries
				where e.Enabled
				select e.Id, StringComparer.OrdinalIgnoreCase);
		}
		else
		{
			order = ReadLauncherOrder();
			requestedEnabled = ReadLauncherSelected();
		}
		order = NormalizeOrder(order, modules);
		LaunchPlan launchPlan = BuildLaunchPlan(order, requestedEnabled, modules, state.AutoEnableDependencies);
		if (dryrun)
		{
			string launchExe = GetLaunchExe(state, text);
			string launchModeText = GetLaunchModeText(state, text);
			string text4 = BuildGameArguments(launchPlan.Order, launchPlan.Enabled);
			Log("launch.log", "DRYRUN mode=" + launchModeText + " library=" + (string.IsNullOrEmpty(text2) ? "traditional" : text2) + " enabled=" + launchPlan.Enabled.Count + " auto=" + launchPlan.AutoEnabled.Count + " game=" + launchExe + " args=" + text4 + " config=" + LauncherDataPath() + " errors=" + launchPlan.Report.ErrorCount);
			Console.WriteLine("mode=" + launchModeText);
			Console.WriteLine("mod_library=" + (string.IsNullOrEmpty(text2) ? "traditional" : text2));
			Console.WriteLine("exe=" + launchExe);
			Console.WriteLine("args=" + text4);
			Console.WriteLine("config=" + LauncherDataPath());
			Console.WriteLine(launchPlan.Report.ToText());
			return;
		}
		if (launchPlan.Report.HasErrors)
		{
			Log("launch.log", launchPlan.Report.ToText());
			Console.Error.WriteLine(launchPlan.Report.ToText());
			return;
		}
		try
		{
			Launch(state, launchPlan.Order, launchPlan.Enabled, modules);
			SaveState(state);
		}
		catch (Exception ex)
		{
			Log("launch.log", "启动失败: " + ex);
			Console.Error.WriteLine(ex.Message);
		}
	}
}
