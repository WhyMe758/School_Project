using System;
using System.IO;
using System.Windows;

namespace School_Project
{
    /// <summary>
    /// Централизованное хранилище строки подключения к базе данных.
    /// Поддерживает два режима: локальный и удалённый (для гибкости).
    /// </summary>
    public static class DbConnection
    {
        private const string ConfigFileName = "connection.txt";

        // Дефолтные строки
        private const string DefaultLocalConnection =
            @"Server=localhost\SQLEXPRESS;Database=SchoolMDB1;Integrated Security=True;TrustServerCertificate=True;";

        private static string _connectionString;

        /// <summary>
        /// Текущая строка подключения.
        /// </summary>
        public static string ConnectionString
        {
            get
            {
                if (_connectionString == null)
                    _connectionString = LoadConnectionString();
                return _connectionString;
            }
        }

        /// <summary>
        /// Путь к файлу конфигурации рядом с .exe.
        /// </summary>
        public static string ConfigFilePath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ConfigFileName);

        /// <summary>
        /// Загружает строку подключения: если файл есть — берет оттуда, иначе — дефолт.
        /// </summary>
        private static string LoadConnectionString()
        {
            try
            {
                string path = ConfigFilePath;

                if (!File.Exists(path))
                {
                    File.WriteAllText(path, DefaultLocalConnection);
                    return DefaultLocalConnection;
                }

                string content = File.ReadAllText(path).Trim();
                if (string.IsNullOrWhiteSpace(content))
                    return DefaultLocalConnection;

                return content;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось прочитать файл настроек подключения:\n{ex.Message}\n\n" +
                    $"Используются настройки по умолчанию.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return DefaultLocalConnection;
            }
        }

        /// <summary>
        /// Переключить на локальный сервер (localhost).
        /// </summary>
        public static void SwitchToLocal()
        {
            SaveConnectionString(DefaultLocalConnection);

            // Сохраняем в настройки профиль
            Properties.Settings.Default.ConnectionMode = "Local";
            Properties.Settings.Default.Save();
        }

        /// <summary>
        /// Переключить на удалённый сервер (по IP).
        /// </summary>
        /// <param name="address">Адрес вида "100.x.x.x,49172"</param>
        public static void SwitchToRemote(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                throw new ArgumentException("Адрес удалённого сервера не может быть пустым.", nameof(address));
            }

            string remoteConnection = $"Server={address};Database=SchoolMDB1;Integrated Security=True;TrustServerCertificate=True;";
            SaveConnectionString(remoteConnection);

            // Сохраняем в настройки профиль
            Properties.Settings.Default.ConnectionMode = "Remote";
            Properties.Settings.Default.RemoteServerAddress = address;
            Properties.Settings.Default.Save();
        }

        /// <summary>
        /// Вспомогательный метод: запись строки в файл и сброс кэша.
        /// </summary>
        private static void SaveConnectionString(string newConnectionString)
        {
            try
            {
                File.WriteAllText(ConfigFilePath, newConnectionString);
                _connectionString = newConnectionString; // обновляем кэш
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось сохранить настройки подключения:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Сбрасывает кэш — после этого при следующем обращении файл будет прочитан заново.
        /// </summary>
        public static void Reload()
        {
            _connectionString = null;
        }
    }
}