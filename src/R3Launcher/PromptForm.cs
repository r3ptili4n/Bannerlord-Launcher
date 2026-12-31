using System.Drawing;
using System.Windows.Forms;

namespace R3Launcher;

public class PromptForm : Form
{
	private TextBox textBox;

	public string Value => textBox.Text.Trim();

	public PromptForm(string title, string initial)
	{
		Text = title;
		base.ClientSize = new Size(460, 155);
		base.StartPosition = FormStartPosition.CenterParent;
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		UiTheme.ApplyAppIcon(this);
		BackColor = UiTheme.Panel2;
		ForeColor = UiTheme.Text;
		Font = new Font("Microsoft YaHei UI", 9f);
		Label value = new Label
		{
			Text = "中文显示名（留空将恢复自动识别）",
			Location = new Point(16, 16),
			AutoSize = true,
			ForeColor = UiTheme.Muted
		};
		base.Controls.Add(value);
		textBox = new TextBox
		{
			Location = new Point(16, 45),
			Size = new Size(428, 25),
			Text = (initial ?? ""),
			BackColor = UiTheme.Panel2,
			ForeColor = UiTheme.Text,
			BorderStyle = BorderStyle.FixedSingle
		};
		base.Controls.Add(textBox);
		Button button = new Button
		{
			Text = "确定",
			DialogResult = DialogResult.OK,
			Location = new Point(268, 100),
			Size = new Size(82, 30)
		};
		Button button2 = new Button
		{
			Text = "取消",
			DialogResult = DialogResult.Cancel,
			Location = new Point(362, 100),
			Size = new Size(82, 30)
		};
		UiTheme.StyleFlatButton(button, primary: true);
		UiTheme.StyleFlatButton(button2, primary: false);
		base.Controls.Add(button);
		base.Controls.Add(button2);
		base.AcceptButton = button;
		base.CancelButton = button2;
		base.Shown += delegate
		{
			textBox.Focus();
			textBox.SelectAll();
		};
	}
}
