using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using LiveCharts;
using LiveCharts.Wpf;

namespace School_Project
{
    public partial class StartupWindow : Window
    {
        public SeriesCollection TopicProgress { get; set; }
        public SeriesCollection ProgressOverTime { get; set; }
        public List<string> TopicNames { get; set; }
        public List<string> Weeks { get; set; }

        private int _currentUserId;
        private string _currentUserFullName;
        private string _currentUserRole;
        private int? _currentStudentId;
        private string _connectionString = DbConnection.ConnectionString;

        // Конструктор с параметрами (вызывается после логина)
        public StartupWindow(int userId, string fullName, string role, int? studentId)
        {
            InitializeComponent();
            _currentUserId = userId;
            _currentUserFullName = fullName;
            _currentUserRole = role;
            _currentStudentId = studentId;
        }

        // Событие загрузки окна
        private async void StartupWindow_Loaded(object sender, RoutedEventArgs e)
        {
            for (int i = 0; i <= 100; i += 2)
            {
                // Меняем ширину заливки
                double totalWidth = ProgressBarBackground.ActualWidth;
                ProgressBarFill.Width = totalWidth * i / 100.0;

                if (i <= 20)
                    LoadStatusText.Text = "Загрузка графиков...";
                else if (i <= 50)
                    LoadStatusText.Text = "Анализ успеваемости...";
                else if (i <= 80)
                    LoadStatusText.Text = "Подготовка отчётов...";
                else
                    LoadStatusText.Text = "Почти готово...";

                await Task.Delay(60);
            }

            // Данные
            LoadDashboardData();
            DataContext = this;

            await Task.Delay(500);

            // Переход
            var mainWindow = new MainWindow(_currentUserId, _currentUserFullName, _currentUserRole, _currentStudentId);
            mainWindow.Show();
            this.Close();
        }

        // Загрузка данных для дашборда
        private void LoadDashboardData()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    double avgGrade = GetAverageGrade(connection);
                    AvgGradeText.Text = avgGrade > 0 ? avgGrade.ToString("F1") : "Нет данных";

                    double successRate = GetSuccessRate(connection);
                    SuccessRateText.Text = successRate > 0 ? $"{successRate:F0}%" : "Нет данных";

                    double progressRate = GetProgressRate(connection);
                    ProgressRateText.Text = progressRate > 0 ? $"{progressRate:F0}%" : "Нет данных";

                    var topicData = GetTopicProgress(connection);
                    TopicNames = topicData.Keys.ToList();
                    TopicProgress = new SeriesCollection
                    {
                        new ColumnSeries
                        {
                            Title = "Успеваемость",
                            Values = new ChartValues<double>(topicData.Values),
                            DataLabels = true,
                            LabelPoint = point => $"{point.Y:F0}%"
                        }
                    };

