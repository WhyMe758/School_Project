using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace School_Project
{
    public partial class StudentCardWindow : Window
    {
        private int _studentId;
        private string _connectionString = DbConnection.ConnectionString;
        private ObservableCollection<TopicGrade> _topics = new ObservableCollection<TopicGrade>();
        private bool _isLoading = false;

        public StudentCardWindow(int studentId, string fullName, string className, string phone)
        {
            InitializeComponent();
            _studentId = studentId;
            StudentName.Text = fullName;
            StudentClass.Text = $"Класс: {className}";
            StudentPhone.Text = $"Телефон: {phone}";

            LoadSubjects();
            LoadTests();
            LoadTestResults();
            LoadAvatar();
        }

        private void LoadSubjects()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT Id, Name FROM Subjects WHERE IsActive = 1 ORDER BY Name";
                    using (var command = new SqlCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        var subjects = new ObservableCollection<Subject>();
                        while (reader.Read())
                        {
                            subjects.Add(new Subject
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1)
                            });
                        }
                        SubjectComboBox.ItemsSource = subjects;

                        if (subjects.Count > 0)
                            SubjectComboBox.SelectedIndex = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки предметов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SubjectComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoading) return;
            if (SubjectComboBox.SelectedValue == null) return;

            _isLoading = true;
            int subjectId = (int)SubjectComboBox.SelectedValue;
            LoadTopics(subjectId);
            _isLoading = false;
        }

        private void LoadTopics(int subjectId)
        {
            _topics.Clear();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT t.Id, t.Name, 
                               sp.Grade, sp.Comment
                        FROM Topics t
                        LEFT JOIN StudentProgress sp ON t.Id = sp.TopicId AND sp.StudentId = @StudentId
                        WHERE t.SubjectId = @SubjectId
                        ORDER BY t.OrderIndex";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@StudentId", _studentId);
                        command.Parameters.AddWithValue("@SubjectId", subjectId);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                _topics.Add(new TopicGrade
                                {
                                    TopicId = reader.GetInt32(0),
                                    TopicName = reader.GetString(1),
                                    Grade = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
                                    Comment = reader.IsDBNull(3) ? "" : reader.GetString(3)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тем: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            TopicsGrid.ItemsSource = _topics;
            TopicsGrid.Items.Refresh();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    foreach (var topic in _topics)
                    {
                        string checkQuery = "SELECT COUNT(*) FROM StudentProgress WHERE StudentId = @StudentId AND TopicId = @TopicId";
                        using (var checkCmd = new SqlCommand(checkQuery, connection))
                        {
                            checkCmd.Parameters.AddWithValue("@StudentId", _studentId);
                            checkCmd.Parameters.AddWithValue("@TopicId", topic.TopicId);
                            int count = (int)checkCmd.ExecuteScalar();

                            if (count > 0)
                            {
                                string updateQuery = @"
                                    UPDATE StudentProgress 
                                    SET Grade = @Grade, Comment = @Comment, Date = GETDATE()
                                    WHERE StudentId = @StudentId AND TopicId = @TopicId";
                                using (var updateCmd = new SqlCommand(updateQuery, connection))
                                {
                                    updateCmd.Parameters.AddWithValue("@StudentId", _studentId);
                                    updateCmd.Parameters.AddWithValue("@TopicId", topic.TopicId);
                                    updateCmd.Parameters.AddWithValue("@Grade", (object)topic.Grade ?? DBNull.Value);
                                    updateCmd.Parameters.AddWithValue("@Comment", (object)topic.Comment ?? DBNull.Value);
                                    updateCmd.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                string insertQuery = @"
                                    INSERT INTO StudentProgress (StudentId, TopicId, Grade, Comment)
                                    VALUES (@StudentId, @TopicId, @Grade, @Comment)";
                                using (var insertCmd = new SqlCommand(insertQuery, connection))
                                {
                                    insertCmd.Parameters.AddWithValue("@StudentId", _studentId);
                                    insertCmd.Parameters.AddWithValue("@TopicId", topic.TopicId);
                                    insertCmd.Parameters.AddWithValue("@Grade", (object)topic.Grade ?? DBNull.Value);
                                    insertCmd.Parameters.AddWithValue("@Comment", (object)topic.Comment ?? DBNull.Value);
                                    insertCmd.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                }

                MessageBox.Show("Данные успешно сохранены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTests()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                SELECT DISTINCT t.Id, t.Title 
                FROM Tests t
                JOIN Topics tp ON t.TopicId = tp.Id
                JOIN StudentProgress sp ON tp.Id = sp.TopicId
                WHERE sp.StudentId = @StudentId
                  AND t.Id NOT IN (
                      SELECT TestId FROM TestResults WHERE StudentId = @StudentId
                  )
                ORDER BY t.Title";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", _studentId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            var tests = new List<Test>();
                            while (reader.Read())
                            {
                                tests.Add(new Test
                                {
                                    Id = reader.GetInt32(0),
                                    Title = reader.GetString(1)
                                });
                            }
                            TestComboBox.ItemsSource = tests;
                            if (tests.Count > 0)
                                TestComboBox.SelectedIndex = 0;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тестов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTestResults()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT 
                            t.Title AS TestTitle,
                            tr.Score,
                            tr.MaxScore,
                            tr.CompletedAt
                        FROM TestResults tr
                        JOIN Tests t ON tr.TestId = t.Id
                        WHERE tr.StudentId = @StudentId
                        ORDER BY tr.CompletedAt DESC";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", _studentId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            var results = new List<TestResult>();
                            while (reader.Read())
                            {
                                results.Add(new TestResult
                                {
                                    TestTitle = reader.GetString(0),
                                    Score = reader.GetInt32(1),
                                    MaxScore = reader.GetInt32(2),
                                    CompletedAt = reader.GetDateTime(3)
                                });
                            }
                            TestResultsGrid.ItemsSource = results;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки результатов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TestComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TestComboBox.SelectedItem is Test selectedTest)
            {
                var results = TestResultsGrid.ItemsSource as List<TestResult>;
                if (results != null && results.Any(r => r.TestTitle == selectedTest.Title))
                {
                    TestStatusText.Text = $"✅ Тест \"{selectedTest.Title}\" уже пройден. Попробуйте ещё раз!";
                }
                else
                {
                    TestStatusText.Text = $"📌 Выберите тест \"{selectedTest.Title}\" и нажмите 'Пройти тест'";
                }
            }
        }

        private void StartTest_Click(object sender, RoutedEventArgs e)
        {
            if (TestComboBox.SelectedItem is Test selectedTest)
            {
                var testWindow = new TestWindow(_studentId, selectedTest.Id, selectedTest.Title);
                testWindow.ShowDialog();

                LoadTestResults();
                LoadTests();
            }
            else
            {
                MessageBox.Show("Выберите тест для прохождения.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Загружаем аватарку из БД при открытии карточки
        private void LoadAvatar()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT Avatar FROM Students WHERE Id = @Id";
                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Id", _studentId);
                        var result = cmd.ExecuteScalar();

                        // Если в БД реально лежат байты
                        if (result != null && result != DBNull.Value)
                        {
                            byte[] imageBytes = (byte[])result;

                            // Превращаем байты в WPF-картинку
                            using (var ms = new System.IO.MemoryStream(imageBytes))
                            {
                                var image = new System.Windows.Media.Imaging.BitmapImage();
                                image.BeginInit();
                                image.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                                image.StreamSource = ms;
                                image.EndInit();

                                AvatarImage.Source = image;
                                AvatarImage.Visibility = Visibility.Visible;
                                AvatarPlaceholder.Visibility = Visibility.Collapsed;
                            }
                        }
                    }
                }
            }
            catch
            {
                // Если картинки нет или база упала - молча показываем заглушку
            }
        }

        // Клик по аватарке - выбор нового файла
        private void Avatar_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var openDialog = new Microsoft.Win32.OpenFileDialog();
            openDialog.Filter = "Картинки (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png";

            if (openDialog.ShowDialog() == true)
            {
                try
                {
                    // Читаем файл как массив байтов
                    byte[] imageBytes = System.IO.File.ReadAllBytes(openDialog.FileName);

                    // Сохраняем в БД
                    using (var connection = new SqlConnection(_connectionString))
                    {
                        connection.Open();
                        string query = "UPDATE Students SET Avatar = @Avatar WHERE Id = @Id";
                        using (var cmd = new SqlCommand(query, connection))
                        {
                            cmd.Parameters.AddWithValue("@Id", _studentId);
                            // Важно: указываем, что это VARBINARY(MAX), а не просто текст
                            cmd.Parameters.Add("@Avatar", System.Data.SqlDbType.VarBinary, -1).Value = imageBytes;
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // Сразу обновляем картинку на экране
                    LoadAvatar();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось сохранить фото: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }

    // ===== МОДЕЛИ =====

    public class Subject
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class TopicGrade
    {
        public int TopicId { get; set; }
        public string TopicName { get; set; }
        public int? Grade { get; set; }
        public string Comment { get; set; }
    }

    public class Test
    {
        public int Id { get; set; }
        public int TopicId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class TestResult
    {
        public string TestTitle { get; set; }
        public int Score { get; set; }
        public int MaxScore { get; set; }
        public DateTime CompletedAt { get; set; }
    }

    public class TestQuestion
    {
        public int Id { get; set; }
        public string QuestionText { get; set; }
        public string OptionA { get; set; }
        public string OptionB { get; set; }
        public string OptionC { get; set; }
        public string OptionD { get; set; }
        public string CorrectOption { get; set; }
    }

    public class TestResultDetail
    {
        public string QuestionText { get; set; }
        public string UserAnswer { get; set; }
        public string CorrectAnswer { get; set; }
        public bool IsCorrect { get; set; }
        public string OptionA { get; set; }
        public string OptionB { get; set; }
        public string OptionC { get; set; }
        public string OptionD { get; set; }
    }
}