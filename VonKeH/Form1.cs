using System;
using System.Drawing;
using System.Windows.Forms;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;
using CmlLib.Core.ProcessBuilder;

namespace VonKeH
{
    public partial class Form1 : Form
    {
        private MSession session;
        private Label lblStatus;
        private Button btnLaunch;
        private Button btnLogin;
        private Button btnLogout;
        private ProgressBar progressBar;
        private Button btnSelectVersion;
        private Panel versionPanel;
        private string selectedVersion = "26.4.1";
        private bool isScaled = false;

        private readonly Size originalBtnLaunchSize = new Size(300, 55);
        private readonly Size originalBtnNormalSize = new Size(200, 35);
        private readonly Size originalVersionPanelSize = new Size(320, 220);

        public Form1()
        {
            InitializeComponent();
            this.Text = "VonKeH";
            this.Size = new Size(500, 420);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(30, 30, 30);
            this.ForeColor = Color.White;
            this.MinimumSize = new Size(500, 420);

            lblStatus = new Label
            {
                Text = "Status: Niezalogowany",
                Size = new Size(440, 25),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };

            btnLogin = new Button
            {
                Text = "Zaloguj się (Microsoft)",
                Size = originalBtnNormalSize,
                BackColor = Color.FromArgb(50, 50, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9)
            };
            btnLogin.FlatAppearance.BorderSize = 0;

            btnLaunch = new Button
            {
                Text = "Run Minecraft VonKeH",
                Size = originalBtnLaunchSize,
                BackColor = Color.Black,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Enabled = false
            };
            btnLaunch.FlatAppearance.BorderSize = 0;
            btnLaunch.MouseEnter += (s, e) => btnLaunch.BackColor = Color.FromArgb(0, 120, 215);
            btnLaunch.MouseLeave += (s, e) => btnLaunch.BackColor = Color.Black;

            btnSelectVersion = new Button
            {
                Text = "Wersja: " + selectedVersion,
                Size = originalBtnNormalSize,
                BackColor = Color.FromArgb(50, 50, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9)
            };
            btnSelectVersion.FlatAppearance.BorderSize = 0;

            btnLogout = new Button
            {
                Text = "Wyloguj się",
                Size = originalBtnNormalSize,
                BackColor = Color.FromArgb(50, 50, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Visible = false,
                Font = new Font("Segoe UI", 9)
            };
            btnLogout.FlatAppearance.BorderSize = 0;

            versionPanel = new Panel
            {
                Size = originalVersionPanelSize,
                BackColor = Color.FromArgb(40, 40, 40),
                Visible = false,
                BorderStyle = BorderStyle.FixedSingle
            };

            CreateVersionButtons();

            progressBar = new ProgressBar
            {
                Dock = DockStyle.Bottom,
                Height = 4,
                Style = ProgressBarStyle.Continuous
            };

            btnLogin.Click += async (s, e) => await Login(true);
            btnLogout.Click += (s, e) =>
            {
                session = null;
                lblStatus.Text = "Status: Wylogowano";
                btnLaunch.Enabled = false;
                btnLogin.Visible = true;
                btnLogout.Visible = false;
                versionPanel.Visible = false;
            };

            btnSelectVersion.Click += (s, e) =>
            {
                versionPanel.Visible = !versionPanel.Visible;
                CenterControls();
            };

            btnLaunch.Click += async (s, e) =>
            {
                try
                {
                    btnLaunch.Enabled = false;
                    lblStatus.Text = "Status: Przygotowywanie gry...";

                    var path = new MinecraftPath();
                    var launcher = new MinecraftLauncher(path);

                    launcher.FileProgressChanged += (sender, args) =>
                    {
                        this.Invoke(() =>
                        {
                            lblStatus.Text = $"[{args.ProgressedTasks}/{args.TotalTasks}] {args.Name}";
                        });
                    };

                    launcher.ByteProgressChanged += (sender, args) =>
                    {
                        if (args.TotalBytes > 0)
                        {
                            int percent = (int)(args.ProgressedBytes * 100.0 / args.TotalBytes);
                            this.Invoke(() => progressBar.Value = Math.Min(percent, 100));
                        }
                    };

                    await launcher.InstallAsync(selectedVersion);

                    var option = new MLaunchOption
                    {
                        Session = session,
                        MaximumRamMb = 6144
                    };

                    var process = await launcher.BuildProcessAsync(selectedVersion, option);
                    process.Start();

                    lblStatus.Text = "Status: Gra uruchomiona!";
                    MessageBox.Show("Minecraft został uruchomiony!");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Błąd: " + ex.Message);
                }
                finally
                {
                    btnLaunch.Enabled = true;
                    progressBar.Value = 0;
                }
            };

            this.Controls.Add(lblStatus);
            this.Controls.Add(btnLogin);
            this.Controls.Add(btnLaunch);
            this.Controls.Add(btnSelectVersion);
            this.Controls.Add(btnLogout);
            this.Controls.Add(versionPanel);
            this.Controls.Add(progressBar);

            this.Resize += (s, e) =>
            {
                HandleFullscreenScaling();
                CenterControls();
            };

            this.Load += async (s, e) =>
            {
                CenterControls();
                await Login(false);
            };
        }

        private void CreateVersionButtons()
        {
            versionPanel.Controls.Clear();

            string[] versions = {
                "26.4.1", "26.3", "1.21.11", "1.21.8", "1.21.4",
                "1.21.1", "1.20.6", "1.20.4", "1.20.1", "1.19.4",
                "1.18.2", "1.17.1", "1.16.4", "1.12.2", "1.8.9"
            };

            float scale = isScaled ? 2f : 1f;
            int btnWidth = (int)(90 * scale);
            int btnHeight = (int)(35 * scale);
            int spacingX = (int)(100 * scale);
            int spacingY = (int)(45 * scale);

            int x = 10, y = 10;
            int col = 0;

            foreach (string ver in versions)
            {
                Button btnVer = new Button
                {
                    Text = ver,
                    Size = new Size(btnWidth, btnHeight),
                    Location = new Point(x, y),
                    BackColor = Color.Black,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9 * scale, FontStyle.Bold)
                };
                btnVer.FlatAppearance.BorderSize = 0;
                btnVer.MouseEnter += (s, e) => btnVer.BackColor = Color.FromArgb(0, 120, 215);
                btnVer.MouseLeave += (s, e) => btnVer.BackColor = Color.Black;
                btnVer.Click += (s, e) =>
                {
                    selectedVersion = btnVer.Text;
                    btnSelectVersion.Text = "Wersja: " + selectedVersion;
                    versionPanel.Visible = false;
                };
                versionPanel.Controls.Add(btnVer);

                col++;
                if (col >= 3)
                {
                    col = 0;
                    x = 10;
                    y += spacingY;
                }
                else
                {
                    x += spacingX;
                }
            }
        }

