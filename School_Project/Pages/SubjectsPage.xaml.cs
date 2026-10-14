using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace School_Project.Pages
{
    public partial class SubjectsPage : Page
    {
        private string _connectionString = DbConnection.ConnectionString;
        private int? _selectedSubjectId = null;

        public SubjectsPage()
        {
            InitializeComponent();
            LoadSubjects();
        }

        private void LoadSubjects()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT Id, Name FROM Subjects WHERE IsActive = 1 ORDER BY Name";
                    using (var cmd = new SqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        var subjects = new List<Subject>();
                        while (reader.Read())
                        {
                            subjects.Add(new Subject
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1)
                            });
                        }
                        SubjectsGrid.ItemsSource = subjects;
                        InfoText.Text = $"Всего предметов: {subjects.Count}";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки предметов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTopics(int subjectId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT Id, Name, OrderIndex FROM Topics WHERE SubjectId = @SubjectId ORDER BY OrderIndex";
                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@SubjectId", subjectId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            var topics = new List<Topic>();
                            while (reader.Read())
                            {
                                topics.Add(new Topic
                                {
                                    Id = reader.GetInt32(0),
                                    Name = reader.GetString(1),
                                    OrderIndex = reader.GetInt32(2)
                                });
                            }
                            TopicsGrid.ItemsSource = topics;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тем: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SubjectsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectsGrid.SelectedItem is Subject selectedSubject)
            {
                _selectedSubjectId = selectedSubject.Id;
                LoadTopics(selectedSubject.Id);
                InfoText.Text = $"Предмет: {selectedSubject.Name}";
            }
        }

        // ===== ПРЕДМЕТЫ =====

        private void AddSubject_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new InputDialog("Введите название предмета:", "Добавление предмета");
            if (dialog.ShowDialog() == true)
            {
                string newName = dialog.Answer;
                if (string.IsNullOrWhiteSpace(newName)) return;

                try
                {
                    using (var connection = new SqlConnection(_connectionString))
                    {
                        connection.Open();
                        string query = "INSERT INTO Subjects (Name) VALUES (@Name)";
                        using (var cmd = new SqlCommand(query, connection))
                        {
                            cmd.Parameters.AddWithValue("@Name", newName);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadSubjects();
                    MessageBox.Show("Предмет добавлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void EditSubject_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSubjectId == null)
            {
                MessageBox.Show("Выберите предмет для редактирования.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selected = SubjectsGrid.SelectedItem as Subject;
            var dialog = new InputDialog("Введите новое название предмета:", "Редактирование предмета", selected.Name);
            if (dialog.ShowDialog() == true)
            {
                string newName = dialog.Answer;
                if (string.IsNullOrWhiteSpace(newName)) return;

                try
                {
                    using (var connection = new SqlConnection(_connectionString))
                    {
                        connection.Open();
                        string query = "UPDATE Subjects SET Name = @Name WHERE Id = @Id";
                        using (var cmd = new SqlCommand(query, connection))
                        {
                            cmd.Parameters.AddWithValue("@Name", newName);
                            cmd.Parameters.AddWithValue("@Id", _selectedSubjectId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadSubjects();
                    MessageBox.Show("Предмет обновлён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void DeleteSubject_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSubjectId == null)
            {
                MessageBox.Show("Выберите предмет для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show("Удалить предмет и все его темы?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.No) return;

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string deleteTopics = "DELETE FROM Topics WHERE SubjectId = @SubjectId";
                    using (var cmd = new SqlCommand(deleteTopics, connection))
                    {
                        cmd.Parameters.AddWithValue("@SubjectId", _selectedSubjectId);
                        cmd.ExecuteNonQuery();
                    }

                    string deleteSubject = "DELETE FROM Subjects WHERE Id = @Id";
                    using (var cmd = new SqlCommand(deleteSubject, connection))
                    {
                        cmd.Parameters.AddWithValue("@Id", _selectedSubjectId);
                        cmd.ExecuteNonQuery();
                    }
                }
                _selectedSubjectId = null;
                TopicsGrid.ItemsSource = null;
                LoadSubjects();
                InfoText.Text = "Выберите предмет для просмотра тем";
                MessageBox.Show("Предмет удалён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ===== ТЕМЫ =====

        private void AddTopic_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSubjectId == null)
            {
                MessageBox.Show("Сначала выберите предмет.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var nameDialog = new InputDialog("Введите название темы:", "Добавление темы");
            if (nameDialog.ShowDialog() != true) return;
            string newName = nameDialog.Answer;
            if (string.IsNullOrWhiteSpace(newName)) return;

            var orderDialog = new InputDialog("Введите порядковый номер темы:", "Порядок темы", "1");
            if (orderDialog.ShowDialog() != true) return;
            if (!int.TryParse(orderDialog.Answer, out int orderIndex)) orderIndex = 1;

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "INSERT INTO Topics (SubjectId, Name, OrderIndex) VALUES (@SubjectId, @Name, @OrderIndex)";
                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@SubjectId", _selectedSubjectId);
                        cmd.Parameters.AddWithValue("@Name", newName);
                        cmd.Parameters.AddWithValue("@OrderIndex", orderIndex);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadTopics(_selectedSubjectId.Value);
                MessageBox.Show("Тема добавлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления темы: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EditTopic_Click(object sender, RoutedEventArgs e)
        {
            if (TopicsGrid.SelectedItem is Topic selectedTopic)
            {
                var nameDialog = new InputDialog("Введите новое название темы:", "Редактирование темы", selectedTopic.Name);
                if (nameDialog.ShowDialog() != true) return;
                string newName = nameDialog.Answer;
                if (string.IsNullOrWhiteSpace(newName)) return;

                var orderDialog = new InputDialog("Введите новый порядковый номер:", "Порядок темы", selectedTopic.OrderIndex.ToString());
                if (orderDialog.ShowDialog() != true) return;
                if (!int.TryParse(orderDialog.Answer, out int orderIndex)) orderIndex = selectedTopic.OrderIndex;

                try
                {
                    using (var connection = new SqlConnection(_connectionString))
                    {
                        connection.Open();
                        string query = "UPDATE Topics SET Name = @Name, OrderIndex = @OrderIndex WHERE Id = @Id";
                        using (var cmd = new SqlCommand(query, connection))
                        {
                            cmd.Parameters.AddWithValue("@Name", newName);
                            cmd.Parameters.AddWithValue("@OrderIndex", orderIndex);
                            cmd.Parameters.AddWithValue("@Id", selectedTopic.Id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadTopics(_selectedSubjectId.Value);
                    MessageBox.Show("Тема обновлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления темы: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Выберите тему для редактирования.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void DeleteTopic_Click(object sender, RoutedEventArgs e)
        {
            if (TopicsGrid.SelectedItem is Topic selectedTopic)
            {
                var result = MessageBox.Show($"Удалить тему \"{selectedTopic.Name}\"?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.No) return;

                try
                {
                    using (var connection = new SqlConnection(_connectionString))
                    {
                        connection.Open();
                        string query = "DELETE FROM Topics WHERE Id = @Id";
                        using (var cmd = new SqlCommand(query, connection))
                        {
                            cmd.Parameters.AddWithValue("@Id", selectedTopic.Id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadTopics(_selectedSubjectId.Value);
                    MessageBox.Show("Тема удалена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления темы: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Выберите тему для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    public class Subject
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class Topic
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int OrderIndex { get; set; }
    }
}