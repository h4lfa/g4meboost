using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Input;
using G4meBoost.Localization;

namespace G4meBoost.Models
{
    public class RamActionCardModel : INotifyPropertyChanged
    {
        private bool _isRunning;
        private string _resultText = "";

        public string Key { get; init; } = "";
        public string TitleKey { get; init; } = "";
        public string DescriptionKey { get; init; } = "";
        public Func<Task<string>>? ExecuteAction { get; init; }

        public string Title => Loc.Get(TitleKey);
        public string Description => Loc.Get(DescriptionKey);
        public string ActionButtonText => IsRunning ? Loc.Get("ram_action_running") : Loc.Get("ram_action_clean");

        public bool IsRunning
        {
            get => _isRunning;
            set
            {
                if (_isRunning == value) return;
                _isRunning = value;
                OnPropertyChanged(nameof(IsRunning));
                OnPropertyChanged(nameof(ActionButtonText));
                OnPropertyChanged(nameof(CanExecute));
            }
        }

        public bool CanExecute => !IsRunning;

        public string ResultText
        {
            get => _resultText;
            set
            {
                _resultText = value;
                OnPropertyChanged(nameof(ResultText));
                OnPropertyChanged(nameof(HasResult));
            }
        }

        public bool HasResult => !string.IsNullOrEmpty(_resultText);

        public async Task ExecuteAsync()
        {
            if (IsRunning || ExecuteAction == null) return;
            IsRunning = true;
            ResultText = "";
            try
            {
                string result = await Task.Run(ExecuteAction);
                ResultText = result;
            }
            catch (Exception ex)
            {
                ResultText = "Ошибка: " + ex.Message;
            }
            finally
            {
                IsRunning = false;
            }
        }

        public void RefreshLocalization()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(ActionButtonText));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
