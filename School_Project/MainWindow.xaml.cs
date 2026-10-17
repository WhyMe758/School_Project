using School_Project.Pages;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace School_Project
{
    public partial class MainWindow : Window
    {
        private Button _lastSelectedButton;
        private bool _isMenuCollapsed = false;
        private int _currentUserId;
        private string _currentUserFullName;
        private string _currentUserRole;
        private int? _currentStudentId;

        public MainWindow(int userId, string fullName, string role, int? studentId)
        {
            InitializeComponent();
            _currentUserId = userId;
            _currentUserFullName = fullName;
            _currentUserRole = role;
            _currentStudentId = studentId;

            WelcomeTextBlock.Text = $"Добро пожаловать, {fullName}!";

            SetupMenuByRole();

            if (_currentUserRole == "Student")
            {
                MainContentFrame.Navigate(new StudentDashboardPage(_currentStudentId ?? 0));
            }
            else
            {
                MainContentFrame.Navigate(new DashboardPage());
            }

            UpdateDate();

            if (DashboardButton != null && DashboardButton.Visibility == Visibility.Visible)
            {
                ResetAllButtons();
                HighlightButton(DashboardButton);
                _lastSelectedButton = DashboardButton;
            }
        }

        private void SetupMenuByRole()
        {
            AdminUsersButton.Visibility = Visibility.Collapsed;
            AddStudentButton.Visibility = Visibility.Collapsed;
            DashboardButton.Visibility = Visibility.Collapsed;
            StudentsButton.Visibility = Visibility.Collapsed;
            SubjectsButton.Visibility = Visibility.Collapsed;
            ReportsButton.Visibility = Visibility.Collapsed;
            SettingsButton.Visibility = Visibility.Collapsed;
            CreateTestButton.Visibility = Visibility.Collapsed;

            switch (_currentUserRole)
            {
                case "Admin":
                    AdminUsersButton.Visibility = Visibility.Visible;
                    AddStudentButton.Visibility = Visibility.Visible;
                    SettingsButton.Visibility = Visibility.Visible;
                    break;

                case "Teacher":
                    DashboardButton.Visibility = Visibility.Visible;
                    StudentsButton.Visibility = Visibility.Visible;
                    SubjectsButton.Visibility = Visibility.Visible;
                    ReportsButton.Visibility = Visibility.Visible;
                    SettingsButton.Visibility = Visibility.Visible;
                    CreateTestButton.Visibility = Visibility.Visible;
                    break;

                case "Student":
                    DashboardButton.Visibility = Visibility.Visible;
                    DashboardText.Text = "Моя успеваемость";
                    SettingsButton.Visibility = Visibility.Visible;
                    break;

                default:
                    DashboardButton.Visibility = Visibility.Visible;
                    StudentsButton.Visibility = Visibility.Visible;
                    SubjectsButton.Visibility = Visibility.Visible;
                    ReportsButton.Visibility = Visibility.Visible;
                    SettingsButton.Visibility = Visibility.Visible;
                    CreateTestButton.Visibility = Visibility.Visible;
                    break;
            }
        }

        private void UpdateDate()
        {
            string today = DateTime.Now.ToString("d MMMM yyyy", new System.Globalization.CultureInfo("ru-RU"));
            DateTextBlock.Text = $"Сегодня: {today} · событий не запланировано!";
        }

        private void ResetAllButtons()
        {
            var buttons = FindVisualChildren<Button>(this);
            foreach (var btn in buttons)
            {
                if (btn.Name == null ||
                    (!btn.Name.EndsWith("Button") && btn.Name != "ExitButton"))
                    continue;

                if (btn.Name == "ExitButton") continue;

                btn.Background = Brushes.Transparent;
                btn.Foreground = (Brush)FindResource("MenuTextBrush");
            }
        }

        private void HighlightButton(object sender)
        {
            if (_lastSelectedButton != null)
            {
                _lastSelectedButton.Background = Brushes.Transparent;
                _lastSelectedButton.Foreground = (Brush)FindResource("MenuTextBrush");
            }

            if (sender is Button clickedButton)
            {
                clickedButton.Background = (Brush)FindResource("ButtonHighlightBrush");
                clickedButton.Foreground = (Brush)FindResource("ButtonBackgroundBrush");
                _lastSelectedButton = clickedButton;
            }
        }

        private Button FindButtonByContent(string content)
        {
            foreach (var btn in FindVisualChildren<Button>(this))
            {
                if (btn.Content is Grid grid)
                {
                    foreach (var child in grid.Children)
                    {
                        if (child is TextBlock textBlock && textBlock.Text == content)
                        {
                            return btn;
                        }
                    }
                }
                if (btn.Content as string == content)
                {
                    return btn;
                }
            }
            return null;
        }

        private IEnumerable<T> FindVisualChildren<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj != null)
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(depObj); i++)
                {
                    DependencyObject child = VisualTreeHelper.GetChild(depObj, i);
                    if (child != null && child is T)
                    {
                        yield return (T)child;
                    }

                    foreach (T childOfChild in FindVisualChildren<T>(child))
                    {
                        yield return childOfChild;
                    }
                }
            }
        }

        private void ToggleMenu_Click(object sender, RoutedEventArgs e)
        {
            _isMenuCollapsed = !_isMenuCollapsed;

            MenuPanel.BeginAnimation(FrameworkElement.WidthProperty, null);

            DoubleAnimation widthAnimation = new DoubleAnimation();
            widthAnimation.Duration = TimeSpan.FromMilliseconds(300);
            widthAnimation.EasingFunction = new QuadraticEase();

            ThicknessAnimation marginAnimation = new ThicknessAnimation();
            marginAnimation.Duration = TimeSpan.FromMilliseconds(300);
            marginAnimation.EasingFunction = new QuadraticEase();

            if (_isMenuCollapsed)
            {
                widthAnimation.To = 65;
                marginAnimation.To = new Thickness(10, 20, 30, 20);
                LogoPanel.Visibility = Visibility.Collapsed;
                HideAllText();
                SetButtonsWidth(65);
            }
            else
            {
                widthAnimation.To = 260;
                marginAnimation.To = new Thickness(30, 20, 30, 20);
                LogoPanel.Visibility = Visibility.Visible;
                ShowAllText();
                SetButtonsWidth(double.NaN);
            }

            MenuPanel.BeginAnimation(FrameworkElement.WidthProperty, widthAnimation);
            MainContentGrid.BeginAnimation(FrameworkElement.MarginProperty, marginAnimation);
        }

        private void SetButtonsWidth(double width)
        {
            var buttons = FindVisualChildren<Button>(this);
            foreach (var btn in buttons)
            {
                if (btn.Content is Grid)
                {
                    if (double.IsNaN(width))
                    {
                        btn.HorizontalAlignment = HorizontalAlignment.Stretch;
                        btn.Width = double.NaN;
                        btn.MinWidth = 0;
                    }
                    else
                    {
                        btn.HorizontalAlignment = HorizontalAlignment.Center;
                        btn.Width = width - 5;
                        btn.MinWidth = 0;
                    }
                }
            }
        }

        private void HideAllText()
        {
            var buttons = FindVisualChildren<Button>(this);
            foreach (var btn in buttons)
            {
                if (btn.Content is Grid grid)
                {
                    foreach (var child in grid.Children)
                    {
                        if (child is TextBlock textBlock && textBlock.Name != null && textBlock.Name.EndsWith("Text"))
                        {
                            textBlock.Visibility = Visibility.Collapsed;
                        }
                    }
                }
            }
        }

        private void ShowAllText()
        {
            var buttons = FindVisualChildren<Button>(this);
            foreach (var btn in buttons)
            {
                if (btn.Content is Grid grid)
                {
                    foreach (var child in grid.Children)
                    {
                        if (child is TextBlock textBlock && textBlock.Name != null && textBlock.Name.EndsWith("Text"))
                        {
                            textBlock.Visibility = Visibility.Visible;
                        }
                    }
                }
            }
        }

        private void AdminUsers_Click(object sender, RoutedEventArgs e)
        {
            ResetAllButtons();
            MainContentFrame.Navigate(new AdminUsersPage());
            HighlightButton(sender);
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            ResetAllButtons();
            if (_currentUserRole == "Student")
            {
                MainContentFrame.Navigate(new StudentDashboardPage(_currentStudentId ?? 0));
            }
            else
            {
                MainContentFrame.Navigate(new DashboardPage());
            }
            HighlightButton(sender);
        }

        private void Students_Click(object sender, RoutedEventArgs e)
        {
            ResetAllButtons();
            MainContentFrame.Navigate(new StudentsPage());
            HighlightButton(sender);
        }

        private void Subjects_Click(object sender, RoutedEventArgs e)
        {
            ResetAllButtons();
            MainContentFrame.Navigate(new SubjectsPage());
            HighlightButton(sender);
        }

        private void Reports_Click(object sender, RoutedEventArgs e)
        {
            ResetAllButtons();
            MainContentFrame.Navigate(new ReportsPage());
            HighlightButton(sender);
        }

        private void CreateTest_Click(object sender, RoutedEventArgs e)
        {
            ResetAllButtons();
            MainContentFrame.Navigate(new CreateTestPage());
            HighlightButton(sender);
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            ResetAllButtons();
            MainContentFrame.Navigate(new SettingsPage(_currentUserId, _currentUserRole));
            HighlightButton(sender);
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            UpdateDate();

            // Перезагружаем текущую страницу в MainContentFrame
            if (MainContentFrame.Content is Page currentPage)
            {
                Page newPage = null;

                switch (currentPage)
                {
                    case StudentDashboardPage _:
                        newPage = new StudentDashboardPage(_currentStudentId ?? 0);
                        break;

                    case DashboardPage _:
                        newPage = new DashboardPage();
                        break;

                    case StudentsPage _:
                        newPage = new StudentsPage();
                        break;

                    case SubjectsPage _:
                        newPage = new SubjectsPage();
                        break;

                    case ReportsPage _:
                        newPage = new ReportsPage();
                        break;

                    case CreateTestPage _:
                        newPage = new CreateTestPage();
                        break;

                    case AdminUsersPage _:
                        newPage = new AdminUsersPage();
                        break;

                    case SettingsPage _:
                        newPage = new SettingsPage(_currentUserId, _currentUserRole);
                        break;

                    default:
                        // Неизвестная страница - просто обновляем дату
                        break;
                }

                if (newPage != null)
                {
                    MainContentFrame.Navigate(newPage);

                    // Восстанавливаем подсветку соответствующей кнопки меню
                    Button buttonToHighlight = null;

                    switch (currentPage)
                    {
                        case StudentDashboardPage _:
                        case DashboardPage _:
                            buttonToHighlight = DashboardButton;
                            break;
                        case StudentsPage _:
                            buttonToHighlight = StudentsButton;
                            break;
                        case SubjectsPage _:
                            buttonToHighlight = SubjectsButton;
                            break;
                        case ReportsPage _:
                            buttonToHighlight = ReportsButton;
                            break;
                        case CreateTestPage _:
                            buttonToHighlight = CreateTestButton;
                            break;
                        case AdminUsersPage _:
                            buttonToHighlight = AdminUsersButton;
                            break;
                        case SettingsPage _:
                            buttonToHighlight = SettingsButton;
                            break;
                    }

                    if (buttonToHighlight != null)
                    {
                        ResetAllButtons();
                        HighlightButton(buttonToHighlight);
                    }
                }
            }
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите выйти из приложения?", "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }

        private void AddStudent_Click(object sender, RoutedEventArgs e)
        {
            var window = new AddStudentWindow();
            window.Owner = this;

            if (window.ShowDialog() == true && window.CreatedStudentId > 0)
            {
                // Если админ не отказался от создания пользователя - открываем AdminUsersPage
                // с предзаполнением (роль Student + выбранный ученик)
                if (!AddStudentWindow.DeclinedUserPrompt)
                {
                    ResetAllButtons();
                    MainContentFrame.Navigate(new AdminUsersPage(window.CreatedStudentId));
                    HighlightButton(AdminUsersButton);
                }
            }
        }
    }
}