using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace School_Project
{
    public partial class TestWindow : Window
    {
        private int _studentId;
        private int _testId;
        private string _connectionString = DbConnection.ConnectionString;
        private List<TestQuestion> _questions = new List<TestQuestion>();
        private List<RadioButton> _selectedAnswers = new List<RadioButton>();

        public TestWindow(int studentId, int testId, string testTitle)
        {
            InitializeComponent();
            _studentId = studentId;
            _testId = testId;
            TestTitleText.Text = $"🧪 {testTitle}";

            LoadQuestions();
        }

        private void LoadQuestions()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT Id, QuestionText, OptionA, OptionB, OptionC, OptionD, CorrectOption
                        FROM TestQuestions
                        WHERE TestId = @TestId
                        ORDER BY Id";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@TestId", _testId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            int questionNumber = 1;
                            while (reader.Read())
                            {
                                var question = new TestQuestion
                                {
                                    Id = reader.GetInt32(0),
                                    QuestionText = reader.GetString(1),
                                    OptionA = reader.GetString(2),
                                    OptionB = reader.GetString(3),
                                    OptionC = reader.GetString(4),
                                    OptionD = reader.GetString(5),
                                    CorrectOption = reader.GetString(6)
                                };
                                _questions.Add(question);

                                var border = new Border
                                {
                                    CornerRadius = new CornerRadius(8),
                                    Padding = new Thickness(12),
                                    Margin = new Thickness(0, 0, 0, 10),
                                    BorderThickness = new Thickness(1)
                                };
                                border.SetResourceReference(Border.BackgroundProperty, "CardBackgroundBrush");
                                border.SetResourceReference(Border.BorderBrushProperty, "TableBorderBrush");

                                var stackPanel = new StackPanel();

                                var questionText = new TextBlock
                                {
                                    Text = $"{questionNumber}. {question.QuestionText}",
                                    FontSize = 14,
                                    FontWeight = FontWeights.SemiBold,
                                    Margin = new Thickness(0, 0, 0, 8),
                                    TextWrapping = TextWrapping.Wrap
                                };
                                questionText.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryTextBrush");
                                stackPanel.Children.Add(questionText);

                                var options = new List<(string letter, string text)>
                                {
                                    ("A", question.OptionA),
                                    ("B", question.OptionB),
                                    ("C", question.OptionC),
                                    ("D", question.OptionD)
                                };

                                foreach (var option in options)
                                {
                                    var radioButton = new RadioButton
                                    {
                                        Content = $"{option.letter}. {option.text}",
                                        Tag = option.letter,
                                        GroupName = $"Question_{question.Id}",
                                        Style = (Style)FindResource("TestRadioButtonStyle")
                                    };
                                    stackPanel.Children.Add(radioButton);
                                    _selectedAnswers.Add(radioButton);
                                }

                                border.Child = stackPanel;
                                QuestionsPanel.Children.Add(border);
                                questionNumber++;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки вопросов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SubmitTest_Click(object sender, RoutedEventArgs e)
        {
            int score = 0;
            int maxScore = _questions.Count;
            var results = new List<TestResultDetail>();

            foreach (var question in _questions)
            {
                var selectedRadio = _selectedAnswers.FirstOrDefault(r => r.GroupName == $"Question_{question.Id}" && r.IsChecked == true);
                string userAnswer = selectedRadio?.Tag as string;
                bool isCorrect = userAnswer == question.CorrectOption;

                if (isCorrect) score++;

                results.Add(new TestResultDetail
                {
                    QuestionText = question.QuestionText,
                    UserAnswer = userAnswer ?? "Не выбрано",
                    CorrectAnswer = question.CorrectOption,
                    IsCorrect = isCorrect,
                    OptionA = question.OptionA,
                    OptionB = question.OptionB,
                    OptionC = question.OptionC,
                    OptionD = question.OptionD
                });
            }

            SaveResult(score, maxScore);
            ShowResult(results, score, maxScore);
        }

        private void SaveResult(int score, int maxScore)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        INSERT INTO TestResults (StudentId, TestId, Score, MaxScore)
                        VALUES (@StudentId, @TestId, @Score, @MaxScore)";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", _studentId);
                        cmd.Parameters.AddWithValue("@TestId", _testId);
                        cmd.Parameters.AddWithValue("@Score", score);
                        cmd.Parameters.AddWithValue("@MaxScore", maxScore);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения результата: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowResult(List<TestResultDetail> results, int score, int maxScore)
        {
            QuestionsPanel.Children.Clear();

            double percent = (double)score / maxScore * 100;
            var resultText = new TextBlock
            {
                Text = $"🏆 Результат: {score} / {maxScore} ({percent:F0}%)",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20)
            };
            if (percent >= 60)
                resultText.SetResourceReference(TextBlock.ForegroundProperty, "CorrectTextBrush");
            else
                resultText.SetResourceReference(TextBlock.ForegroundProperty, "IncorrectTextBrush");
            QuestionsPanel.Children.Add(resultText);

            foreach (var result in results)
            {
                var border = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                if (result.IsCorrect)
                    border.SetResourceReference(Border.BackgroundProperty, "CorrectBackgroundBrush");
                else
                    border.SetResourceReference(Border.BackgroundProperty, "IncorrectBackgroundBrush");

                var stackPanel = new StackPanel();

                var qText = new TextBlock
                {
                    Text = result.QuestionText,
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 5),
                    TextWrapping = TextWrapping.Wrap
                };
                qText.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryTextBrush");
                stackPanel.Children.Add(qText);

                var answerText = new TextBlock
                {
                    Text = $"Ваш ответ: {result.UserAnswer} {(result.IsCorrect ? "✅" : "❌")}",
                    FontSize = 13
                };
                if (result.IsCorrect)
                    answerText.SetResourceReference(TextBlock.ForegroundProperty, "CorrectTextBrush");
                else
                    answerText.SetResourceReference(TextBlock.ForegroundProperty, "IncorrectTextBrush");
                stackPanel.Children.Add(answerText);

                if (!result.IsCorrect)
                {
                    string correctText = "";
                    if (result.CorrectAnswer == "A")
                        correctText = result.OptionA;
                    else if (result.CorrectAnswer == "B")
                        correctText = result.OptionB;
                    else if (result.CorrectAnswer == "C")
                        correctText = result.OptionC;
                    else if (result.CorrectAnswer == "D")
                        correctText = result.OptionD;

                    var correctAnswerText = new TextBlock
                    {
                        Text = $"✅ Правильный ответ: {result.CorrectAnswer}) {correctText}",
                        FontSize = 13,
                        TextWrapping = TextWrapping.Wrap
                    };
                    correctAnswerText.SetResourceReference(TextBlock.ForegroundProperty, "CorrectTextBrush");
                    stackPanel.Children.Add(correctAnswerText);
                }

                border.Child = stackPanel;
                QuestionsPanel.Children.Add(border);
            }

            SubmitTestButton.IsEnabled = false;
        }

        private void CloseWindow_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}