        private void HandleFullscreenScaling()
        {
            bool shouldScale = this.WindowState == FormWindowState.Maximized;

            if (shouldScale && !isScaled)
            {
                isScaled = true;
                ApplyScale(2f);
            }
            else if (!shouldScale && isScaled)
            {
                isScaled = false;
                ApplyScale(1f);
            }
        }

        private void ApplyScale(float scale)
        {
            btnLaunch.Size = new Size((int)(originalBtnLaunchSize.Width * scale), (int)(originalBtnLaunchSize.Height * scale));
            btnLaunch.Font = new Font("Segoe UI", 12 * scale, FontStyle.Bold);

            btnLogin.Size = new Size((int)(originalBtnNormalSize.Width * scale), (int)(originalBtnNormalSize.Height * scale));
            btnLogin.Font = new Font("Segoe UI", 9 * scale);

            btnSelectVersion.Size = new Size((int)(originalBtnNormalSize.Width * scale), (int)(originalBtnNormalSize.Height * scale));
            btnSelectVersion.Font = new Font("Segoe UI", 9 * scale);

            btnLogout.Size = new Size((int)(originalBtnNormalSize.Width * scale), (int)(originalBtnNormalSize.Height * scale));
            btnLogout.Font = new Font("Segoe UI", 9 * scale);

            lblStatus.Font = new Font("Segoe UI", 10 * scale, FontStyle.Bold);
            lblStatus.Size = new Size((int)(440 * scale), (int)(25 * scale));

            versionPanel.Size = new Size((int)(originalVersionPanelSize.Width * scale), (int)(originalVersionPanelSize.Height * scale));
            CreateVersionButtons();

            progressBar.Height = (int)(4 * scale);
        }

        private void CenterControls()
        {
            int centerX = this.ClientSize.Width / 2;

            if (isScaled)
            {
                // Bliżej statusu przy pełnym ekranie
                lblStatus.Location = new Point(centerX - lblStatus.Width / 2, 40);
                btnLogin.Location = new Point(centerX - btnLogin.Width / 2, 100);
                btnLaunch.Location = new Point(centerX - btnLaunch.Width / 2, 180);
                btnSelectVersion.Location = new Point(centerX - btnSelectVersion.Width / 2, 300);
                btnLogout.Location = new Point(centerX - btnLogout.Width / 2, 380);
            }
            else
            {
                lblStatus.Location = new Point(centerX - lblStatus.Width / 2, 30);
                btnLogin.Location = new Point(centerX - btnLogin.Width / 2, 80);
                btnLaunch.Location = new Point(centerX - btnLaunch.Width / 2, 140);
                btnSelectVersion.Location = new Point(centerX - btnSelectVersion.Width / 2, 210);
                btnLogout.Location = new Point(centerX - btnLogout.Width / 2, 255);
            }

            versionPanel.Location = new Point(centerX - versionPanel.Width / 2, (this.ClientSize.Height - versionPanel.Height) / 2);
            versionPanel.BringToFront();
        }

        private async Task Login(bool forceInteractive)
        {
            try
            {
                lblStatus.Text = "Status: Sprawdzanie logowania...";
                var loginHandler = JELoginHandlerBuilder.BuildDefault();

                if (forceInteractive)
                {
                    session = await loginHandler.AuthenticateInteractively();
                }
                else
                {
                    try
                    {
                        session = await loginHandler.Authenticate();
                    }
                    catch
                    {
                        lblStatus.Text = "Status: Niezalogowany";
                        btnLogin.Visible = true;
                        btnLogout.Visible = false;
                        return;
                    }
                }

                lblStatus.Text = "Status: Zalogowano jako " + session.Username;
                btnLaunch.Enabled = true;
                btnLogin.Visible = false;
                btnLogout.Visible = true;
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Status: Niezalogowany";
                btnLogin.Visible = true;
                btnLogout.Visible = false;
                MessageBox.Show("Błąd logowania: " + ex.Message);
            }
        }
    }
}