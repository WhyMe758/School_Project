using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace School_Project.Pages
{
    public partial class StudentsPage : Page
    {
        private string _connectionString = DbConnection.ConnectionString;

        public StudentsPage()
        {
            InitializeComponent();
            LoadStudents("");
        }

        private void StudentsGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (StudentsGrid.SelectedItem is Student selectedStudent)
            {
                string fullName = $"{selectedStudent.LastName} {selectedStudent.FirstName} {selectedStudent.Patronymic}".Trim();
                var cardWindow = new StudentCardWindow(
                    selectedStudent.Id,
                    fullName,
                    selectedStudent.Class,
                    selectedStudent.Phone
                );
                cardWindow.ShowDialog();
                LoadStudents(SearchBox.Text); // Обновляем таблицу после закрытия
            }
        }

        private void LoadStudents(string searchTerm)
        {
            var students = new List<Student>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT Id, LastName, FirstName, Patronymic, Class, Phone FROM Students WHERE IsActive = 1";

                    if (!string.IsNullOrEmpty(searchTerm))
                    {
                        query += " AND (LastName LIKE @Search OR FirstName LIKE @Search OR Patronymic LIKE @Search)";
                    }

                    using (var command = new SqlCommand(query, connection))
                    {
                        if (!string.IsNullOrEmpty(searchTerm))
                        {
                            command.Parameters.AddWithValue("@Search", "%" + searchTerm + "%");
                        }

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                students.Add(new Student
                                {
                                    Id = reader.GetInt32(0),
                                    LastName = reader.GetString(1),
                                    FirstName = reader.GetString(2),
                                    Patronymic = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    Class = reader.GetString(4),
                                    Phone = reader.IsDBNull(5) ? "" : reader.GetString(5)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки учеников: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            StudentsGrid.ItemsSource = students;
        }

        // Поиск при вводе
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadStudents(SearchBox.Text);

            // Показываем или скрываем крестик
            if (!string.IsNullOrEmpty(SearchBox.Text))
            {
                ClearButton.Visibility = Visibility.Visible;
            }
            else
            {
                ClearButton.Visibility = Visibility.Collapsed;
            }
        }

        // Кнопка "Найти"
        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            LoadStudents(SearchBox.Text);
        }

        // Крестик (очистка)
        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            LoadStudents("");
            SearchBox.Focus();
        }

        private void StudentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Здесь позже будет открытие карточки ученика
        }
    }

    public class Student
    {
        public int Id { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string Patronymic { get; set; }
        public string Class { get; set; }
        public string Phone { get; set; }
    }
}