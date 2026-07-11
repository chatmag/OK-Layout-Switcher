using System;
using System.Threading;
using System.Windows.Forms;

namespace LayoutSwitcher;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "LayoutSwitcher_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("OK Layout Switcher is already running.", "OK Layout Switcher",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        using var ctx = new TrayAppContext();
        Application.Run(ctx);
    }
}
