using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace School_Project.Pages
{
    public partial class StudentDashboardPage : Page
    {
        private int _studentId;
        private string _connectionString = DbConnection.ConnectionString;

        public StudentDashboardPage(int studentId)
        {
            InitializeComponent();
            _studentId = studentId;
            LoadData();
        }

        private void LoadData()
        {
            LoadSubjectsProgress();
            LoadAvailableTests();
        }

        private void LoadSubjectsProgress()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT 
                            sub.Id AS SubjectId,
                            sub.Name AS SubjectName,
                            STRING_AGG(CAST(sp.Grade AS NVARCHAR(10)), ',') AS GradesList,
                            AVG(CAST(sp.Grade AS FLOAT)) AS AvgGrade
                        FROM Subjects sub
                        LEFT JOIN Topics t ON sub.Id = t.SubjectId
                        LEFT JOIN StudentProgress sp ON t.Id = sp.TopicId AND sp.StudentId = @StudentId
                        WHERE sub.IsActive = 1 AND sp.Grade IS NOT NULL
                        GROUP BY sub.Id, sub.Name
                        ORDER BY sub.Name";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", _studentId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            var subjects = new List<StudentSubjectProgress>();
                            while (reader.Read())
                            {
                                var gradesStr = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                var grades = string.IsNullOrEmpty(gradesStr)
                                    ? new List<int>()
                                    : gradesStr.Split(',')
                                               .Where(s => !string.IsNullOrWhiteSpace(s))
                                               .Select(g => int.Parse(g.Trim()))
                                               .ToList();

                                subjects.Add(new StudentSubjectProgress
                                {
                                    SubjectId = reader.GetInt32(0),
                                    SubjectName = reader.GetString(1),
                                    Grades = grades,
                                    AvgGrade = reader.IsDBNull(3) ? 0 : reader.GetDouble(3)
                                });
                            }
                            SubjectsProgressGrid.ItemsSource = subjects;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки успеваемости: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SubjectsProgressGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!(SubjectsProgressGrid.SelectedItem is StudentSubjectProgress selected))
                return;

            // Если по предмету нет оценок — не открываем окно
            if (selected.Grades == null || selected.Grades.Count == 0)
            {
                MessageBox.Show(
                    $"По предмету «{selected.SubjectName}» пока нет оценок.",
                    "Нет данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            string studentName = GetStudentFullName();

            var detailWindow = new SubjectDetailWindow(
                _studentId,
                selected.SubjectId,
                selected.SubjectName,
                studentName);

            detailWindow.Owner = Window.GetWindow(this);
            detailWindow.ShowDialog();
        }

        private string GetStudentFullName()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT LastName + ' ' + FirstName + ISNULL(' ' + Patronymic, '') FROM Students WHERE Id = @Id";
                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Id", _studentId);
                        var result = cmd.ExecuteScalar();
                        return result?.ToString() ?? "Ученик";
                    }
                }
            }
            catch
            {
                return "Ученик";
            }
        }

        private void LoadAvailableTests()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT t.Id, t.Title, tp.Name AS TopicName
                        FROM Tests t
                        JOIN Topics tp ON t.TopicId = tp.Id
                        WHERE t.Id NOT IN (
                            SELECT TestId FROM TestResults WHERE StudentId = @StudentId
                        )
                        ORDER BY t.Title";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", _studentId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            var tests = new List<AvailableTest>();
                            while (reader.Read())
                            {
                                tests.Add(new AvailableTest
                                {
                                    Id = reader.GetInt32(0),
                                    Title = reader.GetString(1),
                                    TopicName = reader.GetString(2)
                                });
                            }
                            TestsGrid.ItemsSource = tests;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тестов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StartTest_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;

            int testId = (int)button.Tag;
            var test = (TestsGrid.SelectedItem as AvailableTest);
            if (test == null) return;

            var testWindow = new TestWindow(_studentId, testId, test.Title);
            testWindow.ShowDialog();

            LoadData();
        }
    }

    public class AvailableTest
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string TopicName { get; set; }
    }

    public class StudentSubjectProgress
    {
        public int SubjectId { get; set; }
        public string SubjectName { get; set; }
        public List<int> Grades { get; set; }
        public double AvgGrade { get; set; }
    }
}