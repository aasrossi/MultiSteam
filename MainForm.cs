using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MultiSteam
{
    public partial class MainForm : Form
    {
        private const string ALL_GAMES_OPTION = "[All Installed Games]";
        private const string STEAMWORKS_SHARED_APPID = "228980";
        private const long COPY_FILE_LIMIT_BYTES = 64L * 1024L * 1024L;
        private const string TRAY_ICON_RESOURCE = "MultiSteam.applogo.ico";

        private static readonly string[] RESERVED_STEAM_DIRS = new[]
        {
            "appcache", "bin", "clientui", "config", "controller_base", "depotcache",
            "dumps", "friends", "graphics", "logs", "package", "public", "resource",
            "steam", "steamapps", "steamui", "tenfoot", "userdata"
        };

        private static readonly HashSet<string> NON_GAME_PROCESS_NAMES = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "steam", "steamwebhelper", "steamservice", "steamerrorreporter", "steamerrorreporter64",
            "gameoverlayui", "gameoverlayui64", "multisteam", "explorer", "cmd", "conhost",
            "powershell", "pwsh", "taskkill", "tasklist", "svchost", "dllhost", "rundll32",
            "ctfmon", "sihost", "taskhostw", "runtimebroker", "applicationframehost",
            "textinputhost", "searchhost", "startmenuexperiencehost", "shellexperiencehost",
            "widgets", "dwm", "csrss", "lsass", "chrome", "msedge", "firefox", "brave", "opera",
            "discord", "obs64", "devenv", "code", "notepad", "protonvpn", "protonvpn.client",
            "protonvpnservice", "wireguard"
        };

        private readonly object _gameCacheLock = new object();
        private HashSet<string> _knownGameExes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, HashSet<string>> _gameExesByAppId = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        private string _cachedUser2Raw = "";
        private SecurityIdentifier _cachedUser2Sid;

        private sealed class InstalledGameInfo
        {
            public string AppId;
            public string Name;
            public string InstallDir;
            public string SteamAppsDir;
            public string AcfPath;

            public override string ToString()
            {
                return Name + " (" + AppId + ")";
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateHardLink(string lpFileName, string lpExistingFileName, IntPtr lpSecurityAttributes);

        private readonly Settings _s = Settings.Load();

        public MainForm()
        {
            InitializeComponent();
            trayIcon.Icon = LoadTrayIcon();
        }

        private static Icon LoadTrayIcon()
        {
            using (Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream(TRAY_ICON_RESOURCE))
            {
                return new Icon(stream, SystemInformation.SmallIconSize);
            }
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            SetPrepProgress(0, "Ready - click Prepare Steam B to set up your dual folder.");
            LoadToUi();
            bool ok = RegisterHotKey(Handle, HOTKEY_ID, MOD_CONTROL | MOD_ALT, (uint)Keys.X);
            Log(ok ? "Hotkey ready: Ctrl+Alt+X switches active dual game windows." : "Could not register Ctrl+Alt+X (already used by another program).");
            padTimer.Start();
            monTimer.Start();
            Log("Controller ready: click both sticks (L3 + R3) together to switch active dual game windows.");
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            padTimer.Stop();
            monTimer.Stop();
            if (IsHandleCreated) UnregisterHotKey(Handle, HOTKEY_ID);
            SaveFromUi();
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            // Hide() keeps the window handle, so the Ctrl+Alt+X hotkey stays registered.
            if (WindowState == FormWindowState.Minimized) Hide();
        }

        private void trayIcon_DoubleClick(object sender, EventArgs e)
        {
            ShowFromTray();
        }

        private void trayMenuOpen_Click(object sender, EventArgs e)
        {
            ShowFromTray();
        }

        private void trayMenuExit_Click(object sender, EventArgs e)
        {
            // An open dialog still needs this window, so bring it forward instead.
            if (Visible && !CanFocus) Activate();
            else Close();
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            string prevDefaultB = GetDefaultSteamBDir(txtSteam.Text);
            if (!string.IsNullOrWhiteSpace(txtSteam.Text) && File.Exists(txtSteam.Text))
            {
                openSteamDialog.InitialDirectory = Path.GetDirectoryName(txtSteam.Text);
                openSteamDialog.FileName = Path.GetFileName(txtSteam.Text);
            }
            if (openSteamDialog.ShowDialog(this) == DialogResult.OK)
            {
                txtSteam.Text = openSteamDialog.FileName;
                string curB = (txtSteamBDir.Text ?? "").Trim();
                if (curB.Length == 0 || curB.Equals(prevDefaultB, StringComparison.OrdinalIgnoreCase))
                {
                    txtSteamBDir.Text = GetDefaultSteamBDir(openSteamDialog.FileName);
                }
                ScanInstalledGames(GetSelectedAppIdValue(), true);
            }
        }

        private void btnBrowseB_Click(object sender, EventArgs e)
        {
            string current = (txtSteamBDir.Text ?? "").Trim();
            if (current.Length > 0)
            {
                string existing = current;
                while (!string.IsNullOrEmpty(existing) && !Directory.Exists(existing))
                {
                    existing = Path.GetDirectoryName(existing);
                }
                if (!string.IsNullOrEmpty(existing) && Directory.Exists(existing))
                {
                    browseSteamBDialog.InitialDirectory = existing;
                    browseSteamBDialog.SelectedPath = existing;
                }
            }
            if (browseSteamBDialog.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(browseSteamBDialog.SelectedPath))
            {
                txtSteamBDir.Text = browseSteamBDialog.SelectedPath;
                SaveFromUi();
                RefreshKnownGameExes(browseSteamBDialog.SelectedPath, null);
                Log("Selected Steam B folder: " + browseSteamBDialog.SelectedPath);
            }
        }

        private void btnScanGames_Click(object sender, EventArgs e)
        {
            try
            {
                ScanInstalledGames(GetSelectedAppIdValue(), true);
            }
            catch (Exception ex) { Log("Error: " + ex.Message); }
        }

        private async void btnPrepB_Click(object sender, EventArgs e)
        {
            btnPrepB.Enabled = false;
            string prevText = btnPrepB.Text;
            SetPrepProgress(0, "Starting Prepare Steam B...");
            btnPrepB.Text = "Preparing... 0%";
            var progress = new Progress<(int Percent, string Status)>(update =>
            {
                if (IsDisposed) return;
                SetPrepProgress(update.Percent, update.Status);
                if (!btnPrepB.Enabled)
                {
                    btnPrepB.Text = "Preparing... " + update.Percent + "%";
                }
            });
            try
            {
                SaveFromUi();
                if (!TryValidateSteamPaths(out _, out string validationError))
                {
                    SetPrepProgress(0, "Prepare Steam B stopped: " + validationError);
                    Log("Error: " + validationError);
                    return;
                }

                string targetAppId = GetSelectedAppIdValue();
                Exception bgError = null;
                await Task.Run(() =>
                {
                    try
                    {
                        PrepareSteamBFolder(targetAppId, true, progress);
                    }
                    catch (Exception ex)
                    {
                        bgError = ex;
                    }
                });

                if (bgError is Win32Exception w32)
                {
                    SetPrepProgress(0, "Prepare Steam B stopped (Windows error " + w32.NativeErrorCode + ").");
                    Log("Windows error " + w32.NativeErrorCode + ": " + w32.Message);
                    return;
                }
                if (bgError != null)
                {
                    SetPrepProgress(0, "Prepare Steam B stopped: " + bgError.Message);
                    Log("Error: " + bgError.Message);
                    return;
                }

                SetPrepProgress(100, "Prepare Steam B complete (100%).");
            }
            catch (Win32Exception ex)
            {
                SetPrepProgress(0, "Prepare Steam B stopped (Windows error " + ex.NativeErrorCode + ").");
                Log("Windows error " + ex.NativeErrorCode + ": " + ex.Message);
            }
            catch (Exception ex)
            {
                SetPrepProgress(0, "Prepare Steam B stopped: " + ex.Message);
                Log("Error: " + ex.Message);
            }
            finally
            {
                btnPrepB.Text = prevText;
                btnPrepB.Enabled = true;
            }
        }

        private void SetPrepProgress(int percent, string statusText)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => SetPrepProgress(percent, statusText)));
                return;
            }
            if (toolStripProgressBar1 == null || toolStripProgressBar1.IsDisposed) return;

            int clamped = Math.Max(0, Math.Min(100, percent));
            toolStripProgressBar1.Minimum = 0;
            toolStripProgressBar1.Style = ProgressBarStyle.Continuous;

            ProgressBar innerBar = toolStripProgressBar1.ProgressBar;
            if (innerBar != null && !innerBar.IsDisposed)
            {
                if (clamped >= 100)
                {
                    innerBar.Maximum = 101;
                    innerBar.Value = 101;
                    innerBar.Maximum = 100;
                    innerBar.Value = 100;
                }
                else
                {
                    innerBar.Maximum = 100;
                    if (clamped > innerBar.Value)
                    {
                        innerBar.Value = clamped + 1;
                    }
                    innerBar.Value = clamped;
                }
            }
            else
            {
                toolStripProgressBar1.Maximum = 100;
                toolStripProgressBar1.Value = clamped;
            }

            if (!string.IsNullOrEmpty(statusText))
            {
                toolStripProgressBar1.ToolTipText = statusText;
            }
            statusStrip1?.Refresh();
        }

        private void btnSetup1_Click(object sender, EventArgs e)
        {
            try
            {
                SaveFromUi();
                StartSteam1(false);
            }
            catch (Win32Exception ex) { Log("Windows error " + ex.NativeErrorCode + ": " + ex.Message); }
            catch (Exception ex) { Log("Error: " + ex.Message); }
        }

        private async void btnSetup2_Click(object sender, EventArgs e)
        {
            btnSetup2.Enabled = false;
            try
            {
                SaveFromUi();
                string passInput = txtPass2.Text;
                string targetAppId = GetSelectedAppIdValue();
                await StartSteam2Async(false, passInput, targetAppId);
            }
            catch (Win32Exception ex) { Log("Windows error " + ex.NativeErrorCode + ": " + ex.Message); }
            catch (Exception ex) { Log("Error: " + ex.Message); }
            finally
            {
                btnSetup2.Enabled = true;
            }
        }

        private void btnKill_Click(object sender, EventArgs e)
        {
            try
            {
                SaveFromUi();
                CloseSteams();
            }
            catch (Win32Exception ex) { Log("Windows error " + ex.NativeErrorCode + ": " + ex.Message); }
            catch (Exception ex) { Log("Error: " + ex.Message); }
        }

        private void LoadToUi()
        {
            txtSteam.Text = _s.SteamExe;
            string savedB = (_s.SteamBDir ?? "").Trim();
            string tempRoot = Path.GetTempPath().TrimEnd('\\');
            bool isDeletedTempB = savedB.Length > 0
                && tempRoot.Length > 0
                && savedB.StartsWith(tempRoot + "\\", StringComparison.OrdinalIgnoreCase)
                && !Directory.Exists(savedB);
            if (savedB.Length == 0 || isDeletedTempB)
            {
                txtSteamBDir.Text = GetDefaultSteamBDir(_s.SteamExe);
            }
            else
            {
                txtSteamBDir.Text = savedB;
            }
            txtUser2.Text = _s.User2;
            chkRemember.Checked = !string.IsNullOrEmpty(_s.Pass2Protected);
            chkVpnB.Checked = _s.UseVpnForSteamB;
            txtVpnAdapter.Text = _s.VpnAdapterName;
            ScanInstalledGames(_s.AppId, false);
        }

        private void SaveFromUi()
        {
            _s.SteamExe = txtSteam.Text.Trim();
            _s.SteamBDir = txtSteamBDir.Text.Trim();
            _s.AppId = GetSelectedAppIdValue();
            _s.User2 = txtUser2.Text.Trim();
            if (chkRemember.Checked)
            {
                if (txtPass2.Text.Length > 0) _s.Pass2Protected = Settings.Protect(txtPass2.Text);
            }
            else _s.Pass2Protected = "";
            _s.UseVpnForSteamB = chkVpnB.Checked;
            _s.VpnAdapterName = txtVpnAdapter.Text.Trim();
            _s.Save();
        }

        private string GetSelectedAppIdValue()
        {
            if (cmbGame.SelectedItem is InstalledGameInfo info) return info.AppId;
            string raw = (cmbGame.Text ?? "").Trim();
            if (raw.Equals(ALL_GAMES_OPTION, StringComparison.OrdinalIgnoreCase) || raw.Equals("*", StringComparison.Ordinal))
            {
                return "*";
            }
            int openParen = raw.LastIndexOf('(');
            int closeParen = raw.LastIndexOf(')');
            if (openParen >= 0 && closeParen > openParen + 1)
            {
                string inside = raw.Substring(openParen + 1, closeParen - openParen - 1).Trim();
                if (inside.All(char.IsDigit)) return inside;
            }
            return raw;
        }

        private void ScanInstalledGames(string preferredAppId, bool logSummary)
        {
            cmbGame.BeginUpdate();
            try
            {
                cmbGame.Items.Clear();
                cmbGame.Items.Add(ALL_GAMES_OPTION);

                string steamExe = (txtSteam.Text ?? "").Trim();
                List<InstalledGameInfo> games = File.Exists(steamExe)
                    ? DiscoverInstalledGames(Path.GetDirectoryName(steamExe), false)
                    : new List<InstalledGameInfo>();

                RefreshKnownGameExes((txtSteamBDir.Text ?? "").Trim(), games);

                int matchIndex = -1;
                string want = (preferredAppId ?? "").Trim();
                if (want.Equals("*", StringComparison.Ordinal)) matchIndex = 0;

                for (int i = 0; i < games.Count; i++)
                {
                    int idx = cmbGame.Items.Add(games[i]);
                    if (matchIndex < 0 && games[i].AppId.Equals(want, StringComparison.OrdinalIgnoreCase))
                    {
                        matchIndex = idx;
                    }
                }

                if (matchIndex >= 0)
                {
                    cmbGame.SelectedIndex = matchIndex;
                }
                else if (want.Length > 0)
                {
                    cmbGame.Text = want;
                }
                else
                {
                    cmbGame.SelectedIndex = 0;
                }

                if (logSummary)
                {
                    Log("Scanned Steam libraries: found " + games.Count + " installed game(s).");
                }
            }
            finally
            {
                cmbGame.EndUpdate();
            }
        }

        private void Log(string m)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => Log(m))); return; }
            txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss ") + m + Environment.NewLine);
        }

        private string Args(string ipcName, bool launchGame, bool chooser)
        {
            string a = "-master_ipc_name_override " + ipcName;
            if (chooser) a += " -userchooser";
            if (launchGame && !string.IsNullOrWhiteSpace(_s.AppId) && !_s.AppId.Equals("*", StringComparison.Ordinal))
            {
                a += " -applaunch " + _s.AppId;
            }
            return a;
        }

        private void CheckSteamExe()
        {
            if (string.IsNullOrWhiteSpace(_s.SteamExe) || !File.Exists(_s.SteamExe))
            {
                throw new FileNotFoundException("steam.exe not found: " + _s.SteamExe);
            }
        }

        // Steam A: your normal Windows user
        private void StartSteam1(bool launchGame)
        {
            if (string.IsNullOrWhiteSpace(_s.SteamExe) || !File.Exists(_s.SteamExe))
            {
                Log("Error: steam.exe not found: " + _s.SteamExe);
                return;
            }
            var psi = new ProcessStartInfo(_s.SteamExe, Args("steamA", launchGame, false))
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(_s.SteamExe)
            };
            Process.Start(psi);
            Log("Started Steam A" + (launchGame ? " + game" : "") + " as " + Environment.UserName);
        }

        // Steam B: second Windows user, dedicated Steam B folder + junctions, active VPN check
        private async Task StartSteam2Async(bool launchGame, string passInput, string targetAppId)
        {
            if (!TryValidateSteamPaths(out _, out string validationError))
            {
                Log("Error: " + validationError);
                return;
            }
            if (string.IsNullOrEmpty(_s.User2))
            {
                Log("Error: Enter the second Windows user name.");
                return;
            }

            string pass = passInput ?? "";
            if (pass.Length == 0 && !string.IsNullOrEmpty(_s.Pass2Protected)) pass = Settings.Unprotect(_s.Pass2Protected);
            if (pass.Length == 0)
            {
                Log("Error: Enter the second Windows user's password.");
                return;
            }

            string vpnNote = "";
            if (_s.UseVpnForSteamB)
            {
                string vpnIp = VerifyActiveVpnIp(_s.VpnAdapterName);
                vpnNote = " [VPN active: " + vpnIp + "]";
            }

            string steamBExe = null;
            Exception bgError = null;
            await Task.Run(() =>
            {
                try
                {
                    steamBExe = PrepareSteamBFolder(targetAppId, false);
                }
                catch (Exception ex)
                {
                    bgError = ex;
                }
            });

            if (bgError is Win32Exception w32)
            {
                Log("Windows error " + w32.NativeErrorCode + ": " + w32.Message);
                return;
            }
            if (bgError != null)
            {
                Log("Error: " + bgError.Message);
                return;
            }

            string steamBDir = Path.GetDirectoryName(steamBExe);

            var sec = new SecureString();
            foreach (char c in pass) sec.AppendChar(c);
            sec.MakeReadOnly();

            string user = _s.User2, domain = Environment.MachineName;
            int slash = user.IndexOf('\\');
            if (slash > 0) { domain = user.Substring(0, slash); user = user.Substring(slash + 1); }

            string steamArgs = Args("steamB", launchGame, !launchGame);
            var psi = new ProcessStartInfo(steamBExe, steamArgs)
            {
                UseShellExecute = false,
                WorkingDirectory = steamBDir,
                UserName = user,
                Domain = domain,
                Password = sec,
                LoadUserProfile = true
            };

            Process.Start(psi);
            Log("Started Steam B" + (launchGame ? " + game" : " (sign-in)") + " from " + steamBDir + " as " + domain + "\\" + user + vpnNote);
        }

        private static string GetDefaultSteamBDir(string steamExe)
        {
            string trimmed = (steamExe ?? "").Trim();
            if (trimmed.Length > 0)
            {
                try
                {
                    string steamDir = Path.GetDirectoryName(trimmed);
                    if (!string.IsNullOrEmpty(steamDir))
                    {
                        return Path.Combine(steamDir, "dual");
                    }
                }
                catch { }
            }
            string root = Path.GetPathRoot(Environment.SystemDirectory);
            return Path.Combine(root, "MultiSteam_SteamB");
        }

        private bool TryValidateSteamPaths(out string effectiveSteamBDir, out string errorMessage)
        {
            effectiveSteamBDir = "";
            errorMessage = "";

            string steamExe = (_s.SteamExe ?? "").Trim();
            if (steamExe.Length == 0 || !File.Exists(steamExe))
            {
                errorMessage = "steam.exe not found: " + steamExe;
                return false;
            }

            string dir = (_s.SteamBDir ?? "").Trim();
            if (dir.Length == 0) dir = GetDefaultSteamBDir(steamExe);
            if (!Path.IsPathRooted(dir))
            {
                string exampleDir = GetDefaultSteamBDir(steamExe);
                errorMessage = "Steam B folder must be a full path (for example " + exampleDir + ").";
                return false;
            }

            string fullA;
            string fullB;
            try
            {
                fullA = Path.GetFullPath(Path.GetDirectoryName(steamExe)).TrimEnd('\\');
                fullB = Path.GetFullPath(dir).TrimEnd('\\');
            }
            catch (Exception ex)
            {
                errorMessage = "Invalid Steam folder path: " + ex.Message;
                return false;
            }

            if (fullA.Equals(fullB, StringComparison.OrdinalIgnoreCase)
                || fullA.StartsWith(fullB + "\\", StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "Steam B folder cannot be Steam A's root folder or a parent folder above it.";
                return false;
            }

            if (fullB.StartsWith(fullA + "\\", StringComparison.OrdinalIgnoreCase))
            {
                string rel = fullB.Substring(fullA.Length + 1);
                int sep = rel.IndexOf('\\');
                string firstSeg = sep >= 0 ? rel.Substring(0, sep) : rel;
                if (RESERVED_STEAM_DIRS.Any(r => r.Equals(firstSeg, StringComparison.OrdinalIgnoreCase)))
                {
                    errorMessage =
                        "Steam B folder cannot be placed inside Steam's internal '" + firstSeg +
                        "' folder. Pick '" + Path.Combine(fullA, "dual") + "' or another folder/drive.";
                    return false;
                }
            }

            string myProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\');
            if (myProfile.Length > 0 && (fullB.Equals(myProfile, StringComparison.OrdinalIgnoreCase)
                || fullB.StartsWith(myProfile + "\\", StringComparison.OrdinalIgnoreCase)))
            {
                errorMessage =
                    "Do not place Steam B inside your personal Windows user profile (" + myProfile +
                    ") because Windows blocks Account B from entering it. Pick '" + Path.Combine(fullA, "dual") + "' or any drive folder.";
                return false;
            }

            string bRoot = Path.GetPathRoot(fullB);
            if (!string.IsNullOrEmpty(bRoot))
            {
                DriveInfo drive;
                try
                {
                    drive = new DriveInfo(bRoot);
                }
                catch (Exception ex)
                {
                    errorMessage = "Invalid drive " + bRoot + ": " + ex.Message;
                    return false;
                }

                if (!drive.IsReady)
                {
                    errorMessage = "Drive " + bRoot + " is not ready or disconnected.";
                    return false;
                }
                if (!string.Equals(drive.DriveFormat, "NTFS", StringComparison.OrdinalIgnoreCase))
                {
                    errorMessage =
                        "Drive " + bRoot + " is formatted as " + drive.DriveFormat +
                        ". Steam B 0-GB game junctions require an NTFS internal or external drive.";
                    return false;
                }
            }

            effectiveSteamBDir = fullB;
            return true;
        }

        private string GetEffectiveSteamBDir()
        {
            if (!TryValidateSteamPaths(out string fullB, out string err))
            {
                throw new InvalidOperationException(err);
            }
            return fullB;
        }

        private string PrepareSteamBFolder(
            string targetAppId,
            bool verbose,
            IProgress<(int Percent, string Status)> progress = null)
        {
            progress?.Report((5, "Validating Steam paths and target drive..."));
            CheckSteamExe();
            string steamDir = Path.GetDirectoryName(_s.SteamExe);
            string steamBDir = GetEffectiveSteamBDir();

            NTAccount user2Account = TryResolveUser2Account();

            progress?.Report((12, "Creating Steam B folders and copying steam.exe..."));
            Directory.CreateDirectory(steamBDir);
            GrantModifyOnDirectory(steamBDir, user2Account);

            string dstSteamExe = Path.Combine(steamBDir, "steam.exe");
            if (!File.Exists(dstSteamExe) || File.GetLastWriteTimeUtc(_s.SteamExe) > File.GetLastWriteTimeUtc(dstSteamExe))
            {
                try { File.Copy(_s.SteamExe, dstSteamExe, true); }
                catch (IOException) when (File.Exists(dstSteamExe)) { }
            }
            GrantModifyOnFile(dstSteamExe, user2Account);

            string dstSteamApps = Path.Combine(steamBDir, "steamapps");
            Directory.CreateDirectory(dstSteamApps);
            GrantModifyOnDirectory(dstSteamApps, user2Account);

            string dstCommon = Path.Combine(dstSteamApps, "common");
            Directory.CreateDirectory(dstCommon);
            GrantModifyOnDirectory(dstCommon, user2Account);

            progress?.Report((20, "Scanning installed Steam games..."));
            List<InstalledGameInfo> allInstalled = DiscoverInstalledGames(steamDir, true);
            var toPrepare = new List<InstalledGameInfo>();
            string want = (targetAppId ?? "").Trim();

            if (want.Equals("*", StringComparison.Ordinal))
            {
                toPrepare.AddRange(allInstalled);
            }
            else if (want.Length > 0)
            {
                InstalledGameInfo selected = allInstalled.FirstOrDefault(g => g.AppId.Equals(want, StringComparison.OrdinalIgnoreCase));
                if (selected != null)
                {
                    toPrepare.Add(selected);
                }
                else if (verbose)
                {
                    Log("Warning: App ID " + want + " was not found in any Steam library.");
                }

                InstalledGameInfo redist = allInstalled.FirstOrDefault(g => g.AppId.Equals(STEAMWORKS_SHARED_APPID, StringComparison.Ordinal));
                if (redist != null && !toPrepare.Any(g => g.AppId.Equals(STEAMWORKS_SHARED_APPID, StringComparison.Ordinal)))
                {
                    toPrepare.Add(redist);
                }
            }

            var splitGameExes = new List<string>();
            int preparedGames = 0;

            for (int gIdx = 0; gIdx < toPrepare.Count; gIdx++)
            {
                InstalledGameInfo game = toPrepare[gIdx];
                double sliceStart = 22.0 + (72.0 * gIdx / toPrepare.Count);
                double sliceEnd = 22.0 + (72.0 * (gIdx + 1) / toPrepare.Count);
                string stepLabel = "Preparing " + game.Name + "...";
                progress?.Report(((int)Math.Round(sliceStart), stepLabel));

                string dstAcf = Path.Combine(dstSteamApps, Path.GetFileName(game.AcfPath));
                if (!File.Exists(dstAcf) || File.GetLastWriteTimeUtc(game.AcfPath) > File.GetLastWriteTimeUtc(dstAcf))
                {
                    File.Copy(game.AcfPath, dstAcf, true);
                }
                GrantModifyOnFile(dstAcf, user2Account);

                string srcGameDir = Path.Combine(game.SteamAppsDir, "common", game.InstallDir);
                if (!Directory.Exists(srcGameDir))
                {
                    progress?.Report(((int)Math.Round(sliceEnd), stepLabel));
                    continue;
                }

                string dstGameDir = Path.Combine(dstCommon, game.InstallDir);
                var foundExes = new List<string>();
                Action<double> itemProgress = progress == null
                    ? null
                    : fraction =>
                    {
                        int pct = (int)Math.Round(sliceStart + ((sliceEnd - sliceStart) * fraction));
                        progress.Report((pct, stepLabel));
                    };

                MirrorGameDirectory(srcGameDir, dstGameDir, user2Account, foundExes, itemProgress);

                if (!game.AppId.Equals(STEAMWORKS_SHARED_APPID, StringComparison.Ordinal))
                {
                    preparedGames++;
                    string primaryExe = PickPrimaryGameExe(foundExes, game.InstallDir);
                    if (primaryExe.Length > 0 && !splitGameExes.Contains(primaryExe, StringComparer.OrdinalIgnoreCase))
                    {
                        splitGameExes.Add(primaryExe);
                    }
                }
            }

            progress?.Report((97, "Refreshing dual-game cache..."));
            RefreshKnownGameExes(
                steamBDir,
                allInstalled.Where(g => !g.AppId.Equals(STEAMWORKS_SHARED_APPID, StringComparison.Ordinal)).ToList());

            if (verbose)
            {
                Log("Prepared Steam B folder: " + steamBDir + " (" + preparedGames + " game(s) ready).");
                Log("ProtonVPN Split Tunneling (Included apps) -> add: " + dstSteamExe);
                string webHelper = Path.Combine(steamBDir, "bin", "cef", "cef.win7x64", "steamwebhelper.exe");
                if (File.Exists(webHelper))
                {
                    Log("ProtonVPN Split Tunneling (Included apps) -> add: " + webHelper);
                }
                foreach (string exePath in splitGameExes)
                {
                    Log("ProtonVPN Split Tunneling (Included apps) -> add: " + exePath);
                }
            }

            progress?.Report((100, "Prepare Steam B complete (100%)."));
            return dstSteamExe;
        }

        private static void MirrorGameDirectory(
            string srcDir,
            string dstDir,
            NTAccount user2Account,
            List<string> copiedExes,
            Action<double> onRootItemProgress = null)
        {
            if (!DirectoryHasExecutable(srcDir))
            {
                if (!Directory.Exists(dstDir))
                {
                    CreateDirectoryJunction(dstDir, srcDir);
                }
                onRootItemProgress?.Invoke(1.0);
                return;
            }

            if (Directory.Exists(dstDir))
            {
                var existingInfo = new DirectoryInfo(dstDir);
                if ((existingInfo.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    Directory.Delete(dstDir, false);
                }
            }

            Directory.CreateDirectory(dstDir);
            GrantModifyOnDirectory(dstDir, user2Account);

            bool sameRoot = string.Equals(
                Path.GetPathRoot(srcDir),
                Path.GetPathRoot(dstDir),
                StringComparison.OrdinalIgnoreCase);

            string[] files = Directory.GetFiles(srcDir);
            string[] subDirs = Directory.GetDirectories(srcDir);
            int totalItems = files.Length + subDirs.Length;
            int doneItems = 0;

            foreach (string srcFile in files)
            {
                string name = Path.GetFileName(srcFile);
                string dstFile = Path.Combine(dstDir, name);
                bool isExe = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);

                var srcInfo = new FileInfo(srcFile);
                if (!isExe && sameRoot && srcInfo.Length > COPY_FILE_LIMIT_BYTES)
                {
                    if (!File.Exists(dstFile))
                    {
                        if (!CreateHardLink(dstFile, srcFile, IntPtr.Zero))
                        {
                            File.Copy(srcFile, dstFile, true);
                        }
                    }
                }
                else
                {
                    if (!File.Exists(dstFile) || srcInfo.LastWriteTimeUtc > File.GetLastWriteTimeUtc(dstFile))
                    {
                        try { File.Copy(srcFile, dstFile, true); }
                        catch (IOException) when (File.Exists(dstFile)) { }
                    }
                    GrantModifyOnFile(dstFile, user2Account);
                }

                if (isExe)
                {
                    copiedExes.Add(dstFile);
                }

                doneItems++;
                if (onRootItemProgress != null && totalItems > 0)
                {
                    onRootItemProgress((double)doneItems / totalItems);
                }
            }

            foreach (string srcSub in subDirs)
            {
                string subName = Path.GetFileName(srcSub);
                string dstSub = Path.Combine(dstDir, subName);
                MirrorGameDirectory(srcSub, dstSub, user2Account, copiedExes, null);

                doneItems++;
                if (onRootItemProgress != null && totalItems > 0)
                {
                    onRootItemProgress((double)doneItems / totalItems);
                }
            }

            if (onRootItemProgress != null && totalItems == 0)
            {
                onRootItemProgress(1.0);
            }
        }

        private static bool DirectoryHasExecutable(string dirPath)
        {
            try
            {
                var opts = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = true,
                    AttributesToSkip = FileAttributes.ReparsePoint
                };
                return Directory.EnumerateFiles(dirPath, "*.exe", opts).Any();
            }
            catch
            {
                return false;
            }
        }

        private static string PickPrimaryGameExe(List<string> exes, string installDir)
        {
            if (exes == null || exes.Count == 0) return "";
            var candidates = exes.Where(p => !IsHelperExecutable(Path.GetFileName(p))).ToList();
            if (candidates.Count == 0) candidates = exes;

            string cleanInstall = (installDir ?? "").Replace(" ", "");
            string byShipping = candidates.FirstOrDefault(p =>
                Path.GetFileName(p).EndsWith("-Win64-Shipping.exe", StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(byShipping)) return byShipping;

            string byName = candidates.FirstOrDefault(p =>
                cleanInstall.Length > 0 &&
                Path.GetFileNameWithoutExtension(p).Replace(" ", "").Contains(cleanInstall, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(byName)) return byName;

            return candidates
                .OrderByDescending(p => File.Exists(p) ? new FileInfo(p).Length : 0L)
                .First();
        }

        private static bool IsHelperExecutable(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return true;
            string lower = fileName.ToLowerInvariant();
            return lower.Contains("crash")
                || lower.Contains("unins")
                || lower.Contains("redist")
                || lower.Contains("setup")
                || lower.Contains("dxsetup")
                || lower.Contains("vcredist")
                || lower.Contains("dotnet")
                || lower.Contains("easyanticheat")
                || lower.Contains("battleye");
        }

        private static List<InstalledGameInfo> DiscoverInstalledGames(string steamDir, bool includeRedist)
        {
            var results = new List<InstalledGameInfo>();
            if (string.IsNullOrEmpty(steamDir) || !Directory.Exists(steamDir)) return results;

            var steamAppsDirs = new List<string>();
            string primary = Path.Combine(steamDir, "steamapps");
            if (Directory.Exists(primary)) steamAppsDirs.Add(primary);

            string vdf = Path.Combine(primary, "libraryfolders.vdf");
            if (File.Exists(vdf))
            {
                foreach (string line in File.ReadAllLines(vdf))
                {
                    string libPath = ReadVdfValue(line, "path");
                    if (!string.IsNullOrEmpty(libPath))
                    {
                        string candidate = Path.Combine(libPath, "steamapps");
                        if (Directory.Exists(candidate) && !steamAppsDirs.Any(d => d.Equals(candidate, StringComparison.OrdinalIgnoreCase)))
                        {
                            steamAppsDirs.Add(candidate);
                        }
                    }
                }
            }

            foreach (string sa in steamAppsDirs)
            {
                string[] manifests;
                try { manifests = Directory.GetFiles(sa, "appmanifest_*.acf"); }
                catch { continue; }

                foreach (string acf in manifests)
                {
                    string foundId = "";
                    string foundName = "";
                    string foundInstall = "";
                    try
                    {
                        foreach (string line in File.ReadAllLines(acf))
                        {
                            if (foundId.Length == 0) foundId = ReadVdfValue(line, "appid") ?? "";
                            if (foundName.Length == 0) foundName = ReadVdfValue(line, "name") ?? "";
                            if (foundInstall.Length == 0) foundInstall = ReadVdfValue(line, "installdir") ?? "";
                            if (foundId.Length > 0 && foundName.Length > 0 && foundInstall.Length > 0) break;
                        }
                    }
                    catch { continue; }

                    if (foundId.Length == 0 || foundInstall.Length == 0) continue;
                    if (!includeRedist && foundId.Equals(STEAMWORKS_SHARED_APPID, StringComparison.Ordinal)) continue;
                    if (results.Any(r => r.AppId.Equals(foundId, StringComparison.OrdinalIgnoreCase))) continue;

                    results.Add(new InstalledGameInfo
                    {
                        AppId = foundId,
                        Name = foundName.Length > 0 ? foundName : foundInstall,
                        InstallDir = foundInstall,
                        SteamAppsDir = sa,
                        AcfPath = acf
                    });
                }
            }

            return results.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string ReadVdfValue(string line, string key)
        {
            string trimmed = line.Trim();
            string prefix = "\"" + key + "\"";
            if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
            int q1 = trimmed.IndexOf('"', prefix.Length);
            if (q1 < 0) return null;
            int q2 = trimmed.LastIndexOf('"');
            if (q2 <= q1) return null;
            return trimmed.Substring(q1 + 1, q2 - q1 - 1).Replace("\\\\", "\\");
        }

        private static void CreateDirectoryJunction(string linkPath, string targetPath)
        {
            string args = "/S /C \"mklink /J \"" + linkPath + "\" \"" + targetPath + "\"\"";
            var psi = new ProcessStartInfo("cmd.exe", args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (var p = Process.Start(psi))
            {
                Task<string> outTask = p.StandardOutput.ReadToEndAsync();
                Task<string> errTask = p.StandardError.ReadToEndAsync();
                p.WaitForExit();
                Task.WaitAll(outTask, errTask);
                if (p.ExitCode != 0 && !Directory.Exists(linkPath))
                {
                    throw new IOException("mklink /J failed for " + linkPath + ": " + errTask.Result.Trim());
                }
            }
        }

        private NTAccount TryResolveUser2Account()
        {
            string rawUser = (_s.User2 ?? "").Trim();
            if (rawUser.Length == 0) return null;
            string account = rawUser.Contains("\\") ? rawUser : (Environment.MachineName + "\\" + rawUser);
            return new NTAccount(account);
        }

        private static void GrantModifyOnDirectory(string dirPath, NTAccount account)
        {
            if (account == null || string.IsNullOrEmpty(dirPath) || !Directory.Exists(dirPath)) return;
            try
            {
                var dirInfo = new DirectoryInfo(dirPath);
                if ((dirInfo.Attributes & FileAttributes.ReparsePoint) != 0) return;
                DirectorySecurity acl = dirInfo.GetAccessControl();
                var rule = new FileSystemAccessRule(
                    account,
                    FileSystemRights.Modify,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None,
                    AccessControlType.Allow);
                acl.SetAccessRule(rule);
                dirInfo.SetAccessControl(acl);
            }
            catch (IdentityNotMappedException)
            {
                throw new InvalidOperationException("Windows user '" + account.Value + "' was not found on this PC.");
            }
            catch (UnauthorizedAccessException) { }
            catch { }
        }

        private static void GrantModifyOnFile(string filePath, NTAccount account)
        {
            if (account == null || string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;
            try
            {
                var fileInfo = new FileInfo(filePath);
                FileSecurity acl = fileInfo.GetAccessControl();
                var rule = new FileSystemAccessRule(
                    account,
                    FileSystemRights.Modify,
                    InheritanceFlags.None,
                    PropagationFlags.None,
                    AccessControlType.Allow);
                acl.SetAccessRule(rule);
                fileInfo.SetAccessControl(acl);
            }
            catch (UnauthorizedAccessException) { }
            catch { }
        }

        private string VerifyActiveVpnIp(string adapterOrIp)
        {
            string target = (adapterOrIp ?? "").Trim();
            if (target.Length == 0) throw new InvalidOperationException("Enter the VPN IP or adapter name (for example ProtonVPN).");

            NetworkInterface[] active = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .ToArray();

            if (IPAddress.TryParse(target, out IPAddress parsedIp) && parsedIp.AddressFamily == AddressFamily.InterNetwork)
            {
                bool ipUp = active.Any(n => n.GetIPProperties().UnicastAddresses.Any(u => u.Address.Equals(parsedIp)));
                if (!ipUp) throw new InvalidOperationException("VPN IP " + target + " is not active on any connected adapter. Connect ProtonVPN first.");
                return target;
            }

            if (target.StartsWith("{", StringComparison.Ordinal) && target.EndsWith("}", StringComparison.Ordinal))
            {
                NetworkInterface byGuid = active.FirstOrDefault(n => n.Id.Equals(target, StringComparison.OrdinalIgnoreCase));
                if (byGuid == null) throw new InvalidOperationException("VPN adapter GUID " + target + " is not connected. Connect ProtonVPN first.");
                UnicastIPAddressInformation guidIp = byGuid.GetIPProperties().UnicastAddresses
                    .FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork);
                return guidIp != null ? guidIp.Address.ToString() : byGuid.Id;
            }

            string altMatch = target.Equals("ProtonVPN", StringComparison.OrdinalIgnoreCase) ? "Proton" : target;
            foreach (NetworkInterface ni in active)
            {
                bool matches = ni.Name.Contains(target, StringComparison.OrdinalIgnoreCase)
                    || ni.Description.Contains(target, StringComparison.OrdinalIgnoreCase)
                    || ni.Name.Contains(altMatch, StringComparison.OrdinalIgnoreCase)
                    || ni.Description.Contains(altMatch, StringComparison.OrdinalIgnoreCase);
                if (!matches) continue;

                foreach (UnicastIPAddressInformation uni in ni.GetIPProperties().UnicastAddresses)
                {
                    if (uni.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    byte[] b = uni.Address.GetAddressBytes();
                    if (b[0] == 169 && b[1] == 254) continue;
                    string ip = uni.Address.ToString();
                    Log("Verified active VPN adapter '" + ni.Name + "' (" + ip + ")");
                    return ip;
                }
            }

            throw new InvalidOperationException("No connected VPN adapter matching '" + target + "' was found. Connect ProtonVPN first.");
        }

        private void CloseSteams()
        {
            foreach (var p in Process.GetProcessesByName("steam"))
            {
                try { p.Kill(); } catch (Exception ex) { Log("Could not close steam pid " + p.Id + ": " + ex.Message); }
            }
            Log("Close request sent to Steam A processes.");
            if (!string.IsNullOrEmpty(_s.User2)) KillSteamB();
        }

        private void RefreshKnownGameExes(string steamBDir, List<InstalledGameInfo> installedGames)
        {
            var allNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var byApp = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            if (installedGames == null)
            {
                installedGames = new List<InstalledGameInfo>();
                foreach (object item in cmbGame.Items)
                {
                    if (item is InstalledGameInfo g) installedGames.Add(g);
                }
            }

            string cleanB = (steamBDir ?? "").Trim();
            string commonB = "";
            if (cleanB.Length > 0)
            {
                try { commonB = Path.Combine(cleanB, "steamapps", "common"); }
                catch { commonB = ""; }
            }

            foreach (InstalledGameInfo game in installedGames)
            {
                if (game == null || string.IsNullOrEmpty(game.AppId) || string.IsNullOrEmpty(game.InstallDir)) continue;
                var appSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (commonB.Length > 0)
                {
                    string preparedDir = Path.Combine(commonB, game.InstallDir);
                    CollectGameExeNames(preparedDir, true, appSet);
                }

                if (!string.IsNullOrEmpty(game.SteamAppsDir))
                {
                    string srcGameDir = Path.Combine(game.SteamAppsDir, "common", game.InstallDir);
                    CollectGameExeNames(srcGameDir, false, appSet);
                    string win64Dir = Path.Combine(srcGameDir, "Binaries", "Win64");
                    CollectGameExeNames(win64Dir, false, appSet);
                    string engineBinDir = Path.Combine(srcGameDir, game.InstallDir.Replace(" ", ""), "Binaries", "Win64");
                    CollectGameExeNames(engineBinDir, false, appSet);
                }

                if (appSet.Count > 0)
                {
                    byApp[game.AppId] = appSet;
                    foreach (string n in appSet) allNames.Add(n);
                }
            }

            if (commonB.Length > 0 && Directory.Exists(commonB))
            {
                CollectGameExeNames(commonB, true, allNames);
            }

            lock (_gameCacheLock)
            {
                _knownGameExes = allNames;
                if (byApp.Count > 0) _gameExesByAppId = byApp;
            }
        }

        private static void CollectGameExeNames(string dirPath, bool recurseNonJunctions, HashSet<string> target)
        {
            if (string.IsNullOrEmpty(dirPath) || !Directory.Exists(dirPath)) return;
            try
            {
                var opts = new EnumerationOptions
                {
                    RecurseSubdirectories = recurseNonJunctions,
                    IgnoreInaccessible = true,
                    AttributesToSkip = FileAttributes.ReparsePoint
                };
                foreach (string exePath in Directory.EnumerateFiles(dirPath, "*.exe", opts))
                {
                    string fileName = Path.GetFileName(exePath);
                    if (IsHelperExecutable(fileName)) continue;
                    string procName = Path.GetFileNameWithoutExtension(exePath);
                    if (string.IsNullOrEmpty(procName) || NON_GAME_PROCESS_NAMES.Contains(procName)) continue;
                    target.Add(procName);
                }
            }
            catch { }
        }

        // ---- Auto-close Steam B after its game exits (works for any game + launcher handoffs) ----
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint TOKEN_QUERY = 0x0008;
        private const int TOKEN_USER_CLASS = 1;
        private const int ERROR_ACCESS_DENIED = 5;

        [StructLayout(LayoutKind.Sequential)]
        private struct SID_AND_ATTRIBUTES
        {
            public IntPtr Sid;
            public uint Attributes;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr ProcessHandle, uint DesiredAccess, out IntPtr TokenHandle);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool GetTokenInformation(
            IntPtr TokenHandle,
            int TokenInformationClass,
            IntPtr TokenInformation,
            int TokenInformationLength,
            out int ReturnLength);

        private int _bPid;
        private string _bGameExe = "";
        private bool _closingB;

        private async void monTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (_closingB || string.IsNullOrWhiteSpace(_s.User2)) return;

                if (_bPid == 0)
                {
                    if (TryFindRunningUser2Game(out int foundPid, out string foundName))
                    {
                        _bPid = foundPid;
                        _bGameExe = foundName;
                        Log("Watching " + _bGameExe + " B (pid " + _bPid + ").");
                    }
                }
                else if (!IsProcessStillRunning(_bPid))
                {
                    string exitedName = _bGameExe;
                    _bPid = 0;
                    _bGameExe = "";
                    _closingB = true;
                    Log(exitedName + " B closed. Checking for launcher handoff / closing Steam B in 8 s...");
                    await Task.Delay(8000);

                    if (TryFindRunningUser2Game(out int nextPid, out string nextName))
                    {
                        _bPid = nextPid;
                        _bGameExe = nextName;
                        _closingB = false;
                        Log("Watching " + _bGameExe + " B (pid " + _bPid + ").");
                        return;
                    }

                    if (IsSteamBRunning())
                    {
                        KillSteamB();
                    }
                    _closingB = false;
                }
            }
            catch (Exception ex) { _closingB = false; Log("Monitor error: " + ex.Message); }
        }

        private static bool IsProcessStillRunning(int pid)
        {
            if (pid <= 0) return false;
            try
            {
                using (Process p = Process.GetProcessById(pid))
                {
                    return !p.HasExited;
                }
            }
            catch (Win32Exception)
            {
                // HasExited throws Win32Exception (Access Denied) while another Windows user's process is still alive.
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private SecurityIdentifier GetCachedUser2Sid()
        {
            string raw = (_s.User2 ?? "").Trim();
            if (raw.Length == 0) return null;
            if (raw.Equals(_cachedUser2Raw, StringComparison.OrdinalIgnoreCase) && _cachedUser2Sid != null)
            {
                return _cachedUser2Sid;
            }
            try
            {
                string acct = raw.Contains("\\") ? raw : (Environment.MachineName + "\\" + raw);
                var sid = (SecurityIdentifier)new NTAccount(acct).Translate(typeof(SecurityIdentifier));
                _cachedUser2Raw = raw;
                _cachedUser2Sid = sid;
                return sid;
            }
            catch
            {
                return null;
            }
        }

        private bool IsSteamBRunning()
        {
            int mySession = Process.GetCurrentProcess().SessionId;
            SecurityIdentifier user2Sid = GetCachedUser2Sid();
            Process[] steams = Process.GetProcessesByName("steam");
            try
            {
                foreach (Process p in steams)
                {
                    if (IsProcessOwnedByUser2(p, mySession, user2Sid)) return true;
                }
                return false;
            }
            finally
            {
                foreach (Process p in steams) p.Dispose();
            }
        }

        private bool TryFindRunningUser2Game(out int pid, out string exeName)
        {
            pid = 0;
            exeName = "";

            if (!IsSteamBRunning()) return false;

            HashSet<string> knownSnapshot;
            lock (_gameCacheLock)
            {
                knownSnapshot = new HashSet<string>(_knownGameExes, StringComparer.OrdinalIgnoreCase);
            }
            if (knownSnapshot.Count == 0) return false;

            int mySession = Process.GetCurrentProcess().SessionId;
            SecurityIdentifier user2Sid = GetCachedUser2Sid();
            Process[] allProcs = Process.GetProcesses();
            try
            {
                foreach (Process p in allProcs)
                {
                    string name;
                    try { name = p.ProcessName; }
                    catch { continue; }

                    if (!knownSnapshot.Contains(name) || NON_GAME_PROCESS_NAMES.Contains(name)) continue;
                    if (IsProcessOwnedByUser2(p, mySession, user2Sid))
                    {
                        pid = p.Id;
                        exeName = name;
                        return true;
                    }
                }
                return false;
            }
            finally
            {
                foreach (Process p in allProcs) p.Dispose();
            }
        }

        private static bool IsProcessOwnedByUser2(Process proc, int mySessionId, SecurityIdentifier user2Sid)
        {
            int procSession;
            try { procSession = proc.SessionId; }
            catch { return false; }
            if (procSession != mySessionId) return false;

            if (TryGetProcessUserSid(proc.Id, out SecurityIdentifier sid, out int win32Err))
            {
                return user2Sid != null && sid.Equals(user2Sid);
            }
            return win32Err == ERROR_ACCESS_DENIED;
        }

        private static bool TryGetProcessUserSid(int pid, out SecurityIdentifier sid, out int win32Error)
        {
            sid = null;
            win32Error = 0;
            IntPtr hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc == IntPtr.Zero)
            {
                win32Error = Marshal.GetLastWin32Error();
                return false;
            }

            IntPtr hTok = IntPtr.Zero;
            IntPtr buf = IntPtr.Zero;
            try
            {
                if (!OpenProcessToken(hProc, TOKEN_QUERY, out hTok))
                {
                    win32Error = Marshal.GetLastWin32Error();
                    return false;
                }
                GetTokenInformation(hTok, TOKEN_USER_CLASS, IntPtr.Zero, 0, out int needed);
                if (needed <= 0)
                {
                    win32Error = Marshal.GetLastWin32Error();
                    return false;
                }
                buf = Marshal.AllocHGlobal(needed);
                if (!GetTokenInformation(hTok, TOKEN_USER_CLASS, buf, needed, out _))
                {
                    win32Error = Marshal.GetLastWin32Error();
                    return false;
                }
                SID_AND_ATTRIBUTES saa = Marshal.PtrToStructure<SID_AND_ATTRIBUTES>(buf);
                if (saa.Sid == IntPtr.Zero) return false;
                sid = new SecurityIdentifier(saa.Sid);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf);
                if (hTok != IntPtr.Zero) CloseHandle(hTok);
                CloseHandle(hProc);
            }
        }

        // Runs taskkill AS the second Windows user so it is allowed to end that user's Steam processes
        private void KillSteamB()
        {
            string pass = txtPass2.Text;
            if (pass.Length == 0 && !string.IsNullOrEmpty(_s.Pass2Protected)) pass = Settings.Unprotect(_s.Pass2Protected);
            if (string.IsNullOrEmpty(_s.User2) || pass.Length == 0) { Log("Cannot close Steam B: user or password missing."); return; }

            var sec = new SecureString();
            foreach (char c in pass) sec.AppendChar(c);
            sec.MakeReadOnly();

            string user = _s.User2, domain = Environment.MachineName;
            int slash = user.IndexOf('\\');
            if (slash > 0) { domain = user.Substring(0, slash); user = user.Substring(slash + 1); }

            string args = "/F /T /FI \"USERNAME eq " + domain + "\\" + user + "\" /IM steam.exe /IM steamwebhelper.exe";
            var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "taskkill.exe"), args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Environment.SystemDirectory,
                UserName = user,
                Domain = domain,
                Password = sec,
                LoadUserProfile = true
            };
            Process.Start(psi);
            Log("Closed Steam B.");
        }

        // ---- Global hotkey (Ctrl+Alt+X) and Controller (L3+R3): switch active dual game windows ----
        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_ID = 1;
        private const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2;
        private const uint GW_OWNER = 4;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] private static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        // ---- Controller: L3 + R3 (click both sticks) switches windows (XInput, works without focus) ----
        private const ushort PAD_L3 = 0x0040, PAD_R3 = 0x0080;
        private const ushort PAD_COMBO = PAD_L3 | PAD_R3;

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_GAMEPAD
        {
            public ushort wButtons; public byte bLeftTrigger, bRightTrigger;
            public short sThumbLX, sThumbLY, sThumbRX, sThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_STATE { public uint dwPacketNumber; public XINPUT_GAMEPAD Gamepad; }

        [DllImport("xinput1_4.dll")] private static extern uint XInputGetState(uint index, out XINPUT_STATE state);

        private bool _comboHeld;

        private void padTimer_Tick(object sender, EventArgs e)
        {
            bool down = false;
            for (uint i = 0; i < 4; i++)
            {
                try
                {
                    if (XInputGetState(i, out XINPUT_STATE st) == 0 && (st.Gamepad.wButtons & PAD_COMBO) == PAD_COMBO)
                    { down = true; break; }
                }
                catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException) { padTimer.Stop(); Log("XInput not available; controller switch disabled."); return; }
            }
            if (down && !_comboHeld) SwitchGameWindow();   // fire once per press
            _comboHeld = down;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID) SwitchGameWindow();
            base.WndProc(ref m);
        }

        private void SwitchGameWindow()
        {
            Dictionary<int, IntPtr> windowByPid = GetVisibleGameWindowsByPid();
            IntPtr fgHwnd = GetForegroundWindow();
            GetWindowThreadProcessId(fgHwnd, out uint fgPidRaw);
            int fgPid = (int)fgPidRaw;

            List<IntPtr> wins = FindDualGameWindows(windowByPid, fgPid);
            if (wins.Count < 2)
            {
                Log("Hotkey: fewer than 2 matching game windows found.");
                return;
            }

            int idx = wins.IndexOf(fgHwnd);
            if (idx < 0 && fgPid > 0 && windowByPid.TryGetValue(fgPid, out IntPtr mappedFg))
            {
                idx = wins.IndexOf(mappedFg);
            }
            IntPtr next = wins[(idx + 1) % wins.Count];

            if (IsIconic(next)) ShowWindow(next, 9); // SW_RESTORE
            keybd_event(0x12, 0, 0, UIntPtr.Zero);   // tap Alt so Windows allows the focus change
            keybd_event(0x12, 0, 2, UIntPtr.Zero);
            SetForegroundWindow(next);
        }

        private List<IntPtr> FindDualGameWindows(Dictionary<int, IntPtr> windowByPid, int fgPid)
        {
            int mySession = Process.GetCurrentProcess().SessionId;
            var pidsByName = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
            string fgProcName = "";

            Process[] allProcs = Process.GetProcesses();
            try
            {
                foreach (Process p in allProcs)
                {
                    int pid = p.Id;
                    if (!windowByPid.ContainsKey(pid)) continue;

                    int sess;
                    string name;
                    try
                    {
                        sess = p.SessionId;
                        name = p.ProcessName;
                    }
                    catch { continue; }

                    if (sess != mySession || string.IsNullOrEmpty(name)) continue;
                    if (pid == fgPid) fgProcName = name;
                    if (NON_GAME_PROCESS_NAMES.Contains(name)) continue;

                    if (!pidsByName.TryGetValue(name, out List<int> list))
                    {
                        list = new List<int>();
                        pidsByName[name] = list;
                    }
                    list.Add(pid);
                }
            }
            finally
            {
                foreach (Process p in allProcs) p.Dispose();
            }

            // 1. If the user is currently focused inside one of two windows of a game, switch to its twin.
            if (fgProcName.Length > 0 && pidsByName.TryGetValue(fgProcName, out List<int> fgList) && fgList.Count >= 2)
            {
                return BuildOrderedWindowList(fgList, windowByPid);
            }

            HashSet<string> selectedNames = null;
            HashSet<string> knownNames;
            string selectedAppId = GetSelectedAppIdValue();
            lock (_gameCacheLock)
            {
                if (!string.IsNullOrEmpty(selectedAppId) && !selectedAppId.Equals("*", StringComparison.Ordinal))
                {
                    _gameExesByAppId.TryGetValue(selectedAppId, out selectedNames);
                    if (selectedNames != null) selectedNames = new HashSet<string>(selectedNames, StringComparer.OrdinalIgnoreCase);
                }
                knownNames = new HashSet<string>(_knownGameExes, StringComparer.OrdinalIgnoreCase);
            }

            // 2. Check the game selected in the Steam Game dropdown.
            if (selectedNames != null)
            {
                foreach (string name in selectedNames)
                {
                    if (pidsByName.TryGetValue(name, out List<int> list) && list.Count >= 2)
                    {
                        return BuildOrderedWindowList(list, windowByPid);
                    }
                }
            }

            // 3. Check any installed / prepared Steam game with 2+ windows open.
            foreach (string name in knownNames)
            {
                if (pidsByName.TryGetValue(name, out List<int> list) && list.Count >= 2)
                {
                    return BuildOrderedWindowList(list, windowByPid);
                }
            }

            // 4. Universal fallback: any non-system app with 2+ visible windows open.
            var fallback = pidsByName.Values.FirstOrDefault(l => l.Count >= 2);
            if (fallback != null)
            {
                return BuildOrderedWindowList(fallback, windowByPid);
            }

            return new List<IntPtr>();
        }

        private static List<IntPtr> BuildOrderedWindowList(List<int> pids, Dictionary<int, IntPtr> windowByPid)
        {
            return pids
                .OrderBy(id => id)
                .Select(id => windowByPid[id])
                .Where(h => h != IntPtr.Zero)
                .Distinct()
                .ToList();
        }

        private static Dictionary<int, IntPtr> GetVisibleGameWindowsByPid()
        {
            var bestWindow = new Dictionary<int, IntPtr>();
            var bestArea = new Dictionary<int, long>();

            EnumWindows((hWnd, _) =>
            {
                if (!IsWindowVisible(hWnd)) return true;
                if (GetWindow(hWnd, GW_OWNER) != IntPtr.Zero) return true;
                int exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);
                if ((exStyle & WS_EX_TOOLWINDOW) != 0) return true;

                long area = 1;
                if (!IsIconic(hWnd))
                {
                    if (!GetWindowRect(hWnd, out RECT r)) return true;
                    int w = r.Right - r.Left;
                    int h = r.Bottom - r.Top;
                    if (w < 100 || h < 100) return true;
                    area = (long)w * h;
                }

                GetWindowThreadProcessId(hWnd, out uint rawPid);
                int pid = (int)rawPid;
                if (pid <= 0) return true;

                if (!bestArea.TryGetValue(pid, out long prev) || area > prev)
                {
                    bestArea[pid] = area;
                    bestWindow[pid] = hWnd;
                }
                return true;
            }, IntPtr.Zero);

            return bestWindow;
        }

        private void toolStripSplitButton1_ButtonClick(object sender, EventArgs e)
        {
            using (var about = new AboutBox())
            {
                about.ShowDialog(this);
            }
        }
    }
}
