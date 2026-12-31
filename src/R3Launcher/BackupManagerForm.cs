using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace R3Launcher;

public class BackupManagerForm : Form
{
	private ListView list;

	private Label summary;

	private Button btnRestore;

	private Button btnDelete;

	private Button btnOpenFolder;

	private Button btnRefresh;

	private Button btnCopyPath;

	private BackupInfo SelectedItem
	{
		get
		{
			if (list.SelectedItems.Count == 0)
			{
				return null;
			}
			return list.SelectedItems[0].Tag as BackupInfo;
		}
	}

	public BackupManagerForm()
	{
		Text = "备份管理";
		base.ClientSize = new Size(900, 560);
		base.StartPosition = FormStartPosition.CenterParent;
		UiTheme.ApplyAppIcon(this);
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = new Font("Microsoft YaHei UI", 9f);
		MinimumSize = new Size(820, 500);
		list = new ListView
		{
			Location = new Point(14, 14),
			Size = new Size(860, 458),
			Anchor = (AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right),
			View = View.Details,
			FullRowSelect = true,
			HideSelection = false,
			MultiSelect = false,
			GridLines = false,
			BackColor = UiTheme.Panel2,
			ForeColor = UiTheme.Text,
			BorderStyle = BorderStyle.FixedSingle
		};
		UiTheme.StyleListView(list);
		list.Columns.Add("类型", 110);
		list.Columns.Add("文件名", 300);
		list.Columns.Add("修改时间", 160);
		list.Columns.Add("大小", 90);
		list.Columns.Add("说明", 185);
		ListView listView = list;
		EventHandler value = delegate
		{
			UpdateButtons();
		};
		listView.SelectedIndexChanged += value;
		list.DoubleClick += delegate
		{
			RestoreSelected();
		};
		base.Controls.Add(list);
		summary = new Label
		{
			Location = new Point(14, 478),
			Size = new Size(860, 20),
			Anchor = (AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right),
			ForeColor = UiTheme.Muted
		};
		base.Controls.Add(summary);
		btnOpenFolder = new Button
		{
			Text = "打开备份目录",
			Location = new Point(14, 506),
			Size = new Size(112, 32),
			Anchor = (AnchorStyles.Bottom | AnchorStyles.Left)
		};
		btnRestore = new Button
		{
			Text = "恢复所选存档",
			Location = new Point(136, 506),
			Size = new Size(132, 32),
			Anchor = (AnchorStyles.Bottom | AnchorStyles.Left)
		};
		btnCopyPath = new Button
		{
			Text = "复制路径",
			Location = new Point(278, 506),
			Size = new Size(92, 32),
			Anchor = (AnchorStyles.Bottom | AnchorStyles.Left)
		};
		btnRefresh = new Button
		{
			Text = "刷新",
			Location = new Point(378, 506),
			Size = new Size(78, 32),
			Anchor = (AnchorStyles.Bottom | AnchorStyles.Left)
		};
		btnDelete = new Button
		{
			Text = "删除所选",
			Location = new Point(464, 506),
			Size = new Size(92, 32),
			Anchor = (AnchorStyles.Bottom | AnchorStyles.Left)
		};
		Button button = new Button
		{
			Text = "关闭",
			DialogResult = DialogResult.OK,
			Location = new Point(792, 506),
			Size = new Size(82, 32),
			Anchor = (AnchorStyles.Bottom | AnchorStyles.Right)
		};
		UiTheme.StyleFlatButton(btnOpenFolder, primary: false);
		UiTheme.StyleFlatButton(btnRestore, primary: true);
		UiTheme.StyleFlatButton(btnCopyPath, primary: false);
		UiTheme.StyleFlatButton(btnRefresh, primary: false);
		UiTheme.StyleFlatButton(btnDelete, primary: false);
		UiTheme.StyleFlatButton(button, primary: true);
		Control[] array = new Control[6] { btnOpenFolder, btnRestore, btnCopyPath, btnRefresh, btnDelete, button };
		foreach (Control value2 in array)
		{
			base.Controls.Add(value2);
		}
		btnOpenFolder.Click += delegate
		{
			OpenFolder(Core.BackupsDir);
		};
		btnRestore.Click += delegate
		{
			RestoreSelected();
		};
		btnCopyPath.Click += delegate
		{
			CopySelectedPath();
		};
		btnRefresh.Click += delegate
		{
			RefreshList();
		};
		btnDelete.Click += delegate
		{
			DeleteSelected();
		};
		base.AcceptButton = button;
		base.Load += delegate
		{
			RefreshList();
		};
		UpdateButtons();
	}

	private void RefreshList()
	{
		list.BeginUpdate();
		try
		{
			list.Items.Clear();
			foreach (BackupInfo item in Core.ListBackups())
			{
				ListViewItem listViewItem = new ListViewItem(item.KindText);
				listViewItem.SubItems.Add(item.Name);
				listViewItem.SubItems.Add(item.Modified.ToString("yyyy-MM-dd HH:mm:ss"));
				listViewItem.SubItems.Add(Core.FormatBytes(item.Size));
				listViewItem.SubItems.Add(item.Notes);
				listViewItem.Tag = item;
				list.Items.Add(listViewItem);
			}
		}
		finally
		{
			list.EndUpdate();
		}
		summary.Text = "共 " + list.Items.Count + " 个存档备份；自动只保留最新 5 个。双击或选择后可恢复。";
		UpdateButtons();
	}

	private void UpdateButtons()
	{
		BackupInfo selectedItem = SelectedItem;
		if (btnRestore != null)
		{
			btnRestore.Enabled = selectedItem != null;
		}
		if (btnCopyPath != null)
		{
			btnCopyPath.Enabled = selectedItem != null;
		}
		if (btnDelete != null)
		{
			btnDelete.Enabled = selectedItem != null;
		}
	}

	private void RestoreSelected()
	{
		BackupInfo selectedItem = SelectedItem;
		if (selectedItem == null)
		{
			return;
		}
		try
		{
			Core.RestoreSaveArchive(selectedItem.Path);
			summary.Text = "已恢复存档备份：" + selectedItem.Name + "。恢复前已自动备份当前存档，且只保留最新 5 个存档备份。";
			RefreshList();
		}
		catch (Exception ex)
		{
			Core.Log("error.log", "应用备份失败: " + ex);
			MessageBox.Show(this, ex.Message, "恢复失败", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
	}

	private void DeleteSelected()
	{
		BackupInfo selectedItem = SelectedItem;
		if (selectedItem == null || MessageBox.Show(this, "确定删除存档备份“" + selectedItem.Name + "”？此操作不可撤销。", "删除备份", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) != DialogResult.Yes)
		{
			return;
		}
		try
		{
			Core.DeleteBackup(selectedItem.Path);
			RefreshList();
			summary.Text = "已删除存档备份：" + selectedItem.Name;
		}
		catch (Exception ex)
		{
			Core.Log("error.log", "删除备份失败: " + ex);
			MessageBox.Show(this, ex.Message, "删除失败", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
	}

	private void CopySelectedPath()
	{
		BackupInfo selectedItem = SelectedItem;
		if (selectedItem == null)
		{
			return;
		}
		try
		{
			Clipboard.SetText(selectedItem.Path);
		}
		catch
		{
		}
	}

	private static void OpenFolder(string path)
	{
		try
		{
			if (!Directory.Exists(path))
			{
				Directory.CreateDirectory(path);
			}
			Process.Start(new ProcessStartInfo
			{
				FileName = path,
				UseShellExecute = true
			});
		}
		catch
		{
		}
	}
}
