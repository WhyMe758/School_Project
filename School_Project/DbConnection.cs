using System;
using System.IO;
using System.Windows;

namespace School_Project
{
    /// <summary>
    /// Централизованное хранилище строки подключения к базе данных.
    /// Читает строку из внешнего файла connection.txt рядом с .exe.
    /// Если файла нет — создаёт с настройками по умолчанию.
    /// </summary>
    public static class DbConnection
    {
        /// <summary>
        /// Имя файла с настройками подключения (лежит рядом с .exe).
        /// </summary>
        private const string ConfigFileName = "connection.txt";

        /// <summary>
        /// Строка подключения по умолчанию (используется, если внешний файл отсутствует).
        /// </summary>
        private const string DefaultConnectionString =
            @"Server=localhost\SQLEXPRESS;Database=SchoolMDB1;Integrated Security=True;TrustServerCertificate=True;";

        /// <summary>
        /// Кэшированная строка подключения (читается один раз при первом обращении).
        /// </summary>
        private static string _connectionString;

        /// <summary>
        /// Строка подключения к базе данных.
        /// При первом обращении читает файл connection.txt.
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
        /// Полный путь к файлу конфигурации рядом с .exe.
        /// </summary>
        public static string ConfigFilePath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ConfigFileName);

        /// <summary>
        /// Загружает строку подключения из внешнего файла.
        /// Если файла нет — создаёт его с настройками по умолчанию.
        /// </summary>
        private static string LoadConnectionString()
        {
            try
            {
                string path = ConfigFilePath;

                // Если файла нет — создаём с дефолтом
                if (!File.Exists(path))
                {
                    File.WriteAllText(path, DefaultConnectionString);
                    return DefaultConnectionString;
                }

                // Читаем содержимое
                string content = File.ReadAllText(path).Trim();

                // Если пусто — используем дефолт
                if (string.IsNullOrWhiteSpace(content))
                    return DefaultConnectionString;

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

                return DefaultConnectionString;
            }
        }

        /// <summary>
        /// Сбрасывает кэш — после этого при следующем обращении файл будет прочитан заново.
        /// Полезно, если пользователь изменил connection.txt и хочет применить без перезапуска.
        /// </summary>
        public static void Reload()
        {
            _connectionString = null;
        }
    }
}