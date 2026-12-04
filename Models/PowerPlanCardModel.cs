using System.ComponentModel;
using G4meBoost.Localization;

namespace G4meBoost.Models
{
    public class PowerPlanCardModel : INotifyPropertyChanged
    {
        private bool _isSelected;

        public string TypeKey { get; init; } = "";
        public string TitleKey { get; init; } = "";
        public string DescriptionKey { get; init; } = "";
        public string Guid { get; init; } = "";

        public string Title => Loc.Get(TitleKey);
        public string Description => Loc.Get(DescriptionKey);
        public string ActiveBadge => Loc.Get("pwr_active_tag");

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
            OnPropertyChanged(nameof(ActiveBadge));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
