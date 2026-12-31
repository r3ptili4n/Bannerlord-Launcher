namespace R3Launcher;

public class DiagnosticIssue
{
	public IssueSeverity Severity;

	public string Code = "";

	public string ModuleId = "";

	public string Message = "";

	public override string ToString()
	{
		string obj = ((Severity == IssueSeverity.Error) ? "错误" : ((Severity == IssueSeverity.Warning) ? "警告" : "提示"));
		string text = (string.IsNullOrEmpty(ModuleId) ? "" : ("[" + ModuleId + "] "));
		return obj + " " + text + Message;
	}
}
