using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace School_Project.Pages
{
    public partial class AdminUsersPage : Page
    {
        private string _connectionString = DbConnection.ConnectionString;

        // Тут храним всех учеников, для которых еще не создана учетная запись
        private List<StudentItem> _allFreeStudents = new List<StudentItem>();

        // Флаги, чтобы понять, трогал ли админ поля вручную (тогда авто-заполнение не перебиваем)
        private bool _isAutoFilling = false;
        private bool _loginEdited = false;
        private bool _fullNameEdited = false;
        private bool _passwordEdited = false;

        private StudentItem _selectedStudent = null;

        // Если страницу открыли после создания ученика, сюда прилетает его ID для автозаполнения
        private int? _prefillStudentId = null;

        public AdminUsersPage()
        {
            InitializeComponent();
            LoadUsers();
            LoadFreeStudents();
        }

        // Конструктор, если перешли со страницы "Добавить ученика" и хотим сразу создать аккаунт
        public AdminUsersPage(int prefillStudentId)
        {
            InitializeComponent();
            _prefillStudentId = prefillStudentId;
            LoadUsers();
            LoadFreeStudents();

            // Открываем форму и предзаполняем
            Loaded += (s, e) => PrefillStudent(prefillStudentId);
        }

        private void PrefillStudent(int studentId)
        {
            // Показываем панель создания пользователя
            CreateUserPanel.Visibility = Visibility.Visible;

            // Сбрасываем флаги ручного редактирования
            _isAutoFilling = false;
            _loginEdited = false;
            _fullNameEdited = false;
            _passwordEdited = false;

            // Принудительно ставим роль Student
            foreach (ComboBoxItem item in NewRoleComboBox.Items)
            {
                if (item.Content?.ToString() == "Student")
                {
                    NewRoleComboBox.SelectedItem = item;
                    break;
                }
            }

            // Обновляем список свободных учеников и ищем нужного
            StudentComboBox.ItemsSource = _allFreeStudents;
            StudentComboBox.DisplayMemberPath = "DisplayName";

            var target = _allFreeStudents.FirstOrDefault(s => s.Id == studentId);
            if (target == null)
            {
                MessageBox.Show(
                    "Не удалось найти этого ученика в списке свободных.\n" +
                    "Возможно, для него уже создан пользователь.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Устанавливаем выбранного ученика - сработает SelectionChanged и авто-заполнение
            StudentComboBox.SelectedItem = target;
        }

        // Загружаем список всех юзеров в таблицу
        private void LoadUsers()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT Id, Login, FullName, Role, Email, IsActive
                        FROM Users
                        ORDER BY 
                            CASE Role 
                                WHEN 'Admin' THEN 1 
                                WHEN 'Teacher' THEN 2 
                                WHEN 'Student' THEN 3 
                                ELSE 4 
                            END, FullName";

                    using (var cmd = new SqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        var users = new List<UserItem>();
                        while (reader.Read())
                        {
                            bool isActive = reader.IsDBNull(5) ? true : reader.GetBoolean(5);
                            users.Add(new UserItem
                            {
                                Id = reader.GetInt32(0),
                                Login = reader.GetString(1),
                                FullName = reader.GetString(2),
                                Role = reader.GetString(3),
                                Email = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                IsActive = isActive,
                                StatusText = isActive ? "✅ Активен" : "🚫 Заблокирован"
                            });
                        }
                        UsersGrid.ItemsSource = users;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Загружаем только тех учеников, у которых еще нет аккаунта
        private void LoadFreeStudents()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT s.Id, s.LastName, s.FirstName, s.Patronymic, s.Class, s.BirthDate, s.Phone
                        FROM Students s
                        WHERE s.IsActive = 1
                          AND s.Id NOT IN (SELECT StudentId FROM Users WHERE StudentId IS NOT NULL)
                        ORDER BY s.LastName, s.FirstName";

                    using (var cmd = new SqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        _allFreeStudents.Clear();
                        while (reader.Read())
                        {
                            var birthDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5);
                            var phone = reader.IsDBNull(6) ? "" : reader.GetString(6);

                            var item = new StudentItem
                            {
                                Id = reader.GetInt32(0),
                                LastName = reader.GetString(1),
                                FirstName = reader.GetString(2),
                                Patronymic = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                Class = reader.GetString(4),
                                BirthDate = birthDate,
                                Phone = phone
                            };
                            item.DisplayName = BuildDisplayName(item);
                            _allFreeStudents.Add(item);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки учеников: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Склеиваем ФИО, класс, дату и телефон в одну красивую строку для ComboBox
        private string BuildDisplayName(StudentItem s)
        {
            var parts = new List<string>();

            string fio = $"{s.LastName} {s.FirstName}";
            if (!string.IsNullOrEmpty(s.Patronymic))
                fio += $" {s.Patronymic}";
            parts.Add(fio);

            parts.Add(s.Class);

            if (s.BirthDate.HasValue)
                parts.Add(s.BirthDate.Value.ToString("dd.MM.yyyy"));

            if (!string.IsNullOrEmpty(s.Phone))
                parts.Add(s.Phone);

            return string.Join(" · ", parts);
        }

        // Поиск ученика по первым буквам (срабатывает при вводе)
        private void StudentComboBox_KeyUp(object sender, System.Windows.Input.KeyEventArgs e)
        {
            FilterStudents(StudentComboBox.Text);
        }

        private void FilterStudents(string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText))
            {
                StudentComboBox.ItemsSource = _allFreeStudents;
                StudentComboBox.DisplayMemberPath = "DisplayName";
                return;
            }

            string lower = searchText.ToLower();

            var filtered = _allFreeStudents
                .Where(s => (s.LastName ?? "").ToLower().Contains(lower)
                         || (s.FirstName ?? "").ToLower().Contains(lower)
                         || (s.Patronymic ?? "").ToLower().Contains(lower))
                .ToList();

            StudentComboBox.ItemsSource = filtered;
            StudentComboBox.DisplayMemberPath = "DisplayName";

            if (filtered.Count > 0 && !StudentComboBox.IsDropDownOpen)
            {
                StudentComboBox.IsDropDownOpen = true;
            }
        }

        // Выбрали ученика - сразу подставляем логин, ФИО и пароль
        private void StudentComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (StudentComboBox.SelectedItem is StudentItem student)
            {
                _selectedStudent = student;

                StudentHintPanel.Visibility = Visibility.Collapsed;

                _isAutoFilling = true;

                // Логин (если его еще не трогали руками)
                if (!_loginEdited || string.IsNullOrWhiteSpace(NewLoginBox.Text))
                {
                    NewLoginBox.Text = GenerateLogin(student);
                    _loginEdited = false;
                }

                // ФИО
                if (!_fullNameEdited || string.IsNullOrWhiteSpace(NewFullNameBox.Text))
                {
                    string fio = $"{student.LastName} {student.FirstName}";
                    if (!string.IsNullOrEmpty(student.Patronymic))
                        fio += $" {student.Patronymic}";
                    NewFullNameBox.Text = fio;
                    _fullNameEdited = false;
                }

                // Временный пароль
                if (!_passwordEdited || string.IsNullOrWhiteSpace(NewPasswordBox.Text))
                {
                    NewPasswordBox.Text = GenerateTempPassword(
                        $"{student.LastName} {student.FirstName} {student.Patronymic}".Trim());
                    _passwordEdited = false;
                }

                _isAutoFilling = false;

                ValidateFullNameMatch();
            }
            else
            {
                _selectedStudent = null;
                ClearFullNameError();
            }
        }

        // Генерируем логин по типу i.ivanov, если занят - iv.ivanov и т.д.
        private string GenerateLogin(StudentItem student)
        {
            string lastName = Transliterate(student.LastName).ToLower();
            string firstName = Transliterate(student.FirstName).ToLower();

            if (string.IsNullOrEmpty(lastName)) lastName = "user";
            if (string.IsNullOrEmpty(firstName)) firstName = "x";

            for (int i = 1; i <= firstName.Length; i++)
            {
                string candidate = $"{firstName.Substring(0, i)}.{lastName}";
                if (!LoginExists(candidate))
                    return candidate;
            }

            MessageBox.Show(
                $"Все варианты логина для {student.LastName} {student.FirstName} заняты!\n\n" +
                $"Введите логин вручную.",
                "Внимание",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return "";
        }

        private bool LoginExists(string login)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT COUNT(*) FROM Users WHERE Login = @Login";
                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Login", login);
                        return (int)cmd.ExecuteScalar() > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        // Проверяем, не пытается ли админ подсунуть другого ученика (защита от подмены)
        private void ValidateFullNameMatch()
        {
            if (_selectedStudent == null)
            {
                ClearFullNameError();
                return;
            }

            string enteredFio = (NewFullNameBox.Text ?? "").Trim();
            string expectedFio = $"{_selectedStudent.LastName} {_selectedStudent.FirstName}";
            if (!string.IsNullOrEmpty(_selectedStudent.Patronymic))
                expectedFio += $" {_selectedStudent.Patronymic}";

            if (string.IsNullOrWhiteSpace(enteredFio))
            {
                ClearFullNameError();
                return;
            }

            if (!FioEquals(enteredFio, expectedFio))
            {
                // Красим рамку красным и кидаем подсказку
                NewFullNameBox.BorderBrush = Brushes.Red;
                NewFullNameBox.BorderThickness = new Thickness(2);
                NewFullNameBox.ToolTip =
                    $"🚫 ФИО не совпадает с выбранным учеником.\n\n" +
                    $"Введено: {enteredFio}\n" +
                    $"Ожидается: {expectedFio}";

                CreateUserButton.IsEnabled = false;
            }
            else
            {
                ClearFullNameError();
            }
        }

        private void ClearFullNameError()
        {
            NewFullNameBox.ClearValue(TextBox.BorderBrushProperty);
            NewFullNameBox.BorderThickness = new Thickness(1);
            NewFullNameBox.ToolTip = null;
            CreateUserButton.IsEnabled = true;
        }

        private bool FioEquals(string a, string b)
        {
            return NormalizeFio(a) == NormalizeFio(b);
        }

        // Убираем лишние пробелы и приводим к нижнему регистру для сравнения
        private string NormalizeFio(string fio)
        {
            if (string.IsNullOrEmpty(fio)) return "";
            var parts = fio.Trim()
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.ToLower());
            return string.Join(" ", parts);
        }

        // Отслеживаем, трогал ли админ поля вручную
        private void NewLoginBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isAutoFilling) _loginEdited = true;
        }

        private void NewFullNameBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isAutoFilling)
            {
                _fullNameEdited = true;
                if (_selectedStudent != null)
                    ValidateFullNameMatch();
            }
        }

        private void NewPasswordBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isAutoFilling) _passwordEdited = true;
        }

        // Кнопка-кубик для генерации нового пароля
        private void GeneratePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            string fullName = NewFullNameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(fullName))
            {
                MessageBox.Show("Сначала введите ФИО!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _isAutoFilling = true;
            NewPasswordBox.Text = GenerateTempPassword(fullName);
            _isAutoFilling = false;
            _passwordEdited = false;
        }

        // Открываем форму создания юзера и сбрасываем все поля
        private void ShowCreateForm_Click(object sender, RoutedEventArgs e)
        {
            CreateUserPanel.Visibility = Visibility.Visible;

            _isAutoFilling = false;
            _loginEdited = false;
            _fullNameEdited = false;
            _passwordEdited = false;
            _selectedStudent = null;

            NewLoginBox.Text = "";
            NewFullNameBox.Text = "";
            NewEmailBox.Text = "";
            NewPasswordBox.Text = "";
            NewRoleComboBox.SelectedIndex = 0;

            ClearFullNameError();

            StudentComboBox.ItemsSource = _allFreeStudents;
            StudentComboBox.DisplayMemberPath = "DisplayName";
            StudentComboBox.Text = "";
            StudentSelectionPanel.Visibility = Visibility.Collapsed;
            StudentHintPanel.Visibility = Visibility.Visible;

            NewLoginBox.Focus();
        }

        // Если выбрали роль Student - показываем список учеников. Иначе скрываем.
        private void NewRoleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (StudentSelectionPanel == null) return;

            string role = (NewRoleComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString();
            StudentSelectionPanel.Visibility = role == "Student"
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void CancelCreate_Click(object sender, RoutedEventArgs e)
        {
            CreateUserPanel.Visibility = Visibility.Collapsed;
        }

        // Главная кнопка - создаем юзера в базе
        private void CreateUser_Click(object sender, RoutedEventArgs e)
        {
            string login = NewLoginBox.Text.Trim();
            string fullName = NewFullNameBox.Text.Trim();
            string email = NewEmailBox.Text.Trim();
            string password = NewPasswordBox.Text.Trim();
            string role = (NewRoleComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Teacher";

            if (string.IsNullOrEmpty(login))
            {
                MessageBox.Show("Введите логин!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(fullName))
            {
                MessageBox.Show("Введите ФИО!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(email) || !email.Contains("@"))
            {
                MessageBox.Show("Введите корректный email!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int? studentId = null;

            if (role == "Student")
            {
                if (StudentComboBox.SelectedItem is StudentItem selectedStudent)
                {
                    string expectedFio = $"{selectedStudent.LastName} {selectedStudent.FirstName}";
                    if (!string.IsNullOrEmpty(selectedStudent.Patronymic))
                        expectedFio += $" {selectedStudent.Patronymic}";

                    // Финальная проверка на жульничество
                    if (!FioEquals(fullName, expectedFio))
                    {
                        MessageBox.Show(
                            "🚫 НЕ ЖУЛЬНИЧАТЬ!\n\n" +
                            "ФИО в поле не совпадает с ФИО выбранного ученика.\n\n" +
                            $"Введено: {fullName}\n" +
                            $"Ожидается: {expectedFio}",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    studentId = selectedStudent.Id;
                }
                else
                {
                    MessageBox.Show("Выберите ученика из списка!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            // Если пароль пустой - генерим автоматом
            if (string.IsNullOrEmpty(password))
            {
                password = GenerateTempPassword(fullName);
            }

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Проверяем, нет ли уже такого логина
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Login = @Login";
                    using (var checkCmd = new SqlCommand(checkQuery, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@Login", login);
                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            MessageBox.Show("Пользователь с таким логином уже существует!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    // Создаем
                    string insertQuery = @"
                        INSERT INTO Users (Login, Password, FullName, Role, Email, IsActive, MustChangePassword, StudentId)
                        VALUES (@Login, @Password, @FullName, @Role, @Email, 1, 1, @StudentId)";

                    using (var insertCmd = new SqlCommand(insertQuery, connection))
                    {
                        insertCmd.Parameters.AddWithValue("@Login", login);
                        insertCmd.Parameters.AddWithValue("@Password", password);
                        insertCmd.Parameters.AddWithValue("@FullName", fullName);
                        insertCmd.Parameters.AddWithValue("@Role", role);
                        insertCmd.Parameters.AddWithValue("@Email", email);
                        insertCmd.Parameters.AddWithValue("@StudentId", (object)studentId ?? DBNull.Value);
                        insertCmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(
                    $"Пользователь успешно создан!\n\n" +
                    $"Логин: {login}\n" +
                    $"Временный пароль: {password}\n" +
                    $"Email: {email}\n\n" +
                    $"📧 Данные для входа отправляются на почту...",
                    "Пользователь создан",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                SendEmail(email, fullName, login, password);

                CreateUserPanel.Visibility = Visibility.Collapsed;
                LoadUsers();
                LoadFreeStudents();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания пользователя: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Сброс пароля для выбранного юзера
        private void ResetPassword_Click(object sender, RoutedEventArgs e)
        {
            var selectedUser = UsersGrid.SelectedItem as UserItem;
            if (selectedUser == null)
            {
                MessageBox.Show("Выберите пользователя из списка.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Сбросить пароль для пользователя \"{selectedUser.FullName}\"?\n\n" +
                $"Будет сгенерирован новый временный пароль.",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            string newTempPassword = GenerateTempPassword(selectedUser.FullName);

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                        UPDATE Users 
                        SET Password = @Password, MustChangePassword = 1 
                        WHERE Id = @Id";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Password", newTempPassword);
                        cmd.Parameters.AddWithValue("@Id", selectedUser.Id);
                        cmd.ExecuteNonQuery();
                    }
                }

                SendEmail(selectedUser.Email, selectedUser.FullName, selectedUser.Login, newTempPassword);

                MessageBox.Show(
                    $"Пароль сброшен!\n\n" +
                    $"Новый временный пароль: {newTempPassword}\n\n" +
                    $"✅ Новый пароль отправлен на почту пользователя.",
                    "Пароль сброшен",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сброса пароля: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Блокировка/разблокировка юзера
        private void ToggleActive_Click(object sender, RoutedEventArgs e)
        {
            var selectedUser = UsersGrid.SelectedItem as UserItem;
            if (selectedUser == null)
            {
                MessageBox.Show("Выберите пользователя из списка.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (selectedUser.Role == "Admin" && selectedUser.IsActive)
            {
                var check = MessageBox.Show(
                    $"Вы пытаетесь заблокировать администратора \"{selectedUser.FullName}\".\n\n" +
                    $"Продолжить?",
                    "Внимание",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (check != MessageBoxResult.Yes) return;
            }

            string action = selectedUser.IsActive ? "заблокировать" : "разблокировать";

            var result = MessageBox.Show(
                $"Вы уверены, что хотите {action} пользователя \"{selectedUser.FullName}\"?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "UPDATE Users SET IsActive = @IsActive WHERE Id = @Id";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@IsActive", !selectedUser.IsActive);
                        cmd.Parameters.AddWithValue("@Id", selectedUser.Id);
                        cmd.ExecuteNonQuery();
                    }
                }

                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка изменения статуса: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Отправляем данные для входа на почту через Yandex SMTP
        private async void SendEmail(string toEmail, string fullName, string login, string tempPassword)
        {
            try
            {
                await System.Threading.Tasks.Task.Run(() =>
                {
                    string smtpHost = "smtp.yandex.ru";
                    int smtpPort = 587;
                    string smtpUser = "SchoolSchool.noreply@yandex.ru";
                    string smtpPass = "mevsaatdqrxuhtlx";

                    var message = new System.Net.Mail.MailMessage();
                    message.From = new System.Net.Mail.MailAddress(smtpUser, "Школа-школа");
                    message.To.Add(toEmail);
                    message.Subject = "Доступ к системе «Школа-школа»";
                    message.Body = $@"Здравствуйте, {fullName}!

Для вас создана учётная запись в системе «Школа-школа».

Ваши данные для входа:
Логин: {login}
Временный пароль: {tempPassword}

⚠️ При первом входе система попросит сменить пароль на ваш личный.

С уважением,
Администрация школы";

                    var smtpClient = new System.Net.Mail.SmtpClient(smtpHost, smtpPort);
                    smtpClient.Credentials = new System.Net.NetworkCredential(smtpUser, smtpPass);
                    smtpClient.EnableSsl = true;
                    smtpClient.Send(message);
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось отправить письмо: {ex.Message}\n\nДанные для входа: Логин: {login}, Пароль: {tempPassword}",
                                "Ошибка отправки email",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
            }
        }

        // Генерим временный пароль типа IvIv1828 (2 буквы имени + 2 буквы фамилии + 4 цифры)
        private string GenerateTempPassword(string fullName)
        {
            string[] parts = fullName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            string firstName = parts.Length >= 2 ? parts[1] : parts[0];
            string lastName = parts.Length >= 1 ? parts[0] : "User";

            string namePrefix = GetTwoLetters(firstName);
            string surnamePrefix = GetTwoLetters(lastName);

            var random = new Random();
            string digits = random.Next(1000, 10000).ToString();

            return namePrefix + surnamePrefix + digits;
        }

        private string GetTwoLetters(string word)
        {
            if (string.IsNullOrEmpty(word)) return "XX";

            string translit = Transliterate(word);

            if (translit.Length < 2) return translit.PadRight(2, 'X');

            return char.ToUpper(translit[0]) + char.ToLower(translit[1]).ToString();
        }

        // Переводим русские буквы в английские для логина
        private string Transliterate(string word)
        {
            var map = new System.Collections.Generic.Dictionary<char, string>
            {
                {'а', "a"}, {'б', "b"}, {'в', "v"}, {'г', "g"}, {'д', "d"},
                {'е', "e"}, {'ё', "e"}, {'ж', "zh"}, {'з', "z"}, {'и', "i"},
                {'й', "y"}, {'к', "k"}, {'л', "l"}, {'м', "m"}, {'н', "n"},
                {'о', "o"}, {'п', "p"}, {'р', "r"}, {'с', "s"}, {'т', "t"},
                {'у', "u"}, {'ф', "f"}, {'х', "h"}, {'ц', "ts"}, {'ч', "ch"},
                {'ш', "sh"}, {'щ', "sch"}, {'ъ', ""}, {'ы', "y"}, {'ь', ""},
                {'э', "e"}, {'ю', "yu"}, {'я', "ya"}
            };

            var result = new System.Text.StringBuilder();
            foreach (char c in word.ToLower())
            {
                if (map.ContainsKey(c))
                    result.Append(map[c]);
                else
                    result.Append(c);
            }
            return result.ToString();
        }
    }

    // Модели для таблицы
    public class UserItem
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }
        public string StatusText { get; set; }
    }

    public class StudentItem
    {
        public int Id { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string Patronymic { get; set; }
        public string Class { get; set; }
        public DateTime? BirthDate { get; set; }
        public string Phone { get; set; }
        public string DisplayName { get; set; }
    }
}