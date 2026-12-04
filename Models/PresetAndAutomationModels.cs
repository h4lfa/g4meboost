using System.Collections.Generic;
using System.ComponentModel;
using G4meBoost.Localization;

namespace G4meBoost.Models
{
    public class PresetCardModel : INotifyPropertyChanged
    {
        private bool _isSelected;
        public string Key { get; init; } = ""; // "Safe", "Esports", "Custom"
        public string TitleKey { get; init; } = "";
        public string DescriptionKey { get; init; } = "";

        public string Title => Loc.Get(TitleKey);
        public string Description => Loc.Get(DescriptionKey);

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                OnPropertyChanged(nameof(IsSelected));
            }
        }

        public void RefreshLocalization()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Description));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class KillTargetProcessModel : INotifyPropertyChanged
    {
        private bool _isSelected;
        public string ProcessName { get; init; } = "";
        public bool IsCustom { get; init; }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                OnPropertyChanged(nameof(IsSelected));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class ExportedProfile
    {
        public string ProfileName { get; set; } = "G4meBoost Profile";
        public string PowerPlan { get; set; } = "balanced";
        public Dictionary<string, bool> Tweaks { get; set; } = new();
    }
}
