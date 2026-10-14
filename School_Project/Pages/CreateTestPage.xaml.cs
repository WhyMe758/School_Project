using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace School_Project.Pages
{
    public partial class CreateTestPage : Page
    {
        private string _connectionString = DbConnection.ConnectionString;
        private List<QuestionControl> _questionControls = new List<QuestionControl>();

        // Режим редактирования
        private int? _editTestId = null;

        // ===== КОНСТРУКТОР: СОЗДАНИЕ НОВОГО ТЕСТА =====
        public CreateTestPage()
        {
            InitializeComponent();
            LoadTopics();
            AddQuestion_Click(null, null);
            LoadExistingTests();
        }

        // ===== КОНСТРУКТОР: РЕДАКТИРОВАНИЕ СУЩЕСТВУЮЩЕГО ТЕСТА =====
        public CreateTestPage(int testId)
        {
            InitializeComponent();
            _editTestId = testId;
            LoadTopics();
            LoadExistingTests();
            LoadTestForEditing(testId);
        }

        // ===== ЗАГРУЗКА ТЕМ =====
        private void LoadTopics()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT t.Id, t.Name 
                        FROM Topics t
                        JOIN Subjects s ON t.SubjectId = s.Id
                        WHERE s.IsActive = 1
                        ORDER BY s.Name, t.OrderIndex";

                    using (var cmd = new SqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        var topics = new List<Topic>();
                        while (reader.Read())
                        {
                            topics.Add(new Topic
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1)
                            });
                        }
                        TopicComboBox.ItemsSource = topics;
                        if (topics.Count > 0)
                            TopicComboBox.SelectedIndex = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тем: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ===== ЗАГРУЗКА СПИСКА СУЩЕСТВУЮЩИХ ТЕСТОВ =====
        private void LoadExistingTests()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT 
                            t.Id, 
                            t.Title, 
                            t.CreatedAt,
                            tp.Name AS TopicName,
                            (SELECT COUNT(*) FROM TestQuestions WHERE TestId = t.Id) AS QuestionCount
                        FROM Tests t
                        JOIN Topics tp ON t.TopicId = tp.Id
                        ORDER BY t.CreatedAt DESC";

                    using (var cmd = new SqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        var tests = new List<TestListItem>();
                        while (reader.Read())
                        {
                            tests.Add(new TestListItem
                            {
                                Id = reader.GetInt32(0),
                                Title = reader.GetString(1),
                                CreatedAt = reader.IsDBNull(2) ? DateTime.MinValue : reader.GetDateTime(2),
                                TopicName = reader.GetString(3),
                                QuestionCount = reader.GetInt32(4)
                            });
                        }

                        ExistingTestsGrid.ItemsSource = tests;
                        NoTestsText.Visibility = tests.Count == 0
                            ? Visibility.Visible
                            : Visibility.Collapsed;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тестов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ===== ЗАГРУЗКА ТЕСТА ДЛЯ РЕДАКТИРОВАНИЯ =====
        private void LoadTestForEditing(int testId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Загружаем сам тест
                    string testQuery = "SELECT TopicId, Title FROM Tests WHERE Id = @Id";
                    int topicId = -1;
                    string title = "";

                    using (var cmd = new SqlCommand(testQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@Id", testId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                topicId = reader.GetInt32(0);
                                title = reader.GetString(1);
                            }
                            else
                            {
                                MessageBox.Show("Тест не найден.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                        }
                    }

                    // Устанавливаем значения
                    TestTitleBox.Text = title;

                    // Выбираем тему
                    if (TopicComboBox.ItemsSource is List<Topic> topics)
                    {
                        for (int i = 0; i < topics.Count; i++)
                        {
                            if (topics[i].Id == topicId)
                            {
                                TopicComboBox.SelectedIndex = i;
                                break;
                            }
                        }
                    }

                    // Загружаем вопросы
                    QuestionsPanel.Children.Clear();
                    _questionControls.Clear();

                    string qQuery = @"
                        SELECT QuestionText, OptionA, OptionB, OptionC, OptionD, CorrectOption
                        FROM TestQuestions
                        WHERE TestId = @TestId
                        ORDER BY Id";

                    using (var cmd = new SqlCommand(qQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@TestId", testId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var qc = new QuestionControl();
                                qc.QuestionTextBox.Text = reader.GetString(0);
                                qc.OptionATextBox.Text = reader.GetString(1);
                                qc.OptionBTextBox.Text = reader.GetString(2);
                                qc.OptionCTextBox.Text = reader.GetString(3);
                                qc.OptionDTextBox.Text = reader.GetString(4);

                                string correct = reader.GetString(5);
                                foreach (ComboBoxItem item in qc.CorrectOptionComboBox.Items)
                                {
                                    if (item.Content?.ToString() == correct)
                                    {
                                        qc.CorrectOptionComboBox.SelectedItem = item;
                                        break;
                                    }
                                }

                                _questionControls.Add(qc);
                                QuestionsPanel.Children.Add(qc);
                            }
                        }
                    }

                    // Меняем заголовок и кнопку
                    PageTitleText.Text = $"✏️ Редактирование теста: {title}";
                    SaveButton.Content = "💾 Сохранить изменения";
                    SaveButton.Width = 220;

                    // Прокручиваем наверх, чтобы учитель видел форму
                    var parentScrollViewer = FindParentScrollViewer(this);
                    parentScrollViewer?.ScrollToTop();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки теста: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private ScrollViewer FindParentScrollViewer(DependencyObject child)
        {
            DependencyObject parent = VisualTreeHelper.GetParent(child);
            while (parent != null)
            {
                if (parent is ScrollViewer sv) return sv;
                parent = VisualTreeHelper.GetParent(parent);
            }
            return null;
        }

        // ===== ДОБАВИТЬ ВОПРОС =====
        private void AddQuestion_Click(object sender, RoutedEventArgs e)
        {
            var questionControl = new QuestionControl();
            _questionControls.Add(questionControl);
            QuestionsPanel.Children.Add(questionControl);
        }

        // ===== СОХРАНЕНИЕ ТЕСТА (создание или редактирование) =====
        private void SaveTest_Click(object sender, RoutedEventArgs e)
        {
            if (TopicComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите тему.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(TestTitleBox.Text))
            {
                MessageBox.Show("Введите название теста.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_questionControls.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы один вопрос.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            foreach (var qc in _questionControls)
            {
                if (!qc.IsValid())
                {
                    MessageBox.Show("Заполните все поля вопроса (текст, варианты, правильный ответ).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            int topicId = (int)TopicComboBox.SelectedValue;
            string title = TestTitleBox.Text.Trim();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    if (_editTestId.HasValue)
                    {
                        // ===== РЕДАКТИРОВАНИЕ =====
                        UpdateTest(connection, _editTestId.Value, topicId, title);
                        MessageBox.Show("Тест успешно обновлён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        ExitEditMode();
                    }
                    else
                    {
                        // ===== СОЗДАНИЕ =====
                        int newTestId = InsertTest(connection, topicId, title);
                        InsertQuestions(connection, newTestId);
                        MessageBox.Show("Тест успешно создан!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        ClearForm();
                    }

                    LoadExistingTests();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения теста: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int InsertTest(SqlConnection connection, int topicId, string title)
        {
            string query = @"
                INSERT INTO Tests (TopicId, Title, Description, CreatedAt)
                VALUES (@TopicId, @Title, @Description, GETDATE());
                SELECT SCOPE_IDENTITY();";

            using (var cmd = new SqlCommand(query, connection))
            {
                cmd.Parameters.AddWithValue("@TopicId", topicId);
                cmd.Parameters.AddWithValue("@Title", title);
                cmd.Parameters.AddWithValue("@Description", "");
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private void InsertQuestions(SqlConnection connection, int testId)
        {
            foreach (var qc in _questionControls)
            {
                string query = @"
                    INSERT INTO TestQuestions (TestId, QuestionText, OptionA, OptionB, OptionC, OptionD, CorrectOption)
                    VALUES (@TestId, @QuestionText, @OptionA, @OptionB, @OptionC, @OptionD, @CorrectOption)";

                using (var cmd = new SqlCommand(query, connection))
                {
                    cmd.Parameters.AddWithValue("@TestId", testId);
                    cmd.Parameters.AddWithValue("@QuestionText", qc.QuestionText);
                    cmd.Parameters.AddWithValue("@OptionA", qc.OptionA);
                    cmd.Parameters.AddWithValue("@OptionB", qc.OptionB);
                    cmd.Parameters.AddWithValue("@OptionC", qc.OptionC);
                    cmd.Parameters.AddWithValue("@OptionD", qc.OptionD);
                    cmd.Parameters.AddWithValue("@CorrectOption", qc.CorrectOption);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private void UpdateTest(SqlConnection connection, int testId, int topicId, string title)
        {
            // Обновляем шапку теста
            string updateQuery = "UPDATE Tests SET TopicId = @TopicId, Title = @Title WHERE Id = @Id";
            using (var cmd = new SqlCommand(updateQuery, connection))
            {
                cmd.Parameters.AddWithValue("@TopicId", topicId);
                cmd.Parameters.AddWithValue("@Title", title);
                cmd.Parameters.AddWithValue("@Id", testId);
                cmd.ExecuteNonQuery();
            }

            // Проще всего: удалить все старые вопросы и вставить новые
            string deleteQ = "DELETE FROM TestQuestions WHERE TestId = @TestId";
            using (var cmd = new SqlCommand(deleteQ, connection))
            {
                cmd.Parameters.AddWithValue("@TestId", testId);
                cmd.ExecuteNonQuery();
            }

            InsertQuestions(connection, testId);
        }

        // ===== ВЫХОД ИЗ РЕЖИМА РЕДАКТИРОВАНИЯ =====
        private void ExitEditMode()
        {
            _editTestId = null;
            PageTitleText.Text = "🧪 Создание теста";
            SaveButton.Content = "💾 Сохранить тест";
            SaveButton.Width = 200;
            ClearForm();
        }

        // ===== ОЧИСТКА ФОРМЫ =====
        private void ClearForm()
        {
            TestTitleBox.Text = "";
            QuestionsPanel.Children.Clear();
            _questionControls.Clear();
            if (TopicComboBox.Items.Count > 0)
                TopicComboBox.SelectedIndex = 0;
            AddQuestion_Click(null, null);
        }

        // ===== КНОПКА "ИЗМЕНИТЬ" В ТАБЛИЦЕ =====
        private void EditTest_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn)) return;
            if (!(btn.Tag is int testId)) return;

            _editTestId = testId;
            LoadTestForEditing(testId);
        }

        // ===== КНОПКА "УДАЛИТЬ" В ТАБЛИЦЕ =====
        private void DeleteTest_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn)) return;
            if (!(btn.Tag is int testId)) return;

            // Узнаём, сколько учеников проходили тест
            int attemptsCount = 0;
            string testTitle = "";

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string titleQuery = "SELECT Title FROM Tests WHERE Id = @Id";
                    using (var cmd = new SqlCommand(titleQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@Id", testId);
                        var results = cmd.ExecuteScalar();
                        testTitle = results?.ToString() ?? "тест";
                    }

                    string countQuery = "SELECT COUNT(*) FROM TestResults WHERE TestId = @Id";
                    using (var cmd = new SqlCommand(countQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@Id", testId);
                        attemptsCount = (int)cmd.ExecuteScalar();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка проверки теста: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string warning = attemptsCount > 0
                ? $"⚠ Тест «{testTitle}» проходили {attemptsCount} раз(а).\n\nВсе результаты будут удалены вместе с тестом.\n\nПродолжить?"
                : $"Удалить тест «{testTitle}»?";

            var result = MessageBox.Show(
                warning,
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            // Удаляем в транзакции
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    using (var transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            // 1. Удаляем результаты
                            string delResults = "DELETE FROM TestResults WHERE TestId = @Id";
                            using (var cmd = new SqlCommand(delResults, connection, transaction))
                            {
                                cmd.Parameters.AddWithValue("@Id", testId);
                                cmd.ExecuteNonQuery();
                            }

                            // 2. Удаляем вопросы
                            string delQuestions = "DELETE FROM TestQuestions WHERE TestId = @Id";
                            using (var cmd = new SqlCommand(delQuestions, connection, transaction))
                            {
                                cmd.Parameters.AddWithValue("@Id", testId);
                                cmd.ExecuteNonQuery();
                            }

                            // 3. Удаляем сам тест
                            string delTest = "DELETE FROM Tests WHERE Id = @Id";
                            using (var cmd = new SqlCommand(delTest, connection, transaction))
                            {
                                cmd.Parameters.AddWithValue("@Id", testId);
                                cmd.ExecuteNonQuery();
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                MessageBox.Show("Тест успешно удалён.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                // Если редактировали удалённый тест — выходим из edit-режима
                if (_editTestId == testId)
                    ExitEditMode();

                LoadExistingTests();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ===== ОТМЕНА =====
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (_editTestId.HasValue)
            {
                // В режиме редактирования — выходим в режим создания нового
                ExitEditMode();
                return;
            }

            // Иначе — уходим на дашборд
            var mainWindow = Application.Current.MainWindow as MainWindow;
            if (mainWindow != null)
                mainWindow.MainContentFrame.Navigate(new DashboardPage());
        }
    }

    // ===== МОДЕЛЬ СПИСКА ТЕСТОВ =====
    public class TestListItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string TopicName { get; set; }
        public int QuestionCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ===== КОНТРОЛ ВОПРОСА =====
    public class QuestionControl : StackPanel
    {
        public TextBox QuestionTextBox { get; private set; }
        public TextBox OptionATextBox { get; private set; }
        public TextBox OptionBTextBox { get; private set; }
        public TextBox OptionCTextBox { get; private set; }
        public TextBox OptionDTextBox { get; private set; }
        public ComboBox CorrectOptionComboBox { get; private set; }

        public string QuestionText => QuestionTextBox.Text.Trim();
        public string OptionA => OptionATextBox.Text.Trim();
        public string OptionB => OptionBTextBox.Text.Trim();
        public string OptionC => OptionCTextBox.Text.Trim();
        public string OptionD => OptionDTextBox.Text.Trim();
        public string CorrectOption => (CorrectOptionComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";

        private Brush GetBrush(string key)
        {
            return (Brush)Application.Current.FindResource(key);
        }

        public QuestionControl()
        {
            Margin = new Thickness(0, 0, 0, 15);

            var cardBgBrush = GetBrush("CardBackgroundBrush");
            var inputBgBrush = GetBrush("InputBackgroundBrush");
            var inputBorderBrush = GetBrush("InputBorderBrush");
            var inputTextBrush = GetBrush("InputTextBrush");
            var primaryTextBrush = GetBrush("PrimaryTextBrush");
            var secondaryTextBrush = GetBrush("SecondaryTextBrush");

            Background = cardBgBrush;

            Children.Add(new TextBlock
            {
                Text = "Вопрос:",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = primaryTextBrush,
                Margin = new Thickness(0, 0, 0, 5)
            });

            QuestionTextBox = new TextBox
            {
                Height = 35,
                FontSize = 13,
                Padding = new Thickness(8),
                Background = inputBgBrush,
                BorderBrush = inputBorderBrush,
                Foreground = inputTextBrush,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 10)
            };
            Children.Add(QuestionTextBox);

            var optionsGrid = new Grid();
            optionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            optionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            optionsGrid.Margin = new Thickness(0, 0, 0, 10);

            var leftPanel = new StackPanel();
            var rightPanel = new StackPanel();

            leftPanel.Children.Add(new TextBlock { Text = "A)", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = primaryTextBrush, Margin = new Thickness(0, 0, 0, 3) });
            OptionATextBox = new TextBox { Height = 33, FontSize = 13, Padding = new Thickness(8), Background = inputBgBrush, BorderBrush = inputBorderBrush, Foreground = inputTextBrush, BorderThickness = new Thickness(1) };
            leftPanel.Children.Add(OptionATextBox);

            leftPanel.Children.Add(new TextBlock { Text = "B)", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = primaryTextBrush, Margin = new Thickness(0, 10, 0, 3) });
            OptionBTextBox = new TextBox { Height = 33, FontSize = 13, Padding = new Thickness(8), Background = inputBgBrush, BorderBrush = inputBorderBrush, Foreground = inputTextBrush, BorderThickness = new Thickness(1) };
            leftPanel.Children.Add(OptionBTextBox);

            rightPanel.Children.Add(new TextBlock { Text = "C)", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = primaryTextBrush, Margin = new Thickness(0, 0, 0, 3) });
            OptionCTextBox = new TextBox { Height = 33, FontSize = 13, Padding = new Thickness(8), Background = inputBgBrush, BorderBrush = inputBorderBrush, Foreground = inputTextBrush, BorderThickness = new Thickness(1) };
            rightPanel.Children.Add(OptionCTextBox);

            rightPanel.Children.Add(new TextBlock { Text = "D)", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = primaryTextBrush, Margin = new Thickness(0, 10, 0, 3) });
            OptionDTextBox = new TextBox { Height = 33, FontSize = 13, Padding = new Thickness(8), Background = inputBgBrush, BorderBrush = inputBorderBrush, Foreground = inputTextBrush, BorderThickness = new Thickness(1) };
            rightPanel.Children.Add(OptionDTextBox);

            optionsGrid.Children.Add(leftPanel);
            optionsGrid.Children.Add(rightPanel);
            Grid.SetColumn(leftPanel, 0);
            Grid.SetColumn(rightPanel, 1);

            Children.Add(optionsGrid);

            Children.Add(new TextBlock
            {
                Text = "Правильный ответ:",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = primaryTextBrush,
                Margin = new Thickness(0, 0, 0, 5)
            });

            CorrectOptionComboBox = new ComboBox
            {
                Height = 30,
                FontSize = 13,
                Background = inputBgBrush,
                BorderBrush = inputBorderBrush,
                Foreground = inputTextBrush,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 10)
            };
            CorrectOptionComboBox.Items.Add(new ComboBoxItem { Content = "A" });
            CorrectOptionComboBox.Items.Add(new ComboBoxItem { Content = "B" });
            CorrectOptionComboBox.Items.Add(new ComboBoxItem { Content = "C" });
            CorrectOptionComboBox.Items.Add(new ComboBoxItem { Content = "D" });
            CorrectOptionComboBox.SelectedIndex = 0;

            Children.Add(CorrectOptionComboBox);

            var deleteButton = new Button
            {
                Content = "🗑️ Удалить вопрос",
                Height = 30,
                Width = 140,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF5350")),
                Foreground = new SolidColorBrush(Colors.White),
                FontWeight = FontWeights.SemiBold,
                FontSize = 12,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 5, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            deleteButton.Click += (s, e) =>
            {
                var parent = Parent as Panel;
                parent?.Children.Remove(this);
            };

            Children.Add(deleteButton);
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(QuestionText) &&
                   !string.IsNullOrWhiteSpace(OptionA) &&
                   !string.IsNullOrWhiteSpace(OptionB) &&
                   !string.IsNullOrWhiteSpace(OptionC) &&
                   !string.IsNullOrWhiteSpace(OptionD) &&
                   !string.IsNullOrWhiteSpace(CorrectOption);
        }
    }
}