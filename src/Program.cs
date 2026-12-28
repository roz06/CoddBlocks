using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CoddBlock
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        // Runs the self-tests when requested, otherwise initializes and opens the main window.
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--test")
            {
                return SelfTests.RunAll();
            }

            try
            {
                SetProcessDPIAware();
            }
            catch
            {
                // Ignore if unavailable
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }
    }
}
