using School_Project.Properties;
using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace School_Project
{
    public partial class App : Application
    {
        private static string _currentTheme = "LightTheme.xaml";
        private string _connectionString = DbConnection.ConnectionString;

        // Текущая тема (чтобы знать, какую ресурсную библиотеку подгружать)
        public static string CurrentTheme => _currentTheme;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Смотрим, какую тему юзер выбирал в прошлый раз. Если нету — ставим светлую.
            string savedTheme = Settings.Default.Theme;
            if (string.IsNullOrEmpty(savedTheme))
                savedTheme = "LightTheme.xaml";

            // Загружаем тему ДО открытия окон, чтобы не было мигания
            ApplyThemeImmediate(savedTheme);

            // А тут проверяем "Запомнить меня". Если юзер уже заходил — пускаем сразу.
            int savedUserId = Settings.Default.SavedUserId;
            if (savedUserId > 0 && TryAutoLogin(savedUserId))
                return; // Если авто-вход сработал, окно логина не показываем

            // Если авто-входа не было — показываем окно входа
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

                    // Ищем юзера по его Id (который сохранился при прошлом входе)
                    string sql = "SELECT Id, FullName, Role, IsActive, StudentId FROM Users WHERE Id = @Id";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Id", userId);

                        using (var rdr = command.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                // Если юзера заблокировали — не пускаем
                                bool userActive = rdr.IsDBNull(3) ? true : rdr.GetBoolean(3);
                                if (!userActive) return false;

                                int foundId = rdr.GetInt32(0);
                                string foundFullName = rdr.GetString(1);
                                string foundRole = rdr.GetString(2);
                                int? foundStudentId = rdr.IsDBNull(4) ? (int?)null : rdr.GetInt32(4);

                                // Проверка привязки для ученика (если ученик, но без StudentId — это баг базы)
                                if (foundRole == "Student" && foundStudentId == null)
                                {
                                    MessageBox.Show(
                                        "🚫 Учётка не привязана к ученику.\n\nОбратитесь к администратору.",
                                        "Доступ запрещён",
                                        MessageBoxButton.OK,
                                        MessageBoxImage.Error);
                                    return false;
                                }

                                // Всё ок — открываем стартовое окно (заставку)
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
                // Если что-то пошло не так - тихо игнорируем и показываем обычное окно логина
            }

            return false;
        }

        /// <summary>
        /// Меняет тему во всём приложении без перезапуска (с плавной анимацией)
        /// </summary>
        public void ChangeTheme(string themeName)
        {
            _currentTheme = themeName;

            // Запоминаем выбор, чтобы в следующий раз запуститься с этой же темой
            Settings.Default.Theme = themeName;
            Settings.Default.Save();

            // Запускаем плавный переход
            SmoothThemeTransition(themeName);
        }

        /// <summary>
        /// Плавная смена темы. Накладываем полупрозрачный слой, меняем тему, убираем слой.
        /// Выглядит как мягкое "моргание", глаз не режет.
        /// </summary>
        private void SmoothThemeTransition(string newThemeName)
        {
            // Определяем цвет оверлея: если уходим в тёмную — затемняем (чёрный), в светлую — осветляем (белый)
            bool goingToDark = newThemeName == "DarkTheme.xaml";
            var overlayColor = goingToDark ? Colors.Black : Colors.White;

            // Создаём сам оверлей (пока невидимый)
            var overlay = new Border
            {
                Background = new SolidColorBrush(overlayColor),
                Opacity = 0,
                IsHitTestVisible = true // Чтобы юзер не кликал, пока идёт переход
            };

            // Ищем активное окно (вдруг это LoginWindow, StartupWindow или MainWindow)
            Window activeWindow = null;
            foreach (Window w in Current.Windows)
            {
                if (w.IsActive)
                {
                    activeWindow = w;
                    break;
                }
            }
            if (activeWindow == null && Current.MainWindow != null)
                activeWindow = Current.MainWindow;

            // Если окно не нашли (бывает при запуске) — просто меняем тему без анимации
            if (activeWindow == null)
            {
                ApplyThemeImmediate(newThemeName);
                return;
            }

            // Оборачиваем контент окна в Grid, чтобы оверлей был поверх всего
            var rootGrid = new Grid();
            var oldContent = activeWindow.Content as UIElement;

            if (oldContent != null)
            {
                activeWindow.Content = null;
                rootGrid.Children.Add(oldContent);
                rootGrid.Children.Add(overlay);
                activeWindow.Content = rootGrid;
            }

            // Анимация 1: Плавно делаем оверлей видимым (150 мс)
            var fadeIn = new DoubleAnimation(0, 0.85, TimeSpan.FromMilliseconds(150));

            fadeIn.Completed += (s, e) =>
            {
                // Когда оверлей закрыл экран — БАХ! Меняем тему
                ApplyThemeImmediate(newThemeName);

                // Анимация 2: Плавно убираем оверлей (250 мс)
                var fadeOut = new DoubleAnimation(0.85, 0, TimeSpan.FromMilliseconds(250));

                fadeOut.Completed += (s2, e2) =>
                {
                    // Когда оверлей исчез — удаляем его из визуального дерева, чтобы не мешал
                    if (rootGrid.Children.Contains(overlay))
                        rootGrid.Children.Remove(overlay);
                };

                overlay.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            };

            overlay.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        /// <summary>
        /// Загружает словарь ресурсов с новой темой (без анимации)
        /// </summary>
        private void ApplyThemeImmediate(string themeName)
        {
            _currentTheme = themeName;

            var newTheme = new ResourceDictionary
            {
                Source = new System.Uri($"Themes/{themeName}", System.UriKind.Relative)
            };

            // Находим все старые словари тем и готовим их к удалению
            var toRemove = new System.Collections.Generic.List<ResourceDictionary>();
            foreach (var dict in Resources.MergedDictionaries)
            {
                if (dict.Source != null && dict.Source.OriginalString.Contains("Theme"))
                {
                    toRemove.Add(dict);
                }
            }

            // Удаляем старые
            foreach (var dict in toRemove)
            {
                Resources.MergedDictionaries.Remove(dict);
            }

            // Добавляем новую
            Resources.MergedDictionaries.Add(newTheme);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            base.OnExit(e);
            // При выходе сохраняем тему
            Settings.Default.Theme = _currentTheme;
            Settings.Default.Save();
        }
    }
}