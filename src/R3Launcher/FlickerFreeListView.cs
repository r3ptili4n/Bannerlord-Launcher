using System.Windows.Forms;

namespace R3Launcher;

public class FlickerFreeListView : ListView
{
	public FlickerFreeListView()
	{
		DoubleBuffered = true;
		SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}
}
