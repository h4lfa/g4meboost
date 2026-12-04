using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using G4meBoost.Services;

namespace G4meBoost.Views
{
    public class RunningProcessChoice : INotifyPropertyChanged
    {
        private bool _isSelected;
        public string ProcessName { get; init; } = "";
        public string WindowTitle { get; init; } = "";
        public string DisplayLabel => string.IsNullOrWhiteSpace(WindowTitle)
            ? ProcessName
            : $"{ProcessName} — {WindowTitle}";

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; PropertyChanged?.Invoke(this, new(nameof(IsSelected))); }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public partial class ProcessPickerDialog : Window
    {
        private readonly List<RunningProcessChoice> _allRunning = new();
        private readonly ObservableCollection<RunningProcessChoice> _filtered = new();

        public List<string> SelectedProcesses { get; private set; } = new();

        public ProcessPickerDialog(IEnumerable<string> alreadyAdded)
        {
            InitializeComponent();

            var existingSet = new HashSet<string>(alreadyAdded.Select(ProcessKillerService.NormalizeName), StringComparer.OrdinalIgnoreCase);

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var proc in Process.GetProcesses())
            {
                try
                {
                    string name = ProcessKillerService.NormalizeName(proc.ProcessName);
                    if (ProcessKillerService.IsProtected(name)) continue;
                    if (existingSet.Contains(name)) continue;

                    string title = "";
                    try { title = proc.MainWindowTitle?.Trim() ?? ""; } catch { }

                    if (seen.Add(name))
                    {
                        _allRunning.Add(new RunningProcessChoice
                        {
                            ProcessName = name,
                            WindowTitle = title.Length > 40 ? title[..37] + "..." : title
                        });
                    }
                }
                catch { }
                finally
                {
                    proc.Dispose();
                }
            }

            _allRunning = _allRunning
                .OrderByDescending(p => !string.IsNullOrEmpty(p.WindowTitle))
                .ThenBy(p => p.ProcessName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var item in _allRunning)
                _filtered.Add(item);

            ProcessList.ItemsSource = _filtered;
        }

        private void OnSearchChanged(object sender, TextChangedEventArgs e)
        {
            string q = SearchBox.Text.Trim();
            SearchPlaceholder.Visibility = string.IsNullOrEmpty(q) ? Visibility.Visible : Visibility.Collapsed;

            _filtered.Clear();
            foreach (var item in _allRunning.Where(p =>
                string.IsNullOrEmpty(q) ||
                p.ProcessName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                p.WindowTitle.Contains(q, StringComparison.OrdinalIgnoreCase)))
            {
                _filtered.Add(item);
            }
        }

        private void OnAddSelected(object sender, RoutedEventArgs e)
        {
            SelectedProcesses = _allRunning
                .Where(p => p.IsSelected)
                .Select(p => p.ProcessName)
                .ToList();
            DialogResult = true;
            Close();
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
