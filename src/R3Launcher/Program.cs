using System;
using System.Linq;
using System.Windows.Forms;

namespace R3Launcher;

internal static class Program
{
	[STAThread]
	private static void Main(string[] args)
	{
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		bool flag = args.Any((string x) => string.Equals(x, "--smoke", StringComparison.OrdinalIgnoreCase));
		bool flag2 = args.Any((string x) => string.Equals(x, "--list", StringComparison.OrdinalIgnoreCase));
		bool flag3 = args.Any((string x) => string.Equals(x, "--selftest", StringComparison.OrdinalIgnoreCase));
		bool flag4 = args.Any((string x) => string.Equals(x, "--selftest-links", StringComparison.OrdinalIgnoreCase));
		bool flag5 = args.Any((string x) => string.Equals(x, "--launch", StringComparison.OrdinalIgnoreCase));
		bool dryrun = args.Any((string x) => string.Equals(x, "--dryrun", StringComparison.OrdinalIgnoreCase));
		bool num = args.Any((string x) => string.Equals(x, "--game-host", StringComparison.OrdinalIgnoreCase));
		bool flag6 = args.Any((string x) => string.Equals(x, "--cleanup-links", StringComparison.OrdinalIgnoreCase));
		if (num)
		{
			int num2 = Array.FindIndex(args, (string x) => string.Equals(x, "--game-host", StringComparison.OrdinalIgnoreCase));
			Core.RunGameHost(args.Skip(num2 + 1).ToArray());
			return;
		}
		string presetName = null;
		string modLibrarySelection = null;
		string gameFolder = null;
		int result = 0;
		for (int i = 0; i < args.Length - 1; i++)
		{
			if (string.Equals(args[i], "--preset", StringComparison.OrdinalIgnoreCase))
			{
				presetName = args[i + 1];
			}
		}
		for (int j = 0; j < args.Length - 1; j++)
		{
			if (string.Equals(args[j], "--mod-library", StringComparison.OrdinalIgnoreCase) || string.Equals(args[j], "--mod-version", StringComparison.OrdinalIgnoreCase))
			{
				modLibrarySelection = args[j + 1];
			}
		}
		for (int k = 0; k < args.Length - 1; k++)
		{
			if (string.Equals(args[k], "--game-folder", StringComparison.OrdinalIgnoreCase))
			{
				gameFolder = args[k + 1];
			}
		}
		for (int l = 0; l < args.Length - 1; l++)
		{
			if (string.Equals(args[l], "--wait-pid", StringComparison.OrdinalIgnoreCase))
			{
				int.TryParse(args[l + 1], out result);
			}
		}
		if (args.Any((string x) => string.Equals(x, "--traditional", StringComparison.OrdinalIgnoreCase) || string.Equals(x, "--root-mods", StringComparison.OrdinalIgnoreCase)))
		{
			modLibrarySelection = "traditional";
		}
		if (flag6)
		{
			Core.CleanupLinksCli(gameFolder, result);
			return;
		}
		if (flag4)
		{
			Core.SelftestLinks();
			return;
		}
		if (flag3)
		{
			Core.Selftest();
			return;
		}
		if (flag2)
		{
			Core.ListToFile();
			return;
		}
		if (flag5)
		{
			Core.LaunchCli(presetName, dryrun, modLibrarySelection);
			return;
		}
		try
		{
			MainForm form = new MainForm();
			if (flag)
			{
				form.Shown += delegate
				{
					form.Close();
				};
			}
			Application.Run(form);
		}
		catch (Exception ex)
		{
			Core.Log("error.log", ex.ToString());
			MessageBox.Show(ex.Message, "r3ptili4n Launcher 错误", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
	}
}