                    var progressData = GetRealProgress(connection);
                    Weeks = progressData.Keys.ToList();
                    ProgressOverTime = new SeriesCollection
                    {
                        new LineSeries
                        {
                            Title = "Проходимость",
                            Values = new ChartValues<double>(progressData.Values),
                            Fill = System.Windows.Media.Brushes.Transparent,
                            PointGeometry = DefaultGeometries.Circle,
                            PointGeometrySize = 10,
                            Stroke = System.Windows.Media.Brushes.Orange,
                            StrokeThickness = 3,
                            DataLabels = true,
                            LabelPoint = point => $"{point.Y:F0}%"
                        }
                    };
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                SetDefaultData();
            }
        }

        private double GetAverageGrade(SqlConnection connection)
        {
            string query = "SELECT AVG(CAST(Grade AS FLOAT)) FROM StudentProgress WHERE Grade IS NOT NULL";
            using (var cmd = new SqlCommand(query, connection))
            {
                var result = cmd.ExecuteScalar();
                return result == DBNull.Value ? 0 : Convert.ToDouble(result);
            }
        }

        private double GetSuccessRate(SqlConnection connection)
        {
            string query = @"
                WITH StudentAvg AS (
                    SELECT StudentId, AVG(CAST(Grade AS FLOAT)) as AvgGrade
                    FROM StudentProgress
                    WHERE Grade IS NOT NULL
                    GROUP BY StudentId
                )
                SELECT 
                    CASE 
                        WHEN COUNT(*) = 0 THEN 0
                        ELSE (CAST(SUM(CASE WHEN AvgGrade >= 4 THEN 1 ELSE 0 END) AS FLOAT) / COUNT(*)) * 100
                    END
                FROM StudentAvg";
            using (var cmd = new SqlCommand(query, connection))
            {
                var result = cmd.ExecuteScalar();
                return result == DBNull.Value ? 0 : Convert.ToDouble(result);
            }
        }

        private double GetProgressRate(SqlConnection connection)
        {
            string query = @"
                SELECT 
                    CASE 
                        WHEN COUNT(*) = 0 THEN 0
                        ELSE (CAST(SUM(CASE WHEN Grade >= 3 THEN 1 ELSE 0 END) AS FLOAT) / COUNT(*)) * 100
                    END
                FROM StudentProgress
                WHERE Grade IS NOT NULL";
            using (var cmd = new SqlCommand(query, connection))
            {
                var result = cmd.ExecuteScalar();
                return result == DBNull.Value ? 0 : Convert.ToDouble(result);
            }
        }

        private Dictionary<string, double> GetTopicProgress(SqlConnection connection)
        {
            var result = new Dictionary<string, double>();
            string query = @"
                SELECT t.Name, 
                       AVG(CAST(sp.Grade AS FLOAT)) as AvgGrade
                FROM Topics t
                LEFT JOIN StudentProgress sp ON t.Id = sp.TopicId
                WHERE sp.Grade IS NOT NULL
                GROUP BY t.Name
                ORDER BY t.Name";
            using (var cmd = new SqlCommand(query, connection))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    result[reader.GetString(0)] = reader.GetDouble(1);
                }
            }
            return result;
        }

        private Dictionary<string, double> GetRealProgress(SqlConnection connection)
        {
            var result = new Dictionary<string, double>();

            string query = @"
                SELECT 
                    t.Name,
                    COUNT(*) as TotalStudents,
                    SUM(CASE WHEN sp.Grade >= 3 THEN 1 ELSE 0 END) as PassedStudents
                FROM Topics t
                LEFT JOIN StudentProgress sp ON t.Id = sp.TopicId
                WHERE sp.Grade IS NOT NULL
                GROUP BY t.Name
                ORDER BY t.Name";

            using (var cmd = new SqlCommand(query, connection))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    string topicName = reader.GetString(0);
                    int total = reader.GetInt32(1);
                    int passed = reader.GetInt32(2);
                    double progress = total > 0 ? (double)passed / total * 100 : 0;
                    result[topicName] = progress;
                }
            }

            return result;
        }

        private void SetDefaultData()
        {
            AvgGradeText.Text = "Нет данных";
            SuccessRateText.Text = "Нет данных";
            ProgressRateText.Text = "Нет данных";

            TopicNames = new List<string> { "Алгебра", "Геометрия", "Физика", "Химия", "Биология", "История" };
            TopicProgress = new SeriesCollection
            {
                new ColumnSeries
                {
                    Title = "Успеваемость",
                    Values = new ChartValues<double> { 85, 72, 90, 68, 79, 95 },
                    DataLabels = true,
                    LabelPoint = point => $"{point.Y}%"
                }
            };

            Weeks = new List<string> { "1 нед", "2 нед", "3 нед", "4 нед", "5 нед", "6 нед" };
            ProgressOverTime = new SeriesCollection
            {
                new LineSeries
                {
                    Title = "План",
                    Values = new ChartValues<double> { 20, 40, 60, 80, 90, 100 },
                    PointGeometry = null,
                    Stroke = System.Windows.Media.Brushes.Gray,
                    StrokeDashArray = new System.Windows.Media.DoubleCollection { 4, 2 },
                    StrokeThickness = 2
                },
                new LineSeries
                {
                    Title = "Факт",
                    Values = new ChartValues<double> { 15, 35, 55, 70, 82, 78 },
                    Fill = System.Windows.Media.Brushes.Transparent,
                    PointGeometry = DefaultGeometries.Circle,
                    PointGeometrySize = 10,
                    Stroke = System.Windows.Media.Brushes.Orange,
                    StrokeThickness = 3
                }
            };
        }
    }
}