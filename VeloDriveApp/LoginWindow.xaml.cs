using System;
using System.Diagnostics;
using System.Windows;

namespace VeloDriveApp
{
    /// <summary>
    /// Окно входа — первое окно приложения.
    /// </summary>
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        /// <summary>Проверяет логин и пароль в базе данных и открывает список товаров.</summary>
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;
            if (login.Length == 0 || password.Length == 0)
            {
                MessageBox.Show("Введите логин и пароль. Оба поля обязательны для заполнения.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            UserInfo user;
            try
            {
                user = Db.Authenticate(login, password);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка авторизации: " + ex);
                MessageBox.Show("Не удалось подключиться к базе данных. Проверьте, что SQL Server запущен, " +
                                "а строка подключения в файле App.config указана верно.\n\n" + ex.Message,
                    "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (user == null)
            {
                MessageBox.Show("Неверный логин или пароль. Проверьте раскладку клавиатуры и повторите ввод.",
                    "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Error);
                PasswordBox.Clear();
                return;
            }

            OpenProducts(user);
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            OpenProducts(null);
        }

        private void OpenProducts(UserInfo user)
        {
            Session.CurrentUser = user;
            ProductsWindow window = new ProductsWindow();
            window.Show();
            Close();
        }
    }
}
