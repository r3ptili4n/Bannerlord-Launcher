using System;
using System.Collections.Generic;

namespace R3Launcher;

public class ModuleInfo
{
	public string Id = "";

	public string Name = "";

	public string ChineseName = "";

	public string Version = "";

	public string Folder = "";

	public string FolderPath = "";

	public string ModuleType = "";

	public string Url = "";

	public string UpdateInfo = "";

	public string Description = "";

	public string ParseError = "";

	public bool IsValid = true;

	public bool IsOfficial;

	public bool IsDefault;

	public bool IsDuplicate;

	public bool IsWorkshop;

	public string WorkshopId = "";

	public bool IsVersionLibrary;

	public string LibraryVersion = "";

	public bool HasManagedBinary;

	public List<string> Dependencies = new List<string>();

	public List<string> LoadBefore = new List<string>();

	public List<string> LoadAfter = new List<string>();

	public List<string> IncompatibleModules = new List<string>();

	public List<string> DeclaredBinaries = new List<string>();

	public List<string> MissingBinaries = new List<string>();

	public string DisplayName
	{
		get
		{
			if (!string.IsNullOrEmpty(Name))
			{
				return Core.StripLocalizationToken(Name);
			}
			return Id;
		}
	}

	public string Category
	{
		get
		{
			if (IsOfficial)
			{
				return "官方";
			}
			if (IsVersionLibrary)
			{
				return "版本库";
			}
			if (IsWorkshop || string.Equals(ModuleType, "Workshop", StringComparison.OrdinalIgnoreCase))
			{
				return "创意工坊";
			}
			if (string.Equals(ModuleType, "DLC", StringComparison.OrdinalIgnoreCase))
			{
				return "DLC";
			}
			if (string.Equals(ModuleType, "Community", StringComparison.OrdinalIgnoreCase))
			{
				return "社区";
			}
			if (string.IsNullOrEmpty(ModuleType))
			{
				return "社区";
			}
			return ModuleType;
		}
	}
}
