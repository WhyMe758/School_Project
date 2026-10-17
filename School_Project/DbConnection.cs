using System;
using System.IO;
using System.Windows;

namespace School_Project
{
    /// <summary>
    /// Класс-синглтон для хранения строки подключения к БД.
    /// Читает настройки из connection.txt рядом с .exe, чтобы юзер мог менять сервер без пересборки.
    /// </summary>
    public static class DbConnection
    {
        private const string ConfigFileName = "connection.txt";

        // Строка для локальной базы. Если файла с настройками нет - берем эту.
        private const string DefaultLocalConnection =
            @"Server=localhost\SQLEXPRESS;Database=SchoolMDB1;Integrated Security=True;TrustServerCertificate=True;";

        private static string _connectionString;

        /// <summary>
        /// Текущая строка подключения. Ленивая загрузка: читаем файл только при первом обращении.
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
        /// Полный путь к файлу настроек (лежит рядом с исполняемым файлом).
        /// </summary>
        public static string ConfigFilePath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ConfigFileName);

        /// <summary>
        /// Читаем настройки из файла. Если файла нет или он пустой - подсовываем дефолт и создаем файл.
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
                // Если файл занят или нет прав на чтение - ругаемся, но работаем на дефолте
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
        /// Быстрое переключение на локальный сервер (localhost).
        /// </summary>
        public static void SwitchToLocal()
        {
            SaveConnectionString(DefaultLocalConnection);

            // Запоминаем выбор в настройках приложения
            Properties.Settings.Default.ConnectionMode = "Local";
            Properties.Settings.Default.Save();
        }

        /// <summary>
        /// Переключение на удаленный сервер (например, по IP из Tailscale).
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

            Properties.Settings.Default.ConnectionMode = "Remote";
            Properties.Settings.Default.RemoteServerAddress = address;
            Properties.Settings.Default.Save();
        }

        /// <summary>
        /// Пишем новую строку в файл и обновляем кэш.
        /// </summary>
        private static void SaveConnectionString(string newConnectionString)
        {
            try
            {
                File.WriteAllText(ConfigFilePath, newConnectionString);
                _connectionString = newConnectionString; // сразу обновляем, чтобы не перезагружать прогу
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось сохранить настройки подключения:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Сбрасывает кэш. Полезно, если connection.txt поменяли вручную и хотим перечитать.
        /// </summary>
        public static void Reload()
        {
            _connectionString = null;
        }
    }
}