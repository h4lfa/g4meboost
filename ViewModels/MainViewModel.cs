using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using G4meBoost.Helpers;
using G4meBoost.Localization;
using G4meBoost.Models;
using G4meBoost.Services;
using G4meBoost.Views;
using Microsoft.Win32;

namespace G4meBoost.ViewModels
{
    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Func<object?, bool>? _canExecute;
        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        { _execute = execute; _canExecute = canExecute; }
        public RelayCommand(Action execute) : this(_ => execute()) { }
        public RelayCommand(Action execute, Func<bool> canExecute) : this(_ => execute(), _ => canExecute()) { }
        public bool CanExecute(object? p) => _canExecute?.Invoke(p) ?? true;
        public void Execute(object? p) => _execute(p);
        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
    }

    public class CategoryInfo : INotifyPropertyChanged
    {
        private bool _isSelected;
        public string Key { get; init; } = "";
        public string IconData { get; init; } = "";
        public string DisplayName => Loc.Get(Key);
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; PropertyChanged?.Invoke(this, new(nameof(IsSelected))); }
        }
        public void RefreshName() => PropertyChanged?.Invoke(this, new(nameof(DisplayName)));
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    public class MainViewModel : INotifyPropertyChanged
    {
        private bool _isGamingMode;
        private string _statusText = "";
        private readonly List<OptimizationItem> _allItems;
        private UserSettings _settings;
        private CategoryInfo? _selectedCategory;
        private int _gridColumns = 2;
        private bool _showRebootBanner;
        private bool _isCreatingRestorePoint;
        private string _customProcessInput = "";
        private string _killResultText = "";

        // Hardware Info
        private string _hwCpu = "...";
        private string _hwCpuCores = "";
        private string _hwGpu = "...";
        private string _hwGpuVram = "";
        private string _hwRam = "...";
        private string _hwOs = "...";
        private string _hwPower = "...";

        // Telemetry
        private readonly DispatcherTimer _telemetryTimer;
        private bool _isTelemetryPaused;
        private double _cpuPercent;
        private string _cpuLoadText = "0%";
        private string _ramUsageText = "0 / 0 ГБ";
        private double _ramUsedPercent;
        private string _ramAppsText = "0 ГБ";
        private string _ramStandbyText = "0 ГБ";
        private string _ramFreeText = "0 ГБ";
        private GridLength _ramAppsWidth = new(1, GridUnitType.Star);
        private GridLength _ramStandbyWidth = new(0.3, GridUnitType.Star);
        private GridLength _ramFreeWidth = new(0.7, GridUnitType.Star);

        // Automation Timer
        private readonly DispatcherTimer _gameWatchTimer;
        private bool _autoBoostTriggered;

        public ObservableCollection<CategoryInfo> Categories { get; } = new();
        public ObservableCollection<OptimizationItem> CurrentItems { get; } = new();
        public ObservableCollection<PowerPlanCardModel> PowerPlans { get; } = new();
        public ObservableCollection<RamActionCardModel> RamActions { get; } = new();
        public ObservableCollection<PresetCardModel> Presets { get; } = new();
        public ObservableCollection<TrackedGameItem> TrackedGames { get; } = new();
        public ObservableCollection<KillTargetProcessModel> KillTargets { get; } = new();

        public ICommand ToggleLangCommand { get; }
        public ICommand SelectCategoryCommand { get; }
        public ICommand CreateRestorePointCommand { get; }
        public ICommand ResetToStockCommand { get; }
        public ICommand SelectPowerPlanCommand { get; }
        public ICommand ExecuteRamActionCommand { get; }
        public ICommand QuickRollbackCommand { get; }
        public ICommand OpenGitHubCommand { get; }
        public ICommand SelectPresetCommand { get; }
        public ICommand ExportProfileCommand { get; }
        public ICommand ImportProfileCommand { get; }
        public ICommand ToggleTooltipCommand { get; }
        public ICommand RebootNowCommand { get; }
        public ICommand DismissRebootBannerCommand { get; }
        public ICommand AddGameCommand { get; }
        public ICommand RemoveGameCommand { get; }
        public ICommand KillSelectedProcessesCommand { get; }
        public ICommand AddCustomKillProcessCommand { get; }
        public ICommand RemoveCustomKillProcessCommand { get; }
        public ICommand PickRunningProcessesCommand { get; }

        public MainViewModel()
        {
            _settings = SettingsManager.Load();
            Loc.Lang = _settings.Language;

            InitializeCategories();
            InitializePowerPlans();
            InitializeRamActions();
            InitializePresets();
            InitializeAutomationLists();

            _allItems = CreateOptimizationItems();
            foreach (var item in _allItems)
            {
                item.UserToggled += OnUserManuallyToggledItem;
            }

            InitializeStates();
            _isGamingMode = _allItems.Count(i => i.IsEnabled) > _allItems.Count / 2;

            RefreshCurrentItems();

            // ── Commands ──
            ToggleLangCommand = new RelayCommand(() =>
            {
                Loc.Toggle();
                _settings.Language = Loc.Lang;
                SettingsManager.Save(_settings);
                RefreshAllText();
            });

            SelectCategoryCommand = new RelayCommand(param =>
            {
                if (param is CategoryInfo cat)
                {
                    foreach (var c in Categories) c.IsSelected = false;
                    cat.IsSelected = true;
                    SelectedCategory = cat;
                    RefreshCurrentItems();
                }
            });

            SelectPowerPlanCommand = new RelayCommand(param =>
            {
                if (param is PowerPlanCardModel plan)
                {
                    BackupService.EnsureBackupExists();
                    bool ok = PowerPlanOptimizer.TrySetPlanByType(plan.TypeKey, out bool usedOverlay, out bool s0ix);
                    SyncActivePowerPlan();
                    OnPropertyChanged(nameof(ModeStatus));
                    OnPropertyChanged(nameof(SidebarModeStatus));
                    if (ok && usedOverlay)
                        StatusText = string.Format(Loc.Get("pwr_s0ix_overlay_ok"), plan.Title);
                    else if (ok)
                        StatusText = $"{Loc.Get("pwr_title")}: {plan.Title} ✓";
                    else
                        StatusText = Loc.Get(s0ix ? "pwr_err_s0ix" : "pwr_err_failed");
                }
            });

            ExecuteRamActionCommand = new RelayCommand(async param =>
            {
                if (param is RamActionCardModel action)
                {
                    StatusText = Loc.Get("ram_action_running");
                    await action.ExecuteAsync();
                    StatusText = action.ResultText;
                    await RefreshTelemetryOnceAsync();
                }
            });

            QuickRollbackCommand = new RelayCommand(() =>
            {
                IsGamingMode = false;
                PowerPlanOptimizer.TrySetPlanByType("balanced", out _, out _);
                SyncActivePowerPlan();
                OnPropertyChanged(nameof(ModeStatus));
                OnPropertyChanged(nameof(SidebarModeStatus));
                StatusText = Loc.Get("status_ready");
            });

            CreateRestorePointCommand = new RelayCommand(async () => await CreateRestorePointAsync(), () => !_isCreatingRestorePoint);

            ResetToStockCommand = new RelayCommand(ResetToStock);

            OpenGitHubCommand = new RelayCommand(() =>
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
            });

            SelectPresetCommand = new RelayCommand(param =>
            {
                if (param is PresetCardModel preset && preset.Key != "Custom")
                {
                    ApplyPreset(preset.Key);
                }
            });

            ExportProfileCommand = new RelayCommand(ExportProfile);
            ImportProfileCommand = new RelayCommand(ImportProfile);

            ToggleTooltipCommand = new RelayCommand(param =>
            {
                if (param is OptimizationItem target)
                {
                    bool next = !target.IsTooltipOpen;
                    foreach (var item in _allItems)
                        item.IsTooltipOpen = false;
                    target.IsTooltipOpen = next;
                }
            });

            RebootNowCommand = new RelayCommand(RebootNow);
            DismissRebootBannerCommand = new RelayCommand(() => ShowRebootBanner = false);

            AddGameCommand = new RelayCommand(AddTrackedGame);
            RemoveGameCommand = new RelayCommand(param =>
            {
                if (param is TrackedGameItem game)
                {
                    TrackedGames.Remove(game);
                    _settings.TrackedGames = TrackedGames.ToList();
                    SettingsManager.Save(_settings);
                }
            });

            KillSelectedProcessesCommand = new RelayCommand(KillSelectedProcesses);
            AddCustomKillProcessCommand = new RelayCommand(AddCustomKillProcess);
            RemoveCustomKillProcessCommand = new RelayCommand(param =>
            {
                if (param is KillTargetProcessModel target && target.IsCustom)
                {
                    KillTargets.Remove(target);
                    SaveKillTargets();
                }
            });
            PickRunningProcessesCommand = new RelayCommand(PickRunningProcesses);

            Loc.LanguageChanged += RefreshAllText;
            StatusText = Loc.Get("status_ready");

            // Load hardware info asynchronously
            _ = LoadHardwareInfoAsync();

            // Lightweight telemetry timer (1.8s, paused completely when minimized or in tray)
            _telemetryTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.8) };
            _telemetryTimer.Tick += async (_, _) => await RefreshTelemetryOnceAsync();
            _telemetryTimer.Start();
            _ = RefreshTelemetryOnceAsync();

            // Lightweight game watcher timer (4s)
            _gameWatchTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.0) };
            _gameWatchTimer.Tick += (_, _) => CheckTrackedGames();
            if (_settings.AutoDetectGames)
                _gameWatchTimer.Start();
        }

        // ── Properties ──

        public CategoryInfo? SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                _selectedCategory = value;
                OnPropertyChanged(nameof(SelectedCategory));
                OnPropertyChanged(nameof(SelectedCategoryKey));
                OnPropertyChanged(nameof(CurrentCategoryTitle));
                OnPropertyChanged(nameof(CurrentCategorySubtitle));
            }
        }

        public string SelectedCategoryKey => _selectedCategory?.Key ?? "cat_overview";

        public string CurrentCategoryTitle => SelectedCategoryKey switch
        {
            "cat_services" => Loc.Get("hdr_services_t"),
            "cat_network"  => Loc.Get("hdr_network_t"),
            "cat_visual"   => Loc.Get("hdr_visual_t"),
            "cat_gamebar"  => Loc.Get("hdr_gamebar_t"),
            "cat_process"  => Loc.Get("hdr_process_t"),
            _ => ""
        };

        public string CurrentCategorySubtitle => SelectedCategoryKey switch
        {
            "cat_services" => Loc.Get("hdr_services_d"),
            "cat_network"  => Loc.Get("hdr_network_d"),
            "cat_visual"   => Loc.Get("hdr_visual_d"),
            "cat_gamebar"  => Loc.Get("hdr_gamebar_d"),
            "cat_process"  => Loc.Get("hdr_process_d"),
            _ => ""
        };

        public int GridColumns
        {
            get => _gridColumns;
            set
            {
                if (_gridColumns == value) return;
                _gridColumns = value;
                OnPropertyChanged(nameof(GridColumns));
            }
        }

        public void UpdateWindowWidth(double width)
        {
            GridColumns = width < 1020 ? 1 : 2;
        }

        public bool IsGamingMode
        {
            get => _isGamingMode;
            set
            {
                if (_isGamingMode == value) return;
                _isGamingMode = value;
                OnPropertyChanged(nameof(IsGamingMode));
                OnPropertyChanged(nameof(ModeTitle));
                OnPropertyChanged(nameof(ModeStatus));
                OnPropertyChanged(nameof(SidebarModeStatus));
                ApplyGamingMode(value);
            }
        }

        public string ModeTitle => Loc.Get("gaming_mode");

        public string ModeStatus
        {
            get
            {
                var count = CountAppliedOptimizations();
                return _isGamingMode
                    ? $"{Loc.Get("mode_on")} • {Loc.FormatOptimizationsApplied(count)}"
                    : $"{Loc.Get("mode_off")} • {Loc.FormatOptimizationsApplied(count)}";
            }
        }

        public string SidebarModeStatus
        {
            get
            {
                var count = CountAppliedOptimizations();
                return _isGamingMode
                    ? $"{Loc.Get("mode_on")} • {count}"
                    : $"{Loc.Get("mode_off")} • {count}";
            }
        }

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(nameof(StatusText)); }
        }

        public bool ShowRebootBanner
        {
            get => _showRebootBanner;
            set { _showRebootBanner = value; OnPropertyChanged(nameof(ShowRebootBanner)); }
        }

        public bool AutoCleanRamOnGameMode
        {
            get => _settings.AutoCleanRamOnGameMode;
            set
            {
                if (_settings.AutoCleanRamOnGameMode == value) return;
                _settings.AutoCleanRamOnGameMode = value;
                SettingsManager.Save(_settings);
                OnPropertyChanged(nameof(AutoCleanRamOnGameMode));
            }
        }

        public bool MinimizeToTray
        {
            get => _settings.MinimizeToTray;
            set
            {
                if (_settings.MinimizeToTray == value) return;
                _settings.MinimizeToTray = value;
                SettingsManager.Save(_settings);
                OnPropertyChanged(nameof(MinimizeToTray));
            }
        }

        public bool AutoDetectGames
        {
            get => _settings.AutoDetectGames;
            set
            {
                if (_settings.AutoDetectGames == value) return;
                _settings.AutoDetectGames = value;
                SettingsManager.Save(_settings);
                OnPropertyChanged(nameof(AutoDetectGames));
                if (value) _gameWatchTimer.Start();
                else _gameWatchTimer.Stop();
            }
        }

        public bool AutoKillProcesses
        {
            get => _settings.AutoKillProcesses;
            set
            {
                if (_settings.AutoKillProcesses == value) return;
                _settings.AutoKillProcesses = value;
                SettingsManager.Save(_settings);
                OnPropertyChanged(nameof(AutoKillProcesses));
            }
        }

        public string CustomProcessInput
        {
            get => _customProcessInput;
            set
            {
                _customProcessInput = value;
                OnPropertyChanged(nameof(CustomProcessInput));
                OnPropertyChanged(nameof(IsCustomProcessInputEmpty));
            }
        }

        public bool IsCustomProcessInputEmpty => string.IsNullOrEmpty(_customProcessInput);

        public string KillResultText
        {
            get => _killResultText;
            set { _killResultText = value; OnPropertyChanged(nameof(KillResultText)); }
        }

        public bool HasNoTrackedGames => TrackedGames.Count == 0;

        // Hardware Info Properties
        public string HwCpu { get => _hwCpu; set { _hwCpu = value; OnPropertyChanged(nameof(HwCpu)); } }
        public string HwCpuCores { get => _hwCpuCores; set { _hwCpuCores = value; OnPropertyChanged(nameof(HwCpuCores)); } }
        public string HwGpu { get => _hwGpu; set { _hwGpu = value; OnPropertyChanged(nameof(HwGpu)); } }
        public string HwGpuVram { get => _hwGpuVram; set { _hwGpuVram = value; OnPropertyChanged(nameof(HwGpuVram)); } }
        public string HwRam { get => _hwRam; set { _hwRam = value; OnPropertyChanged(nameof(HwRam)); } }
        public string HwOs { get => _hwOs; set { _hwOs = value; OnPropertyChanged(nameof(HwOs)); } }
        public string HwPower { get => _hwPower; set { _hwPower = value; OnPropertyChanged(nameof(HwPower)); } }

        // Telemetry Properties
        public double CpuPercent { get => _cpuPercent; set { _cpuPercent = value; OnPropertyChanged(nameof(CpuPercent)); } }
        public string CpuLoadText { get => _cpuLoadText; set { _cpuLoadText = value; OnPropertyChanged(nameof(CpuLoadText)); } }
        public double RamUsedPercent { get => _ramUsedPercent; set { _ramUsedPercent = value; OnPropertyChanged(nameof(RamUsedPercent)); } }
        public string RamUsageText { get => _ramUsageText; set { _ramUsageText = value; OnPropertyChanged(nameof(RamUsageText)); } }
        public string RamAppsText { get => _ramAppsText; set { _ramAppsText = value; OnPropertyChanged(nameof(RamAppsText)); } }
        public string RamStandbyText { get => _ramStandbyText; set { _ramStandbyText = value; OnPropertyChanged(nameof(RamStandbyText)); } }
        public string RamFreeText { get => _ramFreeText; set { _ramFreeText = value; OnPropertyChanged(nameof(RamFreeText)); } }
        public GridLength RamAppsWidth { get => _ramAppsWidth; set { _ramAppsWidth = value; OnPropertyChanged(nameof(RamAppsWidth)); } }
        public GridLength RamStandbyWidth { get => _ramStandbyWidth; set { _ramStandbyWidth = value; OnPropertyChanged(nameof(RamStandbyWidth)); } }
        public GridLength RamFreeWidth { get => _ramFreeWidth; set { _ramFreeWidth = value; OnPropertyChanged(nameof(RamFreeWidth)); } }

        public string LangButtonText => Loc.Lang == "ru" ? "EN" : "RU";
        public string RestorePointText => Loc.Get("restore_point");
        public string QuickRollbackText => Loc.Get("quick_rollback");

        // ── Initialization ──

        private void InitializeCategories()
        {
            var catConfigs = new[]
            {
                ("cat_overview",   "M 2,2 H 8 V 8 H 2 Z M 11,2 H 17 V 8 H 11 Z M 2,11 H 8 V 17 H 2 Z M 11,11 H 17 V 17 H 11 Z"),
                ("cat_services",   "M 3,5 H 17 M 3,10 H 17 M 3,15 H 17 M 7,3 V 7 M 13,8 V 12 M 9,13 V 17"),
                ("cat_power",      "M 10,1 L 4,10 H 10 L 8,18 L 15,8 H 9 Z"),
                ("cat_ram",        "M 3,5 H 17 V 14 H 3 Z M 6,14 V 17 M 10,14 V 17 M 14,14 V 17 M 6,2 V 5 M 10,2 V 5 M 14,2 V 5"),
                ("cat_network",    "M 10,2 A 8,8 0 1 1 9.99,2 Z M 2,10 H 18 M 10,2 A 4,8 0 0 1 10,18 A 4,8 0 0 1 10,2"),
                ("cat_visual",     "M 2,10 C 5,5 15,5 18,10 C 15,15 5,15 2,10 Z M 10,8 A 2,2 0 1 1 9.99,8"),
                ("cat_gamebar",    "M 4,7 H 16 L 18,14 L 14,15 L 12,12 H 8 L 6,15 L 2,14 Z M 6,10 H 8 M 7,9 V 11 M 13,10 H 14"),
                ("cat_process",    "M 2,10 H 5 L 7,4 L 11,16 L 13,10 H 18"),
                ("cat_automation", "M 5,3 L 16,10 L 5,17 Z"),
                ("cat_settings",   "M 10,6 A 4,4 0 1 1 9.99,6 Z M 10,1 V 3 M 10,17 V 19 M 1,10 H 3 M 17,10 H 19 M 3.5,3.5 L 5,5 M 15,15 L 16.5,16.5 M 16.5,3.5 L 15,5 M 5,15 L 3.5,16.5")
            };

            foreach (var (key, icon) in catConfigs)
                Categories.Add(new CategoryInfo { Key = key, IconData = icon });

            _selectedCategory = Categories[0];
            _selectedCategory.IsSelected = true;
        }

        private void InitializePowerPlans()
        {
            PowerPlans.Clear();
            PowerPlans.Add(new PowerPlanCardModel
            {
                TypeKey = "balanced",
                TitleKey = "pwr_balanced",
                DescriptionKey = "pwr_balanced_d",
                Guid = PowerPlanOptimizer.BalancedGuid
            });
            PowerPlans.Add(new PowerPlanCardModel
            {
                TypeKey = "high",
                TitleKey = "pwr_high",
                DescriptionKey = "pwr_high_d",
                Guid = PowerPlanOptimizer.HighPerfGuid
            });
            PowerPlans.Add(new PowerPlanCardModel
            {
                TypeKey = "ultimate",
                TitleKey = "pwr_ultimate",
                DescriptionKey = "pwr_ultimate_d",
                Guid = PowerPlanOptimizer.UltimateGuid
            });
            SyncActivePowerPlan();
        }

        private void SyncActivePowerPlan()
        {
            string activeType = PowerPlanOptimizer.GetActivePlanType();
            foreach (var plan in PowerPlans)
                plan.IsSelected = string.Equals(plan.TypeKey, activeType, StringComparison.OrdinalIgnoreCase);

            HwPower = PowerPlanOptimizer.GetActivePlanDisplayName();
        }

        private void InitializeRamActions()
        {
            RamActions.Clear();
            RamActions.Add(new RamActionCardModel
            {
                Key = "ram_standby",
                TitleKey = "ram_standby",
                DescriptionKey = "ram_standby_d",
                ExecuteAction = async () =>
                {
                    await Task.Delay(300);
                    RamCleaner.ClearStandbyList();
                    RamCleaner.ClearWorkingSets();
                    return Loc.Get("ram_standby_done");
                }
            });
            RamActions.Add(new RamActionCardModel
            {
                Key = "ram_temp",
                TitleKey = "ram_temp",
                DescriptionKey = "ram_temp_d",
                ExecuteAction = async () =>
                {
                    await Task.Delay(350);
                    long freed = RamCleaner.ClearTempFiles();
                    return string.Format(Loc.Get("ram_temp_done"), Loc.FormatBytes(freed));
                }
            });
            RamActions.Add(new RamActionCardModel
            {
                Key = "ram_dns",
                TitleKey = "ram_dns",
                DescriptionKey = "ram_dns_d",
                ExecuteAction = async () =>
                {
                    await Task.Delay(200);
                    RamCleaner.FlushDns();
                    return Loc.Get("ram_dns_done");
                }
            });
        }

        private void InitializePresets()
        {
            Presets.Clear();
            Presets.Add(new PresetCardModel { Key = "Safe", TitleKey = "preset_safe", DescriptionKey = "preset_safe_d" });
            Presets.Add(new PresetCardModel { Key = "Esports", TitleKey = "preset_esports", DescriptionKey = "preset_esports_d" });
            Presets.Add(new PresetCardModel { Key = "Custom", TitleKey = "preset_custom", DescriptionKey = "preset_custom_d" });
            SyncPresetSelection(_settings.ActivePreset);
        }

        private void SyncPresetSelection(string key)
        {
            foreach (var p in Presets)
                p.IsSelected = string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase);
        }

        private void InitializeAutomationLists()
        {
            TrackedGames.Clear();
            foreach (var g in _settings.TrackedGames)
                TrackedGames.Add(g);
            TrackedGames.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoTrackedGames));

            KillTargets.Clear();
            var defaultCandidates = new[] { "chrome", "msedge", "opera", "firefox", "Discord", "Telegram", "OneDrive", "Spotify", "EpicGamesLauncher", "Battle.net", "EADesktop" };
            var defaultSet = new HashSet<string>(defaultCandidates, StringComparer.OrdinalIgnoreCase);
            var selectedSet = new HashSet<string>(_settings.KillTargetProcesses, StringComparer.OrdinalIgnoreCase);
            var customSet = new HashSet<string>(_settings.CustomKillTargetProcesses, StringComparer.OrdinalIgnoreCase);
            var combined = defaultCandidates
                .Union(_settings.CustomKillTargetProcesses, StringComparer.OrdinalIgnoreCase)
                .Union(_settings.KillTargetProcesses, StringComparer.OrdinalIgnoreCase);

            foreach (var procName in combined)
            {
                if (ProcessKillerService.IsProtected(procName)) continue;
                var model = new KillTargetProcessModel
                {
                    ProcessName = procName,
                    IsCustom = customSet.Contains(procName) || !defaultSet.Contains(procName),
                    IsSelected = selectedSet.Contains(procName)
                };
                model.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(KillTargetProcessModel.IsSelected))
                        SaveKillTargets();
                };
                KillTargets.Add(model);
            }
        }

        private void SaveKillTargets()
        {
            _settings.KillTargetProcesses = KillTargets.Where(k => k.IsSelected).Select(k => k.ProcessName).ToList();
            _settings.CustomKillTargetProcesses = KillTargets.Where(k => k.IsCustom).Select(k => k.ProcessName).ToList();
            SettingsManager.Save(_settings);
        }

        private List<OptimizationItem> CreateOptimizationItems()
        {
            return new List<OptimizationItem>
            {
                // ── Services ──
                new() { NameKey = "svc_sysmain", DescriptionKey = "svc_sysmain_d", Category = "cat_services",
                    ImpactTagKeys = new[] { "tag_ram", "tag_fps" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "svc_sysmain_w", TooltipWhyKey = "svc_sysmain_y", TooltipSideEffectsKey = "svc_sysmain_s",
                    ApplyAction = on => { if (on) ServiceOptimizer.DisableService("SysMain"); else ServiceOptimizer.EnableService("SysMain"); } },

                new() { NameKey = "svc_wsearch", DescriptionKey = "svc_wsearch_d", Category = "cat_services",
                    ImpactTagKeys = new[] { "tag_cpu", "tag_fps" }, SafetyKey = "tag_caution",
                    TooltipWhatKey = "svc_wsearch_w", TooltipWhyKey = "svc_wsearch_y", TooltipSideEffectsKey = "svc_wsearch_s",
                    ApplyAction = on => { if (on) ServiceOptimizer.DisableService("WSearch"); else ServiceOptimizer.EnableService("WSearch"); } },

                new() { NameKey = "svc_diagtrack", DescriptionKey = "svc_diagtrack_d", Category = "cat_services",
                    ImpactTagKeys = new[] { "tag_cpu", "tag_net" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "svc_diagtrack_w", TooltipWhyKey = "svc_diagtrack_y", TooltipSideEffectsKey = "svc_diagtrack_s",
                    ApplyAction = on => { if (on) ServiceOptimizer.DisableService("DiagTrack"); else ServiceOptimizer.EnableService("DiagTrack"); } },

                new() { NameKey = "svc_dmwappush", DescriptionKey = "svc_dmwappush_d", Category = "cat_services",
                    ImpactTagKeys = new[] { "tag_ram" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "svc_dmwappush_w", TooltipWhyKey = "svc_dmwappush_y", TooltipSideEffectsKey = "svc_dmwappush_s",
                    ApplyAction = on => { if (on) ServiceOptimizer.DisableService("dmwappushservice"); else ServiceOptimizer.EnableService("dmwappushservice"); } },

                new() { NameKey = "svc_wersvc", DescriptionKey = "svc_wersvc_d", Category = "cat_services",
                    ImpactTagKeys = new[] { "tag_cpu" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "svc_wersvc_w", TooltipWhyKey = "svc_wersvc_y", TooltipSideEffectsKey = "svc_wersvc_s",
                    ApplyAction = on => { if (on) ServiceOptimizer.DisableService("WerSvc"); else ServiceOptimizer.EnableService("WerSvc"); } },

                new() { NameKey = "svc_mapsbroker", DescriptionKey = "svc_mapsbroker_d", Category = "cat_services",
                    ImpactTagKeys = new[] { "tag_ram" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "svc_mapsbroker_w", TooltipWhyKey = "svc_mapsbroker_y", TooltipSideEffectsKey = "svc_mapsbroker_s",
                    ApplyAction = on => { if (on) ServiceOptimizer.DisableService("MapsBroker"); else ServiceOptimizer.EnableService("MapsBroker"); } },

                new() { NameKey = "svc_fax", DescriptionKey = "svc_fax_d", Category = "cat_services",
                    ImpactTagKeys = new[] { "tag_ram" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "svc_fax_w", TooltipWhyKey = "svc_fax_y", TooltipSideEffectsKey = "svc_fax_s",
                    ApplyAction = on => { if (on) ServiceOptimizer.DisableService("Fax"); else ServiceOptimizer.EnableService("Fax"); } },

                // ── Network ──
                new() { NameKey = "net_nagle", DescriptionKey = "net_nagle_d", Category = "cat_network",
                    ImpactTagKeys = new[] { "tag_net", "tag_input_lag" }, SafetyKey = "tag_safe", RequiresReboot = true,
                    TooltipWhatKey = "net_nagle_w", TooltipWhyKey = "net_nagle_y", TooltipSideEffectsKey = "net_nagle_s",
                    ApplyAction = on => { if (on) NetworkOptimizer.DisableNagle(); else NetworkOptimizer.EnableNagle(); } },

                new() { NameKey = "net_throttle", DescriptionKey = "net_throttle_d", Category = "cat_network",
                    ImpactTagKeys = new[] { "tag_net" }, SafetyKey = "tag_safe", RequiresReboot = true,
                    TooltipWhatKey = "net_throttle_w", TooltipWhyKey = "net_throttle_y", TooltipSideEffectsKey = "net_throttle_s",
                    ApplyAction = on => { if (on) NetworkOptimizer.DisableThrottling(); else NetworkOptimizer.EnableThrottling(); } },

                new() { NameKey = "net_tcpack", DescriptionKey = "net_tcpack_d", Category = "cat_network",
                    ImpactTagKeys = new[] { "tag_net", "tag_input_lag" }, SafetyKey = "tag_caution", RequiresReboot = true,
                    TooltipWhatKey = "net_tcpack_w", TooltipWhyKey = "net_tcpack_y", TooltipSideEffectsKey = "net_tcpack_s",
                    ApplyAction = on => { if (on) NetworkOptimizer.EnableFastAck(); else NetworkOptimizer.DisableFastAck(); } },

                // ── Visual ──
                new() { NameKey = "vis_animations", DescriptionKey = "vis_animations_d", Category = "cat_visual",
                    ImpactTagKeys = new[] { "tag_fps", "tag_cpu" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "vis_animations_w", TooltipWhyKey = "vis_animations_y", TooltipSideEffectsKey = "vis_animations_s",
                    ApplyAction = on => { if (on) VisualEffectsOptimizer.DisableAnimations(); else VisualEffectsOptimizer.EnableAnimations(); } },

                new() { NameKey = "vis_transparency", DescriptionKey = "vis_transparency_d", Category = "cat_visual",
                    ImpactTagKeys = new[] { "tag_fps", "tag_ram" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "vis_transparency_w", TooltipWhyKey = "vis_transparency_y", TooltipSideEffectsKey = "vis_transparency_s",
                    ApplyAction = on => { if (on) VisualEffectsOptimizer.DisableTransparency(); else VisualEffectsOptimizer.EnableTransparency(); } },

                new() { NameKey = "vis_shadows", DescriptionKey = "vis_shadows_d", Category = "cat_visual",
                    ImpactTagKeys = new[] { "tag_fps" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "vis_shadows_w", TooltipWhyKey = "vis_shadows_y", TooltipSideEffectsKey = "vis_shadows_s",
                    ApplyAction = on => { if (on) VisualEffectsOptimizer.DisableShadows(); else VisualEffectsOptimizer.EnableShadows(); } },

                // ── Gaming (including Stage 5.5 tweaks) ──
                new() { NameKey = "gb_bar", DescriptionKey = "gb_bar_d", Category = "cat_gamebar",
                    ImpactTagKeys = new[] { "tag_fps", "tag_ram" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "gb_bar_w", TooltipWhyKey = "gb_bar_y", TooltipSideEffectsKey = "gb_bar_s",
                    ApplyAction = on => { if (on) GameBarOptimizer.DisableGameBar(); else GameBarOptimizer.EnableGameBar(); } },

                new() { NameKey = "gb_dvr", DescriptionKey = "gb_dvr_d", Category = "cat_gamebar",
                    ImpactTagKeys = new[] { "tag_fps", "tag_input_lag" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "gb_dvr_w", TooltipWhyKey = "gb_dvr_y", TooltipSideEffectsKey = "gb_dvr_s",
                    ApplyAction = on => { if (on) GameBarOptimizer.DisableGameDvr(); else GameBarOptimizer.EnableGameDvr(); } },

                new() { NameKey = "gb_fullscreen", DescriptionKey = "gb_fullscreen_d", Category = "cat_gamebar",
                    ImpactTagKeys = new[] { "tag_input_lag", "tag_fps" }, SafetyKey = "tag_caution",
                    TooltipWhatKey = "gb_fullscreen_w", TooltipWhyKey = "gb_fullscreen_y", TooltipSideEffectsKey = "gb_fullscreen_s",
                    ApplyAction = on => { if (on) GameBarOptimizer.DisableFullscreenOptimizations(); else GameBarOptimizer.EnableFullscreenOptimizations(); } },

                new() { NameKey = "gb_tips", DescriptionKey = "gb_tips_d", Category = "cat_gamebar",
                    ImpactTagKeys = new[] { "tag_ram" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "gb_tips_w", TooltipWhyKey = "gb_tips_y", TooltipSideEffectsKey = "gb_tips_s",
                    ApplyAction = on => { if (on) GameBarOptimizer.DisableTips(); else GameBarOptimizer.EnableTips(); } },

                new() { NameKey = "gb_mouse_accel", DescriptionKey = "gb_mouse_accel_d", Category = "cat_gamebar",
                    ImpactTagKeys = new[] { "tag_input_lag" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "gb_mouse_accel_w", TooltipWhyKey = "gb_mouse_accel_y", TooltipSideEffectsKey = "gb_mouse_accel_s",
                    ApplyAction = on => { if (on) GameBarOptimizer.DisableMouseAcceleration(); else GameBarOptimizer.EnableMouseAcceleration(); } },

                new() { NameKey = "gb_sticky_keys", DescriptionKey = "gb_sticky_keys_d", Category = "cat_gamebar",
                    ImpactTagKeys = new[] { "tag_input_lag" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "gb_sticky_keys_w", TooltipWhyKey = "gb_sticky_keys_y", TooltipSideEffectsKey = "gb_sticky_keys_s",
                    ApplyAction = on => { if (on) GameBarOptimizer.DisableStickyKeys(); else GameBarOptimizer.EnableStickyKeys(); } },

                // ── Process Priority & Hardware Tuning (including Stage 5.5 tweaks) ──
                new() { NameKey = "proc_priority", DescriptionKey = "proc_priority_d", Category = "cat_process",
                    ImpactTagKeys = new[] { "tag_fps", "tag_cpu" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "proc_priority_w", TooltipWhyKey = "proc_priority_y", TooltipSideEffectsKey = "proc_priority_s",
                    ApplyAction = on => { if (on) ProcessPriorityManager.SetGamingPriority(); else ProcessPriorityManager.ResetPriority(); } },

                new() { NameKey = "proc_gpu", DescriptionKey = "proc_gpu_d", Category = "cat_process",
                    ImpactTagKeys = new[] { "tag_fps" }, SafetyKey = "tag_safe",
                    TooltipWhatKey = "proc_gpu_w", TooltipWhyKey = "proc_gpu_y", TooltipSideEffectsKey = "proc_gpu_s",
                    ApplyAction = on => { if (on) ProcessPriorityManager.SetGpuPriority(); else ProcessPriorityManager.ResetGpuPriority(); } },

                new() { NameKey = "proc_timer", DescriptionKey = "proc_timer_d", Category = "cat_process",
                    ImpactTagKeys = new[] { "tag_input_lag", "tag_fps" }, SafetyKey = "tag_safe", RequiresReboot = true,
                    TooltipWhatKey = "proc_timer_w", TooltipWhyKey = "proc_timer_y", TooltipSideEffectsKey = "proc_timer_s",
                    ApplyAction = on => { if (on) ProcessPriorityManager.EnableHighResTimer(); else ProcessPriorityManager.DisableHighResTimer(); } },

                new() { NameKey = "proc_hags", DescriptionKey = "proc_hags_d", Category = "cat_process",
                    ImpactTagKeys = new[] { "tag_fps", "tag_input_lag" }, SafetyKey = "tag_caution", RequiresReboot = true,
                    TooltipWhatKey = "proc_hags_w", TooltipWhyKey = "proc_hags_y", TooltipSideEffectsKey = "proc_hags_s",
                    ApplyAction = on => { if (on) ProcessPriorityManager.EnableHags(); else ProcessPriorityManager.DisableHags(); } },

                new() { NameKey = "proc_core_parking", DescriptionKey = "proc_core_parking_d", Category = "cat_process",
                    ImpactTagKeys = new[] { "tag_fps", "tag_input_lag" }, SafetyKey = "tag_caution",
                    TooltipWhatKey = "proc_core_parking_w", TooltipWhyKey = "proc_core_parking_y", TooltipSideEffectsKey = "proc_core_parking_s",
                    ApplyAction = on => { if (on) ProcessPriorityManager.DisableCoreParking(); else ProcessPriorityManager.EnableCoreParking(); } },
            };
        }

        private void InitializeStates()
        {
            foreach (var item in _allItems)
            {
                try
                {
                    bool state = item.NameKey switch
                    {
                        "svc_sysmain"       => ServiceOptimizer.IsServiceDisabled("SysMain"),
                        "svc_wsearch"       => ServiceOptimizer.IsServiceDisabled("WSearch"),
                        "svc_diagtrack"     => ServiceOptimizer.IsServiceDisabled("DiagTrack"),
                        "svc_dmwappush"     => ServiceOptimizer.IsServiceDisabled("dmwappushservice"),
                        "svc_wersvc"        => ServiceOptimizer.IsServiceDisabled("WerSvc"),
                        "svc_mapsbroker"    => ServiceOptimizer.IsServiceDisabled("MapsBroker"),
                        "svc_fax"           => ServiceOptimizer.IsServiceDisabled("Fax"),

                        "net_nagle"         => NetworkOptimizer.IsNagleDisabled(),
                        "net_throttle"      => NetworkOptimizer.IsThrottlingDisabled(),
                        "net_tcpack"        => NetworkOptimizer.IsFastAckEnabled(),

                        "vis_animations"    => VisualEffectsOptimizer.AreAnimationsDisabled(),
                        "vis_transparency"  => VisualEffectsOptimizer.IsTransparencyDisabled(),
                        "vis_shadows"       => VisualEffectsOptimizer.AreShadowsDisabled(),

                        "gb_bar"            => GameBarOptimizer.IsGameBarDisabled(),
                        "gb_dvr"            => GameBarOptimizer.IsGameDvrDisabled(),
                        "gb_fullscreen"     => GameBarOptimizer.AreFullscreenOptimizationsDisabled(),
                        "gb_tips"           => GameBarOptimizer.AreTipsDisabled(),
                        "gb_mouse_accel"    => GameBarOptimizer.IsMouseAccelerationDisabled(),
                        "gb_sticky_keys"    => GameBarOptimizer.AreStickyKeysDisabled(),

                        "proc_priority"     => ProcessPriorityManager.IsGamingPrioritySet(),
                        "proc_gpu"          => ProcessPriorityManager.IsGpuPriorityMax(),
                        "proc_timer"        => ProcessPriorityManager.IsHighResTimerEnabled(),
                        "proc_hags"         => ProcessPriorityManager.IsHagsEnabled(),
                        "proc_core_parking" => ProcessPriorityManager.IsCoreParkingDisabled(),
                        _ => false
                    };
                    item.SetEnabledSilent(state);
                }
                catch
                {
                    item.SetEnabledSilent(false);
                }
            }
        }

        private void OnUserManuallyToggledItem(OptimizationItem item)
        {
            BackupService.EnsureBackupExists();
            if (item.RequiresReboot)
                ShowRebootBanner = true;

            _settings.ActivePreset = "Custom";
            SettingsManager.Save(_settings);
            SyncPresetSelection("Custom");
            OnPropertyChanged(nameof(ModeStatus));
            OnPropertyChanged(nameof(SidebarModeStatus));
        }

        public void RefreshCurrentItems()
        {
            CurrentItems.Clear();
            if (_selectedCategory == null) return;
            foreach (var item in _allItems.Where(i => i.Category == _selectedCategory.Key))
                CurrentItems.Add(item);
        }

        private void ApplyGamingMode(bool enable)
        {
            BackupService.EnsureBackupExists();
            StatusText = enable ? Loc.Get("status_applying") : Loc.Get("status_reverting");

            bool anyRebootRequired = false;
            foreach (var item in _allItems)
            {
                try
                {
                    if (item.IsEnabled != enable)
                    {
                        item.ApplyProgrammatic(enable);
                        if (item.RequiresReboot) anyRebootRequired = true;
                    }
                }
                catch { }
            }

            if (anyRebootRequired) ShowRebootBanner = true;

            bool pwrOk = true;
            bool usedOverlay = false;
            bool s0ix = false;

            if (enable)
            {
                pwrOk = PowerPlanOptimizer.TrySetPlanByType("ultimate", out usedOverlay, out s0ix);
                if (!pwrOk) pwrOk = PowerPlanOptimizer.TrySetPlanByType("high", out usedOverlay, out s0ix);
                SyncActivePowerPlan();

                if (AutoCleanRamOnGameMode)
                {
                    _ = Task.Run(async () =>
                    {
                        try { RamCleaner.CleanAll(); } catch { }
                        await RefreshTelemetryOnceAsync();
                    });
                }

                if (AutoKillProcesses)
                {
                    var selected = KillTargets.Where(k => k.IsSelected).Select(k => k.ProcessName).ToList();
                    if (selected.Count > 0)
                        _ = Task.Run(() => ProcessKillerService.KillProcesses(selected));
                }
            }
            else
            {
                PowerPlanOptimizer.TrySetPlanByType("balanced", out _, out _);
                SyncActivePowerPlan();
            }

            if (enable && pwrOk && usedOverlay)
                StatusText = string.Format(Loc.Get("pwr_s0ix_overlay_ok"), PowerPlanOptimizer.GetActivePlanDisplayName());
            else if (enable && !pwrOk && s0ix)
                StatusText = Loc.Get("pwr_preset_s0ix_note");
            else
                StatusText = Loc.Get("status_ready");

            OnPropertyChanged(nameof(ModeStatus));
            OnPropertyChanged(nameof(SidebarModeStatus));
        }

        // ── Presets & Import/Export (Stage 5.2) ──

        private static readonly HashSet<string> SafePresetKeys = new()
        {
            "svc_diagtrack", "svc_dmwappush", "svc_wersvc", "svc_mapsbroker", "svc_fax",
            "gb_dvr", "gb_tips", "gb_sticky_keys"
        };

        private void ApplyPreset(string presetKey)
        {
            BackupService.EnsureBackupExists();
            StatusText = Loc.Get("status_applying");
            bool anyReboot = false;
            bool pwrOk = true;
            bool usedOverlay = false;
            bool s0ix = false;

            if (presetKey == "Safe")
            {
                foreach (var item in _allItems)
                {
                    bool target = SafePresetKeys.Contains(item.NameKey);
                    if (item.IsEnabled != target)
                    {
                        item.ApplyProgrammatic(target);
                        if (item.RequiresReboot) anyReboot = true;
                    }
                }
                pwrOk = PowerPlanOptimizer.TrySetPlanByType("high", out usedOverlay, out s0ix);
                SyncActivePowerPlan();
            }
            else if (presetKey == "Esports")
            {
                foreach (var item in _allItems)
                {
                    if (!item.IsEnabled)
                    {
                        item.ApplyProgrammatic(true);
                        if (item.RequiresReboot) anyReboot = true;
                    }
                }
                pwrOk = PowerPlanOptimizer.TrySetPlanByType("ultimate", out usedOverlay, out s0ix);
                if (!pwrOk) pwrOk = PowerPlanOptimizer.TrySetPlanByType("high", out usedOverlay, out s0ix);
                SyncActivePowerPlan();
            }

            if (anyReboot) ShowRebootBanner = true;

            _isGamingMode = _allItems.Count(i => i.IsEnabled) > _allItems.Count / 2;
            OnPropertyChanged(nameof(IsGamingMode));
            OnPropertyChanged(nameof(ModeStatus));
            OnPropertyChanged(nameof(SidebarModeStatus));

            _settings.ActivePreset = presetKey;
            SettingsManager.Save(_settings);
            SyncPresetSelection(presetKey);
            if (pwrOk && usedOverlay)
                StatusText = string.Format(Loc.Get("pwr_s0ix_overlay_ok"), PowerPlanOptimizer.GetActivePlanDisplayName());
            else if (!pwrOk && s0ix)
                StatusText = Loc.Get("pwr_preset_s0ix_note");
            else
                StatusText = Loc.Get("status_ready");
        }

        private void ExportProfile()
        {
            var dlg = new SaveFileDialog
            {
                Filter = "JSON Profile (*.json)|*.json",
                FileName = "G4meBoost-Profile.json"
            };
            if (dlg.ShowDialog() == true)
            {
                var profile = new ExportedProfile
                {
                    ProfileName = "G4meBoost Custom Profile",
                    PowerPlan = PowerPlanOptimizer.GetActivePlanType(),
                    Tweaks = _allItems.ToDictionary(i => i.NameKey, i => i.IsEnabled)
                };
                string json = JsonSerializer.Serialize(profile, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(dlg.FileName, json);
                StatusText = Loc.Get("profile_exported");
            }
        }

        private void ImportProfile()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "JSON Profile (*.json)|*.json"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    BackupService.EnsureBackupExists();
                    string json = File.ReadAllText(dlg.FileName);
                    var profile = JsonSerializer.Deserialize<ExportedProfile>(json);
                    if (profile == null) return;

                    bool anyReboot = false;
                    foreach (var item in _allItems)
                    {
                        if (profile.Tweaks.TryGetValue(item.NameKey, out bool targetState) && item.IsEnabled != targetState)
                        {
                            item.ApplyProgrammatic(targetState);
                            if (item.RequiresReboot) anyReboot = true;
                        }
                    }

                    PowerPlanOptimizer.TrySetPlanByType(profile.PowerPlan, out _, out _);
                    SyncActivePowerPlan();

                    if (anyReboot) ShowRebootBanner = true;
                    _settings.ActivePreset = "Custom";
                    SettingsManager.Save(_settings);
                    SyncPresetSelection("Custom");

                    _isGamingMode = _allItems.Count(i => i.IsEnabled) > _allItems.Count / 2;
                    OnPropertyChanged(nameof(IsGamingMode));
                    OnPropertyChanged(nameof(ModeStatus));
                    OnPropertyChanged(nameof(SidebarModeStatus));
                    StatusText = Loc.Get("profile_imported");
                }
                catch (Exception ex)
                {
                    StatusText = ex.Message;
                }
            }
        }

        // ── Safety: Restore Point & Stock Reset ──

        private async Task CreateRestorePointAsync()
        {
            _isCreatingRestorePoint = true;
            StatusText = Loc.Get("restore_creating");
            try
            {
                await Task.Run(() =>
                {
                    CmdHelper.RunPowerShell(
                        "Checkpoint-Computer -Description 'G4meBoost v2.0 Backup' -RestorePointType 'MODIFY_SETTINGS'");
                });
                StatusText = Loc.Get("restore_created");
            }
            catch
            {
                StatusText = Loc.Get("restore_failed");
            }
            finally
            {
                _isCreatingRestorePoint = false;
            }
        }

        private void ResetToStock()
        {
            var dlg = new ConfirmDialog(Loc.Get("reset_stock_confirm_title"), Loc.Get("reset_stock_confirm_body"), isDanger: true)
            {
                Owner = Application.Current.MainWindow
            };
            if (dlg.ShowDialog() != true) return;

            StatusText = Loc.Get("status_reverting");
            BackupService.RestoreToStock();
            InitializeStates();
            SyncActivePowerPlan();

            _isGamingMode = false;
            OnPropertyChanged(nameof(IsGamingMode));
            OnPropertyChanged(nameof(ModeStatus));
            OnPropertyChanged(nameof(SidebarModeStatus));

            _settings.ActivePreset = "Custom";
            SettingsManager.Save(_settings);
            SyncPresetSelection("Custom");

            StatusText = Loc.Get("reset_done");
        }

        private void RebootNow()
        {
            var dlg = new ConfirmDialog(Loc.Get("reboot_confirm_title"), Loc.Get("reboot_confirm_body"), isDanger: true)
            {
                Owner = Application.Current.MainWindow
            };
            if (dlg.ShowDialog() == true)
            {
                CmdHelper.Run("shutdown.exe", "/r /t 0");
            }
        }

        // ── Automation & Process Killer ──

        private void AddTrackedGame()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Executable (*.exe)|*.exe"
            };
            if (dlg.ShowDialog() == true)
            {
                string exeName = Path.GetFileName(dlg.FileName);
                string cleanName = Path.GetFileNameWithoutExtension(dlg.FileName);

                if (TrackedGames.Any(g => string.Equals(g.ExeName, exeName, StringComparison.OrdinalIgnoreCase)))
                    return;

                TrackedGames.Add(new TrackedGameItem
                {
                    Name = cleanName,
                    ExeName = exeName,
                    FullPath = dlg.FileName
                });
                _settings.TrackedGames = TrackedGames.ToList();
                SettingsManager.Save(_settings);
            }
        }

        private void CheckTrackedGames()
        {
            if (!_settings.AutoDetectGames || TrackedGames.Count == 0) return;

            var running = ProcessKillerService.GetRunningProcessNames();
            bool anyGameRunning = TrackedGames.Any(g =>
                running.Contains(ProcessKillerService.NormalizeName(g.ExeName)));

            if (anyGameRunning && !IsGamingMode)
            {
                _autoBoostTriggered = true;
                IsGamingMode = true;
            }
            else if (!anyGameRunning && _autoBoostTriggered && IsGamingMode)
            {
                _autoBoostTriggered = false;
                IsGamingMode = false;
            }
        }

        private void KillSelectedProcesses()
        {
            var selected = KillTargets.Where(k => k.IsSelected).Select(k => k.ProcessName).ToList();
            int count = ProcessKillerService.KillProcesses(selected);
            KillResultText = string.Format(Loc.Get("pk_killed_fmt"), count);
            StatusText = KillResultText;
        }

        private void AddCustomKillProcess()
        {
            string raw = CustomProcessInput.Trim();
            if (string.IsNullOrEmpty(raw)) return;
            string clean = ProcessKillerService.NormalizeName(raw);

            if (ProcessKillerService.IsProtected(clean))
            {
                KillResultText = "⛔ Системный процесс защищён";
                return;
            }

            AddKillTargetInternal(clean, isCustom: true);
            CustomProcessInput = "";
        }

        private void PickRunningProcesses()
        {
            var dlg = new ProcessPickerDialog(KillTargets.Select(k => k.ProcessName))
            {
                Owner = Application.Current.MainWindow
            };
            if (dlg.ShowDialog() == true && dlg.SelectedProcesses.Count > 0)
            {
                foreach (var procName in dlg.SelectedProcesses)
                    AddKillTargetInternal(procName, isCustom: true);
            }
        }

        private void AddKillTargetInternal(string cleanName, bool isCustom)
        {
            if (ProcessKillerService.IsProtected(cleanName)) return;
            if (!KillTargets.Any(k => string.Equals(k.ProcessName, cleanName, StringComparison.OrdinalIgnoreCase)))
            {
                var model = new KillTargetProcessModel
                {
                    ProcessName = cleanName,
                    IsCustom = isCustom,
                    IsSelected = true
                };
                model.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(KillTargetProcessModel.IsSelected))
                        SaveKillTargets();
                };
                KillTargets.Add(model);
                SaveKillTargets();
            }
        }

        // ── Hardware & Telemetry (Stage 3) ──

        private async Task LoadHardwareInfoAsync()
        {
            var hw = await Task.Run(SystemInfoService.GetHardwareProfile);
            HwCpu = hw.CpuName;
            HwCpuCores = string.Format(Loc.Get("hw_cores_fmt"), hw.PhysicalCores, hw.LogicalThreads);
            HwGpu = hw.GpuName;
            HwGpuVram = string.IsNullOrEmpty(hw.GpuVram) ? "" : string.Format(Loc.Get("hw_vram_fmt"), hw.GpuVram);
            HwRam = hw.RamSummary;
            HwOs = hw.OsVersion;
            HwPower = PowerPlanOptimizer.GetActivePlanDisplayName();
        }

        public void PauseTelemetry()
        {
            _isTelemetryPaused = true;
            _telemetryTimer.Stop();
        }

        public void ResumeTelemetry()
        {
            if (!_isTelemetryPaused) return;
            _isTelemetryPaused = false;
            _ = RefreshTelemetryOnceAsync();
            _telemetryTimer.Start();
        }

        private async Task RefreshTelemetryOnceAsync()
        {
            if (_isTelemetryPaused) return;
            var snap = await Task.Run(SystemInfoService.GetLiveTelemetry);

            CpuPercent = Math.Round(snap.CpuPercent, 1);
            CpuLoadText = $"{CpuPercent:0}%";

            long total = Math.Max(1, snap.TotalRamBytes);
            long usedAndStandby = Math.Max(0, total - snap.FreeBytes);
            long apps = Math.Max(0, snap.UsedByAppsBytes);
            long standby = Math.Max(0, snap.StandbyCacheBytes);
            long free = Math.Max(0, snap.FreeBytes);

            RamUsedPercent = Math.Round((double)apps / total * 100.0, 1);
            RamUsageText = $"{Loc.FormatBytes(apps)} / {Loc.FormatBytes(total)} ({RamUsedPercent:0}%)";

            RamAppsText = Loc.FormatBytes(apps);
            RamStandbyText = Loc.FormatBytes(standby);
            RamFreeText = Loc.FormatBytes(free);

            // Segmented bar proportional GridLengths (avoid 0 causing WPF issues if all 0)
            RamAppsWidth = new GridLength(Math.Max(1, apps / 1048576.0), GridUnitType.Star);
            RamStandbyWidth = new GridLength(Math.Max(1, standby / 1048576.0), GridUnitType.Star);
            RamFreeWidth = new GridLength(Math.Max(1, free / 1048576.0), GridUnitType.Star);
        }

        public void TriggerTrayRamClean()
        {
            _ = Task.Run(async () =>
            {
                try { RamCleaner.CleanAll(); } catch { }
                await Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    StatusText = Loc.Get("ram_standby_done");
                    await RefreshTelemetryOnceAsync();
                });
            });
        }

        // ── Localization & Refresh ──

        public void RefreshAllText()
        {
            OnPropertyChanged(nameof(ModeTitle));
            OnPropertyChanged(nameof(ModeStatus));
            OnPropertyChanged(nameof(SidebarModeStatus));
            OnPropertyChanged(nameof(CurrentCategoryTitle));
            OnPropertyChanged(nameof(CurrentCategorySubtitle));
            OnPropertyChanged(nameof(LangButtonText));
            OnPropertyChanged(nameof(RestorePointText));
            OnPropertyChanged(nameof(QuickRollbackText));
            OnPropertyChanged(nameof(StatusText));

            foreach (var cat in Categories) cat.RefreshName();
            foreach (var plan in PowerPlans) plan.RefreshLocalization();
            foreach (var ram in RamActions) ram.RefreshLocalization();
            foreach (var preset in Presets) preset.RefreshLocalization();
            foreach (var item in _allItems) item.RefreshLocalization();

            HwPower = PowerPlanOptimizer.GetActivePlanDisplayName();
            _ = LoadHardwareInfoAsync();
            _ = RefreshTelemetryOnceAsync();
            RefreshCurrentItems();
        }

        public int CountAppliedOptimizations()
        {
            int count = _allItems.Count(i => i.IsEnabled);
            if (PowerPlanOptimizer.IsGamingPowerPlanActive()) count++;
            return count;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
