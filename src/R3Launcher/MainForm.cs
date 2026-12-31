using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace R3Launcher;

public class MainForm : Form
{
	private class ModLibraryChoice
	{
		public string Value = "";

		public string Text = "";

		public override string ToString()
		{
			return Text ?? "";
		}
	}

	private static readonly Color C_BG = UiTheme.Bg;

	private static readonly Color C_PANEL = UiTheme.Panel;

	private static readonly Color C_PANEL2 = UiTheme.Panel2;

	private static readonly Color C_PANEL3 = UiTheme.Panel3;

	private static readonly Color C_GOLD = UiTheme.Gold;

	private static readonly Color C_GOLD_DARK = UiTheme.GoldDark;

	private static readonly Color C_TEXT = UiTheme.Text;

	private static readonly Color C_MUTED = UiTheme.Muted;

	private static readonly Color C_DIM = UiTheme.Dim;

	private static readonly Color C_GREEN = UiTheme.Green;

	private static readonly Color C_YELLOW = UiTheme.Yellow;

	private static readonly Color C_RED = UiTheme.Red;

	private static readonly Color C_BLUE = UiTheme.Blue;

	private State state;

	private string gameFolder;

	private List<ModuleInfo> modules = new List<ModuleInfo>();

	private List<string> currentOrder = new List<string>();

	private HashSet<string> currentEnabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private Dictionary<string, string> cnNames;

	private HashSet<string> pinnedModules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private ListView list;

	private TextBox txtSearch;

	private ComboBox cmbView;

	private ComboBox cmbPreset;

	private ComboBox cmbModLibrary;

	private CheckBox chkMinimize;

	private CheckBox chkAutoDeps;

	private CheckBox chkBackup;

	private CheckBox chkClose;

	private Label lblGame;

	private Label lblGameVersion;

	private Label lblSummary;

	private Label lblVersion;

	private Label lblSearchLabel;

	private Label lblModLibraryLabel;

	private Label lblPresetLabel;

	private Button btnSavePreset;

	private Button btnLoadPreset;

	private Button btnDeletePreset;

	private ToolStripStatusLabel currentStatusLabel;

	private Button btnLaunch;

	private Button btnChooseGame;

	private Button btnTools;

	private TextBox txtSelectedModule;

	private Panel contentHost;

	private SplitContainer mainSplit;

	private ToolTip toolTip;

	private bool suppressChecks;

	private bool suppressModLibraryEvents;

	private bool protectChineseNameClick;

	private bool dragging;

	private int dragInsertIndex = -1;

	private string dragInsertTargetId;

	private bool dragInsertAfter;

	private Panel dragInsertLine;

	private ColumnHeader colStatus;

	private ColumnHeader colModuleName;

	private ColumnHeader colChineseName;

	private ColumnHeader colType;

	private ColumnHeader colVersion;

	private int detailPanelWidth = 200;

	public MainForm()
	{
		state = Core.LoadState();
		pinnedModules = new HashSet<string>((state.PinnedModules ?? "").Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);
		gameFolder = (Core.IsGameFolder(state.GameFolder) ? state.GameFolder : Core.FindGameFolder());
		if (string.IsNullOrEmpty(gameFolder))
		{
			using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
			folderBrowserDialog.Description = "请选择包含 bin\\Win64_Shipping_Client\\Bannerlord.exe 的游戏目录";
			if (folderBrowserDialog.ShowDialog() == DialogResult.OK && Core.IsGameFolder(folderBrowserDialog.SelectedPath))
			{
				gameFolder = folderBrowserDialog.SelectedPath;
			}
		}
		if (string.IsNullOrEmpty(gameFolder))
		{
			throw new InvalidOperationException("未找到 Bannerlord.exe。请把启动器放在游戏 Modules 目录，或手动选择游戏目录。");
		}
		state.GameFolder = gameFolder;
		detailPanelWidth = Math.Max(170, state.DetailPanelWidth);
		LoadModules();
		InitializeForm();
		InitializeControls();
		LayoutMainArea();
		LoadInitialConfiguration();
	}

	private void LoadModules()
	{
		modules = Core.ScanModules(gameFolder, state.ModLibrarySelection);
		cnNames = Core.LoadCnNames();
		foreach (ModuleInfo module in modules)
		{
			module.ChineseName = Core.DetectChineseName(module, cnNames);
		}
	}

	private void InitializeForm()
	{
		Text = "r3ptili4n Launcher · Bannerlord Mod Manager";
		int num;
		int num2;
		if (state.WindowWidth >= 1200)
		{
			num = ((state.WindowHeight < 760) ? 1 : 0);
			if (num == 0)
			{
				num2 = Math.Max(1200, state.WindowWidth);
				goto IL_0051;
			}
		}
		else
		{
			num = 1;
		}
		num2 = 1360;
		goto IL_0051;
		IL_0051:
		int windowWidth = num2;
		int windowHeight = ((num != 0) ? 860 : Math.Max(760, state.WindowHeight));
		state.WindowWidth = windowWidth;
		state.WindowHeight = windowHeight;
		base.ClientSize = new Size(windowWidth, windowHeight);
		MinimumSize = new Size(1200, 760);
		if (state.WindowMaximized)
		{
			base.WindowState = FormWindowState.Maximized;
		}
		base.StartPosition = FormStartPosition.CenterScreen;
		base.FormBorderStyle = FormBorderStyle.Sizable;
		base.MaximizeBox = true;
		base.AutoScaleMode = AutoScaleMode.Dpi;
		UiTheme.ApplyAppIcon(this);
		BackColor = UiTheme.Bg;
		ForeColor = UiTheme.Text;
		Font = new Font("Microsoft YaHei UI", 10f);
		base.KeyPreview = true;
		DoubleBuffered = true;
		toolTip = new ToolTip
		{
			AutoPopDelay = 12000,
			InitialDelay = 350,
			ReshowDelay = 100,
			ShowAlways = true
		};
		base.FormClosing += delegate
		{
			SaveUiState();
		};
		base.Resize += delegate
		{
			UpdateSummary();
			LayoutTopControls();
			LayoutMainArea();
			LayoutModuleColumns();
		};
		base.Shown += delegate
		{
			UiTheme.ApplyDarkTitleBar(this);
			LayoutMainArea();
			BeginInvoke((MethodInvoker)delegate
			{
				UiTheme.ApplyDarkTitleBar(this);
				LayoutTopControls();
				ApplyMainSplitSizing();
				LayoutModuleColumns();
				UpdateSelectedModuleDetails();
			});
		};
		base.KeyDown += OnKeyDown;
	}

