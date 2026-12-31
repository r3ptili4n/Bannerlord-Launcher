using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace R3Launcher;

public static class UiTheme
{
	public static readonly Color Bg = ColorTranslator.FromHtml("#0F0C09");

	public static readonly Color Panel = ColorTranslator.FromHtml("#18130E");

	public static readonly Color Panel2 = ColorTranslator.FromHtml("#211A12");

	public static readonly Color Panel3 = ColorTranslator.FromHtml("#342719");

	public static readonly Color RowAlt = ColorTranslator.FromHtml("#1C1711");

	public static readonly Color Gold = ColorTranslator.FromHtml("#D1B06F");

	public static readonly Color GoldDark = ColorTranslator.FromHtml("#7A5A31");

	public static readonly Color Text = ColorTranslator.FromHtml("#EFE3CE");

	public static readonly Color Muted = ColorTranslator.FromHtml("#B29B76");

	public static readonly Color Dim = ColorTranslator.FromHtml("#806E53");

	public static readonly Color Green = ColorTranslator.FromHtml("#A9C268");

	public static readonly Color Yellow = ColorTranslator.FromHtml("#E0B24D");

	public static readonly Color Red = ColorTranslator.FromHtml("#D86D5F");

	public static readonly Color Blue = ColorTranslator.FromHtml("#94BFD1");

	public static Color ColorFromHtml(string hex)
	{
		return ColorTranslator.FromHtml(hex);
	}

	public static void StyleFlatButton(Button button, bool primary)
	{
		button.FlatStyle = FlatStyle.Flat;
		button.UseVisualStyleBackColor = false;
		button.Cursor = Cursors.Hand;
		button.BackColor = (primary ? ColorFromHtml("#4B331E") : Panel2);
		button.ForeColor = (primary ? ColorFromHtml("#FFF0CB") : Text);
		button.FlatAppearance.BorderColor = (primary ? Gold : GoldDark);
		button.FlatAppearance.BorderSize = 1;
		button.FlatAppearance.MouseOverBackColor = (primary ? ColorFromHtml("#654624") : Panel3);
		button.FlatAppearance.MouseDownBackColor = (primary ? ColorFromHtml("#2E2117") : ColorFromHtml("#3A2B1A"));
	}

