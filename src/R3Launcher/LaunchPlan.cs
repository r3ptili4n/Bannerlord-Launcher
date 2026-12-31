using System;
using System.Collections.Generic;

namespace R3Launcher;

public class LaunchPlan
{
	public List<string> Order = new List<string>();

	public HashSet<string> Enabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public List<string> AutoEnabled = new List<string>();

	public DiagnosticReport Report = new DiagnosticReport();
}
