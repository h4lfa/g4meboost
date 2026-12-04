using System;
using System.Drawing;
using System.Windows;
using G4meBoost.Localization;
using WinForms = System.Windows.Forms;

namespace G4meBoost.Services
{
    public sealed class TrayService : IDisposable
    {
        private readonly WinForms.NotifyIcon _notifyIcon;
        private readonly WinForms.ToolStripMenuItem _openItem;
        private readonly WinForms.ToolStripMenuItem _toggleBoostItem;
        private readonly WinForms.ToolStripMenuItem _cleanRamItem;
        private readonly WinForms.ToolStripMenuItem _exitItem;

        public event Action? OpenRequested;
        public event Action? ToggleBoostRequested;
        public event Action? CleanRamRequested;
        public event Action? ExitRequested;

        public TrayService()
        {
            var menu = new WinForms.ContextMenuStrip
            {
                Renderer = new DarkMenuRenderer(),
                ShowImageMargin = false,
                BackColor = Color.FromArgb(22, 27, 34),
                ForeColor = Color.FromArgb(230, 237, 243)
            };

            _openItem = new WinForms.ToolStripMenuItem { Font = new Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold) };
            _openItem.Click += (_, _) => OpenRequested?.Invoke();

            _toggleBoostItem = new WinForms.ToolStripMenuItem { Font = new Font("Segoe UI", 9.5f) };
            _toggleBoostItem.Click += (_, _) => ToggleBoostRequested?.Invoke();

            _cleanRamItem = new WinForms.ToolStripMenuItem { Font = new Font("Segoe UI", 9.5f) };
            _cleanRamItem.Click += (_, _) => CleanRamRequested?.Invoke();

            _exitItem = new WinForms.ToolStripMenuItem { Font = new Font("Segoe UI", 9.5f) };
            _exitItem.Click += (_, _) => ExitRequested?.Invoke();

            menu.Items.Add(_openItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(_toggleBoostItem);
            menu.Items.Add(_cleanRamItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(_exitItem);

            Icon? icon = LoadAppIcon();
            _notifyIcon = new WinForms.NotifyIcon
            {
                Icon = icon ?? SystemIcons.Application,
                Text = "G4meB∞st v2.0",
                ContextMenuStrip = menu,
                Visible = true
            };

            _notifyIcon.DoubleClick += (_, _) => OpenRequested?.Invoke();
            RefreshLanguage();
        }

        public void RefreshLanguage()
        {
            _openItem.Text = Loc.Get("tray_open");
            _toggleBoostItem.Text = Loc.Get("tray_toggle_boost");
            _cleanRamItem.Text = Loc.Get("tray_clean_ram");
            _exitItem.Text = Loc.Get("tray_exit");
        }

        private static Icon? LoadAppIcon()
        {
            try
            {
                var uri = new Uri("pack://application:,,,/Assets/app.ico");
                var streamInfo = Application.GetResourceStream(uri);
                if (streamInfo != null)
                    return new Icon(streamInfo.Stream);
            }
            catch { }
            return null;
        }

        public void Dispose()
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }

        private class DarkMenuRenderer : WinForms.ToolStripProfessionalRenderer
        {
            public DarkMenuRenderer() : base(new DarkColorTable()) { }

            protected override void OnRenderItemText(WinForms.ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = Color.FromArgb(230, 237, 243);
                base.OnRenderItemText(e);
            }
        }

        private class DarkColorTable : WinForms.ProfessionalColorTable
        {
            private readonly Color _bg = Color.FromArgb(22, 27, 34);
            private readonly Color _hover = Color.FromArgb(33, 38, 45);
            private readonly Color _border = Color.FromArgb(48, 54, 61);

            public override Color ToolStripDropDownBackground => _bg;
            public override Color MenuBorder => _border;
            public override Color MenuItemBorder => _border;
            public override Color MenuItemSelected => _hover;
            public override Color SeparatorDark => _border;
            public override Color SeparatorLight => _border;
        }
    }
}
