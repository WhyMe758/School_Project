using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LiveCharts;
using LiveCharts.Wpf;

namespace School_Project.Pages
{
    public partial class DashboardPage : Page
    {
        // Данные для графиков (передаются в интерфейс через DataContext)
        public SeriesCollection TopicProgress { get; set; }
        public SeriesCollection ProgressOverTime { get; set; }
        public List<string> TopicNames { get; set; }
        public List<string> Weeks { get; set; }

        private string _connectionString = DbConnection.ConnectionString;

        public DashboardPage()
        {
            InitializeComponent();
            LoadDashboardData();
            DataContext = this;
        }

        // Главный метод, который собирает всю статистику для дашборда
        private void LoadDashboardData()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    double successRate = GetSuccessRate(connection);
                    SuccessRateText.Text = successRate > 0 ? $"{successRate:F0}%" : "Нет данных";

                    double progressRate = GetProgressRate(connection);
                    ProgressRateText.Text = progressRate > 0 ? $"{progressRate:F0}%" : "Нет данных";

                    // Получаем данные по темам (уже в процентах)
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

                    // Получаем данные по проходимости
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

        // Считаем средний балл по каждой теме и переводим в проценты (где 5 = 100%)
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
                    string topicName = reader.GetString(0);
                    double avgGrade = reader.GetDouble(1);

                    // Переводим оценку (1-5) в проценты (0-100)
                    double percent = avgGrade * 20;

                    result[topicName] = percent;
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

        // Если база пустая или упала, показываем заглушку с фейковыми данными,
        // чтобы графики не выглядели сломанными
        private void SetDefaultData()
        {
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