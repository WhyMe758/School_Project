using School_Project.Properties;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Media;

namespace School_Project
{
    public partial class App : Application
    {
        private static string _currentTheme = "LightTheme.xaml";
        private string _connectionString = DbConnection.ConnectionString;

        public static string CurrentTheme => _currentTheme;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            string savedTheme = Settings.Default.Theme;
            if (string.IsNullOrEmpty(savedTheme))
                savedTheme = "LightTheme.xaml";

            ApplyThemeImmediate(savedTheme);

            // Проверяем "Запомнить меня"
            int savedUserId = Settings.Default.SavedUserId;
            if (savedUserId > 0 && TryAutoLogin(savedUserId))
                return;

            var loginWindow = new LoginWindow();
            loginWindow.Show();
        }

        /// <summary>
        /// Пробует выполнить авто-вход по сохранённому Id пользователя.
        /// Возвращает true, если удалось войти.
        /// </summary>
        private bool TryAutoLogin(int userId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = "SELECT Id, FullName, Role, IsActive, StudentId FROM Users WHERE Id = @Id";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Id", userId);

                        using (var rdr = command.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                bool userActive = rdr.IsDBNull(3) ? true : rdr.GetBoolean(3);
                                if (!userActive) return false;

                                int foundId = rdr.GetInt32(0);
                                string foundFullName = rdr.GetString(1);
                                string foundRole = rdr.GetString(2);
                                int? foundStudentId = rdr.IsDBNull(4) ? (int?)null : rdr.GetInt32(4);

                                // Проверка привязки для ученика
                                if (foundRole == "Student" && foundStudentId == null)
                                {
                                    MessageBox.Show(
                                        "🚫 Учётка не привязана к ученику.\n\nОбратитесь к администратору.",
                                        "Доступ запрещён",
                                        MessageBoxButton.OK,
                                        MessageBoxImage.Error);
                                    return false;
                                }

                                var startupWindow = new StartupWindow(foundId, foundFullName, foundRole, foundStudentId);
                                startupWindow.Show();
                                return true;
                            }
                        }
                    }
                }
            }
            catch
            {
                // Тихо игнорируем — показываем окно логина
            }

            return false;
        }

        /// <summary>
        /// Меняет тему во всём приложении без перезапуска
        /// </summary>
        public void ChangeTheme(string themeName)
        {
            _currentTheme = themeName;

            Settings.Default.Theme = themeName;
            Settings.Default.Save();

            ApplyThemeImmediate(themeName);
        }

        /// <summary>
        /// Загружает словарь ресурсов с новой темой
        /// </summary>
        private void ApplyThemeImmediate(string themeName)
        {
            _currentTheme = themeName;

            var newTheme = new ResourceDictionary
            {
                Source = new System.Uri($"Themes/{themeName}", System.UriKind.Relative)
            };

            var toRemove = new System.Collections.Generic.List<ResourceDictionary>();
            foreach (var dict in Resources.MergedDictionaries)
            {
                if (dict.Source != null && dict.Source.OriginalString.Contains("Theme"))
                {
                    toRemove.Add(dict);
                }
            }
            foreach (var dict in toRemove)
            {
                Resources.MergedDictionaries.Remove(dict);
            }

            Resources.MergedDictionaries.Add(newTheme);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            base.OnExit(e);
            Settings.Default.Theme = _currentTheme;
            Settings.Default.Save();
        }
    }
}