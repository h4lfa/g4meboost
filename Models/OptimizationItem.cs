using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using G4meBoost.Localization;

namespace G4meBoost.Models
{
    public class OptimizationItem : INotifyPropertyChanged
    {
        private bool _isEnabled;
        private string _status = "";
        private bool _isTooltipOpen;

        public string NameKey { get; init; } = "";
        public string DescriptionKey { get; init; } = "";
        public string Category { get; init; } = "";
        public bool IsOneShot { get; init; }

        // Stage 4 Metadata: Tags & Detailed Tooltip
        public string[] ImpactTagKeys { get; init; } = Array.Empty<string>();
        public string SafetyKey { get; init; } = "tag_safe";
        public bool IsCaution => SafetyKey == "tag_caution";
        public bool RequiresReboot { get; init; }

        public string TooltipWhatKey { get; init; } = "";
        public string TooltipWhyKey { get; init; } = "";
        public string TooltipSideEffectsKey { get; init; } = "";

        public Action<bool>? ApplyAction { get; init; }
        public event Action<OptimizationItem>? UserToggled;

        public IEnumerable<string> ImpactTags => ImpactTagKeys.Select(Loc.Get);
        public string SafetyText => Loc.Get(SafetyKey);
        public string RebootTagText => Loc.Get("tag_reboot");

        public string TooltipWhat => string.IsNullOrEmpty(TooltipWhatKey) ? "" : Loc.Get(TooltipWhatKey);
        public string TooltipWhy => string.IsNullOrEmpty(TooltipWhyKey) ? "" : Loc.Get(TooltipWhyKey);
        public string TooltipSideEffects => string.IsNullOrEmpty(TooltipSideEffectsKey) ? "" : Loc.Get(TooltipSideEffectsKey);

        public bool IsTooltipOpen
        {
            get => _isTooltipOpen;
            set
            {
                if (_isTooltipOpen == value) return;
                _isTooltipOpen = value;
                OnPropertyChanged(nameof(IsTooltipOpen));
            }
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                if (_isEnabled == value) return;
                _isEnabled = value;
                OnPropertyChanged(nameof(IsEnabled));

                try
                {
                    ApplyAction?.Invoke(value);
                    Status = "";
                    UserToggled?.Invoke(this);
                }
                catch (Exception ex)
                {
                    Status = ex.Message;
                }
            }
        }

        /// <summary>Sets IsEnabled without triggering ApplyAction (for initialization/sync).</summary>
        public void SetEnabledSilent(bool value)
        {
            _isEnabled = value;
            OnPropertyChanged(nameof(IsEnabled));
        }

        /// <summary>Applies the tweak programmatically (from Preset/GamingMode) without firing UserToggled custom-override.</summary>
        public void ApplyProgrammatic(bool value)
        {
            if (_isEnabled == value) return;
            _isEnabled = value;
            OnPropertyChanged(nameof(IsEnabled));
            try
            {
                ApplyAction?.Invoke(value);
                Status = "";
            }
            catch (Exception ex)
            {
                Status = ex.Message;
            }
        }

        public void RefreshLocalization()
        {
            OnPropertyChanged(nameof(ImpactTags));
            OnPropertyChanged(nameof(SafetyText));
            OnPropertyChanged(nameof(RebootTagText));
            OnPropertyChanged(nameof(TooltipWhat));
            OnPropertyChanged(nameof(TooltipWhy));
            OnPropertyChanged(nameof(TooltipSideEffects));
        }

        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(nameof(Status)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        public void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
