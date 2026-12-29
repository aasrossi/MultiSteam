using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Reflection;

namespace MultiSteam
{
    public partial class SplashScreen : Form
    {
        public SplashScreen()
        {
            InitializeComponent();

            label3.Text = typeof(SplashScreen).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == "BuildDate").Value;
        }

        private void splashForm_timer_close_Tick(object sender, EventArgs e)
        {
            splashForm_timer_close.Stop();
            Close();
        }
    }
}