	private void InitializeControls()
	{
		new Font("Microsoft YaHei UI", 15.5f, FontStyle.Bold, GraphicsUnit.Point);
		Font font = new Font("Microsoft YaHei UI", 22f, FontStyle.Bold, GraphicsUnit.Point);
		Font font2 = new Font("Microsoft YaHei UI", 9.75f, FontStyle.Regular, GraphicsUnit.Point);
		Font font3 = new Font("Microsoft YaHei UI", 10.75f, FontStyle.Bold, GraphicsUnit.Point);
		Font font4 = new Font("Microsoft YaHei UI", 14.5f, FontStyle.Bold, GraphicsUnit.Point);
		TableLayoutPanel tableLayoutPanel = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			BackColor = C_BG,
			ColumnCount = 1,
			RowCount = 2,
			Margin = new Padding(0),
			Padding = new Padding(0)
		};
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
		base.Controls.Add(tableLayoutPanel);
		TableLayoutPanel tableLayoutPanel2 = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			BackColor = C_BG,
			ColumnCount = 2,
			RowCount = 1,
			Margin = new Padding(0),
			Padding = new Padding(0)
		};
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 204f));
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel.Controls.Add(tableLayoutPanel2, 0, 0);
		Panel panel = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL,
			Padding = new Padding(14, 12, 12, 10),
			Margin = new Padding(0)
		};
		tableLayoutPanel2.Controls.Add(panel, 0, 0);
		Label label = new Label
		{
			Dock = DockStyle.Right,
			Width = 1,
			BackColor = C_GOLD_DARK
		};
		panel.Controls.Add(label);
		TableLayoutPanel tableLayoutPanel3 = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL,
			ColumnCount = 1,
			RowCount = 3,
			Margin = new Padding(0),
			Padding = new Padding(0)
		};
		tableLayoutPanel3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Absolute, 84f));
		tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel3.RowStyles.Add(new RowStyle(SizeType.Absolute, 262f));
		panel.Controls.Add(tableLayoutPanel3);
		tableLayoutPanel3.BringToFront();
		label.BringToFront();
		Panel panel2 = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL,
			Margin = new Padding(0, 0, 8, 0)
		};
		tableLayoutPanel3.Controls.Add(panel2, 0, 2);
		TableLayoutPanel tableLayoutPanel4 = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL,
			ColumnCount = 1,
			RowCount = 7,
			Margin = new Padding(0),
			Padding = new Padding(0)
		};
		tableLayoutPanel4.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel4.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
		tableLayoutPanel4.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
		tableLayoutPanel4.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
		tableLayoutPanel4.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));
		tableLayoutPanel4.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel4.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
		tableLayoutPanel4.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));
		panel2.Controls.Add(tableLayoutPanel4);
		chkAutoDeps = MakeOption("自动依赖", state.AutoEnableDependencies);
		chkBackup = MakeOption("备份存档", state.AutoBackupSaves);
		chkClose = MakeOption("启动后关闭", state.CloseAfterLaunch);
		chkMinimize = MakeOption("启动后最小化", state.MinimizeOnLaunch);
		tableLayoutPanel4.Controls.Add(chkAutoDeps, 0, 0);
		tableLayoutPanel4.Controls.Add(chkBackup, 0, 1);
		tableLayoutPanel4.Controls.Add(chkClose, 0, 2);
		tableLayoutPanel4.Controls.Add(chkMinimize, 0, 3);
		toolTip.SetToolTip(chkAutoDeps, "勾选模块时自动打开它依赖的模块；启动前会再次校验依赖和冲突");
		lblGameVersion = new Label
		{
			Dock = DockStyle.Fill,
			TextAlign = ContentAlignment.MiddleLeft,
			ForeColor = C_BLUE,
			Font = font2,
			AutoEllipsis = true,
			Margin = new Padding(0, 4, 0, 0)
		};
		tableLayoutPanel4.Controls.Add(lblGameVersion, 0, 5);
		btnChooseGame = MakeButton("更换游戏目录", 0, 0, 0, 50, font2);
		btnChooseGame.Dock = DockStyle.Fill;
		btnChooseGame.Margin = new Padding(0, 4, 0, 0);
		btnChooseGame.Click += delegate
		{
			ChooseGameFolder();
		};
		tableLayoutPanel4.Controls.Add(btnChooseGame, 0, 6);
		Panel panel3 = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL,
			Margin = new Padding(0, 0, 8, 0)
		};
		tableLayoutPanel3.Controls.Add(panel3, 0, 0);
		PictureBox value = new PictureBox
		{
			Location = new Point(0, 6),
			Size = new Size(42, 42),
			Image = Core.AppIcon.ToBitmap(),
			SizeMode = PictureBoxSizeMode.StretchImage,
			BackColor = C_PANEL
		};
		panel3.Controls.Add(value);
		Label value2 = new Label
		{
			Text = "R3",
			Location = new Point(54, 2),
			Size = new Size(118, 30),
			Font = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold, GraphicsUnit.Point),
			ForeColor = C_GOLD,
			AutoEllipsis = false
		};
		panel3.Controls.Add(value2);
		Label value3 = new Label
		{
			Text = "Launcher",
			Location = new Point(56, 33),
			Size = new Size(116, 20),
			Font = font2,
			ForeColor = C_MUTED,
			AutoEllipsis = true
		};
		panel3.Controls.Add(value3);
		Label value4 = new Label
		{
			Location = new Point(0, 60),
			Size = new Size(172, 1),
			BackColor = C_GOLD_DARK
		};
		panel3.Controls.Add(value4);
		FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel
		{
			Dock = DockStyle.Fill,
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			BackColor = C_PANEL,
			Padding = new Padding(0, 6, 8, 8),
			Margin = new Padding(0)
		};
		tableLayoutPanel3.Controls.Add(flowLayoutPanel, 0, 1);
		Button button = MakeButton("☰  我的模组", 0, 0, 168, 60, font3);
		Button button2 = MakeButton("⚒  诊断工具", 0, 0, 168, 60, font3);
		Button button3 = MakeButton("▣  备份存档", 0, 0, 168, 60, font3);
		Button button4 = MakeButton("▸  模块目录", 0, 0, 168, 60, font3);
		UiTheme.StyleFlatButton(button, primary: true);
		Button[] array = new Button[4] { button, button2, button3, button4 };
		foreach (Button button5 in array)
		{
			button5.Margin = new Padding(0, 0, 0, 9);
			flowLayoutPanel.Controls.Add(button5);
		}
		button.Click += delegate
		{
			txtSearch.Focus();
			txtSearch.SelectAll();
		};
		button2.Click += delegate
		{
			ShowDiagnostics();
		};
		button3.Click += delegate
		{
			ShowBackupManager();
		};
		button4.Click += delegate
		{
			OpenPath(Path.Combine(gameFolder, "Modules"));
		};
		Panel panel4 = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = C_BG,
			Padding = new Padding(14, 14, 14, 12),
			Margin = new Padding(0)
		};
		tableLayoutPanel2.Controls.Add(panel4, 1, 0);
		TableLayoutPanel tableLayoutPanel5 = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			BackColor = C_BG,
			ColumnCount = 1,
			RowCount = 3,
			Margin = new Padding(0),
			Padding = new Padding(0)
		};
		tableLayoutPanel5.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel5.RowStyles.Add(new RowStyle(SizeType.Absolute, 158f));
		tableLayoutPanel5.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel5.RowStyles.Add(new RowStyle(SizeType.Absolute, 92f));
		panel4.Controls.Add(tableLayoutPanel5);
		BorderPanel borderPanel = new BorderPanel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL2,
			BorderColor = C_GOLD_DARK,
			Padding = new Padding(14),
			Margin = new Padding(0, 0, 0, 10)
		};
		tableLayoutPanel5.Controls.Add(borderPanel, 0, 0);
		Label value5 = new Label
		{
			Text = "",
			AutoSize = true,
			Location = new Point(16, 12),
			Font = font,
			ForeColor = C_TEXT,
			BackColor = C_PANEL2,
			Visible = false
		};
		borderPanel.Controls.Add(value5);
		lblVersion = new Label
		{
			Text = "",
			AutoSize = true,
			Location = new Point(720, 18),
			Font = font2,
			ForeColor = C_MUTED,
			BackColor = C_PANEL2,
			Visible = false
		};
		borderPanel.Controls.Add(lblVersion);
		lblGame = new Label
		{
			Location = new Point(18, 50),
			Size = new Size(640, 20),
			AutoEllipsis = true,
			ForeColor = C_DIM,
			BackColor = C_PANEL2,
			Font = font2,
			Visible = false
		};
		borderPanel.Controls.Add(lblGame);
		lblSummary = new Label
		{
			Location = new Point(18, 72),
			Size = new Size(640, 20),
			ForeColor = C_MUTED,
			BackColor = C_PANEL2,
			TextAlign = ContentAlignment.MiddleLeft,
			Font = font2,
			AutoEllipsis = true,
			Visible = false
		};
		borderPanel.Controls.Add(lblSummary);
		lblSearchLabel = new Label
		{
			Text = "搜索 / 筛选",
			Location = new Point(18, 96),
			Size = new Size(96, 18),
			ForeColor = C_MUTED,
			BackColor = C_PANEL2,
			Font = font2,
			Visible = false
		};
		borderPanel.Controls.Add(lblSearchLabel);
		txtSearch = new TextBox
		{
			Location = new Point(18, 112),
			Size = new Size(240, 45),
			BackColor = C_BG,
			ForeColor = C_TEXT,
			BorderStyle = BorderStyle.FixedSingle,
			Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular, GraphicsUnit.Point)
		};
		UiTheme.StyleInput(txtSearch);
		borderPanel.Controls.Add(txtSearch);
		toolTip.SetToolTip(txtSearch, "搜索模块名、中文名、ID；快捷键 Ctrl+F");
		txtSearch.TextChanged += delegate
		{
			RefreshModuleList();
		};
		cmbView = new ComboBox
		{
			Location = new Point(266, 112),
			Size = new Size(126, 45),
			DropDownStyle = ComboBoxStyle.DropDownList,
			BackColor = C_BG,
			ForeColor = C_TEXT,
			FlatStyle = FlatStyle.Flat,
			Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular, GraphicsUnit.Point)
		};
		cmbView.Items.AddRange(new object[7] { "全部模块", "仅启用", "仅禁用", "仅异常", "官方模块", "社区模块", "创意工坊" });
		cmbView.SelectedIndex = 0;
		borderPanel.Controls.Add(cmbView);
		cmbView.SelectedIndexChanged += delegate
		{
			RefreshModuleList();
		};
		lblModLibraryLabel = new Label
		{
			Text = "Mod版本",
			Location = new Point(404, 96),
			Size = new Size(70, 18),
			ForeColor = C_MUTED,
			BackColor = C_PANEL2,
			Font = font2,
			Visible = false
		};
		borderPanel.Controls.Add(lblModLibraryLabel);
		cmbModLibrary = new ComboBox
		{
			Location = new Point(404, 112),
			Size = new Size(150, 45),
			DropDownStyle = ComboBoxStyle.DropDownList,
			BackColor = C_BG,
			ForeColor = C_BLUE,
			FlatStyle = FlatStyle.Flat,
			Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular, GraphicsUnit.Point)
		};
		borderPanel.Controls.Add(cmbModLibrary);
		cmbModLibrary.SelectedIndexChanged += delegate
		{
			OnModLibraryChanged();
		};
		lblPresetLabel = new Label
		{
			Text = "预设",
			Location = new Point(566, 96),
			Size = new Size(54, 18),
			ForeColor = C_MUTED,
			BackColor = C_PANEL2,
			Font = font2,
			Visible = false
		};
		borderPanel.Controls.Add(lblPresetLabel);
		cmbPreset = new ComboBox
		{
			Location = new Point(566, 112),
			Size = new Size(240, 45),
			DropDownStyle = ComboBoxStyle.DropDown,
			BackColor = C_BG,
			ForeColor = C_GOLD,
			FlatStyle = FlatStyle.Flat,
			Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular, GraphicsUnit.Point)
		};
		borderPanel.Controls.Add(cmbPreset);
		btnSavePreset = MakeButton("保存预设", 0, 0, 116, 56, font2);
		btnLoadPreset = MakeButton("载入预设", 0, 0, 116, 56, font2);
		btnDeletePreset = MakeButton("删除预设", 0, 0, 116, 56, font2);
		Control[] array2 = new Control[3] { btnSavePreset, btnLoadPreset, btnDeletePreset };
		foreach (Control control in array2)
		{
			control.Margin = new Padding(0);
			borderPanel.Controls.Add(control);
		}
		borderPanel.Resize += delegate
		{
			LayoutTopControls();
		};
		contentHost = new BorderPanel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL2,
			BorderColor = C_GOLD_DARK,
			Padding = new Padding(1),
			Margin = new Padding(0, 0, 0, 10)
		};
		tableLayoutPanel5.Controls.Add(contentHost, 0, 1);
		mainSplit = new SplitContainer
		{
			Dock = DockStyle.Fill,
			BorderStyle = BorderStyle.None,
			BackColor = C_PANEL2,
			FixedPanel = FixedPanel.Panel2,
			SplitterWidth = 6
		};
		contentHost.Controls.Add(mainSplit);
		mainSplit.Panel1.BackColor = C_PANEL2;
		mainSplit.Panel2.BackColor = C_PANEL;
		mainSplit.SplitterMoved += delegate
		{
			if (mainSplit.Width > 0)
			{
				detailPanelWidth = Math.Max(170, mainSplit.Width - mainSplit.SplitterDistance - mainSplit.SplitterWidth);
			}
			LayoutModuleColumns();
			SaveUiState();
		};
		mainSplit.SizeChanged += delegate
		{
			SetMainSplitDistance();
			LayoutModuleColumns();
		};
		mainSplit.Panel1.Resize += delegate
		{
			LayoutModuleColumns();
		};
		list = new FlickerFreeListView
		{
			Dock = DockStyle.Fill,
			View = View.Details,
			CheckBoxes = true,
			FullRowSelect = true,
			HideSelection = false,
			MultiSelect = false,
			AllowDrop = true,
			GridLines = false,
			BackColor = C_PANEL2,
			ForeColor = C_TEXT,
			BorderStyle = BorderStyle.None,
			HeaderStyle = ColumnHeaderStyle.Nonclickable,
			Margin = new Padding(0),
			Location = new Point(0, 0)
		};
		UiTheme.StyleListView(list);
		colStatus = list.Columns.Add("状态", 86);
		colModuleName = list.Columns.Add("模组名称", 320);
		colChineseName = list.Columns.Add("中文别名", 220);
		colType = list.Columns.Add("类型", 105);
		colVersion = list.Columns.Add("版本", 95);
		mainSplit.Panel1.Controls.Add(list);
		dragInsertLine = new Panel
		{
			Height = 3,
			BackColor = C_GOLD,
			Visible = false,
			Enabled = false
		};
		list.Controls.Add(dragInsertLine);
		dragInsertLine.BringToFront();
		list.ItemCheck += OnItemCheck;
		list.ItemDrag += delegate(object sender, ItemDragEventArgs e)
		{
			if (cmbView.SelectedIndex == 0)
			{
				dragging = true;
				dragInsertIndex = -1;
				dragInsertTargetId = null;
				dragInsertLine.Visible = false;
				list.DoDragDrop((ListViewItem)e.Item, DragDropEffects.Move);
				dragging = false;
				ClearDragInsertLine();
			}
		};
		list.DragEnter += delegate(object sender, DragEventArgs e)
		{
			if (e.Data.GetDataPresent(typeof(ListViewItem)) && cmbView.SelectedIndex == 0)
			{
				e.Effect = DragDropEffects.Move;
			}
			else
			{
				e.Effect = DragDropEffects.None;
			}
		};
		list.DragOver += OnDragOver;
		list.DragLeave += delegate
		{
			ClearDragInsertLine();
		};
		list.DragDrop += OnDragDrop;
		list.MouseDoubleClick += OnListDoubleClick;
		list.MouseDown += OnListMouseDown;
		ContextMenuStrip moduleMenu = new ContextMenuStrip
		{
			ShowImageMargin = false,
			RenderMode = ToolStripRenderMode.System,
			BackColor = C_PANEL2,
			ForeColor = C_TEXT
		};
		ToolStripMenuItem pinItem = new ToolStripMenuItem("置顶（未勾选也保留在顶部）");
		pinItem.Click += delegate
		{
			TogglePinSelectedModule();
		};
		moduleMenu.Items.Add(pinItem);
		moduleMenu.Opening += delegate
		{
			ListViewItem selected = (list.SelectedItems.Count == 1) ? list.SelectedItems[0] : null;
			string text = ((selected == null) ? null : (selected.Tag as string));
			if (string.IsNullOrEmpty(text))
			{
				pinItem.Enabled = false;
				pinItem.Text = "置顶（未勾选也保留在顶部）";
			}
			else if (IsBuiltInPinned(text))
			{
				pinItem.Enabled = false;
				pinItem.Text = "框架前置（固定置顶）";
			}
			else
			{
				pinItem.Enabled = true;
				pinItem.Text = (pinnedModules.Contains(text) ? "取消置顶" : "置顶（未勾选也保留在顶部）");
			}
		};
		list.ContextMenuStrip = moduleMenu;
		list.MouseUp += delegate
		{
			protectChineseNameClick = false;
		};
		list.MouseMove += OnListMouseMove;
		list.KeyDown += OnListKeyDown;
		list.SelectedIndexChanged += delegate
		{
			UpdateSelectedModuleDetails();
		};
		LayoutModuleColumns();
		TableLayoutPanel tableLayoutPanel6 = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL,
			ColumnCount = 1,
			RowCount = 2,
			Padding = new Padding(12, 12, 12, 12)
		};
		tableLayoutPanel6.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel6.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		tableLayoutPanel6.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		mainSplit.Panel2.Controls.Add(tableLayoutPanel6);
		Label control2 = new Label
		{
			Text = "当前选中模块",
			Dock = DockStyle.Fill,
			Height = 24,
			ForeColor = C_GOLD,
			BackColor = C_PANEL,
			Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold),
			Margin = new Padding(0, 0, 0, 8)
		};
		tableLayoutPanel6.Controls.Add(control2, 0, 0);
		Panel panel5 = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL,
			Padding = new Padding(0, 2, 0, 2),
			Margin = new Padding(0)
		};
		txtSelectedModule = new TextBox
		{
			Dock = DockStyle.Fill,
			Multiline = true,
			ReadOnly = true,
			ScrollBars = ScrollBars.Vertical,
			BorderStyle = BorderStyle.None,
			BackColor = C_PANEL,
			ForeColor = C_TEXT,
			Font = new Font("Microsoft YaHei UI", 10f),
			WordWrap = true,
			Text = "点击任意模块可在这里查看依赖、冲突、路径和说明。\r\n\r\n双击“中文别名”列可编辑，Ctrl+F 可快速搜索。"
		};
		panel5.Controls.Add(txtSelectedModule);
		tableLayoutPanel6.Controls.Add(panel5, 0, 1);
		BorderPanel borderPanel2 = new BorderPanel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL2,
			BorderColor = C_GOLD_DARK,
			Padding = new Padding(10),
			Margin = new Padding(0)
		};
		tableLayoutPanel5.Controls.Add(borderPanel2, 0, 2);
		TableLayoutPanel tableLayoutPanel7 = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			BackColor = C_PANEL2,
			Margin = new Padding(0),
			Padding = new Padding(0),
			ColumnCount = 2,
			RowCount = 1
		};
		tableLayoutPanel7.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel7.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210f));
		tableLayoutPanel7.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		borderPanel2.Controls.Add(tableLayoutPanel7);
		FlowLayoutPanel flowLayoutPanel2 = new FlowLayoutPanel
		{
			Dock = DockStyle.Fill,
			WrapContents = false,
			FlowDirection = FlowDirection.LeftToRight,
			BackColor = C_PANEL2,
			Margin = new Padding(0),
			Padding = new Padding(0)
		};
		tableLayoutPanel7.Controls.Add(flowLayoutPanel2, 0, 0);
		Button button6 = MakeButton("全部启用", 0, 0, 112, 58, font2);
		Button button7 = MakeButton("全部停用", 0, 0, 112, 58, font2);
		Button button8 = MakeButton("智能排序", 0, 0, 118, 58, font2);
		Button btnTranslate = MakeButton("补全中文", 0, 0, 122, 58, font2);
		btnTools = MakeButton("更多", 0, 0, 84, 58, font2);
		array2 = new Control[5] { button6, button7, button8, btnTranslate, btnTools };
		foreach (Control control3 in array2)
		{
			control3.Margin = new Padding(0, 7, 10, 0);
			flowLayoutPanel2.Controls.Add(control3);
		}
		btnLaunch = MakeButton("▶ 启动游戏", 0, 0, 196, 66, font4);
		btnLaunch.Dock = DockStyle.Fill;
		btnLaunch.Margin = new Padding(8, 0, 0, 0);
		UiTheme.StyleFlatButton(btnLaunch, primary: true);
		btnLaunch.Click += delegate
		{
			LaunchGame();
		};
		tableLayoutPanel7.Controls.Add(btnLaunch, 1, 0);
		button6.Click += delegate
		{
			SetAllEnabled(enabled: true);
		};
		button7.Click += delegate
		{
			SetAllEnabled(enabled: false);
		};
		button8.Click += delegate
		{
			IntelligentSort();
		};
		btnTranslate.Click += delegate
		{
			TranslateMissingNames(btnTranslate);
		};
		btnSavePreset.Click += delegate
		{
			SavePreset();
		};
		btnLoadPreset.Click += delegate
		{
			LoadPreset();
		};
		btnDeletePreset.Click += delegate
		{
			DeletePreset();
		};
		ContextMenuStrip toolsMenu = new ContextMenuStrip
		{
			ShowImageMargin = false,
			RenderMode = ToolStripRenderMode.System,
			BackColor = C_PANEL2,
			ForeColor = C_TEXT
		};
		toolsMenu.Items.Add("模块目录", null, delegate
		{
			OpenPath(Path.Combine(gameFolder, "Modules"));
		});
		toolsMenu.Items.Add("备份存档", null, delegate
		{
			BackupSaves();
		});
		toolsMenu.Items.Add("备份管理", null, delegate
		{
			ShowBackupManager();
		});
		toolsMenu.Items.Add(new ToolStripSeparator());
		toolsMenu.Items.Add("刷新模块", null, delegate
		{
			RefreshModules();
		});
		toolsMenu.Items.Add("诊断工具", null, delegate
		{
			ShowDiagnostics();
		});
		toolsMenu.Items.Add(new ToolStripSeparator());
		toolsMenu.Items.Add("打开日志目录", null, delegate
		{
			OpenPath(Core.LogsDir);
		});
		toolsMenu.Items.Add("打开备份目录", null, delegate
		{
			OpenPath(Core.BackupsDir);
		});
		toolsMenu.Items.Add(new ToolStripSeparator());
		toolsMenu.Items.Add("关于", null, delegate
		{
			ShowAbout();
		});
		btnTools.Click += delegate
		{
			toolsMenu.Show(btnTools, new Point(0, btnTools.Height));
		};
		StatusStrip statusStrip = new StatusStrip
		{
			Dock = DockStyle.Fill,
			SizingGrip = false,
			BackColor = C_PANEL,
			ForeColor = C_MUTED,
			Padding = new Padding(12, 0, 0, 0)
		};
		currentStatusLabel = new ToolStripStatusLabel("就绪")
		{
			ForeColor = C_GREEN,
			Spring = true,
			TextAlign = ContentAlignment.MiddleLeft
		};
		statusStrip.Items.Add(currentStatusLabel);
		tableLayoutPanel.Controls.Add(statusStrip, 0, 1);
		UpdateGameLabels();
		RefreshModLibraryList();
		RefreshPresetList();
		LayoutTopControls();
	}

	private Button MakeButton(string text, int x, int y, int width, int height, Font font)
	{
		Button obj = new Button
		{
			Text = text,
			Location = new Point(x, y),
			Size = new Size(width, height),
			Font = font
		};
		UiTheme.StyleFlatButton(obj, primary: false);
		return obj;
	}

	private CheckBox MakeOption(string text, bool isChecked)
	{
		return new CheckBox
		{
			Text = text,
			AutoSize = false,
			Dock = DockStyle.Fill,
			TextAlign = ContentAlignment.MiddleLeft,
			Checked = isChecked,
			ForeColor = C_TEXT,
			BackColor = C_PANEL,
			Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular),
			Margin = new Padding(0, 4, 0, 4),
			UseVisualStyleBackColor = false
		};
	}

	private void SetStatus(string text, Color color)
	{
		if (currentStatusLabel != null)
		{
			currentStatusLabel.Text = text;
			currentStatusLabel.ForeColor = color;
		}
	}

	private string SelectedModLibrarySelection()
	{
		if (cmbModLibrary == null)
		{
			if (!string.IsNullOrWhiteSpace(state.ModLibrarySelection))
			{
				return state.ModLibrarySelection;
			}
			return "auto";
		}
		if (!(cmbModLibrary.SelectedItem is ModLibraryChoice modLibraryChoice))
		{
			if (!string.IsNullOrWhiteSpace(state.ModLibrarySelection))
			{
				return state.ModLibrarySelection;
			}
			return "auto";
		}
		return modLibraryChoice.Value ?? "";
	}

	private bool SameModLibrarySelection(string a, string b)
	{
		return string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
	}

	private string ActiveModLibraryText()
	{
		string text = Core.ResolveModLibrarySelection(gameFolder, (state == null) ? "auto" : state.ModLibrarySelection);
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		return "传统模式";
	}

	private string ActivePresetGameVersion()
	{
		return Core.GetGameVersion(gameFolder);
	}

	private string ActivePresetModLibrary()
	{
		string text = SelectedModLibrarySelection();
		return Core.ResolveModLibrarySelection(gameFolder, string.IsNullOrWhiteSpace(text) ? "auto" : text);
	}

	private string ActivePresetScopeText()
	{
		string text = ActivePresetModLibrary();
		return ActivePresetGameVersion() + " / " + (string.IsNullOrEmpty(text) ? "传统模式" : text);
	}

	private void RefreshModLibraryList()
	{
		if (cmbModLibrary == null)
		{
			return;
		}
		string b = (string.IsNullOrWhiteSpace(state.ModLibrarySelection) ? "auto" : state.ModLibrarySelection);
		List<string> list = Core.DiscoverModLibraries(gameFolder);
		string text = Core.ResolveModLibrarySelection(gameFolder, "auto");
		suppressModLibraryEvents = true;
		try
		{
			cmbModLibrary.Items.Clear();
			cmbModLibrary.Items.Add(new ModLibraryChoice
			{
				Value = "auto",
				Text = (string.IsNullOrEmpty(text) ? "自动（传统）" : ("自动（" + text + "）"))
			});
			cmbModLibrary.Items.Add(new ModLibraryChoice
			{
				Value = "traditional",
				Text = "传统模式"
			});
			foreach (string item in list)
			{
				cmbModLibrary.Items.Add(new ModLibraryChoice
				{
					Value = item,
					Text = item
				});
			}
			ModLibraryChoice modLibraryChoice = null;
			foreach (object item2 in cmbModLibrary.Items)
			{
				if (item2 is ModLibraryChoice modLibraryChoice2 && SameModLibrarySelection(modLibraryChoice2.Value, b))
				{
					modLibraryChoice = modLibraryChoice2;
					break;
				}
			}
			if (modLibraryChoice == null && cmbModLibrary.Items.Count > 0)
			{
				modLibraryChoice = cmbModLibrary.Items[0] as ModLibraryChoice;
			}
			if (modLibraryChoice != null)
			{
				cmbModLibrary.SelectedItem = modLibraryChoice;
			}
			state.ModLibrarySelection = ((modLibraryChoice == null) ? "auto" : modLibraryChoice.Value);
		}
		finally
		{
			suppressModLibraryEvents = false;
		}
		if (toolTip != null)
		{
			toolTip.SetToolTip(cmbModLibrary, "自动会匹配当前游戏版本；传统模式扫描根目录 Mod 和创意工坊。版本库模式扫描官方根模块 + 版本库 + 根目录 Mod + 创意工坊。当前：" + ActiveModLibraryText());
		}
	}

	private void OnModLibraryChanged()
	{
		if (!suppressModLibraryEvents && cmbModLibrary != null && state != null)
		{
			string text = SelectedModLibrarySelection();
			if (!SameModLibrarySelection(text, state.ModLibrarySelection))
			{
				state.ModLibrarySelection = text;
				SaveUiState();
				RefreshModules();
				RefreshPresetList();
				SetStatus("已切换 Mod 版本：" + ActiveModLibraryText() + " · 模块 " + modules.Count + " 个", C_GREEN);
			}
		}
	}

	private void UpdateGameLabels()
	{
		string gameVersion = Core.GetGameVersion(gameFolder);
		if (lblGame != null)
		{
			lblGame.Text = "游戏 " + gameVersion + " · Mod库 " + ActiveModLibraryText();
			if (toolTip != null)
			{
				toolTip.SetToolTip(lblGame, gameFolder);
			}
		}
		if (lblGameVersion != null)
		{
			lblGameVersion.Text = gameVersion;
		}
	}

	private string ShortPath(string path, int maxChars)
	{
		if (string.IsNullOrWhiteSpace(path) || path.Length <= maxChars)
		{
			return path ?? "";
		}
		string text = Path.GetPathRoot(path) ?? "";
		string fileName = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
		string text2 = text + "…\\" + fileName;
		if (text2.Length <= maxChars)
		{
			return text2;
		}
		return "…" + path.Substring(Math.Max(0, path.Length - maxChars + 1));
	}

	private void LayoutTopControls()
	{
		if (txtSearch == null || cmbView == null || cmbModLibrary == null || cmbPreset == null)
		{
			return;
		}
		Control control = txtSearch.Parent;
		if (control == null)
		{
			return;
		}
		int num = 18;
		int num2 = 18;
		int num3 = Math.Max(320, control.ClientSize.Width - num - num2);
		if (lblVersion != null)
		{
			lblVersion.Visible = false;
		}
		if (lblGame != null)
		{
			lblGame.Visible = false;
		}
		if (lblSummary != null)
		{
			lblSummary.Visible = false;
		}
		int num4 = 56;
		int num5 = 18;
		int num6 = num5 + num4 + 12;
		int num7 = 8;
		int num8 = 116;
		int num9 = ((btnSavePreset != null) ? 1 : 0) + ((btnLoadPreset != null) ? 1 : 0) + ((btnDeletePreset != null) ? 1 : 0);
		int num10 = num9 * num8 + Math.Max(0, num9 - 1) * num7;
		int num11 = ((num3 < 760) ? 112 : 128);
		int num12 = ((num3 < 760) ? 138 : 178);
		int num13 = Math.Min(260, Math.Max(150, num3 - num11 - num12 - num10 - num7 * 4));
		int num14 = num11 + num12 + num13 + num10 + num7 * 4;
		if (num14 > num3)
		{
			int num15 = num14 - num3;
			int num16 = Math.Min(num15, Math.Max(0, num13 - 118));
			num13 -= num16;
			num15 -= num16;
			if (num15 > 0)
			{
				int num17 = Math.Min(num15, Math.Max(0, num12 - 122));
				num12 -= num17;
				num15 -= num17;
			}
			if (num15 > 0)
			{
				num11 = Math.Max(104, num11 - num15);
			}
		}
		if (lblSearchLabel != null)
		{
			lblSearchLabel.Visible = false;
		}
		if (lblModLibraryLabel != null)
		{
			lblModLibraryLabel.Visible = false;
		}
		if (lblPresetLabel != null)
		{
			lblPresetLabel.Visible = false;
		}
		int num18 = num6 - 10;
		int num19 = num4 + 10;
		int num20 = num6 - 10;
		txtSearch.SetBounds(num, num5, num3, num4);
		cmbView.SetBounds(num, num18, num11, num19);
		cmbModLibrary.SetBounds(cmbView.Right + num7, num18, num12, num19);
		cmbPreset.SetBounds(cmbModLibrary.Right + num7, num18, num13, num19);
		int num21 = cmbPreset.Right + num7;
		if (btnSavePreset != null)
		{
			btnSavePreset.SetBounds(num21, num20, num8, num4);
			num21 = btnSavePreset.Right + num7;
		}
		if (btnLoadPreset != null)
		{
			btnLoadPreset.SetBounds(num21, num20, num8, num4);
			num21 = btnLoadPreset.Right + num7;
		}
		if (btnDeletePreset != null)
		{
			btnDeletePreset.SetBounds(num21, num20, num8, num4);
		}
	}

	private void LayoutModuleColumns()
	{
		if (list == null || mainSplit == null || mainSplit.Panel1 == null)
		{
			return;
		}
		int num = Math.Max(220, mainSplit.Panel1.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 2);
		int num2 = 96;
		int num3 = 112;
		int num4 = 116;
		int num5 = num - num2 - num3 - num4;
		if (num5 < 380)
		{
			num3 = 100;
			num4 = 100;
			num5 = num - num2 - num3 - num4;
		}
		int num6 = Math.Max(220, (int)((double)num5 * 0.52));
		int num7 = Math.Max(160, num5 - num6);
		int num8 = num - num2 - num3 - num4 - num6 - num7;
		if (num8 > 0)
		{
			num7 += num8;
		}
		if (num6 + num7 + num2 + num3 + num4 > num)
		{
			int num9 = num6 + num7 + num2 + num3 + num4 - num;
			int num10 = Math.Min(num9, Math.Max(0, num7 - 150));
			num7 -= num10;
			num9 -= num10;
			int num11 = Math.Min(num9, Math.Max(0, num6 - 190));
			num6 -= num11;
			num9 -= num11;
			if (num9 > 0)
			{
				num4 = Math.Max(88, num4 - num9);
			}
		}
		colStatus.Width = num2;
		colModuleName.Width = num6;
		colChineseName.Width = num7;
		colType.Width = num3;
		colVersion.Width = Math.Max(80, num - num2 - num6 - num7 - num3);
		if (txtSelectedModule != null)
		{
			txtSelectedModule.WordWrap = true;
			txtSelectedModule.ScrollBars = ScrollBars.Vertical;
		}
	}

	private void LayoutMainArea()
	{
		if (contentHost != null)
		{
			SetMainSplitDistance();
		}
	}

	private void ApplyMainSplitSizing()
	{
		if (mainSplit == null || !mainSplit.IsHandleCreated || mainSplit.Width <= 0)
		{
			return;
		}
		try
		{
			if (mainSplit.Panel1MinSize != 520)
			{
				mainSplit.Panel1MinSize = 520;
			}
			if (mainSplit.Panel2MinSize != 170)
			{
				mainSplit.Panel2MinSize = 170;
			}
			if (mainSplit.FixedPanel != FixedPanel.Panel2)
			{
				mainSplit.FixedPanel = FixedPanel.Panel2;
			}
			if (mainSplit.SplitterWidth != 6)
			{
				mainSplit.SplitterWidth = 6;
			}
		}
		catch (ArgumentException)
		{
			return;
		}
		SetMainSplitDistance();
	}

	private void SetMainSplitDistance()
	{
		if (mainSplit == null || !mainSplit.IsHandleCreated || mainSplit.Width <= 0 || mainSplit.Panel1MinSize <= 0 || mainSplit.Panel2MinSize <= 0)
		{
			return;
		}
		int panel1MinSize = mainSplit.Panel1MinSize;
		int num = mainSplit.Width - mainSplit.Panel2MinSize - mainSplit.SplitterWidth;
		if (num < panel1MinSize)
		{
			return;
		}
		int splitterDistance = Math.Max(panel1MinSize, Math.Min(num, mainSplit.Width - detailPanelWidth - mainSplit.SplitterWidth));
		try
		{
			mainSplit.SplitterDistance = splitterDistance;
		}
		catch (ArgumentException)
		{
		}
	}

	private void LoadInitialConfiguration()
	{
		currentOrder = (from id in Core.ReadLauncherOrder()
			where modules.Any((ModuleInfo m) => m.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
			select id).ToList();
		foreach (ModuleInfo module in modules)
		{
			if (!currentOrder.Contains(module.Id, StringComparer.OrdinalIgnoreCase))
			{
				currentOrder.Add(module.Id);
			}
		}
		currentOrder = Core.BuildDependencyAwareOrder(modules, currentOrder);
		currentEnabled = Core.ReadLauncherSelected();
		if (!string.IsNullOrEmpty(state.ActivePreset) && Core.FindPresetPath(state.ActivePreset, ActivePresetGameVersion(), ActivePresetModLibrary()) != null)
		{
			ApplyPreset(state.ActivePreset, reportStatus: false);
		}
		else
		{
			RefreshModuleList();
		}
	}

	private void RefreshModules()
	{
		List<string> source = new List<string>(currentOrder);
		HashSet<string> source2 = new HashSet<string>(currentEnabled, StringComparer.OrdinalIgnoreCase);
		RefreshModLibraryList();
		LoadModules();
		currentOrder = source.Where((string id) => modules.Any((ModuleInfo m) => m.Id.Equals(id, StringComparison.OrdinalIgnoreCase))).ToList();
		foreach (ModuleInfo module in modules)
		{
			if (!currentOrder.Contains(module.Id, StringComparer.OrdinalIgnoreCase))
			{
				currentOrder.Add(module.Id);
			}
		}
		currentOrder = Core.BuildDependencyAwareOrder(modules, currentOrder);
		currentEnabled = new HashSet<string>(source2.Where((string id) => modules.Any((ModuleInfo m) => m.Id.Equals(id, StringComparison.OrdinalIgnoreCase))), StringComparer.OrdinalIgnoreCase);
		UpdateGameLabels();
		LayoutMainArea();
		RefreshPresetList();
		RefreshModuleList();
		SetStatus("已刷新模块：" + modules.Count + " 个 · Mod版本 " + ActiveModLibraryText(), C_GREEN);
	}

	private void ChooseGameFolder()
	{
		using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
		folderBrowserDialog.Description = "请选择 Bannerlord 游戏目录";
		folderBrowserDialog.SelectedPath = gameFolder;
		if (folderBrowserDialog.ShowDialog(this) == DialogResult.OK)
		{
			if (!Core.IsGameFolder(folderBrowserDialog.SelectedPath))
			{
				MessageBox.Show(this, "所选目录中没有找到 bin\\Win64_Shipping_Client\\Bannerlord.exe。", "目录无效", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				return;
			}
			gameFolder = folderBrowserDialog.SelectedPath;
			state.GameFolder = gameFolder;
			RefreshModLibraryList();
			RefreshModules();
		}
	}

	private void RefreshPresetList()
	{
		string value = ((cmbPreset == null) ? state.ActivePreset : cmbPreset.Text);
		cmbPreset.Items.Clear();
		foreach (string item in Core.ListPresetNames(ActivePresetGameVersion(), ActivePresetModLibrary()))
		{
			cmbPreset.Items.Add(item);
		}
		if (!string.IsNullOrEmpty(state.ActivePreset) && cmbPreset.Items.Contains(state.ActivePreset))
		{
			cmbPreset.SelectedItem = state.ActivePreset;
			return;
		}
		if (!string.IsNullOrEmpty(value) && cmbPreset.Items.Contains(value))
		{
			cmbPreset.Text = value;
			return;
		}
		if (cmbPreset.Focused && !string.IsNullOrWhiteSpace(value))
		{
			cmbPreset.Text = value;
			return;
		}
		cmbPreset.Text = "";
		state.ActivePreset = "";
	}

	private void SavePreset()
	{
		string text = (cmbPreset.Text ?? "").Trim();
		if (text.Length == 0)
		{
			SetStatus("请先输入预设名称", C_YELLOW);
			cmbPreset.Focus();
			return;
		}
		try
		{
			Core.WritePreset(text, currentOrder, currentEnabled, modules, ActivePresetGameVersion(), ActivePresetModLibrary());
			state.ActivePreset = text;
			SaveUiState();
			RefreshPresetList();
			cmbPreset.Text = text;
			SetStatus("已保存预设：" + text + " · " + ActivePresetScopeText(), C_GREEN);
		}
		catch (Exception ex)
		{
			Core.Log("error.log", ex.ToString());
			SetStatus("保存预设失败：" + ex.Message, C_RED);
		}
	}

	private void LoadPreset()
	{
		string text = ((cmbPreset.SelectedItem == null) ? cmbPreset.Text : cmbPreset.SelectedItem.ToString()).Trim();
		if (text.Length == 0)
		{
			SetStatus("请选择或输入预设名称", C_YELLOW);
		}
		else if (ApplyPreset(text, reportStatus: true))
		{
			state.ActivePreset = text;
			SaveUiState();
			SetStatus("已载入预设：" + text + " · " + ActivePresetScopeText(), C_GREEN);
		}
	}

	private bool ApplyPreset(string name, bool reportStatus)
	{
		string text = Core.FindPresetPath(name, ActivePresetGameVersion(), ActivePresetModLibrary());
		if (text == null)
		{
			if (reportStatus)
			{
				SetStatus("当前版本没有这个预设：" + name + " · " + ActivePresetScopeText(), C_RED);
			}
			return false;
		}
		try
		{
			Preset preset = Core.ReadPreset(text);
			List<string> list = new List<string>();
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (PresetEntry entry in preset.Entries)
			{
				List<ModuleInfo> source = modules;
				Func<ModuleInfo, bool> predicate = (ModuleInfo m) => m.Id.Equals(entry.Id, StringComparison.OrdinalIgnoreCase);
				if (source.Any(predicate))
				{
					if (!list.Contains(entry.Id, StringComparer.OrdinalIgnoreCase))
					{
						list.Add(entry.Id);
					}
					if (entry.Enabled)
					{
						hashSet.Add(entry.Id);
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
			currentOrder = Core.BuildDependencyAwareOrder(modules, list);
			currentEnabled = hashSet;
			RefreshModuleList();
			return true;
		}
		catch (Exception ex)
		{
			SetStatus("载入预设失败：" + ex.Message, C_RED);
			return false;
		}
	}

	private void DeletePreset()
	{
		string text = ((cmbPreset.SelectedItem == null) ? cmbPreset.Text.Trim() : cmbPreset.SelectedItem.ToString());
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		try
		{
			Core.DeletePreset(text, ActivePresetGameVersion(), ActivePresetModLibrary());
			if (string.Equals(state.ActivePreset, text, StringComparison.OrdinalIgnoreCase))
			{
				state.ActivePreset = "";
			}
			RefreshPresetList();
			SaveUiState();
			SetStatus("已删除预设：" + text, C_GREEN);
		}
		catch (Exception ex)
		{
			SetStatus("删除失败：" + ex.Message, C_RED);
		}
	}

	private bool MatchesFilter(ModuleInfo module, DiagnosticReport report)
	{
		string text = (txtSearch.Text ?? "").Trim().ToLowerInvariant();
		if (text.Length > 0 && !(module.Id + " " + module.DisplayName + " " + module.ChineseName + " " + module.Version + " " + module.Category + " " + module.WorkshopId).ToLowerInvariant().Contains(text))
		{
			return false;
		}
		int selectedIndex = cmbView.SelectedIndex;
		if (selectedIndex == 1 && !currentEnabled.Contains(module.Id))
		{
			return false;
		}
		if (selectedIndex == 2 && currentEnabled.Contains(module.Id))
		{
			return false;
		}
		if (selectedIndex == 3 && !IsModuleProblem(module, report))
		{
			return false;
		}
		if (selectedIndex == 4 && !module.IsOfficial)
		{
			return false;
		}
		if (selectedIndex == 5 && (module.IsOfficial || module.IsWorkshop))
		{
			return false;
		}
		if (selectedIndex == 6 && !module.IsWorkshop)
		{
			return false;
		}
		return true;
	}

	private bool IsModuleProblem(ModuleInfo module, DiagnosticReport report)
	{
		if (!module.IsValid || module.IsDuplicate || module.MissingBinaries.Count > 0)
		{
			return true;
		}
		foreach (DiagnosticIssue issue in report.Issues)
		{
			if (!string.IsNullOrEmpty(issue.ModuleId) && issue.ModuleId.IndexOf(module.Id, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	private string ModuleStatus(ModuleInfo module, DiagnosticReport report)
	{
		if (!module.IsValid)
		{
			return "XML错误";
		}
		if (module.IsDuplicate)
		{
			return "ID重复";
		}
		if (module.MissingBinaries.Count > 0)
		{
			return "DLL缺失";
		}
		if (currentEnabled.Contains(module.Id))
		{
			foreach (DiagnosticIssue issue in report.Issues)
			{
				if (issue.ModuleId.IndexOf(module.Id, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					if (issue.Code == "INCOMPATIBLE")
					{
						return "冲突";
					}
					if (issue.Code == "MISSING_DEPENDENCY" || issue.Code == "DISABLED_DEPENDENCY" || issue.Code == "INVALID_DEPENDENCY")
					{
						return "缺依赖";
					}
					if (issue.Code == "LOAD_ORDER_CYCLE")
					{
						return "循环";
					}
				}
			}
			return "已启用";
		}
		return "已禁用";
	}

	private void RefreshModuleList()
	{
		if (this.list == null)
		{
			return;
		}
		string topId = ((this.list.TopItem == null) ? null : (this.list.TopItem.Tag as string));
		int num = ((this.list.TopItem == null) ? (-1) : this.list.TopItem.Index);
		string selectedId = ((this.list.SelectedItems.Count == 1) ? (this.list.SelectedItems[0].Tag as string) : null);
		DiagnosticReport report = Core.ValidateConfiguration(currentOrder, currentEnabled, modules);
		List<string> list = currentOrder.Where((string id) => modules.Any((ModuleInfo m) => m.Id.Equals(id, StringComparison.OrdinalIgnoreCase))).ToList();
		foreach (ModuleInfo module in modules)
		{
			if (!list.Contains(module.Id, StringComparer.OrdinalIgnoreCase))
			{
				list.Add(module.Id);
			}
		}
		suppressChecks = true;
		this.list.BeginUpdate();
		try
		{
			this.list.Items.Clear();
			foreach (string id2 in list)
			{
				List<ModuleInfo> source = modules;
				Func<ModuleInfo, bool> predicate = (ModuleInfo m) => m.Id.Equals(id2, StringComparison.OrdinalIgnoreCase);
				ModuleInfo moduleInfo = source.FirstOrDefault(predicate);
				if (moduleInfo != null && MatchesFilter(moduleInfo, report))
				{
					string status = ModuleStatus(moduleInfo, report);
					ListViewItem listViewItem = new ListViewItem(CompactModuleStatus(status));
					listViewItem.SubItems.Add(moduleInfo.DisplayName);
					listViewItem.SubItems.Add(moduleInfo.ChineseName);
					listViewItem.SubItems.Add(moduleInfo.Category);
					listViewItem.SubItems.Add(moduleInfo.Version);
					listViewItem.Tag = moduleInfo.Id;
					listViewItem.Checked = currentEnabled.Contains(moduleInfo.Id);
					listViewItem.ForeColor = ModuleForeColor(moduleInfo, status);
					this.list.Items.Add(listViewItem);
				}
			}
		}
		finally
		{
			this.list.EndUpdate();
			suppressChecks = false;
		}
		if (!string.IsNullOrEmpty(selectedId))
		{
			ListViewItem listViewItem2 = this.list.Items.Cast<ListViewItem>().FirstOrDefault((ListViewItem x) => string.Equals(x.Tag as string, selectedId, StringComparison.OrdinalIgnoreCase));
			if (listViewItem2 != null)
			{
				listViewItem2.Selected = true;
				listViewItem2.Focused = true;
			}
		}
		ListViewItem listViewItem3 = ((!string.IsNullOrEmpty(topId)) ? this.list.Items.Cast<ListViewItem>().FirstOrDefault((ListViewItem x) => string.Equals(x.Tag as string, topId, StringComparison.OrdinalIgnoreCase)) : null);
		if (listViewItem3 == null && num >= 0 && this.list.Items.Count > 0)
		{
			listViewItem3 = this.list.Items[Math.Min(num, this.list.Items.Count - 1)];
		}
		if (listViewItem3 != null)
		{
			try
			{
				this.list.TopItem = listViewItem3;
			}
			catch (ArgumentException)
			{
			}
		}
		UpdateSummary(report);
		UpdateSelectedModuleDetails(report);
	}

	private Color ModuleForeColor(ModuleInfo module, string status)
	{
		switch (status)
		{
		case "缺依赖":
		case "循环":
			return C_YELLOW;
		default:
			if (!module.IsOfficial)
			{
				return C_TEXT;
			}
			return C_MUTED;
		case "XML错误":
		case "ID重复":
		case "DLL缺失":
		case "冲突":
			return C_RED;
		}
	}

	private string CompactModuleStatus(string status)
	{
		if (string.Equals(status, "就绪", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "已启用", StringComparison.OrdinalIgnoreCase))
		{
			return "";
		}
		if (string.Equals(status, "未启用", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "已禁用", StringComparison.OrdinalIgnoreCase))
		{
			return "";
		}
		return status;
	}

	private ModuleInfo FindModuleById(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return null;
		}
		return modules.FirstOrDefault((ModuleInfo m) => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));
	}

	private ListViewItem FindModuleItem(string id)
	{
		if (list == null || string.IsNullOrEmpty(id))
		{
			return null;
		}
		foreach (ListViewItem item in list.Items)
		{
			if (string.Equals(item.Tag as string, id, StringComparison.OrdinalIgnoreCase))
			{
				return item;
			}
		}
		return null;
	}

	private void UpdateModuleListItem(ListViewItem item, DiagnosticReport report, bool syncChecked)
	{
		if (item == null)
		{
			return;
		}
		ModuleInfo moduleInfo = FindModuleById(item.Tag as string);
		if (moduleInfo == null)
		{
			return;
		}
		if (item.SubItems.Count > 1)
		{
			item.SubItems[1].Text = moduleInfo.DisplayName;
		}
		if (item.SubItems.Count > 2)
		{
			item.SubItems[2].Text = moduleInfo.ChineseName;
		}
		if (item.SubItems.Count > 3)
		{
			item.SubItems[3].Text = moduleInfo.Category;
		}
		if (item.SubItems.Count > 4)
		{
			item.SubItems[4].Text = moduleInfo.Version;
		}
		string status = ModuleStatus(moduleInfo, report);
		item.Text = CompactModuleStatus(status);
		item.ForeColor = ModuleForeColor(moduleInfo, status);
		if (syncChecked)
		{
			bool flag = currentEnabled.Contains(moduleInfo.Id);
			if (item.Checked != flag)
			{
				item.Checked = flag;
			}
		}
		try
		{
			list.Invalidate(item.Bounds);
		}
		catch
		{
		}
	}

	private List<string> ExpandAffectedModuleIds(IEnumerable<string> ids)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (ids != null)
		{
			foreach (string id in ids)
			{
				if (string.IsNullOrEmpty(id) || !hashSet.Add(id))
				{
					continue;
				}
				foreach (string item in Core.GetDependencyClosure(id, modules))
				{
					hashSet.Add(item);
				}
				foreach (string item2 in Core.GetDependentClosure(id, modules))
				{
					hashSet.Add(item2);
				}
			}
		}
		return hashSet.ToList();
	}

	private void RefreshModuleRows(IEnumerable<string> ids)
	{
		if (list == null)
		{
			return;
		}
		DiagnosticReport report = Core.ValidateConfiguration(currentOrder, currentEnabled, modules);
		suppressChecks = true;
		try
		{
			foreach (string item in ExpandAffectedModuleIds(ids))
			{
				UpdateModuleListItem(FindModuleItem(item), report, syncChecked: true);
			}
		}
		finally
		{
			suppressChecks = false;
		}
		UpdateSummary(report);
		UpdateSelectedModuleDetails(report);
	}

	private void UpdateModuleAliasRow(string id)
	{
		ListViewItem listViewItem = FindModuleItem(id);
		if (listViewItem == null)
		{
			return;
		}
		ModuleInfo moduleInfo = FindModuleById(id);
		if (moduleInfo != null)
		{
			if (listViewItem.SubItems.Count > 2)
			{
				listViewItem.SubItems[2].Text = moduleInfo.ChineseName;
			}
			try
			{
				list.Invalidate(listViewItem.Bounds);
			}
			catch
			{
			}
			if (listViewItem.Selected)
			{
				UpdateSelectedModuleDetails();
			}
		}
	}

	private void RefreshVisibleModulePresentation()
	{
		if (list == null)
		{
			return;
		}
		DiagnosticReport report = Core.ValidateConfiguration(currentOrder, currentEnabled, modules);
		suppressChecks = true;
		try
		{
			foreach (ListViewItem item in list.Items)
			{
				UpdateModuleListItem(item, report, syncChecked: true);
			}
		}
		finally
		{
			suppressChecks = false;
		}
		UpdateSummary(report);
		UpdateSelectedModuleDetails(report);
	}

	private void RefreshAfterCheckChange(IEnumerable<string> ids)
	{
		if (cmbView != null && cmbView.SelectedIndex != 0)
		{
			RefreshModuleList();
		}
		else
		{
			RefreshModuleRows(ids);
		}
	}

	private void UpdateSummary()
	{
		if (lblSummary != null)
		{
			UpdateSummary(Core.ValidateConfiguration(currentOrder, currentEnabled, modules));
		}
	}

	private void UpdateSummary(DiagnosticReport report)
	{
		int num = modules.Count((ModuleInfo m) => m.IsOfficial);
		int num2 = modules.Count((ModuleInfo m) => m.IsWorkshop);
		int num3 = modules.Count((ModuleInfo m) => m.IsVersionLibrary);
		int num4 = modules.Count((ModuleInfo m) => !m.IsOfficial && !m.IsWorkshop && !m.IsVersionLibrary);
		string text = ((report.ErrorCount > 0) ? (" · 错误 " + report.ErrorCount) : ((report.WarningCount > 0) ? (" · 警告 " + report.WarningCount) : " · 正常"));
		string text2 = ((num3 > 0) ? (" / 库 " + num3) : "");
		lblSummary.Text = "模块 " + modules.Count + "（官 " + num + " / 社 " + num4 + " / 坊 " + num2 + text2 + "） · 启用 " + currentEnabled.Count + text;
		lblSummary.ForeColor = ((report.ErrorCount > 0) ? C_RED : ((report.WarningCount > 0) ? C_YELLOW : C_MUTED));
	}

	private void UpdateSelectedModuleDetails()
	{
		UpdateSelectedModuleDetails(Core.ValidateConfiguration(currentOrder, currentEnabled, modules));
	}

	private void UpdateSelectedModuleDetails(DiagnosticReport report)
	{
		if (txtSelectedModule == null)
		{
			return;
		}
		ModuleInfo moduleInfo = null;
		if (list != null && list.SelectedItems.Count == 1)
		{
			string id = (string)list.SelectedItems[0].Tag;
			moduleInfo = modules.FirstOrDefault((ModuleInfo m) => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));
		}
		if (moduleInfo == null)
		{
			txtSelectedModule.Text = "未选中模块。\r\n\r\n提示：点击任意模块可查看依赖、冲突、程序集和描述。\r\n双击模块可直接编辑中文名，Ctrl+F 可快速搜索。";
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(moduleInfo.DisplayName);
		if (!string.IsNullOrWhiteSpace(moduleInfo.ChineseName) && !string.Equals(moduleInfo.ChineseName, moduleInfo.DisplayName, StringComparison.OrdinalIgnoreCase))
		{
			stringBuilder.AppendLine("中文：" + moduleInfo.ChineseName);
		}
		stringBuilder.AppendLine("ID：" + moduleInfo.Id);
		stringBuilder.AppendLine("状态：" + ModuleStatus(moduleInfo, report));
		stringBuilder.AppendLine("类型：" + moduleInfo.Category + (moduleInfo.IsOfficial ? " · 官方内置" : (moduleInfo.IsWorkshop ? " · Steam 创意工坊" : (moduleInfo.IsVersionLibrary ? (" · 版本库 " + moduleInfo.LibraryVersion) : " · 本地社区"))));
		if (moduleInfo.IsWorkshop && !string.IsNullOrWhiteSpace(moduleInfo.WorkshopId))
		{
			stringBuilder.AppendLine("工坊 ID：" + moduleInfo.WorkshopId);
		}
		if (!string.IsNullOrWhiteSpace(moduleInfo.Version))
		{
			stringBuilder.AppendLine("版本：" + moduleInfo.Version);
		}
		stringBuilder.AppendLine("路径：" + moduleInfo.FolderPath);
		stringBuilder.AppendLine("依赖：" + ((moduleInfo.Dependencies.Count == 0) ? "无" : string.Join("、", moduleInfo.Dependencies.ToArray())));
		if (moduleInfo.LoadAfter.Count > 0)
		{
			stringBuilder.AppendLine("后载：" + string.Join("、", moduleInfo.LoadAfter.ToArray()));
		}
		if (moduleInfo.IncompatibleModules.Count > 0)
		{
			stringBuilder.AppendLine("互斥：" + string.Join("、", moduleInfo.IncompatibleModules.ToArray()));
		}
		if (moduleInfo.DeclaredBinaries.Count > 0)
		{
			stringBuilder.AppendLine("声明 DLL：" + string.Join("、", moduleInfo.DeclaredBinaries.ToArray()));
		}
		if (moduleInfo.MissingBinaries.Count > 0)
		{
			stringBuilder.AppendLine("缺少 DLL：" + string.Join("、", moduleInfo.MissingBinaries.ToArray()));
		}
		if (!string.IsNullOrWhiteSpace(moduleInfo.Url))
		{
			stringBuilder.AppendLine("链接：" + moduleInfo.Url);
		}
		if (!string.IsNullOrWhiteSpace(moduleInfo.ParseError))
		{
			stringBuilder.AppendLine();
			stringBuilder.AppendLine("解析错误：" + moduleInfo.ParseError);
		}
		if (!string.IsNullOrWhiteSpace(moduleInfo.Description))
		{
			string text = Core.StripLocalizationToken(moduleInfo.Description).Trim();
			if (text.Length > 260)
			{
				text = text.Substring(0, 260).TrimEnd() + "…";
			}
			stringBuilder.AppendLine();
			stringBuilder.AppendLine(text);
		}
		txtSelectedModule.Text = stringBuilder.ToString().Trim();
	}

	private void OnItemCheck(object sender, ItemCheckEventArgs e)
	{
		if (suppressChecks || protectChineseNameClick || e.Index < 0 || e.Index >= list.Items.Count)
		{
			if (protectChineseNameClick)
			{
				e.NewValue = e.CurrentValue;
			}
			return;
		}
		string id = list.Items[e.Index].Tag as string;
		if (string.IsNullOrEmpty(id) || e.NewValue == e.CurrentValue)
		{
			return;
		}
		if (e.NewValue == CheckState.Unchecked)
		{
			List<string> dependents = (from x in Core.GetDependentClosure(id, modules)
				where currentEnabled.Contains(x)
				select x).ToList();
			currentEnabled.Remove(id);
			foreach (string item in dependents)
			{
				currentEnabled.Remove(item);
			}
			try
			{
				BeginInvoke((MethodInvoker)delegate
				{
					suppressChecks = true;
					try
					{
						foreach (ListViewItem item2 in this.list.Items)
						{
							if (dependents.Contains(item2.Tag as string, StringComparer.OrdinalIgnoreCase))
							{
								item2.Checked = false;
							}
						}
					}
					finally
					{
						suppressChecks = false;
					}
					List<string> list = new List<string>();
					list.Add(id);
					list.AddRange(dependents);
					RefreshAfterCheckChange(list);
				});
			}
			catch (InvalidOperationException)
			{
			}
			SetStatus((dependents.Count == 0) ? ("已禁用：" + id) : ("已禁用：" + id + "（并同步禁用 " + dependents.Count + " 个依赖模块）"), C_YELLOW);
			return;
		}
		currentEnabled.Add(id);
		List<string> autoEnabled = new List<string>();
		if (chkAutoDeps != null && chkAutoDeps.Checked)
		{
			foreach (string item3 in Core.GetDependencyClosure(id, modules))
			{
				if (currentEnabled.Add(item3))
				{
					autoEnabled.Add(item3);
				}
			}
		}
		try
		{
			BeginInvoke((MethodInvoker)delegate
			{
				suppressChecks = true;
				try
				{
					foreach (string item4 in autoEnabled)
					{
						ListViewItem listViewItem2 = FindModuleItem(item4);
						if (listViewItem2 != null)
						{
							listViewItem2.Checked = true;
						}
					}
				}
				finally
				{
					suppressChecks = false;
				}
				List<string> list2 = new List<string>();
				list2.Add(id);
				list2.AddRange(autoEnabled);
				RefreshAfterCheckChange(list2);
			});
		}
		catch (InvalidOperationException)
		{
		}
		SetStatus((autoEnabled.Count == 0) ? ("已启用：" + id) : ("已启用：" + id + "（自动启用 " + autoEnabled.Count + " 个必需依赖）"), C_GREEN);
	}

	private void OnDragOver(object sender, DragEventArgs e)
	{
		if (!dragging || cmbView.SelectedIndex != 0 || !e.Data.GetDataPresent(typeof(ListViewItem)))
		{
			e.Effect = DragDropEffects.None;
			ClearDragInsertLine();
			return;
		}
		e.Effect = DragDropEffects.Move;
		Point point = list.PointToClient(new Point(e.X, e.Y));
		ListViewItem itemAt = list.GetItemAt(point.X, point.Y);
		if (itemAt == null)
		{
			if (list.Items.Count == 0)
			{
				ClearDragInsertLine();
				return;
			}
			ListViewItem listViewItem = list.Items[list.Items.Count - 1];
			dragInsertIndex = list.Items.Count;
			dragInsertTargetId = listViewItem.Tag as string;
			dragInsertAfter = true;
			ShowDragInsertLine(listViewItem.Bounds.Bottom);
		}
		else
		{
			bool flag = point.Y >= itemAt.Bounds.Top + itemAt.Bounds.Height / 2;
			dragInsertIndex = itemAt.Index + (flag ? 1 : 0);
			dragInsertTargetId = itemAt.Tag as string;
			dragInsertAfter = flag;
			ShowDragInsertLine(flag ? itemAt.Bounds.Bottom : itemAt.Bounds.Top);
		}
	}

	private void ShowDragInsertLine(int y)
	{
		if (dragInsertLine != null)
		{
			int num = Math.Max(0, Math.Min(Math.Max(0, list.ClientSize.Height - dragInsertLine.Height), y - dragInsertLine.Height / 2));
			dragInsertLine.Bounds = new Rectangle(0, num, Math.Max(1, list.ClientSize.Width), dragInsertLine.Height);
			dragInsertLine.Visible = true;
			dragInsertLine.BringToFront();
		}
	}

	private void ClearDragInsertLine()
	{
		dragInsertIndex = -1;
		dragInsertTargetId = null;
		dragInsertAfter = false;
		if (dragInsertLine != null)
		{
			dragInsertLine.Visible = false;
		}
	}

	private void OnDragDrop(object sender, DragEventArgs e)
	{
		try
		{
			if (!(e.Data.GetData(typeof(ListViewItem)) is ListViewItem listViewItem) || cmbView.SelectedIndex != 0)
			{
				return;
			}
			string id = listViewItem.Tag as string;
			if (string.IsNullOrEmpty(id))
			{
				return;
			}
			string targetId = dragInsertTargetId;
			bool flag = dragInsertAfter;
			if (string.IsNullOrEmpty(targetId) || string.Equals(id, targetId, StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			currentOrder.RemoveAll((string x) => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
			int num = currentOrder.FindIndex((string x) => string.Equals(x, targetId, StringComparison.OrdinalIgnoreCase));
			if (num >= 0)
			{
				int num2 = num + (flag ? 1 : 0);
				if (num2 < 0)
				{
					num2 = 0;
				}
				if (num2 > currentOrder.Count)
				{
					num2 = currentOrder.Count;
				}
				currentOrder.Insert(num2, id);
				RefreshModuleList();
				SelectById(id);
				SetStatus("已调整加载顺序；金色横线表示拖动插入位置", C_GREEN);
			}
		}
		finally
		{
			dragging = false;
			ClearDragInsertLine();
		}
	}

	private void OnListMouseMove(object sender, MouseEventArgs e)
	{
		ListViewItem item = list.GetItemAt(e.X, e.Y);
		if (item == null)
		{
			return;
		}
		ModuleInfo moduleInfo = modules.FirstOrDefault((ModuleInfo m) => string.Equals(m.Id, (string)item.Tag, StringComparison.OrdinalIgnoreCase));
		if (moduleInfo != null)
		{
			DiagnosticReport report = Core.ValidateConfiguration(currentOrder, currentEnabled, modules);
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine(moduleInfo.DisplayName + (string.IsNullOrEmpty(moduleInfo.ChineseName) ? "" : (" · " + moduleInfo.ChineseName)));
			stringBuilder.AppendLine("ID：" + moduleInfo.Id + "    版本：" + moduleInfo.Version + "    类型：" + moduleInfo.Category + ((moduleInfo.IsWorkshop && !string.IsNullOrEmpty(moduleInfo.WorkshopId)) ? (" #" + moduleInfo.WorkshopId) : ""));
			if (moduleInfo.Dependencies.Count > 0)
			{
				stringBuilder.AppendLine("依赖：" + string.Join(", ", moduleInfo.Dependencies.ToArray()));
			}
			if (moduleInfo.LoadAfter.Count > 0)
			{
				stringBuilder.AppendLine("加载于其后：" + string.Join(", ", moduleInfo.LoadAfter.ToArray()));
			}
			if (moduleInfo.IncompatibleModules.Count > 0)
			{
				stringBuilder.AppendLine("互斥：" + string.Join(", ", moduleInfo.IncompatibleModules.ToArray()));
			}
			stringBuilder.AppendLine("状态：" + ModuleStatus(moduleInfo, report));
			if (!string.IsNullOrEmpty(moduleInfo.Url))
			{
				stringBuilder.AppendLine(moduleInfo.Url);
			}
			toolTip.SetToolTip(list, stringBuilder.ToString());
		}
	}

	private void OnListMouseDown(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Right && list != null)
		{
			ListViewItem item = list.GetItemAt(e.X, e.Y);
			if (item != null)
			{
				item.Selected = true;
				item.Focused = true;
			}
			else
			{
				list.SelectedItems.Clear();
			}
			return;
		}
		if (e.Button == MouseButtons.Left && list != null)
		{
			ListViewHitTestInfo listViewHitTestInfo = list.HitTest(e.Location);
			if (listViewHitTestInfo != null && listViewHitTestInfo.Item != null && listViewHitTestInfo.SubItem != null)
			{
				int num = listViewHitTestInfo.Item.SubItems.IndexOf(listViewHitTestInfo.SubItem);
				protectChineseNameClick = num == 2;
			}
		}
	}

	private void OnListDoubleClick(object sender, MouseEventArgs e)
	{
		ListViewHitTestInfo listViewHitTestInfo = list.HitTest(e.Location);
		if (listViewHitTestInfo == null || listViewHitTestInfo.Item == null || listViewHitTestInfo.SubItem == null || listViewHitTestInfo.Item.SubItems.IndexOf(listViewHitTestInfo.SubItem) != 2)
		{
			return;
		}
		string id = listViewHitTestInfo.Item.Tag as string;
		ModuleInfo moduleInfo = modules.FirstOrDefault((ModuleInfo m) => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));
		if (moduleInfo == null)
		{
			return;
		}
		bool @checked = listViewHitTestInfo.Item.Checked;
		using PromptForm promptForm = new PromptForm("编辑中文别名", moduleInfo.ChineseName);
		if (promptForm.ShowDialog(this) == DialogResult.OK)
		{
			string text = (promptForm.Value ?? "").Trim();
			Core.SaveCnName(moduleInfo.Id, text);
			if (string.IsNullOrWhiteSpace(text))
			{
				cnNames.Remove(moduleInfo.Id);
			}
			else
			{
				cnNames[moduleInfo.Id] = text;
			}
			moduleInfo.ChineseName = Core.DetectChineseName(moduleInfo, cnNames);
			suppressChecks = true;
			try
			{
				listViewHitTestInfo.Item.Checked = @checked;
			}
			finally
			{
				suppressChecks = false;
			}
			UpdateModuleAliasRow(moduleInfo.Id);
			UpdateSelectedModuleDetails();
			SetStatus(string.IsNullOrWhiteSpace(text) ? "已恢复自动中文名" : ("已保存中文名：" + moduleInfo.ChineseName), C_GREEN);
		}
	}

	private void OnListKeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Space && list.SelectedItems.Count == 1)
		{
			list.SelectedItems[0].Checked = !list.SelectedItems[0].Checked;
			e.Handled = true;
		}
	}

	private void OnKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Control && e.KeyCode == Keys.F)
		{
			txtSearch.Focus();
			txtSearch.SelectAll();
			e.Handled = true;
		}
		else if (e.KeyCode == Keys.F5)
		{
			RefreshModules();
			e.Handled = true;
		}
		else if (e.Control && e.KeyCode == Keys.S)
		{
			SavePreset();
			e.Handled = true;
		}
		else if (e.Control && e.KeyCode == Keys.B)
		{
			ShowBackupManager();
			e.Handled = true;
		}
	}

	private void SelectById(string id)
	{
		foreach (ListViewItem item in list.Items)
		{
			if (string.Equals((string)item.Tag, id, StringComparison.OrdinalIgnoreCase))
			{
				item.Selected = true;
				item.Focused = true;
				item.EnsureVisible();
				break;
			}
		}
	}

	private void SetAllEnabled(bool enabled)
	{
		suppressChecks = true;
		if (enabled)
		{
			foreach (ModuleInfo module in modules)
			{
				if (module.IsValid)
				{
					currentEnabled.Add(module.Id);
				}
				else
				{
					currentEnabled.Remove(module.Id);
				}
			}
		}
		else
		{
			currentEnabled.Clear();
		}
		foreach (ListViewItem item in list.Items)
		{
			item.Checked = enabled && modules.Any((ModuleInfo m) => m.Id.Equals((string)item.Tag, StringComparison.OrdinalIgnoreCase) && m.IsValid);
		}
		suppressChecks = false;
		RefreshModuleList();
		SetStatus(enabled ? "已全选可用模块" : "已全部禁用模块", C_GREEN);
	}

	private static bool IsBuiltInPinned(string id)
	{
		return string.Equals(id, "Bannerlord.Harmony", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "Harmony", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "Bannerlord.ButterLib", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "ButterLib", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "Bannerlord.UIExtenderEx", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "UIExtenderEx", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "Bannerlord.MBOptionScreen", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "Bannerlord.MCM", StringComparison.OrdinalIgnoreCase) || string.Equals(id, "MCM", StringComparison.OrdinalIgnoreCase);
	}

	private bool IsPinnedTopModule(ModuleInfo module)
	{
		if (module == null)
		{
			return false;
		}
		return IsBuiltInPinned(module.Id) || pinnedModules.Contains(module.Id);
	}

	private void TogglePinSelectedModule()
	{
		if (list == null || list.SelectedItems.Count != 1)
		{
			return;
		}
		string text = list.SelectedItems[0].Tag as string;
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		if (IsBuiltInPinned(text))
		{
			SetStatus("框架前置固定置顶，无需设置", C_MUTED);
			return;
		}
		bool flag;
		if (pinnedModules.Contains(text))
		{
			pinnedModules.Remove(text);
			flag = false;
		}
		else
		{
			pinnedModules.Add(text);
			flag = true;
		}
		state.PinnedModules = string.Join("|", pinnedModules.OrderBy((string x) => x, StringComparer.OrdinalIgnoreCase));
		SaveUiState();
		SetStatus(flag ? ("已置顶：" + text + "（点击智能排序后固定在顶部）") : ("已取消置顶：" + text + "（点击智能排序后恢复分组）"), C_GREEN);
	}

	private void IntelligentSort()
	{
		Dictionary<string, ModuleInfo> map = modules.Where((ModuleInfo m) => m != null && !string.IsNullOrEmpty(m.Id)).GroupBy((ModuleInfo m) => m.Id, StringComparer.OrdinalIgnoreCase).ToDictionary((IGrouping<string, ModuleInfo> g) => g.Key, (IGrouping<string, ModuleInfo> g) => g.First(), StringComparer.OrdinalIgnoreCase);
		Func<ModuleInfo, bool> isSortableMod = (ModuleInfo module) => module != null && !module.IsOfficial && !IsPinnedTopModule(module) && (module.IsWorkshop || string.Equals(module.ModuleType, "Community", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(module.ModuleType));
		HashSet<string> selectedTop = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Action<string> addSelectedTree = null;
		addSelectedTree = delegate(string id)
		{
			if (string.IsNullOrEmpty(id) || !selectedTop.Add(id) || !map.TryGetValue(id, out var value))
			{
				return;
			}
			foreach (string dependency in value.Dependencies)
			{
				if (map.TryGetValue(dependency, out var value2) && isSortableMod(value2))
				{
					addSelectedTree(value2.Id);
				}
			}
		};
		ModuleInfo value3;
		List<ModuleInfo> pinnedTop = new List<ModuleInfo>();
		HashSet<string> pinnedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in currentOrder)
		{
			if (map.TryGetValue(item, out value3) && IsPinnedTopModule(value3) && pinnedIds.Add(value3.Id))
			{
				pinnedTop.Add(value3);
			}
		}
		foreach (ModuleInfo module in modules)
		{
			if (module != null && IsPinnedTopModule(module) && pinnedIds.Add(module.Id))
			{
				pinnedTop.Add(module);
			}
		}
		foreach (string item in currentEnabled)
		{
			if (map.TryGetValue(item, out value3) && isSortableMod(value3))
			{
				addSelectedTree(value3.Id);
			}
		}
		List<ModuleInfo> list = new List<ModuleInfo>();
		List<ModuleInfo> list2 = new List<ModuleInfo>();
		foreach (string item2 in currentOrder)
		{
			if (map.TryGetValue(item2, out value3))
			{
				if (IsPinnedTopModule(value3))
				{
					continue;
				}
				if (!isSortableMod(value3))
				{
					list.Add(value3);
				}
				else if (selectedTop.Contains(value3.Id))
				{
					list.Add(value3);
				}
				else
				{
					list2.Add(value3);
				}
			}
		}
		list = SortByDependency(list);
		list2 = list2.OrderBy((ModuleInfo m) => m.DisplayName, StringComparer.OrdinalIgnoreCase).ThenBy((ModuleInfo m) => m.Id, StringComparer.OrdinalIgnoreCase).ToList();
		List<string> list3 = new List<string>();
		list3.AddRange(pinnedTop.Select((ModuleInfo m) => m.Id));
		list3.AddRange(list.Select((ModuleInfo m) => m.Id));
		list3.AddRange(list2.Select((ModuleInfo m) => m.Id));
		currentOrder = list3;
		RefreshModuleList();
		DiagnosticReport diagnosticReport = Core.ValidateConfiguration(currentOrder, currentEnabled, modules);
		if (diagnosticReport.HasErrors)
		{
			SetStatus("已按分组和依赖重新排序，但存在配置问题", C_YELLOW);
			ShowDiagnostics(diagnosticReport);
		}
		else
		{
			SetStatus("已按分组和依赖重新排序", C_GREEN);
		}
	}

	private List<ModuleInfo> SortByDependency(List<ModuleInfo> source)
	{
		if (source == null || source.Count == 0)
		{
			return new List<ModuleInfo>();
		}
		List<ModuleInfo> list = new List<ModuleInfo>(source);
		List<string> obj = Core.BuildDependencyAwareOrder(list, list.Select((ModuleInfo m) => m.Id).ToList());
		Dictionary<string, ModuleInfo> dictionary = list.ToDictionary((ModuleInfo m) => m.Id, (ModuleInfo m) => m, StringComparer.OrdinalIgnoreCase);
		List<ModuleInfo> list2 = new List<ModuleInfo>();
		foreach (string item in obj)
		{
			if (dictionary.TryGetValue(item, out var value))
			{
				list2.Add(value);
			}
		}
		if (list2.Count != list.Count)
		{
			return list.OrderBy((ModuleInfo m) => m.DisplayName, StringComparer.OrdinalIgnoreCase).ThenBy((ModuleInfo m) => m.Id, StringComparer.OrdinalIgnoreCase).ToList();
		}
		return list2;
	}

	private void TranslateMissingNames(Button button)
	{
		List<ModuleInfo> pending = modules.Where((ModuleInfo m) => string.IsNullOrEmpty(m.ChineseName)).ToList();
		if (pending.Count == 0)
		{
			SetStatus("所有模块都已有中文名", C_GREEN);
		}
		else
		{
			if (MessageBox.Show(this, "将通过在线翻译为 " + pending.Count + " 个模块补全中文名，可能需要一段时间。继续吗？", "在线翻译", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
			{
				return;
			}
			button.Enabled = false;
			SetStatus("正在翻译模块名，请稍候…", C_BLUE);
			ThreadPool.QueueUserWorkItem(delegate
			{
				int done = 0;
				foreach (ModuleInfo item in pending)
				{
					string text = Core.TranslateToZh(item.DisplayName);
					if (!string.IsNullOrWhiteSpace(text))
					{
						string moduleId = item.Id;
						string chineseName = text.Trim();
						item.ChineseName = chineseName;
						Core.SaveCnName(moduleId, chineseName);
						int num = done;
						done = num + 1;
						int progress = done;
						try
						{
							BeginInvoke((MethodInvoker)delegate
							{
								cnNames[moduleId] = chineseName;
								ModuleInfo moduleInfo = FindModuleById(moduleId);
								if (moduleInfo != null)
								{
									moduleInfo.ChineseName = chineseName;
								}
								UpdateModuleAliasRow(moduleId);
								SetStatus("正在补全中文名：" + progress + " / " + pending.Count, C_BLUE);
							});
						}
						catch
						{
						}
					}
				}
				try
				{
					BeginInvoke((MethodInvoker)delegate
					{
						button.Enabled = true;
						UpdateSummary();
						SetStatus("中文名补全完成：" + done + " 个", C_GREEN);
					});
				}
				catch
				{
				}
			});
		}
	}

	private void BackupSaves()
	{
		try
		{
			string text = Core.BackupSaves();
			SetStatus((text == null) ? "未找到存档目录" : ("存档已备份：" + Path.GetFileName(text)), C_GREEN);
		}
		catch (Exception ex)
		{
			Core.Log("error.log", ex.ToString());
			SetStatus("备份失败：" + ex.Message, C_RED);
		}
	}

	private void ShowDiagnostics()
	{
		ShowDiagnostics(Core.ValidateConfiguration(currentOrder, currentEnabled, modules));
	}

	private void ShowDiagnostics(DiagnosticReport report)
	{
		using DiagnosticsForm diagnosticsForm = new DiagnosticsForm("r3ptili4n Launcher v2.2.0\r\n游戏目录：" + gameFolder + "\r\n游戏版本：" + Core.GetGameVersion(gameFolder) + "\r\nMod版本：" + ActiveModLibraryText() + "\r\nLauncherData：" + Core.LauncherDataPath() + "\r\n模块数：" + modules.Count + "，启用：" + currentEnabled.Count + "\r\n\r\n" + report.ToText());
		diagnosticsForm.ShowDialog(this);
	}

	private void ShowBackupManager()
	{
		using BackupManagerForm backupManagerForm = new BackupManagerForm();
		backupManagerForm.ShowDialog(this);
	}

	private void ShowAbout()
	{
		string text = "r3ptili4n Launcher v2.2.0\r\n\r\n商业级 Bannerlord 启动器 / 模组管理器\r\n支持：依赖诊断、预设管理、存档自动备份与恢复\r\n\r\n游戏目录：" + gameFolder + "\r\n游戏版本：" + Core.GetGameVersion(gameFolder) + "\r\nMod版本：" + ActiveModLibraryText() + "\r\n快捷键：Ctrl+F 搜索，F5 刷新，Ctrl+S 保存预设，Ctrl+B 备份管理";
		MessageBox.Show(this, text, "关于 r3ptili4n Launcher", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void LaunchGame()
	{
		state.GameFolder = gameFolder;
		state.MinimizeOnLaunch = chkMinimize.Checked;
		state.AutoEnableDependencies = chkAutoDeps.Checked;
		state.AutoBackupSaves = chkBackup.Checked;
		state.CloseAfterLaunch = chkClose.Checked;
		state.ModLibrarySelection = SelectedModLibrarySelection();
		LaunchPlan launchPlan = Core.BuildLaunchPlan(currentOrder, currentEnabled, modules, state.AutoEnableDependencies);
		if (launchPlan.AutoEnabled.Count > 0)
		{
			currentEnabled = launchPlan.Enabled;
			RefreshModuleList();
			SetStatus("已自动启用 " + launchPlan.AutoEnabled.Count + " 个依赖", C_GREEN);
		}
		if (launchPlan.Report.HasErrors)
		{
			SetStatus("配置存在错误，未启动", C_RED);
			ShowDiagnostics(launchPlan.Report);
		}
		else
		{
			if (Process.GetProcessesByName("Bannerlord").Length != 0 && MessageBox.Show(this, "检测到 Bannerlord 似乎已经在运行。仍要再启动一个实例吗？", "重复启动", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) != DialogResult.Yes)
			{
				return;
			}
			SaveUiState();
			btnLaunch.Enabled = false;
			try
			{
				Core.Launch(state, launchPlan.Order, launchPlan.Enabled, modules);
				currentOrder = launchPlan.Order;
				currentEnabled = launchPlan.Enabled;
				SetStatus("已启动游戏 · 启用 " + launchPlan.Enabled.Count + " 个模块", C_GREEN);
				if (state.CloseAfterLaunch)
				{
					Close();
				}
				else if (state.MinimizeOnLaunch)
				{
					base.WindowState = FormWindowState.Minimized;
				}
			}
			catch (Exception ex)
			{
				Core.Log("error.log", ex.ToString());
				SetStatus("启动失败：" + ex.Message, C_RED);
				MessageBox.Show(this, ex.Message, "启动失败", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
			finally
			{
				btnLaunch.Enabled = true;
			}
		}
	}

	private void OpenPath(string path)
	{
		try
		{
			if (!Directory.Exists(path) && !File.Exists(path))
			{
				Directory.CreateDirectory(path);
			}
			Process.Start(new ProcessStartInfo
			{
				FileName = path,
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			SetStatus("无法打开路径：" + ex.Message, C_RED);
		}
	}

	private void SaveUiState()
	{
		if (state != null)
		{
			state.GameFolder = gameFolder;
			if (chkMinimize != null)
			{
				state.MinimizeOnLaunch = chkMinimize.Checked;
			}
			if (chkAutoDeps != null)
			{
				state.AutoEnableDependencies = chkAutoDeps.Checked;
			}
			if (chkBackup != null)
			{
				state.AutoBackupSaves = chkBackup.Checked;
			}
			if (chkClose != null)
			{
				state.CloseAfterLaunch = chkClose.Checked;
			}
			if (cmbModLibrary != null)
			{
				state.ModLibrarySelection = SelectedModLibrarySelection();
			}
			state.WindowMaximized = base.WindowState == FormWindowState.Maximized;
			if (base.WindowState == FormWindowState.Normal)
			{
				state.WindowWidth = base.ClientSize.Width;
				state.WindowHeight = base.ClientSize.Height;
			}
			if (mainSplit != null && mainSplit.Width > 0)
			{
				state.DetailPanelWidth = Math.Max(170, mainSplit.Width - mainSplit.SplitterDistance - mainSplit.SplitterWidth);
			}
			else
			{
				state.DetailPanelWidth = Math.Max(170, detailPanelWidth);
			}
			Core.SaveState(state);
		}
	}
}
