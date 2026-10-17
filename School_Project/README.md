# 🏫 School-Project / Школа-Школа

**EN:** Information system for tracking the quality of education in secondary schools.
**RU:** Информационная система учёта качества обучения для общеобразовательного учебного процесса.

---

## 📸 Screenshots / Скриншоты

### 🔐 Login / Вход в систему
![Login](screenshots/login.png)

### 📊 Main menu / Главное меню
![Main](screenshots/main.png)

### 👨‍🎓 Student card / Карточка ученика
![Student Card](screenshots/student_card.png)

### 🧪 Test creation / Создание теста
![Create Test](screenshots/create_test.png)

---

## ✨ Features / Возможности

**EN:** - Three user roles with access separation
**RU:** - Три роли пользователей с разграничением доступа

**EN:** - User management (create, block, reset password)
**RU:** - Управление пользователями (создание, блокировка, сброс пароля)

**EN:** - Student management (add, search, personal cards)
**RU:** - Управление учениками (добавление, поиск, карточки)

**EN:** - Subjects and topics (CRUD)
**RU:** - Предметы и темы (создание, редактирование, удаление)

**EN:** - Tests (create, edit, delete, take)
**RU:** - Тесты (создание, редактирование, удаление, прохождение)

**EN:** - Reports with Excel / PDF export
**RU:** - Отчёты с экспортом в Excel / PDF

**EN:** - Dark / Light theme without restart
**RU:** - Тёмная / Светлая тема без перезапуска

**EN:** - Email notifications (Yandex SMTP)
**RU:** - Email-уведомления (Яндекс SMTP)

**EN:** - Forced password change on first login
**RU:** - Принудительная смена пароля при первом входе

---

## 🛠 Tech Stack / Технологии

| Technology / Технология | Purpose / Назначение |
|-------------------------|----------------------|
| **WPF (.NET Framework 4.7.2)** | Desktop UI / Десктопный интерфейс |
| **C#** | Backend logic / Логика приложения |
| **MS SQL Server Express** | Database / База данных |
| **LiveCharts** | Charts / Графики |
| **EPPlus** | Excel export / Экспорт в Excel |
| **PDFsharp** | PDF export / Экспорт в PDF |
| **MahApps.Metro + MaterialDesign** | UI components / UI-компоненты |
| **Yandex SMTP** | Email notifications / Email-уведомления |

---

## 👥 Roles / Роли

### 🛡 Admin / Администратор
**EN:** Manage users, add students, full system access.
**RU:** Управление пользователями, добавление учеников, полный доступ.

### 👨‍🏫 Teacher / Учитель
**EN:** Manage students, subjects, tests, view reports.
**RU:** Управление учениками, предметами, тестами, просмотр отчётов.

### 👨‍🎓 Student / Ученик
**EN:** View personal grades, take tests.
**RU:** Просмотр личных оценок, прохождение тестов.

---

## 📦 Installation / Установка

### EN

1. Install **SQL Server Express** - [download](https://www.microsoft.com/en-us/sql-server/sql-server-downloads)
2. Install **SQL Server Management Studio** (SSMS).
3. Open SSMS and connect to your server.
4. Execute the `SchoolMDB1.sql` script (File → Open → Run).
5. Open `connection.txt` in Notepad. Check the connection string.
   - Default: `Server=localhost\SQLEXPRESS;Database=SchoolMDB1;Integrated Security=True;TrustServerCertificate=True;`
   - If your server has a different name - change it.
6. Run `School_Project.exe`.

### RU

1. Установите **SQL Server Express** - [скачать](https://www.microsoft.com/en-us/sql-server/sql-server-downloads)
2. Установите **SQL Server Management Studio** (SSMS).
3. Откройте SSMS, подключитесь к серверу.
4. Выполните скрипт `SchoolMDB1.sql` (Файл → Открыть → Выполнить).
5. Откройте `connection.txt` блокнотом. Проверьте строку подключения.
   - По умолчанию: `Server=localhost\SQLEXPRESS;Database=SchoolMDB1;Integrated Security=True;TrustServerCertificate=True;`
   - Если у вас другое имя сервера - измените.
6. Запустите `School_Project.exe`.

### 🔑 Default credentials / Данные для входа по умолчанию

| Login | Password |
|-------|----------|
| `admin` | `admin123` |

**⚠️ EN:** Change password on first login!
**⚠️ RU:** Смените пароль при первом входе!

---

## 📁 Project Structure / Структура проекта

```
School_Project/
|-- Pages/ # Pages (Dashboard, Students, Subjects, Reports...)
|-- Themes/ # Light & Dark themes
|-- screenshots/ # Screenshots for README
|-- App.xaml # Application resources
|-- LoginWindow.xaml # Login window
|-- MainWindow.xaml # Main menu
|-- StudentCardWindow.xaml # Student card
|-- TestWindow.xaml # Test taking window
|-- SubjectDetailWindow.xaml # Subject details
|-- AddStudentWindow.xaml # Add student window
|-- DbConnection.cs # Centralized DB connection
|-- SchoolMDB1.sql # Database creation script
|-- README.md
```

---

## 🔧 Configuration / Настройка

**EN:** The database connection string is stored in `connection.txt` next to `School_Project.exe`. Edit it if your SQL Server is not on `localhost\SQLEXPRESS`.

**RU:** Строка подключения к базе данных хранится в файле `connection.txt` рядом с `School_Project.exe`. Отредактируйте его, если ваш SQL Server не на `localhost\SQLEXPRESS`.

---

## 📄 License / Лицензия

MIT License - see [LICENSE](LICENSE) file.

---

## 👩‍💻 Author / Автор

**Студентка Московского финансово-юридического университета (МФЮА) - Лопинова Анастасия Дмитриевна**

---

## 🙏 Acknowledgments / Благодарности

- [LiveCharts](https://github.com/beto-rodriguez/LiveCharts2) - charts library
- [EPPlus](https://github.com/EPPlusSoftware/EPPlus) - Excel export
- [PDFsharp](http://www.pdfsharp.net/) - PDF export
- [MahApps.Metro](https://github.com/MahApps/MahApps.Metro) - modern UI
- [MaterialDesignInXamlToolkit](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit) - Material Design