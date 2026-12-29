namespace MultiSteam
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            grpPaths = new System.Windows.Forms.GroupBox();
            lblSteam = new System.Windows.Forms.Label();
            txtSteam = new System.Windows.Forms.TextBox();
            btnBrowse = new System.Windows.Forms.Button();
            lblSteamBDir = new System.Windows.Forms.Label();
            txtSteamBDir = new System.Windows.Forms.TextBox();
            btnBrowseB = new System.Windows.Forms.Button();
            btnPrepB = new System.Windows.Forms.Button();
            lblApp = new System.Windows.Forms.Label();
            cmbGame = new System.Windows.Forms.ComboBox();
            btnScanGames = new System.Windows.Forms.Button();
            grpAccountB = new System.Windows.Forms.GroupBox();
            lblUser2 = new System.Windows.Forms.Label();
            txtUser2 = new System.Windows.Forms.TextBox();
            lblPass2 = new System.Windows.Forms.Label();
            txtPass2 = new System.Windows.Forms.TextBox();
            chkRemember = new System.Windows.Forms.CheckBox();
            chkVpnB = new System.Windows.Forms.CheckBox();
            lblVpnAdapter = new System.Windows.Forms.Label();
            txtVpnAdapter = new System.Windows.Forms.TextBox();
            grpActions = new System.Windows.Forms.GroupBox();
            btnSetup1 = new System.Windows.Forms.Button();
            btnSetup2 = new System.Windows.Forms.Button();
            btnKill = new System.Windows.Forms.Button();
            grpLog = new System.Windows.Forms.GroupBox();
            statusStrip1 = new System.Windows.Forms.StatusStrip();
            toolStripProgressBar1 = new System.Windows.Forms.ToolStripProgressBar();
            toolStripSplitButton1 = new System.Windows.Forms.ToolStripSplitButton();
            txtLog = new System.Windows.Forms.TextBox();
            openSteamDialog = new System.Windows.Forms.OpenFileDialog();
            browseSteamBDialog = new System.Windows.Forms.FolderBrowserDialog();
            monTimer = new System.Windows.Forms.Timer(components);
            padTimer = new System.Windows.Forms.Timer(components);
            trayIcon = new System.Windows.Forms.NotifyIcon(components);
            trayMenu = new System.Windows.Forms.ContextMenuStrip(components);
            trayMenuOpen = new System.Windows.Forms.ToolStripMenuItem();
            trayMenuSeparator = new System.Windows.Forms.ToolStripSeparator();
            trayMenuExit = new System.Windows.Forms.ToolStripMenuItem();
            grpPaths.SuspendLayout();
            grpAccountB.SuspendLayout();
            grpActions.SuspendLayout();
            grpLog.SuspendLayout();
            statusStrip1.SuspendLayout();
            trayMenu.SuspendLayout();
            SuspendLayout();
            // 
            // grpPaths
            // 
            grpPaths.Controls.Add(lblSteam);
            grpPaths.Controls.Add(txtSteam);
            grpPaths.Controls.Add(btnBrowse);
            grpPaths.Controls.Add(lblSteamBDir);
            grpPaths.Controls.Add(txtSteamBDir);
            grpPaths.Controls.Add(btnBrowseB);
            grpPaths.Controls.Add(btnPrepB);
            grpPaths.Controls.Add(lblApp);
            grpPaths.Controls.Add(cmbGame);
            grpPaths.Controls.Add(btnScanGames);
            grpPaths.Font = new System.Drawing.Font("Segoe UI", 10F);
            grpPaths.ForeColor = System.Drawing.Color.Navy;
            grpPaths.Location = new System.Drawing.Point(12, 11);
            grpPaths.Name = "grpPaths";
            grpPaths.Size = new System.Drawing.Size(626, 118);
            grpPaths.TabIndex = 0;
            grpPaths.TabStop = false;
            grpPaths.Text = "Paths and Game";
            // 
            // lblSteam
            // 
            lblSteam.AutoSize = true;
            lblSteam.Location = new System.Drawing.Point(9, 28);
            lblSteam.Name = "lblSteam";
            lblSteam.Size = new System.Drawing.Size(128, 19);
            lblSteam.TabIndex = 0;
            lblSteam.Text = "Main Steam \"_.exe\":";
            // 
            // txtSteam
            // 
            txtSteam.Location = new System.Drawing.Point(141, 25);
            txtSteam.Name = "txtSteam";
            txtSteam.Size = new System.Drawing.Size(386, 25);
            txtSteam.TabIndex = 1;
            // 
            // btnBrowse
            // 
            btnBrowse.Location = new System.Drawing.Point(535, 24);
            btnBrowse.Name = "btnBrowse";
            btnBrowse.Size = new System.Drawing.Size(82, 25);
            btnBrowse.TabIndex = 2;
            btnBrowse.Text = "Browse...";
            btnBrowse.UseVisualStyleBackColor = true;
            btnBrowse.Click += btnBrowse_Click;
            // 
            // lblSteamBDir
            // 
            lblSteamBDir.AutoSize = true;
            lblSteamBDir.Location = new System.Drawing.Point(9, 60);
            lblSteamBDir.Name = "lblSteamBDir";
            lblSteamBDir.Size = new System.Drawing.Size(126, 19);
            lblSteamBDir.TabIndex = 3;
            lblSteamBDir.Text = "steam.exe B Folder:";
            // 
            // txtSteamBDir
            // 
            txtSteamBDir.Location = new System.Drawing.Point(141, 55);
            txtSteamBDir.Name = "txtSteamBDir";
            txtSteamBDir.Size = new System.Drawing.Size(242, 25);
            txtSteamBDir.TabIndex = 4;
            // 
            // btnBrowseB
            // 
            btnBrowseB.Location = new System.Drawing.Point(389, 54);
            btnBrowseB.Name = "btnBrowseB";
            btnBrowseB.Size = new System.Drawing.Size(82, 25);
            btnBrowseB.TabIndex = 5;
            btnBrowseB.Text = "Browse...";
            btnBrowseB.UseVisualStyleBackColor = true;
            btnBrowseB.Click += btnBrowseB_Click;
            // 
            // btnPrepB
            // 
            btnPrepB.Location = new System.Drawing.Point(479, 54);
            btnPrepB.Name = "btnPrepB";
            btnPrepB.Size = new System.Drawing.Size(138, 25);
            btnPrepB.TabIndex = 6;
            btnPrepB.Text = "Prepare Steam B";
            btnPrepB.UseVisualStyleBackColor = true;
            btnPrepB.Click += btnPrepB_Click;
            // 
            // lblApp
            // 
            lblApp.AutoSize = true;
            lblApp.Location = new System.Drawing.Point(6, 88);
            lblApp.Name = "lblApp";
            lblApp.Size = new System.Drawing.Size(129, 19);
            lblApp.TabIndex = 7;
            lblApp.Text = "Select Steam Game:";
            // 
            // cmbGame
            // 
            cmbGame.FormattingEnabled = true;
            cmbGame.Location = new System.Drawing.Point(141, 85);
            cmbGame.Name = "cmbGame";
            cmbGame.Size = new System.Drawing.Size(330, 25);
            cmbGame.TabIndex = 8;
            // 
            // btnScanGames
            // 
            btnScanGames.Location = new System.Drawing.Point(479, 84);
            btnScanGames.Name = "btnScanGames";
            btnScanGames.Size = new System.Drawing.Size(138, 25);
            btnScanGames.TabIndex = 9;
            btnScanGames.Text = "Scan Games";
            btnScanGames.UseVisualStyleBackColor = true;
            btnScanGames.Click += btnScanGames_Click;
            // 
            // grpAccountB
            // 
            grpAccountB.Controls.Add(lblUser2);
            grpAccountB.Controls.Add(txtUser2);
            grpAccountB.Controls.Add(lblPass2);
            grpAccountB.Controls.Add(txtPass2);
            grpAccountB.Controls.Add(chkRemember);
            grpAccountB.Controls.Add(chkVpnB);
            grpAccountB.Controls.Add(lblVpnAdapter);
            grpAccountB.Controls.Add(txtVpnAdapter);
            grpAccountB.Font = new System.Drawing.Font("Segoe UI", 10F);
            grpAccountB.ForeColor = System.Drawing.Color.RoyalBlue;
            grpAccountB.Location = new System.Drawing.Point(12, 137);
            grpAccountB.Name = "grpAccountB";
            grpAccountB.Size = new System.Drawing.Size(626, 114);
            grpAccountB.TabIndex = 1;
            grpAccountB.TabStop = false;
            grpAccountB.Text = "System Account B and VPN";
            // 
            // lblUser2
            // 
            lblUser2.AutoSize = true;
            lblUser2.Location = new System.Drawing.Point(9, 29);
            lblUser2.Name = "lblUser2";
            lblUser2.Size = new System.Drawing.Size(110, 19);
            lblUser2.TabIndex = 0;
            lblUser2.Text = "Windows Acct B:";
            // 
            // txtUser2
            // 
            txtUser2.Location = new System.Drawing.Point(121, 26);
            txtUser2.Name = "txtUser2";
            txtUser2.Size = new System.Drawing.Size(176, 25);
            txtUser2.TabIndex = 1;
            // 
            // lblPass2
            // 
            lblPass2.AutoSize = true;
            lblPass2.Location = new System.Drawing.Point(313, 29);
            lblPass2.Name = "lblPass2";
            lblPass2.Size = new System.Drawing.Size(70, 19);
            lblPass2.TabIndex = 2;
            lblPass2.Text = "Password:";
            // 
            // txtPass2
            // 
            txtPass2.Location = new System.Drawing.Point(381, 26);
            txtPass2.Name = "txtPass2";
            txtPass2.Size = new System.Drawing.Size(231, 25);
            txtPass2.TabIndex = 3;
            txtPass2.UseSystemPasswordChar = true;
            // 
            // chkRemember
            // 
            chkRemember.AutoSize = true;
            chkRemember.Location = new System.Drawing.Point(121, 56);
            chkRemember.Name = "chkRemember";
            chkRemember.Size = new System.Drawing.Size(370, 23);
            chkRemember.TabIndex = 4;
            chkRemember.Text = "Remember Password (Encrypted for this Windows login)";
            chkRemember.UseVisualStyleBackColor = true;
            // 
            // chkVpnB
            // 
            chkVpnB.AutoSize = true;
            chkVpnB.Location = new System.Drawing.Point(12, 84);
            chkVpnB.Name = "chkVpnB";
            chkVpnB.Size = new System.Drawing.Size(221, 23);
            chkVpnB.TabIndex = 5;
            chkVpnB.Text = "Require Active VPN for Steam B";
            chkVpnB.UseVisualStyleBackColor = true;
            // 
            // lblVpnAdapter
            // 
            lblVpnAdapter.AutoSize = true;
            lblVpnAdapter.Location = new System.Drawing.Point(261, 85);
            lblVpnAdapter.Name = "lblVpnAdapter";
            lblVpnAdapter.Size = new System.Drawing.Size(117, 19);
            lblVpnAdapter.TabIndex = 6;
            lblVpnAdapter.Text = "VPN IP / Adapter:";
            // 
            // txtVpnAdapter
            // 
            txtVpnAdapter.Location = new System.Drawing.Point(381, 82);
            txtVpnAdapter.Name = "txtVpnAdapter";
            txtVpnAdapter.Size = new System.Drawing.Size(231, 25);
            txtVpnAdapter.TabIndex = 7;
            // 
            // grpActions
            // 
            grpActions.Controls.Add(btnSetup1);
            grpActions.Controls.Add(btnSetup2);
            grpActions.Controls.Add(btnKill);
            grpActions.Font = new System.Drawing.Font("Segoe UI", 10F);
            grpActions.ForeColor = System.Drawing.Color.Navy;
            grpActions.Location = new System.Drawing.Point(12, 259);
            grpActions.Name = "grpActions";
            grpActions.Size = new System.Drawing.Size(626, 102);
            grpActions.TabIndex = 2;
            grpActions.TabStop = false;
            grpActions.Text = "Setup and Launch Controls";
            // 
            // btnSetup1
            // 
            btnSetup1.Location = new System.Drawing.Point(9, 24);
            btnSetup1.Name = "btnSetup1";
            btnSetup1.Size = new System.Drawing.Size(291, 30);
            btnSetup1.TabIndex = 0;
            btnSetup1.Text = "1. Sign in Steam A";
            btnSetup1.UseVisualStyleBackColor = true;
            btnSetup1.Click += btnSetup1_Click;
            // 
            // btnSetup2
            // 
            btnSetup2.Location = new System.Drawing.Point(331, 24);
            btnSetup2.Name = "btnSetup2";
            btnSetup2.Size = new System.Drawing.Size(281, 30);
            btnSetup2.TabIndex = 1;
            btnSetup2.Text = "2. Sign in Steam B (Windows user B)";
            btnSetup2.UseVisualStyleBackColor = true;
            btnSetup2.Click += btnSetup2_Click;
            // 
            // btnKill
            // 
            btnKill.Location = new System.Drawing.Point(9, 60);
            btnKill.Name = "btnKill";
            btnKill.Size = new System.Drawing.Size(603, 30);
            btnKill.TabIndex = 2;
            btnKill.Text = "Close Both Steam Clients";
            btnKill.UseVisualStyleBackColor = true;
            btnKill.Click += btnKill_Click;
            // 
            // grpLog
            // 
            grpLog.Controls.Add(statusStrip1);
            grpLog.Controls.Add(txtLog);
            grpLog.Font = new System.Drawing.Font("Segoe UI", 10F);
            grpLog.Location = new System.Drawing.Point(12, 369);
            grpLog.Name = "grpLog";
            grpLog.Size = new System.Drawing.Size(626, 245);
            grpLog.TabIndex = 3;
            grpLog.TabStop = false;
            grpLog.Text = "Activity Log";
            // 
            // statusStrip1
            // 
            statusStrip1.ImageScalingSize = new System.Drawing.Size(24, 24);
            statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { toolStripProgressBar1, toolStripSplitButton1 });
            statusStrip1.Location = new System.Drawing.Point(3, 212);
            statusStrip1.Name = "statusStrip1";
            statusStrip1.Size = new System.Drawing.Size(620, 30);
            statusStrip1.TabIndex = 1;
            statusStrip1.Text = "statusStrip1";
            // 
            // toolStripProgressBar1
            // 
            toolStripProgressBar1.Margin = new System.Windows.Forms.Padding(1, 3, 16, 3);
            toolStripProgressBar1.Name = "toolStripProgressBar1";
            toolStripProgressBar1.Size = new System.Drawing.Size(550, 24);
            // 
            // toolStripSplitButton1
            // 
            toolStripSplitButton1.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
            toolStripSplitButton1.Image = Properties.Resources.btn_info;
            toolStripSplitButton1.ImageTransparentColor = System.Drawing.Color.Magenta;
            toolStripSplitButton1.Name = "toolStripSplitButton1";
            toolStripSplitButton1.Size = new System.Drawing.Size(40, 28);
            toolStripSplitButton1.ButtonClick += toolStripSplitButton1_ButtonClick;
            // 
            // txtLog
            // 
            txtLog.Font = new System.Drawing.Font("Consolas", 9F);
            txtLog.ForeColor = System.Drawing.Color.Black;
            txtLog.Location = new System.Drawing.Point(9, 24);
            txtLog.Multiline = true;
            txtLog.Name = "txtLog";
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            txtLog.Size = new System.Drawing.Size(608, 180);
            txtLog.TabIndex = 0;
            // 
            // openSteamDialog
            // 
            openSteamDialog.Filter = "steam.exe|steam.exe";
            openSteamDialog.Title = "Select main steam.exe";
            // 
            // browseSteamBDialog
            // 
            browseSteamBDialog.Description = "Select folder for Steam B dual install (NTFS internal or external drive)";
            browseSteamBDialog.UseDescriptionForTitle = true;
            // 
            // monTimer
            // 
            monTimer.Interval = 3000;
            monTimer.Tick += monTimer_Tick;
            // 
            // padTimer
            // 
            padTimer.Interval = 50;
            padTimer.Tick += padTimer_Tick;
            // 
            // trayIcon
            // 
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.Text = "MultiSteam";
            trayIcon.Visible = true;
            trayIcon.DoubleClick += trayIcon_DoubleClick;
            // 
            // trayMenu
            // 
            trayMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { trayMenuOpen, trayMenuSeparator, trayMenuExit });
            trayMenu.Name = "trayMenu";
            trayMenu.Size = new System.Drawing.Size(168, 54);
            // 
            // trayMenuOpen
            // 
            trayMenuOpen.Name = "trayMenuOpen";
            trayMenuOpen.Size = new System.Drawing.Size(167, 22);
            trayMenuOpen.Text = "Open MultiSteam";
            trayMenuOpen.Click += trayMenuOpen_Click;
            // 
            // trayMenuSeparator
            // 
            trayMenuSeparator.Name = "trayMenuSeparator";
            trayMenuSeparator.Size = new System.Drawing.Size(164, 6);
            // 
            // trayMenuExit
            // 
            trayMenuExit.Name = "trayMenuExit";
            trayMenuExit.Size = new System.Drawing.Size(167, 22);
            trayMenuExit.Text = "Exit";
            trayMenuExit.Click += trayMenuExit_Click;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            BackgroundImage = Properties.Resources.multisteam_backsplash_form;
            BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            ClientSize = new System.Drawing.Size(649, 623);
            Controls.Add(grpPaths);
            Controls.Add(grpAccountB);
            Controls.Add(grpActions);
            Controls.Add(grpLog);
            Font = new System.Drawing.Font("Segoe UI", 9F);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            Icon = (System.Drawing.Icon)resources.GetObject("$this.Icon");
            MaximizeBox = false;
            Name = "MainForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "MultiSteam";
            FormClosing += MainForm_FormClosing;
            Load += MainForm_Load;
            Resize += MainForm_Resize;
            grpPaths.ResumeLayout(false);
            grpPaths.PerformLayout();
            grpAccountB.ResumeLayout(false);
            grpAccountB.PerformLayout();
            grpActions.ResumeLayout(false);
            grpLog.ResumeLayout(false);
            grpLog.PerformLayout();
            statusStrip1.ResumeLayout(false);
            statusStrip1.PerformLayout();
            trayMenu.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.GroupBox grpPaths;
        private System.Windows.Forms.Label lblSteam;
        private System.Windows.Forms.TextBox txtSteam;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.Label lblSteamBDir;
        private System.Windows.Forms.TextBox txtSteamBDir;
        private System.Windows.Forms.Button btnBrowseB;
        private System.Windows.Forms.Button btnPrepB;
        private System.Windows.Forms.Label lblApp;
        private System.Windows.Forms.ComboBox cmbGame;
        private System.Windows.Forms.Button btnScanGames;
        private System.Windows.Forms.GroupBox grpAccountB;
        private System.Windows.Forms.Label lblUser2;
        private System.Windows.Forms.TextBox txtUser2;
        private System.Windows.Forms.Label lblPass2;
        private System.Windows.Forms.TextBox txtPass2;
        private System.Windows.Forms.CheckBox chkRemember;
        private System.Windows.Forms.CheckBox chkVpnB;
        private System.Windows.Forms.Label lblVpnAdapter;
        private System.Windows.Forms.TextBox txtVpnAdapter;
        private System.Windows.Forms.GroupBox grpActions;
        private System.Windows.Forms.Button btnSetup1;
        private System.Windows.Forms.Button btnSetup2;
        private System.Windows.Forms.Button btnKill;
        private System.Windows.Forms.GroupBox grpLog;
        private System.Windows.Forms.TextBox txtLog;
        private System.Windows.Forms.OpenFileDialog openSteamDialog;
        private System.Windows.Forms.FolderBrowserDialog browseSteamBDialog;
        private System.Windows.Forms.Timer monTimer;
        private System.Windows.Forms.Timer padTimer;
        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripProgressBar toolStripProgressBar1;
        private System.Windows.Forms.ToolStripSplitButton toolStripSplitButton1;
        private System.Windows.Forms.NotifyIcon trayIcon;
        private System.Windows.Forms.ContextMenuStrip trayMenu;
        private System.Windows.Forms.ToolStripMenuItem trayMenuOpen;
        private System.Windows.Forms.ToolStripSeparator trayMenuSeparator;
        private System.Windows.Forms.ToolStripMenuItem trayMenuExit;
    }
}
