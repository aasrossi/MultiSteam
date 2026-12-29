using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MultiSteam
{
    public partial class AboutBox : Form
    {
        private const int AutoCloseMs = 5000;
        private readonly System.Windows.Forms.Timer _closeTimer;
        private readonly ChipTunePlayer _musicPlayer;

        public AboutBox()
        {
            InitializeComponent();

            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;
            Click += AboutBox_DismissClick;
            label1.Click += AboutBox_DismissClick;
            KeyDown += AboutBox_KeyDown;

            _musicPlayer = new ChipTunePlayer();
            _closeTimer = new System.Windows.Forms.Timer { Interval = AutoCloseMs };
            _closeTimer.Tick += AboutBox_closeTimer_Tick;
        }

        protected override void OnShown(EventArgs e)
        {
            _musicPlayer.Play();
            _closeTimer.Start();
            base.OnShown(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _closeTimer.Stop();
            _closeTimer.Dispose();
            _musicPlayer.Dispose();
            base.OnFormClosed(e);
        }

        private void AboutBox_closeTimer_Tick(object sender, EventArgs e)
        {
            _closeTimer.Stop();
            Close();
        }

        private void AboutBox_DismissClick(object sender, EventArgs e)
        {
            Close();
        }

        private void AboutBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) Close();
        }
    }
}
