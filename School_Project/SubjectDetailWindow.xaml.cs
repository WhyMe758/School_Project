using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;

namespace School_Project
{
    public partial class SubjectDetailWindow : Window
    {
        private string _connectionString = DbConnection.ConnectionString;

        private int _studentId;
        private int _subjectId;

        public SubjectDetailWindow(int studentId, int subjectId, string subjectName, string studentName)
        {
            InitializeComponent();
            _studentId = studentId;
            _subjectId = subjectId;

            SubjectNameText.Text = $"📚 {subjectName}";
            StudentNameText.Text = studentName;

            LoadTopics();
        }

        private void LoadTopics()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    // INNER JOIN - темы без оценок не показываем
                    string query = @"
                        SELECT 
                            t.Id AS TopicId,
                            t.Name AS TopicName,
                            sp.Grade AS Grade,
                            sp.Comment AS Comment,
                            sp.Date AS Date
                        FROM Topics t
                        INNER JOIN StudentProgress sp 
                            ON t.Id = sp.TopicId AND sp.StudentId = @StudentId
                        WHERE t.SubjectId = @SubjectId 
                          AND sp.Grade IS NOT NULL
                        ORDER BY t.OrderIndex, t.Name";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", _studentId);
                        cmd.Parameters.AddWithValue("@SubjectId", _subjectId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            var topics = new List<TopicDetail>();
                            int number = 1;
                            double sumGrades = 0;
                            int countGrades = 0;

                            while (reader.Read())
                            {
                                int grade = reader.GetInt32(2);
                                DateTime? date = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4);

                                topics.Add(new TopicDetail
                                {
                                    Number = number++,
                                    TopicName = reader.GetString(1),
                                    Grade = grade,
                                    Comment = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    Date = date
                                });

                                sumGrades += grade;
                                countGrades++;
                            }

                            // Если оценок нет - сообщаем и закрываем
                            if (topics.Count == 0)
                            {
                                MessageBox.Show(
                                    "По данному предмету пока нет оценок.",
                                    "Нет данных",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Information);
                                Close();
                                return;
                            }

                            TopicsDetailGrid.ItemsSource = topics;

                            // Средний балл
                            double avg = sumGrades / countGrades;
                            AvgGradeText.Text = avg.ToString("F1");

                            // Цвет среднего балла
                            if (avg >= 3.5)
                                AvgGradeText.Foreground = new System.Windows.Media.SolidColorBrush(
                                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#00C853"));
                            else if (avg >= 2.5)
                                AvgGradeText.Foreground = new System.Windows.Media.SolidColorBrush(
                                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FF6D00"));
                            else
                                AvgGradeText.Foreground = new System.Windows.Media.SolidColorBrush(
                                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#EF5350"));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тем: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    public class TopicDetail
    {
        public int Number { get; set; }
        public string TopicName { get; set; }
        public int? Grade { get; set; }
        public string Comment { get; set; }
        public DateTime? Date { get; set; }
    }
}