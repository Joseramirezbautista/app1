using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;

namespace App1
{
    public sealed partial class LoginPage : Page
    {
        // Credenciales de ejemplo (en produccion usar autenticacion real)
        private const string ValidUser = "admin";
        private const string ValidPassword = "1234";

        public LoginPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            // AppNameLogin, LoginLogoIcon and LoginLogoImg are updated via x:Bind in XAML
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            AttemptLogin();
        }

        private void InputBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter)
                AttemptLogin();
        }

        private async void AttemptLogin()
        {
            string username = UsernameBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Por favor, completa todos los campos.");
                return;
            }

            // Real validation against SQLite
            var user = await DataStore.Instance.ValidarLoginAsync(username, password);

            if (user != null)
            {
                // Set global session
                SesionLogica.Instance.UsuarioActual = user;
                
                // Check for active shift
                var corte = await DataStore.Instance.ObtenerCorteActivoAsync();
                SesionLogica.Instance.CorteActual = corte;

                Frame.Navigate(typeof(ShellPage));
            }
            else
            {
                ShowError("Usuario o contraseña incorrectos.");
                PasswordBox.Password = string.Empty;
                PasswordBox.Focus(FocusState.Programmatic);
            }
        }

        private void ShowError(string message)
        {
            ErrorMessage.Text = message;
            ErrorMessage.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
        }
    }
}

