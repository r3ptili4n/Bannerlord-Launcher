using System.Drawing;
using System.Windows.Forms;

namespace R3Launcher;

public class DiagnosticsForm : Form
{
	public DiagnosticsForm(string text)
	{
		Text = "启动器诊断报告";
		base.ClientSize = new Size(760, 520);
		base.StartPosition = FormStartPosition.CenterParent;
		UiTheme.ApplyAppIcon(this);
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = new Font("Microsoft YaHei UI", 9f);
		TextBox report = new TextBox
		{
			Multiline = true,
			ReadOnly = true,
			ScrollBars = ScrollBars.Both,
			WordWrap = false,
			Location = new Point(12, 12),
			Size = new Size(736, 440),
			Anchor = (AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right),
			BackColor = UiTheme.Panel2,
			ForeColor = UiTheme.Text,
			BorderStyle = BorderStyle.FixedSingle,
			Text = text
		};
		base.Controls.Add(report);
		Button button = new Button
		{
			Text = "复制报告",
			Location = new Point(560, 465),
			Size = new Size(86, 30),
			Anchor = (AnchorStyles.Bottom | AnchorStyles.Right)
		};
		Button button2 = new Button
		{
			Text = "关闭",
			DialogResult = DialogResult.OK,
			Location = new Point(662, 465),
			Size = new Size(86, 30),
			Anchor = (AnchorStyles.Bottom | AnchorStyles.Right)
		};
		UiTheme.StyleFlatButton(button, primary: false);
		UiTheme.StyleFlatButton(button2, primary: true);
		base.Controls.Add(button);
		base.Controls.Add(button2);
		button.Click += delegate
		{
			try
			{
				Clipboard.SetText(report.Text);
			}
			catch
			{
			}
		};
		base.AcceptButton = button2;
	}
}
