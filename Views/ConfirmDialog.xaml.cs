using System.Windows;

namespace G4meBoost.Views
{
    public partial class ConfirmDialog : Window
    {
        public ConfirmDialog(string title, string body, bool isDanger = true)
        {
            InitializeComponent();
            TitleText.Text = title;
            BodyText.Text = body;
            if (!isDanger)
                ConfirmBtn.Style = (Style)FindResource("PrimaryAccentButtonStyle");
        }

        private void OnConfirm(object sender, RoutedEventArgs e)
        {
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