	public static void StyleListView(ListView view)
	{
		view.BackColor = ColorFromHtml("#18130E");
		view.ForeColor = Text;
		view.BorderStyle = BorderStyle.None;
		view.GridLines = false;
		view.Font = new Font("Microsoft YaHei UI", 10.75f, FontStyle.Regular, GraphicsUnit.Point);
		view.SmallImageList = new ImageList
		{
			ImageSize = new Size(1, 38),
			ColorDepth = ColorDepth.Depth32Bit
		};
		view.OwnerDraw = true;
		view.DrawColumnHeader += delegate(object sender, DrawListViewColumnHeaderEventArgs e)
		{
			e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
			e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
			using (Brush brush = new SolidBrush(ColorFromHtml("#241B12")))
			{
				e.Graphics.FillRectangle(brush, e.Bounds);
			}
			using (Pen pen = new Pen(GoldDark))
			{
				e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
			}
			Font font = new Font(view.Font, FontStyle.Bold);
			try
			{
				TextRenderer.DrawText(e.Graphics, e.Header.Text, font, new Rectangle(e.Bounds.Left + 12, e.Bounds.Top + 2, e.Bounds.Width - 16, e.Bounds.Height - 4), Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
			}
			finally
			{
				font.Dispose();
			}
		};
		view.DrawItem += delegate(object sender, DrawListViewItemEventArgs e)
		{
			if (view.View != View.Details)
			{
				e.DrawDefault = true;
			}
		};
		view.DrawSubItem += delegate(object sender, DrawListViewSubItemEventArgs e)
		{
			DrawBannerlordSubItem(view, e);
		};
	}

	private static void DrawBannerlordSubItem(ListView view, DrawListViewSubItemEventArgs e)
	{
		bool selected = e.Item.Selected;
		Color color = (selected ? ColorFromHtml("#3A2A18") : ((e.ItemIndex % 2 == 0) ? Panel2 : RowAlt));
		Color foreColor = (selected ? ColorFromHtml("#FFF1C8") : e.Item.ForeColor);
		if (e.ColumnIndex == 2 && !selected)
		{
			foreColor = Muted;
		}
		if (e.ColumnIndex == 3 && !selected)
		{
			foreColor = ((e.SubItem.Text == "官方") ? ColorFromHtml("#D88B36") : ((e.SubItem.Text == "版本库") ? Blue : ((!(e.SubItem.Text == "创意工坊")) ? Muted : ColorFromHtml("#B8A36D"))));
		}
		if (e.ColumnIndex == 4 && !selected)
		{
			foreColor = Muted;
		}
		e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
		e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		using (Brush brush = new SolidBrush(color))
		{
			e.Graphics.FillRectangle(brush, e.Bounds);
		}
		using (Pen pen = new Pen(ColorFromHtml("#332717")))
		{
			e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
		}
		if (selected)
		{
			using Pen pen2 = new Pen(GoldDark);
			e.Graphics.DrawLine(pen2, e.Bounds.Left, e.Bounds.Top, e.Bounds.Right, e.Bounds.Top);
			e.Graphics.DrawLine(pen2, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
		}
		if (e.ColumnIndex == 0)
		{
			Rectangle bounds = new Rectangle(e.Bounds.Left + 10, e.Bounds.Top + Math.Max(6, (e.Bounds.Height - 20) / 2), 34, 20);
			DrawSwitch(e.Graphics, bounds, e.Item.Checked, selected);
		}
		int num = ((e.ColumnIndex == 0) ? 52 : 12);
		Rectangle bounds2 = new Rectangle(e.Bounds.Left + num, e.Bounds.Top + 2, Math.Max(0, e.Bounds.Width - num - 6), Math.Max(0, e.Bounds.Height - 4));
		TextFormatFlags flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;
		Font font = view.Font;
		Font font2 = null;
		if (e.ColumnIndex == 1)
		{
			font2 = new Font(view.Font.FontFamily, view.Font.Size + 0.75f, FontStyle.Regular, GraphicsUnit.Point);
			font = font2;
		}
		else if (e.ColumnIndex == 0 || e.ColumnIndex == 3)
		{
			font2 = new Font(view.Font, FontStyle.Bold);
			font = font2;
		}
		try
		{
			TextRenderer.DrawText(e.Graphics, e.SubItem.Text, font, bounds2, foreColor, flags);
		}
		finally
		{
			font2?.Dispose();
		}
	}

	private static void DrawSwitch(Graphics graphics, Rectangle bounds, bool enabled, bool selected)
	{
		Color color = (enabled ? ColorFromHtml("#657A3D") : ColorFromHtml("#3A3024"));
		Color color2 = (enabled ? Green : (selected ? GoldDark : Dim));
		Color color3 = (enabled ? ColorFromHtml("#F1E6C8") : ColorFromHtml("#B9A787"));
		using (GraphicsPath path = RoundedRect(bounds, 10))
		{
			using Brush brush = new SolidBrush(color);
			using Pen pen = new Pen(color2);
			graphics.FillPath(brush, path);
			graphics.DrawPath(pen, path);
		}
		int num = 15;
		int x = (enabled ? (bounds.Right - num - 3) : (bounds.Left + 3));
		Rectangle rect = new Rectangle(x, bounds.Top + 2, num, num);
		using Brush brush2 = new SolidBrush(color3);
		graphics.FillEllipse(brush2, rect);
	}

	private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
	{
		int num = Math.Max(1, radius * 2);
		GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddArc(bounds.Left, bounds.Top, num, num, 180f, 90f);
		graphicsPath.AddArc(bounds.Right - num, bounds.Top, num, num, 270f, 90f);
		graphicsPath.AddArc(bounds.Right - num, bounds.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(bounds.Left, bounds.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	public static void StyleInput(Control control)
	{
		control.BackColor = ColorFromHtml("#1B1510");
		control.ForeColor = Text;
		control.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular);
	}

	public static void ApplyAppIcon(Form form)
	{
		try
		{
			form.Icon = Core.AppIcon;
		}
		catch
		{
		}
	}

	public static void ApplyDarkTitleBar(Form form)
	{
		if (form == null || Environment.OSVersion.Platform != PlatformID.Win32NT)
		{
			return;
		}
		try
		{
			int attrValue = 1;
			if (DwmSetWindowAttribute(form.Handle, 20, ref attrValue, Marshal.SizeOf(typeof(int))) != 0)
			{
				DwmSetWindowAttribute(form.Handle, 19, ref attrValue, Marshal.SizeOf(typeof(int)));
			}
			int attrValue2 = ColorTranslator.ToWin32(GoldDark);
			int attrValue3 = ColorTranslator.ToWin32(Bg);
			int attrValue4 = ColorTranslator.ToWin32(Text);
			DwmSetWindowAttribute(form.Handle, 34, ref attrValue2, Marshal.SizeOf(typeof(int)));
			DwmSetWindowAttribute(form.Handle, 35, ref attrValue3, Marshal.SizeOf(typeof(int)));
			DwmSetWindowAttribute(form.Handle, 36, ref attrValue4, Marshal.SizeOf(typeof(int)));
		}
		catch
		{
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}
