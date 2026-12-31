using System;
using System.Drawing;
using System.Windows.Forms;

namespace R3Launcher;

public class BorderPanel : Panel
{
	public Color BorderColor = UiTheme.GoldDark;

	public BorderPanel()
	{
		DoubleBuffered = true;
		base.Padding = new Padding(1);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		using Pen pen = new Pen(BorderColor);
		e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, base.Width - 1), Math.Max(0, base.Height - 1));
	}
}
