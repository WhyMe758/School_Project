using School_Project.Properties;
using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace School_Project
{
    public partial class LoginWindow : Window
    {
        private string _connectionString = DbConnection.ConnectionString;

        private int _pendingUserId = -1;
        private string _pendingFullName = "";
        private string _pendingRole = "";
        private int? _pendingStudentId = null;

        private bool _isChangingPassword = false;
        private bool _isPasswordVisible = false;

        public LoginWindow()
        {
            InitializeComponent();
        }

        // ===== АВТО-ВХОД =====
        private void TryAutoLogin()
        {
            int savedUserId = Settings.Default.SavedUserId;
            if (savedUserId <= 0) return;

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT Id, FullName, Role, IsActive, StudentId FROM Users WHERE Id = @Id";
                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Id", savedUserId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                bool isActive = reader.IsDBNull(3) ? true : reader.GetBoolean(3);
                                if (!isActive) return;

                                int userId = reader.GetInt32(0);
                                string fullName = reader.GetString(1);
                                string role = reader.GetString(2);
                                int? studentId = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4);

                                // Проверка привязки для ученика
                                if (role == "Student" && studentId == null)
                                {
                                    MessageBox.Show(
                                        "🚫 Учётка не привязана к ученику.\n\nОбратитесь к администратору.",
                                        "Доступ запрещён",
                                        MessageBoxButton.OK,
                                        MessageBoxImage.Error);
                                    return;
                                }

                                OpenStartupWindow(userId, fullName, role, studentId);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Тихо игнорируем — показываем окно логина
            }
        }

        // ===== ВХОД =====
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isChangingPassword)
            {
                HandlePasswordChange();
                return;
            }

            HandleLogin();
        }

        private void HandleLogin()
        {
            string login = LoginBox.Text.Trim();

            string password = _isPasswordVisible
                ? PasswordTextBox.Text.Trim()
                : PasswordBox.Password.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Заполните все поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT Id, FullName, Role, MustChangePassword, IsActive, StudentId FROM Users WHERE Login = @Login AND Password = @Password";
                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Login", login);
                        cmd.Parameters.AddWithValue("@Password", password);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                bool isActive = reader.IsDBNull(4) ? true : reader.GetBoolean(4);
                                if (!isActive)
                                {
                                    MessageBox.Show(
                                        "🚫 Учётная запись заблокирована.\n\nОбратитесь к администратору.",
                                        "Доступ запрещён",
                                        MessageBoxButton.OK,
                                        MessageBoxImage.Warning);
                                    return;
                                }

                                int userId = reader.GetInt32(0);
                                string fullName = reader.GetString(1);
                                string role = reader.GetString(2);
                                bool mustChangePassword = reader.IsDBNull(3) ? false : reader.GetBoolean(3);
                                int? studentId = reader.IsDBNull(5) ? (int?)null : reader.GetInt32(5);

                                // Проверка привязки для ученика
                                if (role == "Student" && studentId == null)
                                {
                                    MessageBox.Show(
                                        "🚫 Учётка не привязана к ученику.\n\nОбратитесь к администратору.",
                                        "Доступ запрещён",
                                        MessageBoxButton.OK,
                                        MessageBoxImage.Error);
                                    return;
                                }

                                if (mustChangePassword)
                                {
                                    _pendingUserId = userId;
                                    _pendingFullName = fullName;
                                    _pendingRole = role;
                                    _pendingStudentId = studentId;
                                    SwitchToChangePasswordMode();
                                }
                                else
                                {
                                    SaveRememberMe(userId);
                                    OpenStartupWindow(userId, fullName, role, studentId);
                                }
                            }
                            else
                            {
                                MessageBox.Show("Неверный логин или пароль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == -1 || ex.Number == 2 || ex.Number == 53)
            {
                MessageBox.Show(
                    "❌ Не удалось подключиться к базе данных.\n\n" +
                    "Проверьте файл connection.txt рядом с программой.\n\n" +
                    $"Путь: {DbConnection.ConfigFilePath}\n\n" +
                    "Убедитесь, что SQL Server Express запущен.",
                    "Ошибка подключения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void SaveRememberMe(int userId)
        {
            if (RememberMeCheckBox.IsChecked == true)
                Settings.Default.SavedUserId = userId;
            else
                Settings.Default.SavedUserId = 0;

            Settings.Default.Save();
        }

        // ===== ГЛАЗИК =====
        private void TogglePassword_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordVisible = !_isPasswordVisible;

            if (_isPasswordVisible)
            {
                PasswordTextBox.Text = PasswordBox.Password;
                PasswordBox.Visibility = Visibility.Collapsed;
                PasswordTextBox.Visibility = Visibility.Visible;
                TogglePasswordButton.ToolTip = "Скрыть пароль";
                PasswordTextBox.Focus();
                PasswordTextBox.CaretIndex = PasswordTextBox.Text.Length;
            }
            else
            {
                PasswordBox.Password = PasswordTextBox.Text;
                PasswordTextBox.Visibility = Visibility.Collapsed;
                PasswordBox.Visibility = Visibility.Visible;
                TogglePasswordButton.ToolTip = "Показать пароль";
                PasswordBox.Focus();
            }
        }

        // ===== РЕЖИМ СМЕНЫ ПАРОЛЯ =====
        private void SwitchToChangePasswordMode()
        {
            _isChangingPassword = true;

            LoginButton.Content = "Сменить пароль и войти";
            ChangePasswordHint.Visibility = Visibility.Visible;
            ChangePasswordPanel.Visibility = Visibility.Visible;

            var heightAnimation = new DoubleAnimation
            {
                To = 530,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            this.BeginAnimation(Window.HeightProperty, heightAnimation);

            NewPasswordBox.Password = "";
            ConfirmPasswordBox.Password = "";
            NewPasswordBox.Focus();
        }

        private void HandlePasswordChange()
        {
            string newPassword = NewPasswordBox.Password.Trim();
            string confirmPassword = ConfirmPasswordBox.Password.Trim();

            if (string.IsNullOrEmpty(newPassword) || string.IsNullOrEmpty(confirmPassword))
            {
                MessageBox.Show("Заполните оба поля нового пароля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (newPassword.Length < 4)
            {
                MessageBox.Show("Пароль должен быть не короче 4 символов!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (newPassword != confirmPassword)
            {
                MessageBox.Show("Пароли не совпадают!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        UPDATE Users 
                        SET Password = @Password, MustChangePassword = 0 
                        WHERE Id = @Id";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Password", newPassword);
                        cmd.Parameters.AddWithValue("@Id", _pendingUserId);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Пароль успешно изменён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                SaveRememberMe(_pendingUserId);
                OpenStartupWindow(_pendingUserId, _pendingFullName, _pendingRole, _pendingStudentId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка смены пароля: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ===== ОТКРЫТИЕ STARTUPWINDOW =====
        private void OpenStartupWindow(int userId, string fullName, string role, int? studentId)
        {
            var startupWindow = new StartupWindow(userId, fullName, role, studentId);
            startupWindow.Show();
            this.Close();
        }

        // ===== ENTER =====
        private void LoginBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
                LoginButton_Click(sender, e);
        }

        private void PasswordBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
                LoginButton_Click(sender, e);
        }
    }
}