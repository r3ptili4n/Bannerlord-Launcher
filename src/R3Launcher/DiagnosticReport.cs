using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace R3Launcher;

public class DiagnosticReport
{
	public List<DiagnosticIssue> Issues = new List<DiagnosticIssue>();

	public int ErrorCount => Issues.Count((DiagnosticIssue x) => x.Severity == IssueSeverity.Error);

	public int WarningCount => Issues.Count((DiagnosticIssue x) => x.Severity == IssueSeverity.Warning);

	public bool HasErrors => ErrorCount > 0;

	public void Add(IssueSeverity severity, string code, string message, string moduleId)
	{
		Issues.Add(new DiagnosticIssue
		{
			Severity = severity,
			Code = (code ?? ""),
			Message = (message ?? ""),
			ModuleId = (moduleId ?? "")
		});
	}

	public string ToText()
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (Issues.Count == 0)
		{
			stringBuilder.AppendLine("未发现配置问题。可以安全启动。\r\n");
			return stringBuilder.ToString();
		}
		foreach (DiagnosticIssue issue in Issues)
		{
			stringBuilder.AppendLine(issue.ToString());
		}
		return stringBuilder.ToString();
	}
}
