using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using G4meBoost.Localization;
using G4meBoost.Services;
using G4meBoost.ViewModels;

namespace G4meBoost
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _vm;
        private readonly TrayService _tray;
        private bool _isRealExit;

        public MainWindow()
        {
            InitializeComponent();
            _vm = new MainViewModel();
            DataContext = _vm;

            _tray = new TrayService();
            _tray.OpenRequested += () => Dispatcher.Invoke(RestoreFromTray);
            _tray.ToggleBoostRequested += () => Dispatcher.Invoke(() => _vm.IsGamingMode = !_vm.IsGamingMode);
            _tray.CleanRamRequested += () => Dispatcher.Invoke(() => _vm.TriggerTrayRamClean());
            _tray.ExitRequested += () => Dispatcher.Invoke(() =>
            {
                _isRealExit = true;
                Close();
            });

            Loc.LanguageChanged += () => _tray.RefreshLanguage();

            MouseLeftButtonDown += (s, e) =>
            {
                if (e.ChangedButton == MouseButton.Left && e.GetPosition(this).Y <= 42)
                    DragMove();
            };

            _vm.UpdateWindowWidth(Width);
        }

        private void RestoreFromTray()
        {
            Show();
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
            _vm.ResumeTelemetry();
        }

        private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
        {
            _vm.UpdateWindowWidth(e.NewSize.Width);
        }

        private void OnWindowStateChanged(object? sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
                _vm.PauseTelemetry();
            else if (IsVisible)
                _vm.ResumeTelemetry();
        }

        private void OnWindowClosing(object? sender, CancelEventArgs e)
        {
            if (!_isRealExit && _vm.MinimizeToTray)
            {
                e.Cancel = true;
                Hide();
                _vm.PauseTelemetry();
                return;
            }

            _vm.PauseTelemetry();
            _tray.Dispose();
        }

        private void OnMinimize(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void OnMaximize(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                MaxIconPath.Data = Geometry.Parse("M 1,1 L 9,1 L 9,9 L 1,9 Z");
                MaxBtn.ToolTip = Loc.Get("win_maximize");
            }
            else
            {
                WindowState = WindowState.Maximized;
                MaxIconPath.Data = Geometry.Parse("M 1,3 L 7,3 L 7,9 L 1,9 Z M 3,3 L 3,1 L 9,1 L 9,7 L 7,7");
                MaxBtn.ToolTip = Loc.Get("win_restore");
            }
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void OnAuthorClick(object sender, MouseButtonEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://github.com/h4lfa/G4meBoost",
                    UseShellExecute = true
                });
            }
            catch { }
        }
    }
}
