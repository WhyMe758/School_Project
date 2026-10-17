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

        // Список всех вопросов, которые сейчас на форме
        private List<QuestionControl> _questionControls = new List<QuestionControl>();

        // Если тут есть ID, значит мы редактируем тест, а не создаем
        private int? _editTestId = null;

        public CreateTestPage()
        {
            InitializeComponent();
            LoadTopics();
            AddQuestion_Click(null, null); // сразу кидаем один пустой вопрос для удобства
            LoadExistingTests();
        }

        // Конструктор для редактирования
        public CreateTestPage(int testId)
        {
            InitializeComponent();
            _editTestId = testId;
            LoadTopics();
            LoadExistingTests();
            LoadTestForEditing(testId);
        }

        // Загружаем список тем, чтобы учитель мог выбрать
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

        // Загружаем таблицу со всеми уже созданными тестами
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

        // Загружаем данные конкретного теста, если нажали "Редактировать"
        private void LoadTestForEditing(int testId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Сначала тянем название и тему теста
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

                    // Ставим название в текстбокс
                    TestTitleBox.Text = title;

                    // Ищем тему в ComboBox и ставим её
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

                    // Чистим панель с вопросами и загружаем вопросы из базы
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

                    // Меняем заголовок и кнопку, чтобы было понятно, что мы редактируем
                    PageTitleText.Text = $"✏️ Редактирование теста: {title}";
                    SaveButton.Content = "💾 Сохранить изменения";
                    SaveButton.Width = 220;

                    // Прокручиваем наверх, чтобы учитель сразу увидел форму
                    var parentScrollViewer = FindParentScrollViewer(this);
                    parentScrollViewer?.ScrollToTop();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки теста: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Ищем ScrollViewer, чтобы прокрутить страницу наверх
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

        // Кнопка "Добавить вопрос" - создает новый блок с полями
        private void AddQuestion_Click(object sender, RoutedEventArgs e)
        {
            var questionControl = new QuestionControl();
            _questionControls.Add(questionControl);
            QuestionsPanel.Children.Add(questionControl);
        }

        // Сохраняем тест (создание или обновление)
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

            // Проверяем, что все поля вопроса заполнены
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
                        // Режим редактирования: обновляем шапку и перезаписываем вопросы
                        UpdateTest(connection, _editTestId.Value, topicId, title);
                        MessageBox.Show("Тест успешно обновлён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        ExitEditMode();
                    }
                    else
                    {
                        // Режим создания: вставляем новый тест и вопросы к нему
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

        // Вставляем сам тест и возвращаем его ID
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

        // Вставляем вопросы, привязанные к тесту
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

        // Обновляем тест (удаляем старые вопросы и вставляем новые - так проще)
        private void UpdateTest(SqlConnection connection, int testId, int topicId, string title)
        {
            // Обновляем шапку
            string updateQuery = "UPDATE Tests SET TopicId = @TopicId, Title = @Title WHERE Id = @Id";
            using (var cmd = new SqlCommand(updateQuery, connection))
            {
                cmd.Parameters.AddWithValue("@TopicId", topicId);
                cmd.Parameters.AddWithValue("@Title", title);
                cmd.Parameters.AddWithValue("@Id", testId);
                cmd.ExecuteNonQuery();
            }

            // Удаляем все старые вопросы
            string deleteQ = "DELETE FROM TestQuestions WHERE TestId = @TestId";
            using (var cmd = new SqlCommand(deleteQ, connection))
            {
                cmd.Parameters.AddWithValue("@TestId", testId);
                cmd.ExecuteNonQuery();
            }

            // И вставляем новые (которые сейчас на форме)
            InsertQuestions(connection, testId);
        }

        // Выходим из режима редактирования и чистим форму
        private void ExitEditMode()
        {
            _editTestId = null;
            PageTitleText.Text = "🧪 Создание теста";
            SaveButton.Content = "💾 Сохранить тест";
            SaveButton.Width = 200;
            ClearForm();
        }

        private void ClearForm()
        {
            TestTitleBox.Text = "";
            QuestionsPanel.Children.Clear();
            _questionControls.Clear();
            if (TopicComboBox.Items.Count > 0)
                TopicComboBox.SelectedIndex = 0;
            AddQuestion_Click(null, null);
        }

        // Кнопка "Изменить" в таблице
        private void EditTest_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn)) return;
            if (!(btn.Tag is int testId)) return;

            _editTestId = testId;
            LoadTestForEditing(testId);
        }

        // Кнопка "Удалить" в таблице
        private void DeleteTest_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn)) return;
            if (!(btn.Tag is int testId)) return;

            // Узнаем, сколько раз его проходили, чтобы предупредить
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

            // Удаляем в транзакции, чтобы если что-то упадет - ничего не сломалось
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    using (var transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            // Сначала результаты
                            string delResults = "DELETE FROM TestResults WHERE TestId = @Id";
                            using (var cmd = new SqlCommand(delResults, connection, transaction))
                            {
                                cmd.Parameters.AddWithValue("@Id", testId);
                                cmd.ExecuteNonQuery();
                            }

                            // Потом вопросы
                            string delQuestions = "DELETE FROM TestQuestions WHERE TestId = @Id";
                            using (var cmd = new SqlCommand(delQuestions, connection, transaction))
                            {
                                cmd.Parameters.AddWithValue("@Id", testId);
                                cmd.ExecuteNonQuery();
                            }

                            // И сам тест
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

                if (_editTestId == testId)
                    ExitEditMode();

                LoadExistingTests();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Кнопка Отмена
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (_editTestId.HasValue)
            {
                // Если редактировали - возвращаемся в режим создания
                ExitEditMode();
                return;
            }

            // Если создавали - уходим на дашборд
            var mainWindow = Application.Current.MainWindow as MainWindow;
            if (mainWindow != null)
                mainWindow.MainContentFrame.Navigate(new DashboardPage());
        }
    }

    // Модель для таблицы с тестами
    public class TestListItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string TopicName { get; set; }
        public int QuestionCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Сам контрол для вопроса (собирается программно)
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

            // Заголовок "Вопрос:"
            Children.Add(new TextBlock
            {
                Text = "Вопрос:",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = primaryTextBrush,
                Margin = new Thickness(0, 0, 0, 5)
            });

            // Поле для текста вопроса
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

            // Сетка для вариантов ответов A, B (слева) и C, D (справа)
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

            // Выбор правильного ответа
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

            // Кнопка удаления вопроса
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

        // Проверяем, заполнил ли учитель все поля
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