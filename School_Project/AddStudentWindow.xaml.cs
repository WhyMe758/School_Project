using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace School_Project
{
    public partial class AddStudentWindow : Window
    {
        private string _connectionString = DbConnection.ConnectionString;

        // Флаг "админ отказался создавать пользователя" - на текущую сессию приложения
        public static bool DeclinedUserPrompt = false;

        // ID созданного ученика - вернём наружу
        public int CreatedStudentId { get; private set; } = -1;
        public string CreatedStudentFullName { get; private set; } = "";

        public AddStudentWindow()
        {
            InitializeComponent();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string lastName = (LastNameBox.Text ?? "").Trim();
            string firstName = (FirstNameBox.Text ?? "").Trim();
            string patronymic = (PatronymicBox.Text ?? "").Trim();
            string phone = (PhoneBox.Text ?? "").Trim();
            string parentPhone = (ParentPhoneBox.Text ?? "").Trim();

            // ===== ВАЛИДАЦИЯ =====
            if (string.IsNullOrEmpty(lastName))
            {
                MessageBox.Show("Введите фамилию ученика!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                LastNameBox.Focus();
                return;
            }

            if (string.IsNullOrEmpty(firstName))
            {
                MessageBox.Show("Введите имя ученика!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                FirstNameBox.Focus();
                return;
            }

            if (BirthDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Укажите дату рождения!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime birthDate = BirthDatePicker.SelectedDate.Value;

            if (birthDate > DateTime.Today)
            {
                MessageBox.Show("Дата рождения не может быть в будущем!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // ===== КЛАСС =====
            string classNumber = (ClassNumberComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            string classLetter = (ClassLetterComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            string fullClass = classNumber + classLetter;

            if (string.IsNullOrEmpty(classNumber) || string.IsNullOrEmpty(classLetter))
            {
                MessageBox.Show("Выберите класс!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // ===== ПРОВЕРКА ДУБЛИКАТА =====
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Ищем ученика с таким же ФИО + Класс
                    string dupQuery = @"
                        SELECT Id, BirthDate, Phone, ParentPhone
                        FROM Students
                        WHERE LastName = @LastName
                          AND FirstName = @FirstName
                          AND ISNULL(Patronymic, '') = @Patronymic
                          AND Class = @Class";

                    using (var cmd = new SqlCommand(dupQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@LastName", lastName);
                        cmd.Parameters.AddWithValue("@FirstName", firstName);
                        cmd.Parameters.AddWithValue("@Patronymic", patronymic);
                        cmd.Parameters.AddWithValue("@Class", fullClass);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                DateTime? existingBirthDate = reader.IsDBNull(1) ? (DateTime?)null : reader.GetDateTime(1);
                                string existingPhone = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                string existingParentPhone = reader.IsDBNull(3) ? "" : reader.GetString(3);

                                // Если дата рождения отличается - это другой ученик, тёзка
                                bool sameBirthDate = existingBirthDate.HasValue &&
                                                     existingBirthDate.Value.Date == birthDate.Date;

                                if (sameBirthDate)
                                {
                                    // Полное совпадение ФИО + Класс + ДР → требуем телефон
                                    if (string.IsNullOrEmpty(phone) && string.IsNullOrEmpty(parentPhone))
                                    {
                                        reader.Close();
                                        MessageBox.Show(
                                            "🚫 Такой ученик уже есть в базе (совпадают ФИО, класс и дата рождения).\n\n" +
                                            "Чтобы добавить, укажите телефон ученика или родителя - это поможет отличить их.",
                                            "Дубликат",
                                            MessageBoxButton.OK,
                                            MessageBoxImage.Warning);
                                        PhoneBox.Focus();
                                        return;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка проверки дубликата: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // ===== ВСТАВКА =====
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string insertQuery = @"
                        INSERT INTO Students (LastName, FirstName, Patronymic, Class, Phone, ParentPhone, IsActive, BirthDate)
                        OUTPUT INSERTED.Id
                        VALUES (@LastName, @FirstName, @Patronymic, @Class, @Phone, @ParentPhone, 1, @BirthDate)";

                    using (var cmd = new SqlCommand(insertQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@LastName", lastName);
                        cmd.Parameters.AddWithValue("@FirstName", firstName);
                        cmd.Parameters.AddWithValue("@Patronymic", patronymic);
                        cmd.Parameters.AddWithValue("@Class", fullClass);
                        cmd.Parameters.AddWithValue("@Phone", (object)phone ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@ParentPhone", (object)parentPhone ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@BirthDate", birthDate);

                        object result = cmd.ExecuteScalar();
                        CreatedStudentId = Convert.ToInt32(result);
                    }
                }

                CreatedStudentFullName = $"{lastName} {firstName}";
                if (!string.IsNullOrEmpty(patronymic))
                    CreatedStudentFullName += $" {patronymic}";

                // ===== ПРЕДЛОЖЕНИЕ СОЗДАТЬ ПОЛЬЗОВАТЕЛЯ =====
                if (!DeclinedUserPrompt)
                {
                    var answer = MessageBox.Show(
                        $"Ученик «{CreatedStudentFullName}» добавлен! ✅\n\n" +
                        $"Создать учётную запись для входа в систему?",
                        "Ученик добавлен",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (answer == MessageBoxResult.Yes)
                    {
                        DialogResult = true;
                        Close();
                        return;
                    }
                    else
                    {
                        DeclinedUserPrompt = true;
                        DialogResult = true;
                        Close();
                        return;
                    }
                }

                MessageBox.Show(
                    $"Ученик «{CreatedStudentFullName}» добавлен! ✅",
                    "Успех",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания ученика: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}