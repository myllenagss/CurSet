using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CurSet
{
    public class MainForm : Form
    {
        // ==================== PALETAS DE CORES (CLARO E NOTURNO) ====================
        private static class ThemeColors
        {
            public static Color BgWindow;
            public static Color BgGridWell;
            public static Color BgCard;
            public static Color BgPreviewWell;
            public static Color PreviewBorder;
            public static Color BgControl;
            public static Color BgControlHover;
            public static Color BorderSubtle;
            public static Color BorderControl;
            public static Color TextPrimary;
            public static Color TextMuted;
            public static Color BadgeBg;
            public static Color CheckUncheckedFill;
            public static Color CheckUncheckedBorder;
            public static Color AccentCheckBlue;
            public static Color ApplyFill;
            public static Color ApplyHover;
            public static Color ApplyBorder;
            public static Color ApplyText;

            static ThemeColors()
            {
                SetLightTheme();
            }

            public static void SetLightTheme()
            {
                BgWindow = Color.FromArgb(238, 242, 246);             // #EEF2F6
                BgGridWell = Color.FromArgb(226, 232, 240);           // #E2E8F0
                BgCard = Color.White;                                 // #FFFFFF
                BgPreviewWell = Color.FromArgb(241, 245, 249);        // #F1F5F9
                PreviewBorder = Color.FromArgb(220, 227, 236);        // #DCE3EC
                BgControl = Color.FromArgb(248, 250, 252);            // #F8FAFC
                BgControlHover = Color.FromArgb(226, 232, 240);       // #E2E8F0
                BorderSubtle = Color.FromArgb(203, 213, 225);         // #CBD5E1
                BorderControl = Color.FromArgb(196, 207, 220);        // #C4CFDC
                TextPrimary = Color.FromArgb(30, 41, 59);             // #1E293B
                TextMuted = Color.FromArgb(100, 116, 139);            // #64748B
                BadgeBg = Color.FromArgb(220, 227, 236);              // #DCE3EC
                CheckUncheckedFill = Color.White;
                CheckUncheckedBorder = Color.FromArgb(180, 192, 208);
                AccentCheckBlue = Color.FromArgb(78, 137, 214);       // #4E89D6
                ApplyFill = Color.FromArgb(216, 232, 252);            // #D8E8FC (Azul clarinho)
                ApplyHover = Color.FromArgb(196, 220, 250);           // #C4DCFA
                ApplyBorder = Color.FromArgb(147, 187, 238);          // #93BBEE
                ApplyText = Color.FromArgb(29, 63, 128);              // #1D3F80
            }

            public static void SetDarkTheme()
            {
                BgWindow = Color.FromArgb(35, 41, 49);                // #232931
                BgGridWell = Color.FromArgb(27, 32, 39);              // #1B2027
                BgCard = Color.FromArgb(35, 41, 49);                  // #232931
                BgPreviewWell = Color.FromArgb(43, 50, 60);           // #2B323C
                PreviewBorder = Color.FromArgb(72, 83, 98);           // #485362
                BgControl = Color.FromArgb(45, 53, 64);               // #2D3540
                BgControlHover = Color.FromArgb(55, 65, 78);          // #37414E
                BorderSubtle = Color.FromArgb(58, 67, 80);            // #3A4350
                BorderControl = Color.FromArgb(72, 83, 98);           // #485362
                TextPrimary = Color.FromArgb(243, 244, 246);          // #F3F4F6
                TextMuted = Color.FromArgb(156, 163, 175);            // #9CA3AF
                BadgeBg = Color.FromArgb(49, 58, 70);                 // #313A46
                CheckUncheckedFill = Color.FromArgb(45, 53, 64);
                CheckUncheckedBorder = Color.FromArgb(88, 100, 117);
                AccentCheckBlue = Color.FromArgb(43, 144, 217);       // #2B90D9
                ApplyFill = Color.FromArgb(43, 77, 138);              // #2B4D8A (Azul corset)
                ApplyHover = Color.FromArgb(54, 94, 164);             // #365EA4
                ApplyBorder = Color.FromArgb(74, 118, 194);           // #4A76C2
                ApplyText = Color.FromArgb(243, 244, 246);            // #F3F4F6
            }
        }

        private Panel headerPanel = null!;
        private Panel centerWrapper = null!;
        private Panel bottomPanel = null!;
        private Label lblTitle = null!;
        private Label lblSubtitle = null!;
        private Label lblPack = null!;
        private PictureBox pbAppLogo = null!;
        private RoundedDropdownBox dropdownWrapper = null!;
        private ComboBox cbThemes = null!;
        private ModernButton btnNewPack = null!;
        private ModernButton btnDeletePack = null!;
        private ModernButton btnImportFolder = null!;
        private ModernButton btnImportZip = null!;
        private RoundedContainer gridContainer = null!;
        private FlowLayoutPanel gridPanel = null!;
        private ModernCheckBox chkStartup = null!;
        private ModernCheckBox chkTray = null!;
        private ModernButton btnRestore = null!;
        private ModernButton btnApply = null!;
        private NotifyIcon trayIcon = null!;
        private ContextMenuStrip trayMenu = null!;

        private bool allowClose = false;
        private bool isDarkMode = false;

        // Controle da animação de balanço do logo (rápida e frequente até o 1º clique)
        private bool hasClickedLogoOnce = false;
        private Image? baseLogoImage;
        private Bitmap? currentShakeFrame;
        private readonly Point logoRestLocation = new Point(24, 22);
        private readonly System.Windows.Forms.Timer shakeIntervalTimer;
        private readonly System.Windows.Forms.Timer shakeAnimTimer;
        private int shakeStep = 0;
        private readonly float[] shakeAngles = { -14f, 16f, -15f, 12f, -9f, 6f, -3f, 0f };
        private readonly int[] shakeOffsetsX = { -3, 3, -3, 2, -2, 1, -1, 0 };

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        public MainForm(bool startMinimized)
        {
            this.DoubleBuffered = true;
            ThemeColors.SetLightTheme();

            shakeIntervalTimer = new System.Windows.Forms.Timer { Interval = 900 };
            shakeIntervalTimer.Tick += (s, e) =>
            {
                if (hasClickedLogoOnce || baseLogoImage == null)
                {
                    shakeIntervalTimer.Stop();
                    return;
                }
                shakeIntervalTimer.Interval = 2200;
                StartLogoShake();
            };

            shakeAnimTimer = new System.Windows.Forms.Timer { Interval = 20 };
            shakeAnimTimer.Tick += ShakeAnimTimer_Tick;

            InitializeComponent();
            LoadEmbeddedOrCustomAppIcon();
            EnsureDefaultThemeExists();
            LoadThemes();

            chkStartup.Checked = CursorManager.IsStartupEnabled();

            if (startMinimized)
            {
                this.WindowState = FormWindowState.Minimized;
                this.ShowInTaskbar = false;
                this.Visible = false;
            }

            shakeIntervalTimer.Start();
        }

        private void InitializeComponent()
        {
            this.Text = "CurSet v1.0 — Made By: MGSS";
            this.FormBorderStyle = FormBorderStyle.None;
            this.Size = new Size(940, 640);
            this.MinimumSize = new Size(880, 580);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = ThemeColors.BgWindow;
            this.ForeColor = ThemeColors.TextPrimary;
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            this.Paint += (s, e) =>
            {
                using (Pen p = new Pen(ThemeColors.BorderSubtle, 1))
                    e.Graphics.DrawRectangle(p, 0, 0, this.Width - 1, this.Height - 1);
            };

            // Menu da Bandeja (System Tray)
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Abrir CurSet", null, (s, e) => ShowForm());
            trayMenu.Items.Add("Restaurar Padrão do Windows", null, (s, e) => BtnRestore_Click(null, null));
            trayMenu.Items.Add("-");
            trayMenu.Items.Add("Sair", null, (s, e) => { allowClose = true; Application.Exit(); });

            trayIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                ContextMenuStrip = trayMenu,
                Text = "CurSet: Ativo",
                Visible = true
            };
            trayIcon.DoubleClick += (s, e) => ShowForm();

            // ==================== CABEÇALHO ====================
            headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 148,
                BackColor = ThemeColors.BgWindow
            };
            headerPanel.MouseDown += DragWindow_MouseDown;

            Panel windowButtonsPanel = new Panel
            {
                Size = new Size(114, 32),
                Location = new Point(headerPanel.Width - 122, 8),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.Transparent
            };

            Label btnMin = CreateCaptionButton("—", 0);
            btnMin.Click += (s, e) => this.WindowState = FormWindowState.Minimized;

            Label btnMax = CreateCaptionButton("□", 38);
            btnMax.Click += (s, e) =>
            {
                this.WindowState = this.WindowState == FormWindowState.Maximized
                    ? FormWindowState.Normal
                    : FormWindowState.Maximized;
            };

            Label btnClose = CreateCaptionButton("✕", 76, isClose: true);
            btnClose.Click += (s, e) => this.Close();

            windowButtonsPanel.Controls.AddRange(new Control[] { btnMin, btnMax, btnClose });

            pbAppLogo = new PictureBox
            {
                Location = logoRestLocation,
                Size = new Size(56, 56),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                BorderStyle = BorderStyle.None,
                Cursor = Cursors.Hand
            };
            pbAppLogo.MouseClick += PbAppLogo_MouseClick;

            ToolTip logoTip = new ToolTip();
            logoTip.SetToolTip(pbAppLogo, "Clique para alternar entre Modo Claro e Modo Noturno");

            lblTitle = new Label
            {
                Text = "CurSet",
                Location = new Point(92, 22),
                AutoSize = true,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = ThemeColors.TextPrimary
            };
            lblTitle.MouseDown += DragWindow_MouseDown;

            RoundedBadge badgeVersion = new RoundedBadge("v1.0")
            {
                Location = new Point(178, 29),
                Size = new Size(44, 22)
            };

            lblSubtitle = new Label
            {
                Text = "Importe uma pasta/.zip de uma vez ou personalize cada ponteiro manualmente",
                Location = new Point(94, 57),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = ThemeColors.TextMuted
            };
            lblSubtitle.MouseDown += DragWindow_MouseDown;

            lblPack = new Label
            {
                Text = "Pacote ativo:",
                Location = new Point(24, 108),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = ThemeColors.TextPrimary
            };

            dropdownWrapper = new RoundedDropdownBox
            {
                Location = new Point(122, 101),
                Size = new Size(140, 34)
            };

            cbThemes = new ComboBox
            {
                Location = new Point(10, 6),
                Width = 122,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeColors.BgControl,
                ForeColor = ThemeColors.TextPrimary,
                Font = new Font("Segoe UI", 9.5F),
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 22
            };
            cbThemes.DrawItem += CbThemes_DrawItem;
            cbThemes.SelectedIndexChanged += (s, e) => RenderCursorCards();
            dropdownWrapper.Controls.Add(cbThemes);

            btnNewPack = new ModernButton
            {
                Text = "+ Novo",
                Location = new Point(272, 101),
                Size = new Size(88, 34),
                IconKind = VectorIconType.None
            };
            btnNewPack.Click += BtnNewPack_Click;

            btnDeletePack = new ModernButton
            {
                Text = "Excluir",
                Location = new Point(370, 101),
                Size = new Size(92, 34),
                IconKind = VectorIconType.Trash
            };
            btnDeletePack.Click += BtnDeletePack_Click;

            btnImportFolder = new ModernButton
            {
                Text = "Escolher Pasta",
                Location = new Point(headerPanel.Width - 322, 101),
                Size = new Size(146, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                IconKind = VectorIconType.Folder
            };
            btnImportFolder.Click += BtnImportFolder_Click;

            btnImportZip = new ModernButton
            {
                Text = "Importar .ZIP",
                Location = new Point(headerPanel.Width - 166, 101),
                Size = new Size(142, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                IconKind = VectorIconType.ZipBox
            };
            btnImportZip.Click += BtnImportZip_Click;

            headerPanel.Controls.AddRange(new Control[]
            {
                windowButtonsPanel, pbAppLogo, lblTitle, badgeVersion, lblSubtitle,
                lblPack, dropdownWrapper, btnNewPack, btnDeletePack, btnImportFolder, btnImportZip
            });

            // ==================== ÁREA CENTRAL DE CARTÕES ====================
            centerWrapper = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24, 4, 24, 6),
                BackColor = ThemeColors.BgWindow
            };

            gridContainer = new RoundedContainer
            {
                Dock = DockStyle.Fill,
                UseGridWellStyle = true,
                CornerRadius = 10,
                Padding = new Padding(12)
            };

            gridPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ThemeColors.BgGridWell,
                WrapContents = true
            };
            gridPanel.SizeChanged += (s, e) => AdjustCardWidths();

            gridContainer.Controls.Add(gridPanel);
            centerWrapper.Controls.Add(gridContainer);

            // ==================== RODAPÉ ====================
            bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 82,
                BackColor = ThemeColors.BgWindow
            };

            chkStartup = new ModernCheckBox
            {
                Text = "Iniciar com o Windows (Boot Rápido)",
                Location = new Point(24, 14),
                Size = new Size(310, 24)
            };
            chkStartup.CheckedChanged += (s, e) => CursorManager.SetStartup(chkStartup.Checked);

            chkTray = new ModernCheckBox
            {
                Text = "Minimizar para a bandeja (System Tray) ao fechar",
                Location = new Point(24, 44),
                Size = new Size(360, 24),
                Checked = false
            };

            btnRestore = new ModernButton
            {
                Text = "Restaurar Padrão do Windows",
                Location = new Point(bottomPanel.Width - 548, 20),
                Size = new Size(242, 42),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                IconKind = VectorIconType.Refresh
            };
            btnRestore.Click += BtnRestore_Click;

            btnApply = new ModernButton
            {
                Text = "APLICAR CURSORES NO WINDOWS",
                Location = new Point(bottomPanel.Width - 294, 20),
                Size = new Size(270, 42),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                UseApplyAccent = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                IconKind = VectorIconType.Check
            };
            btnApply.Click += BtnApply_Click;

            bottomPanel.Controls.AddRange(new Control[] { chkStartup, chkTray, btnRestore, btnApply });

            this.Controls.Add(centerWrapper);
            this.Controls.Add(headerPanel);
            this.Controls.Add(bottomPanel);

            this.AllowDrop = true;
            this.DragEnter += (s, e) =>
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effect = DragDropEffects.Copy;
            };
            this.DragDrop += Form_DragDrop;

            this.FormClosing += MainForm_FormClosing;
        }

        // ==================== ANIMAÇÃO DE BALANÇO E TROCA DE TEMA ====================

        private void StartLogoShake()
        {
            if (hasClickedLogoOnce || baseLogoImage == null) return;
            shakeStep = 0;
            shakeAnimTimer.Start();
        }

        private void ShakeAnimTimer_Tick(object? sender, EventArgs e)
        {
            if (hasClickedLogoOnce || baseLogoImage == null || shakeStep >= shakeAngles.Length)
            {
                shakeAnimTimer.Stop();
                pbAppLogo.Location = logoRestLocation;
                pbAppLogo.Image = baseLogoImage;
                currentShakeFrame?.Dispose();
                currentShakeFrame = null;
                return;
            }

            float angle = shakeAngles[shakeStep];
            int offsetX = shakeOffsetsX[shakeStep];

            pbAppLogo.Location = new Point(logoRestLocation.X + offsetX, logoRestLocation.Y);

            Bitmap nextFrame = CreateRotatedBitmap(baseLogoImage, angle);
            pbAppLogo.Image = nextFrame;

            currentShakeFrame?.Dispose();
            currentShakeFrame = nextFrame;

            shakeStep++;
        }

        private static Bitmap CreateRotatedBitmap(Image source, float angleDegrees)
        {
            Bitmap rotated = new Bitmap(64, 64);
            using (Graphics g = Graphics.FromImage(rotated))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                g.TranslateTransform(32f, 32f);
                g.RotateTransform(angleDegrees);
                g.TranslateTransform(-32f, -32f);
                g.DrawImage(source, new Rectangle(4, 4, 56, 56));
            }
            return rotated;
        }

        private void PbAppLogo_MouseClick(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                ChangeCustomLogoImage();
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                // Para definitivamente de tremer após o primeiro clique na sessão
                if (!hasClickedLogoOnce)
                {
                    hasClickedLogoOnce = true;
                    shakeIntervalTimer.Stop();
                    shakeAnimTimer.Stop();
                    pbAppLogo.Location = logoRestLocation;
                    pbAppLogo.Image = baseLogoImage;
                    currentShakeFrame?.Dispose();
                    currentShakeFrame = null;
                }

                // Alterna entre Modo Claro e Modo Noturno
                isDarkMode = !isDarkMode;
                ApplyTheme(isDarkMode);
            }
        }

        private void ApplyTheme(bool dark)
        {
            if (dark)
                ThemeColors.SetDarkTheme();
            else
                ThemeColors.SetLightTheme();

            this.SuspendLayout();

            this.BackColor = ThemeColors.BgWindow;
            this.ForeColor = ThemeColors.TextPrimary;

            headerPanel.BackColor = ThemeColors.BgWindow;
            centerWrapper.BackColor = ThemeColors.BgWindow;
            bottomPanel.BackColor = ThemeColors.BgWindow;

            lblTitle.ForeColor = ThemeColors.TextPrimary;
            lblSubtitle.ForeColor = ThemeColors.TextMuted;
            lblPack.ForeColor = ThemeColors.TextPrimary;

            dropdownWrapper.BackColor = ThemeColors.BgWindow;
            cbThemes.BackColor = ThemeColors.BgControl;
            cbThemes.ForeColor = ThemeColors.TextPrimary;

            gridPanel.BackColor = ThemeColors.BgGridWell;

            RenderCursorCards();

            this.ResumeLayout(true);
            this.Invalidate(true);
        }

        private Label CreateCaptionButton(string symbol, int x, bool isClose = false)
        {
            Label lbl = new Label
            {
                Text = symbol,
                Location = new Point(x, 0),
                Size = new Size(36, 28),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = ThemeColors.TextMuted,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            lbl.Paint += (s, e) =>
            {
                if (lbl.BackColor == Color.Transparent)
                    lbl.ForeColor = ThemeColors.TextMuted;
            };
            lbl.MouseEnter += (s, e) =>
            {
                lbl.BackColor = isClose ? Color.FromArgb(230, 57, 70) : ThemeColors.BgControlHover;
                lbl.ForeColor = isClose ? Color.White : ThemeColors.TextPrimary;
            };
            lbl.MouseLeave += (s, e) =>
            {
                lbl.BackColor = Color.Transparent;
                lbl.ForeColor = ThemeColors.TextMuted;
            };
            return lbl;
        }

        private void DragWindow_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
            }
        }

        private void CbThemes_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = selected ? ThemeColors.BgControlHover : ThemeColors.BgControl;

            using (SolidBrush b = new SolidBrush(bg))
                e.Graphics.FillRectangle(b, e.Bounds);

            string text = cbThemes.Items[e.Index]?.ToString() ?? "";
            TextRenderer.DrawText(
                e.Graphics,
                text,
                cbThemes.Font,
                new Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 20, e.Bounds.Height),
                ThemeColors.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter
            );

            if ((e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit)
            {
                using (Pen p = new Pen(ThemeColors.TextMuted, 1.5f))
                {
                    int cx = e.Bounds.Right - 12;
                    int cy = e.Bounds.Y + e.Bounds.Height / 2 - 2;
                    e.Graphics.DrawLines(p, new[] { new Point(cx - 4, cy), new Point(cx, cy + 4), new Point(cx + 4, cy) });
                }
            }
        }

        private void EnsureDefaultThemeExists()
        {
            if (!Directory.Exists(CursorManager.ThemesDirectory) ||
                Directory.GetDirectories(CursorManager.ThemesDirectory).Length == 0)
            {
                CursorManager.CreateEmptyTheme("Meu Pacote");
            }
        }

        private void LoadThemes()
        {
            string previous = cbThemes.SelectedItem?.ToString() ?? "";
            cbThemes.Items.Clear();

            if (Directory.Exists(CursorManager.ThemesDirectory))
            {
                foreach (var dir in Directory.GetDirectories(CursorManager.ThemesDirectory))
                {
                    cbThemes.Items.Add(Path.GetFileName(dir));
                }
            }

            if (cbThemes.Items.Count > 0)
            {
                if (!string.IsNullOrEmpty(previous) && cbThemes.Items.Contains(previous))
                    cbThemes.SelectedItem = previous;
                else
                    cbThemes.SelectedIndex = 0;
            }
        }

        private int CalculateCardWidth()
        {
            int available = gridPanel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 10;
            int columns = 4;
            int gap = 14;
            int width = (available - (gap * columns)) / columns;
            return Math.Max(185, width);
        }

        private void AdjustCardWidths()
        {
            if (gridPanel.Controls.Count == 0) return;
            int newWidth = CalculateCardWidth();
            gridPanel.SuspendLayout();
            foreach (Control ctrl in gridPanel.Controls)
            {
                if (ctrl is RoundedContainer card)
                {
                    card.Width = newWidth;
                    foreach (Control child in card.Controls)
                    {
                        if (child.Name == "previewWell" || child.Name == "btnChoose")
                            child.Width = newWidth - 28;
                        else if (child is Label lbl)
                            lbl.Width = newWidth - 16;
                    }
                }
            }
            gridPanel.ResumeLayout();
        }

        private void RenderCursorCards()
        {
            if (cbThemes.SelectedItem == null) return;
            string themeName = cbThemes.SelectedItem.ToString()!;
            string themePath = Path.Combine(CursorManager.ThemesDirectory, themeName);

            gridPanel.SuspendLayout();
            gridPanel.Controls.Clear();

            var mapping = CursorManager.GetThemeMapping(themePath);
            int cardWidth = CalculateCardWidth();

            foreach (var role in CursorManager.CursorRoles)
            {
                RoundedContainer card = new RoundedContainer
                {
                    Width = cardWidth,
                    Height = 178,
                    CornerRadius = 8,
                    Margin = new Padding(6)
                };

                RoundedContainer previewWell = new RoundedContainer
                {
                    Name = "previewWell",
                    Location = new Point(14, 14),
                    Size = new Size(cardWidth - 28, 56),
                    UsePreviewWellStyle = true,
                    CornerRadius = 6
                };

                PictureBox pb = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    SizeMode = PictureBoxSizeMode.CenterImage,
                    BackColor = Color.Transparent
                };
                previewWell.Controls.Add(pb);

                Label lblRole = new Label
                {
                    Text = role.Value,
                    Location = new Point(8, 78),
                    Size = new Size(cardWidth - 16, 20),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = ThemeColors.TextPrimary,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
                };

                bool hasCustom = mapping.TryGetValue(role.Key, out string? filePath) &&
                                 !string.IsNullOrEmpty(filePath) &&
                                 File.Exists(filePath);

                Label lblFile = new Label
                {
                    Text = hasCustom ? Path.GetFileName(filePath) : "Padrão Windows",
                    Location = new Point(8, 100),
                    Size = new Size(cardWidth - 16, 18),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = ThemeColors.TextMuted,
                    Font = new Font("Segoe UI", 8.5F)
                };

                if (hasCustom && filePath != null)
                {
                    LoadCursorPreviewImage(pb, filePath);
                }

                ModernButton btnChooseSingle = new ModernButton
                {
                    Name = "btnChoose",
                    Text = "Escolher...",
                    Location = new Point(14, 130),
                    Size = new Size(cardWidth - 28, 32),
                    Font = new Font("Segoe UI", 9F),
                    IconKind = VectorIconType.Folder
                };

                string currentRoleKey = role.Key;
                string currentRoleTitle = role.Value;

                btnChooseSingle.Click += (s, e) =>
                {
                    using (OpenFileDialog ofd = new OpenFileDialog())
                    {
                        ofd.Title = $"Escolher ponteiro para: {currentRoleTitle}";
                        ofd.Filter = "Cursores e Imagens (*.cur;*.ani;*.png;*.jpg;*.ico;*.bmp)|*.cur;*.ani;*.png;*.jpg;*.jpeg;*.ico;*.bmp|Todos os arquivos (*.*)|*.*";
                        if (ofd.ShowDialog() == DialogResult.OK)
                        {
                            try
                            {
                                string activeTheme = cbThemes.SelectedItem?.ToString() ?? "Meu Pacote";
                                CursorManager.SetManualCursorFile(ofd.FileName, activeTheme, currentRoleKey);
                                RenderCursorCards();
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show($"Não foi possível carregar este arquivo:\n{ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                };

                card.Controls.AddRange(new Control[] { previewWell, lblRole, lblFile, btnChooseSingle });
                gridPanel.Controls.Add(card);
            }

            gridPanel.ResumeLayout();
        }

        private void LoadCursorPreviewImage(PictureBox pb, string cursorPath)
        {
            try
            {
                IntPtr hCursor = CursorManager.LoadCursorFromFile(cursorPath);
                if (hCursor != IntPtr.Zero)
                {
                    Bitmap bmp = new Bitmap(32, 32);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        using (Cursor c = new Cursor(hCursor))
                        {
                            c.Draw(g, new Rectangle(0, 0, 32, 32));
                        }
                    }
                    pb.Image = bmp;
                    CursorManager.DestroyCursor(hCursor);
                }
            }
            catch { }
        }

        // ==================== AÇÕES DE IMPORTAÇÃO / PACOTES ====================

        private void BtnImportFolder_Click(object? sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Selecione a pasta contendo os cursores (.cur, .ani ou imagens)";
                fbd.UseDescriptionForTitle = true;
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        string packName = CursorManager.ImportFolderPack(fbd.SelectedPath);
                        LoadThemes();
                        cbThemes.SelectedItem = packName;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Erro ao importar pasta: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void BtnImportZip_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Pacote Compactado (*.zip)|*.zip";
                ofd.Title = "Selecione o pacote .ZIP de cursores";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        string packName = CursorManager.ImportZipPack(ofd.FileName);
                        LoadThemes();
                        cbThemes.SelectedItem = packName;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Erro ao importar .zip: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void BtnNewPack_Click(object? sender, EventArgs e)
        {
            string input = PromptDialog("Nome do novo pacote personalizado:", "Novo Pacote CurSet", $"Custom_{cbThemes.Items.Count + 1}");
            if (!string.IsNullOrWhiteSpace(input))
            {
                string created = CursorManager.CreateEmptyTheme(input);
                LoadThemes();
                cbThemes.SelectedItem = created;
            }
        }

        private void BtnDeletePack_Click(object? sender, EventArgs e)
        {
            if (cbThemes.SelectedItem == null) return;
            string selected = cbThemes.SelectedItem.ToString()!;

            if (MessageBox.Show($"Deseja excluir o pacote '{selected}'?", "Confirmar exclusão", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                string path = Path.Combine(CursorManager.ThemesDirectory, selected);
                if (Directory.Exists(path))
                    Directory.Delete(path, true);

                EnsureDefaultThemeExists();
                LoadThemes();
            }
        }

        private void Form_DragDrop(object? sender, DragEventArgs e)
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] items && items.Length > 0)
            {
                string first = items[0];
                try
                {
                    if (Directory.Exists(first))
                    {
                        string packName = CursorManager.ImportFolderPack(first);
                        LoadThemes();
                        cbThemes.SelectedItem = packName;
                    }
                    else if (Path.GetExtension(first).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        string packName = CursorManager.ImportZipPack(first);
                        LoadThemes();
                        cbThemes.SelectedItem = packName;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erro ao importar: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // ==================== APLICAR & RESTAURAR ====================

        private void BtnApply_Click(object? sender, EventArgs e)
        {
            if (cbThemes.SelectedItem == null) return;
            string theme = cbThemes.SelectedItem.ToString()!;

            if (CursorManager.ApplyCursorPack(theme))
            {
                trayIcon.ShowBalloonTip(2000, "CurSet", $"Pacote '{theme}' aplicado ao Windows!", ToolTipIcon.None);
            }
            else
            {
                MessageBox.Show("Erro ao aplicar o pacote.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnRestore_Click(object? sender, EventArgs? e)
        {
            CursorManager.RestoreDefaultCursors();
            trayIcon.ShowBalloonTip(2000, "CurSet", "Cursores padrão do Windows restaurados.", ToolTipIcon.None);
        }

        // ==================== ÍCONE DO APLICATIVO ====================

        private void ChangeCustomLogoImage()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Selecione seu ícone PNG ou ICO do CurSet";
                ofd.Filter = "Imagens (*.png;*.ico;*.jpg)|*.png;*.ico;*.jpg;*.jpeg";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        using (Image img = Image.FromFile(ofd.FileName))
                        using (Bitmap bmp = new Bitmap(img, new Size(128, 128)))
                        {
                            bmp.Save(CursorManager.SavedAppIconPath, System.Drawing.Imaging.ImageFormat.Png);
                        }
                        LoadEmbeddedOrCustomAppIcon();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Erro ao carregar ícone: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void LoadEmbeddedOrCustomAppIcon()
        {
            if (File.Exists(CursorManager.SavedAppIconPath))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(CursorManager.SavedAppIconPath);
                    using (MemoryStream ms = new MemoryStream(bytes))
                    using (Bitmap loaded = new Bitmap(ms))
                    {
                        baseLogoImage?.Dispose();
                        baseLogoImage = new Bitmap(loaded);
                        pbAppLogo.Image = baseLogoImage;

                        using (Bitmap iconBmp = new Bitmap(loaded, new Size(64, 64)))
                        {
                            IntPtr hIcon = iconBmp.GetHicon();
                            Icon appIcon = (Icon)Icon.FromHandle(hIcon).Clone();
                            DestroyIcon(hIcon);

                            this.Icon = appIcon;
                            trayIcon.Icon = appIcon;
                        }
                        return;
                    }
                }
                catch { }
            }

            try
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    using (Icon? embeddedIcon = Icon.ExtractAssociatedIcon(exePath))
                    {
                        if (embeddedIcon != null)
                        {
                            this.Icon = (Icon)embeddedIcon.Clone();
                            trayIcon.Icon = (Icon)embeddedIcon.Clone();
                            baseLogoImage?.Dispose();
                            baseLogoImage = embeddedIcon.ToBitmap();
                            pbAppLogo.Image = baseLogoImage;
                            return;
                        }
                    }
                }
            }
            catch { }

            Bitmap fallback = new Bitmap(64, 64);
            using (Graphics g = Graphics.FromImage(fallback))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                Point[] arrow = { new Point(16, 8), new Point(16, 52), new Point(28, 41), new Point(36, 57), new Point(44, 53), new Point(35, 37), new Point(50, 37) };
                using (SolidBrush whiteBrush = new SolidBrush(Color.White))
                using (Pen bluePen = new Pen(Color.FromArgb(43, 77, 138), 3))
                {
                    g.FillPolygon(whiteBrush, arrow);
                    g.DrawPolygon(bluePen, arrow);
                }
            }
            baseLogoImage?.Dispose();
            baseLogoImage = fallback;
            pbAppLogo.Image = baseLogoImage;
        }

        private string PromptDialog(string text, string caption, string defaultValue)
        {
            Form prompt = new Form
            {
                Width = 370,
                Height = 165,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = caption,
                StartPosition = FormStartPosition.CenterParent,
                BackColor = ThemeColors.BgWindow,
                ForeColor = ThemeColors.TextPrimary,
                MaximizeBox = false,
                MinimizeBox = false
            };

            Label lbl = new Label { Left = 18, Top = 18, Text = text, AutoSize = true, ForeColor = ThemeColors.TextMuted };
            TextBox txt = new TextBox { Left = 18, Top = 44, Width = 318, Text = defaultValue, BackColor = ThemeColors.BgCard, ForeColor = ThemeColors.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            ModernButton ok = new ModernButton
            {
                Text = "Criar",
                Left = 250,
                Width = 86,
                Top = 80,
                Height = 32,
                UseApplyAccent = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                DialogResult = DialogResult.OK
            };

            prompt.Controls.AddRange(new Control[] { lbl, txt, ok });
            prompt.AcceptButton = ok;

            return prompt.ShowDialog() == DialogResult.OK ? txt.Text : "";
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (chkTray.Checked && !allowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                trayIcon.ShowBalloonTip(1500, "CurSet", "Minimizado para a bandeja do sistema.", ToolTipIcon.None);
            }
            else
            {
                shakeIntervalTimer.Stop();
                shakeIntervalTimer.Dispose();
                shakeAnimTimer.Stop();
                shakeAnimTimer.Dispose();
                currentShakeFrame?.Dispose();
                baseLogoImage?.Dispose();
                trayIcon.Dispose();
            }
        }

        private void ShowForm()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.Activate();
        }

        // ==================== CONTROLES CUSTOMIZADOS DINÂMICOS ====================

        private static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private enum VectorIconType
        {
            None,
            Folder,
            ZipBox,
            Trash,
            Refresh,
            Check
        }

        private class RoundedContainer : Panel
        {
            public bool UseGridWellStyle { get; set; } = false;
            public bool UsePreviewWellStyle { get; set; } = false;
            public int CornerRadius { get; set; } = 8;

            public RoundedContainer()
            {
                this.DoubleBuffered = true;
                this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);

                Color fill = UseGridWellStyle
                    ? ThemeColors.BgGridWell
                    : (UsePreviewWellStyle ? ThemeColors.BgPreviewWell : ThemeColors.BgCard);

                Color border = UsePreviewWellStyle
                    ? ThemeColors.PreviewBorder
                    : ThemeColors.BorderSubtle;

                using (GraphicsPath path = CreateRoundedPath(rect, CornerRadius))
                using (SolidBrush brush = new SolidBrush(fill))
                using (Pen pen = new Pen(border, 1))
                {
                    e.Graphics.FillPath(brush, path);
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }

        private class RoundedDropdownBox : Panel
        {
            public RoundedDropdownBox()
            {
                this.DoubleBuffered = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
                using (GraphicsPath path = CreateRoundedPath(rect, 6))
                using (SolidBrush brush = new SolidBrush(ThemeColors.BgControl))
                using (Pen pen = new Pen(ThemeColors.BorderControl, 1))
                {
                    e.Graphics.FillPath(brush, path);
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }

        private class RoundedBadge : Control
        {
            public RoundedBadge(string text)
            {
                this.Text = text;
                this.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                this.DoubleBuffered = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
                using (GraphicsPath path = CreateRoundedPath(rect, 6))
                using (SolidBrush brush = new SolidBrush(ThemeColors.BadgeBg))
                {
                    e.Graphics.FillPath(brush, path);
                }
                TextRenderer.DrawText(e.Graphics, this.Text, this.Font, rect, ThemeColors.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        private class ModernButton : Button
        {
            public bool UseApplyAccent { get; set; } = false;
            public VectorIconType IconKind { get; set; } = VectorIconType.None;

            private bool isHovered = false;

            public ModernButton()
            {
                this.FlatStyle = FlatStyle.Flat;
                this.FlatAppearance.BorderSize = 0;
                this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                this.Cursor = Cursors.Hand;
                this.DoubleBuffered = true;
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                isHovered = true;
                this.Invalidate();
                base.OnMouseEnter(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                isHovered = false;
                this.Invalidate();
                base.OnMouseLeave(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);

                Color fill = UseApplyAccent
                    ? (isHovered ? ThemeColors.ApplyHover : ThemeColors.ApplyFill)
                    : (isHovered ? ThemeColors.BgControlHover : ThemeColors.BgControl);

                Color border = UseApplyAccent ? ThemeColors.ApplyBorder : ThemeColors.BorderControl;
                Color textCol = UseApplyAccent ? ThemeColors.ApplyText : ThemeColors.TextPrimary;

                using (GraphicsPath path = CreateRoundedPath(rect, 6))
                using (SolidBrush brush = new SolidBrush(fill))
                using (Pen pen = new Pen(border, 1))
                {
                    e.Graphics.FillPath(brush, path);
                    e.Graphics.DrawPath(pen, path);
                }

                Size textSize = TextRenderer.MeasureText(this.Text, this.Font);
                int iconSize = IconKind == VectorIconType.None ? 0 : 14;
                int spacing = IconKind == VectorIconType.None ? 0 : 7;
                int totalWidth = iconSize + spacing + textSize.Width;
                int startX = (this.Width - totalWidth) / 2;

                if (IconKind != VectorIconType.None)
                {
                    int iconY = (this.Height - iconSize) / 2;
                    DrawVectorIcon(e.Graphics, IconKind, new Rectangle(startX, iconY, iconSize, iconSize), textCol);
                }

                Rectangle textRect = new Rectangle(startX + iconSize + spacing, 0, textSize.Width + 4, this.Height);
                TextRenderer.DrawText(e.Graphics, this.Text, this.Font, textRect, textCol, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }

            private static void DrawVectorIcon(Graphics g, VectorIconType kind, Rectangle r, Color color)
            {
                using (Pen p = new Pen(color, 1.4f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;

                    switch (kind)
                    {
                        case VectorIconType.Folder:
                            g.DrawPolygon(p, new[]
                            {
                                new Point(r.X + 1, r.Y + 3),
                                new Point(r.X + 5, r.Y + 3),
                                new Point(r.X + 7, r.Y + 5),
                                new Point(r.Right - 1, r.Y + 5),
                                new Point(r.Right - 1, r.Bottom - 2),
                                new Point(r.X + 1, r.Bottom - 2)
                            });
                            break;

                        case VectorIconType.ZipBox:
                            int cx = r.X + r.Width / 2;
                            g.DrawPolygon(p, new[]
                            {
                                new Point(cx, r.Y + 1),
                                new Point(r.Right - 1, r.Y + 4),
                                new Point(r.Right - 1, r.Bottom - 4),
                                new Point(cx, r.Bottom - 1),
                                new Point(r.X + 1, r.Bottom - 4),
                                new Point(r.X + 1, r.Y + 4)
                            });
                            g.DrawLine(p, r.X + 1, r.Y + 4, cx, r.Y + 7);
                            g.DrawLine(p, r.Right - 1, r.Y + 4, cx, r.Y + 7);
                            g.DrawLine(p, cx, r.Y + 7, cx, r.Bottom - 1);
                            break;

                        case VectorIconType.Trash:
                            g.DrawLine(p, r.X + 2, r.Y + 3, r.Right - 2, r.Y + 3);
                            g.DrawRectangle(p, r.X + 5, r.Y + 1, 4, 2);
                            g.DrawRectangle(p, r.X + 3, r.Y + 3, 8, 9);
                            g.DrawLine(p, r.X + 6, r.Y + 6, r.X + 6, r.Y + 10);
                            g.DrawLine(p, r.X + 8, r.Y + 6, r.X + 8, r.Y + 10);
                            break;

                        case VectorIconType.Refresh:
                            g.DrawArc(p, r.X + 2, r.Y + 2, 10, 10, 35, 295);
                            g.DrawLine(p, r.X + 9, r.Y + 1, r.X + 12, r.Y + 3);
                            g.DrawLine(p, r.X + 12, r.Y + 3, r.X + 9, r.Y + 5);
                            break;

                        case VectorIconType.Check:
                            g.DrawLines(p, new[]
                            {
                                new Point(r.X + 2, r.Y + 7),
                                new Point(r.X + 6, r.Y + 11),
                                new Point(r.Right - 2, r.Y + 3)
                            });
                            break;
                    }
                }
            }
        }

        private class ModernCheckBox : CheckBox
        {
            public ModernCheckBox()
            {
                this.Font = new Font("Segoe UI", 9.5F);
                this.Cursor = Cursors.Hand;
                this.DoubleBuffered = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush bg = new SolidBrush(ThemeColors.BgWindow))
                    e.Graphics.FillRectangle(bg, this.ClientRectangle);

                Rectangle box = new Rectangle(1, (this.Height - 16) / 2, 16, 16);
                using (GraphicsPath path = CreateRoundedPath(box, 4))
                {
                    if (this.Checked)
                    {
                        using (SolidBrush fill = new SolidBrush(ThemeColors.AccentCheckBlue))
                            e.Graphics.FillPath(fill, path);

                        using (Pen checkPen = new Pen(Color.White, 1.8f))
                        {
                            checkPen.StartCap = LineCap.Round;
                            checkPen.EndCap = LineCap.Round;
                            e.Graphics.DrawLines(checkPen, new[]
                            {
                                new Point(box.X + 4, box.Y + 8),
                                new Point(box.X + 7, box.Y + 11),
                                new Point(box.X + 12, box.Y + 5)
                            });
                        }
                    }
                    else
                    {
                        using (SolidBrush fill = new SolidBrush(ThemeColors.CheckUncheckedFill))
                        using (Pen border = new Pen(ThemeColors.CheckUncheckedBorder, 1.2f))
                        {
                            e.Graphics.FillPath(fill, path);
                            e.Graphics.DrawPath(border, path);
                        }
                    }
                }

                Rectangle textRect = new Rectangle(24, 0, this.Width - 24, this.Height);
                TextRenderer.DrawText(e.Graphics, this.Text, this.Font, textRect, ThemeColors.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }
        }
    }
}