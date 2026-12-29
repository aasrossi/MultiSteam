using System;
using System.Windows.Forms;

namespace MultiSteam
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();

            using (SplashScreen splash = new SplashScreen())
            {
                splash.ShowDialog();
            }

            Application.Run(new MainForm());
        }
    }
}
