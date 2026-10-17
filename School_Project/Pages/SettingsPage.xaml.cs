using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace School_Project.Pages
{
    public partial class SettingsPage : Page
    {
        private int _currentUserId;
        private string _currentUserRole;
        private string _connectionString = DbConnection.ConnectionString;

        public SettingsPage(int userId = 0, string role = "")
        {
            InitializeComponent();
            _currentUserId = userId;
            _currentUserRole = role;

            UserInfoText.Text = $"Вы вошли как: {GetUserName()} (роль: {_currentUserRole})";
            UpdateThemeToggle();
            LoadConnectionSettings();
        }

        // ===== ЗАГРУЗКА НАСТРОЕК ПОДКЛЮЧЕНИЯ =====
        private void LoadConnectionSettings()
        {
            string mode = Properties.Settings.Default.ConnectionMode;
            string remoteAddress = Properties.Settings.Default.RemoteServerAddress;

            if (mode == "Remote")
            {
                RemoteRb.IsChecked = true;
                RemoteIpTextBox.Text = remoteAddress;
            }
            else
            {
                LocalRb.IsChecked = true;
            }

            UpdateRemotePanelVisibility();
        }

        private void ConnectionMode_Changed(object sender, RoutedEventArgs e)
        {
            UpdateRemotePanelVisibility();
        }

        private void UpdateRemotePanelVisibility()
        {
            if (RemotePanel != null && RemoteRb != null)
            {
                RemotePanel.Visibility = RemoteRb.IsChecked == true
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void ApplyConnection_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (LocalRb.IsChecked == true)
                {
                    DbConnection.SwitchToLocal();
                    MessageBox.Show("Настройки подключения обновлены: Локальный сервер.\n\nПерезапустите приложение для применения.",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else if (RemoteRb.IsChecked == true)
                {
                    string address = RemoteIpTextBox.Text.Trim();
                    if (string.IsNullOrWhiteSpace(address))
                    {
                        MessageBox.Show("Введите IP-адрес и порт удалённого сервера.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    DbConnection.SwitchToRemote(address);
                    MessageBox.Show("Настройки подключения обновлены: Удалённый сервер.\n\nПерезапустите приложение для применения.",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка применения настроек: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ===== СМЕНА ТЕМЫ =====
        private void ThemeToggle_MouseDown(object sender, MouseButtonEventArgs e)
        {
            string currentTheme = App.CurrentTheme;
            var app = (App)Application.Current;

            if (currentTheme == "LightTheme.xaml")
                app.ChangeTheme("DarkTheme.xaml");
            else
                app.ChangeTheme("LightTheme.xaml");

            UpdateThemeToggle();
        }

        private void UpdateThemeToggle()
        {
            string currentTheme = App.CurrentTheme;

            if (currentTheme == "DarkTheme.xaml")
            {
                ThemeThumb.HorizontalAlignment = HorizontalAlignment.Right;
                ThemeThumb.Margin = new Thickness(0, 0, 3, 0);
                ThemeStatusText.Text = "🌙 Тёмная тема активна";
            }
            else
            {
                ThemeThumb.HorizontalAlignment = HorizontalAlignment.Left;
                ThemeThumb.Margin = new Thickness(3, 0, 0, 0);
                ThemeStatusText.Text = "☀️ Светлая тема активна";
            }
        }

        // ===== ИМЯ ПОЛЬЗОВАТЕЛЯ =====
        private string GetUserName()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT FullName FROM Users WHERE Id = @Id";
                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Id", _currentUserId);
                        var result = cmd.ExecuteScalar();
                        return result?.ToString() ?? "Неизвестный";
                    }
                }
            }
            catch
            {
                return "Неизвестный";
            }
        }

        // ===== СМЕНА ПАРОЛЯ =====
        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            string currentPassword = CurrentPasswordBox.Password.Trim();
            string newPassword = NewPasswordBox.Password.Trim();
            string confirmPassword = ConfirmPasswordBox.Password.Trim();

            if (string.IsNullOrEmpty(currentPassword) ||
                string.IsNullOrEmpty(newPassword) ||
                string.IsNullOrEmpty(confirmPassword))
            {
                MessageBox.Show("Заполните все поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (newPassword.Length < 4)
            {
                MessageBox.Show("Новый пароль должен быть не короче 4 символов!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (newPassword != confirmPassword)
            {
                MessageBox.Show("Новый пароль и подтверждение не совпадают!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (currentPassword == newPassword)
            {
                MessageBox.Show("Новый пароль должен отличаться от текущего!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Id = @Id AND Password = @Password";
                    using (var checkCmd = new SqlCommand(checkQuery, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@Id", _currentUserId);
                        checkCmd.Parameters.AddWithValue("@Password", currentPassword);
                        int count = (int)checkCmd.ExecuteScalar();

                        if (count == 0)
                        {
                            MessageBox.Show("Текущий пароль введён неверно!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                    }

                    string updateQuery = @"
                        UPDATE Users 
                        SET Password = @NewPassword, MustChangePassword = 0 
                        WHERE Id = @Id";

                    using (var updateCmd = new SqlCommand(updateQuery, connection))
                    {
                        updateCmd.Parameters.AddWithValue("@NewPassword", newPassword);
                        updateCmd.Parameters.AddWithValue("@Id", _currentUserId);
                        updateCmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Пароль успешно изменён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                CurrentPasswordBox.Password = "";
                NewPasswordBox.Password = "";
                ConfirmPasswordBox.Password = "";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка смены пароля: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ===== ВЫХОД ИЗ АККАУНТА =====
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Выйти из аккаунта?\n\nВы вернётесь к экрану входа.",
                "Выход из аккаунта",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            Properties.Settings.Default.SavedUserId = 0;
            Properties.Settings.Default.Save();

            var loginWindow = new LoginWindow();
            loginWindow.Show();

            foreach (Window window in Application.Current.Windows)
            {
                if (window is MainWindow)
                {
                    window.Close();
                    break;
                }
            }
        }
    }
}