using OfficeOpenXml;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace School_Project.Pages
{
    public partial class ReportsPage : Page
    {
        private string _connectionString = DbConnection.ConnectionString;

        public ReportsPage()
        {
            InitializeComponent();
            LoadClasses();
            LoadSubjects();
            GenerateReport();
        }

        private void LoadSubjects()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT Name FROM Subjects WHERE IsActive = 1 ORDER BY Name";
                    using (var cmd = new SqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            SubjectFilterComboBox.Items.Add(reader.GetString(0));
                        }
                    }
                }
            }
            catch { }
        }

        /// <summary>
        /// Загружает список классов из БД (из таблицы Students)
        /// </summary>
        private void LoadClasses()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT DISTINCT Class FROM Students WHERE IsActive = 1 ORDER BY Class";
                    using (var cmd = new SqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ClassFilterComboBox.Items.Add(new ComboBoxItem { Content = reader.GetString(0) });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки классов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateReport_Click(object sender, RoutedEventArgs e)
        {
            GenerateReport();
        }

        private void GenerateReport()
        {
            string classFilter = GetComboBoxText(ClassFilterComboBox);
            string subjectFilter = GetComboBoxText(SubjectFilterComboBox);
            string gradeFilter = GetComboBoxText(GradeFilterComboBox);

            if (classFilter == "Все классы") classFilter = null;
            if (subjectFilter == "Все предметы") subjectFilter = null;
            if (gradeFilter == "Все оценки") gradeFilter = null;

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    TotalStudentsText.Text = GetTotalStudents(connection, classFilter, gradeFilter).ToString();
                    TotalSubjectsText.Text = GetTotalSubjects(connection, subjectFilter).ToString();
                    AvgGradeTotalText.Text = GetAvgGrade(connection, classFilter, subjectFilter, gradeFilter).ToString("F1");

                    var classProgress = GetClassProgress(connection, classFilter, subjectFilter, gradeFilter);
                    ClassProgressGrid.ItemsSource = classProgress;

                    var subjectProgress = GetSubjectProgress(connection, classFilter, subjectFilter, gradeFilter);
                    SubjectProgressGrid.ItemsSource = subjectProgress;

                    DebtorsGrid.ItemsSource = GetDebtors(connection, classFilter, subjectFilter);

                    UpdateInfo(classProgress, subjectProgress, classFilter, subjectFilter, gradeFilter);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки отчёта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetComboBoxText(ComboBox comboBox)
        {
            var selected = comboBox.SelectedItem;
            if (selected == null) return null;

            // Если это ComboBoxItem - берём его Content
            if (selected is ComboBoxItem item)
                return item.Content?.ToString();

            // Если это строка - возвращаем как есть
            return selected.ToString();
        }

        private void ExportPdf_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var saveDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "PDF файлы (*.pdf)|*.pdf",
                    FileName = $"Отчёт_{DateTime.Now:yyyy-MM-dd}"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    using (var document = new PdfDocument())
                    {
                        document.Info.Title = "Отчёт по успеваемости";
                        document.Info.Author = "Школа-школа";

                        var page = document.AddPage();
                        page.Width = XUnit.FromMillimeter(210);
                        page.Height = XUnit.FromMillimeter(297);

                        var gfx = XGraphics.FromPdfPage(page);

                        var fontTitle = new XFont("Arial", 16, XFontStyleEx.Bold);
                        var fontHeader = new XFont("Arial", 12, XFontStyleEx.Bold);
                        var fontNormal = new XFont("Arial", 10, XFontStyleEx.Regular);

                        int y = 30;
                        gfx.DrawString("📊 Отчёт по успеваемости", fontTitle, XBrushes.Black, new XRect(20, y, 180, 30), XStringFormats.TopLeft);
                        y += 30;
                        gfx.DrawString($"Дата: {DateTime.Now:dd.MM.yyyy HH:mm}", fontNormal, XBrushes.Black, new XRect(20, y, 180, 20), XStringFormats.TopLeft);
                        y += 30;
                        gfx.DrawString($"Всего учеников: {TotalStudentsText.Text}", fontNormal, XBrushes.Black, new XRect(20, y, 180, 20), XStringFormats.TopLeft);
                        y += 20;
                        gfx.DrawString($"Всего предметов: {TotalSubjectsText.Text}", fontNormal, XBrushes.Black, new XRect(20, y, 180, 20), XStringFormats.TopLeft);
                        y += 20;
                        gfx.DrawString($"Средний балл: {AvgGradeTotalText.Text}", fontNormal, XBrushes.Black, new XRect(20, y, 180, 20), XStringFormats.TopLeft);
                        y += 40;

                        // Таблица: Успеваемость по классам
                        gfx.DrawString("Успеваемость по классам", fontHeader, XBrushes.Black, new XRect(20, y, 180, 20), XStringFormats.TopLeft);
                        y += 25;

                        gfx.DrawString("Класс", fontHeader, XBrushes.Black, new XRect(20, y, 60, 20), XStringFormats.TopLeft);
                        gfx.DrawString("Учеников", fontHeader, XBrushes.Black, new XRect(90, y, 50, 20), XStringFormats.TopLeft);
                        gfx.DrawString("Ср. балл", fontHeader, XBrushes.Black, new XRect(150, y, 50, 20), XStringFormats.TopLeft);
                        gfx.DrawString("Успеваемость", fontHeader, XBrushes.Black, new XRect(210, y, 60, 20), XStringFormats.TopLeft);
                        y += 20;

                        if (ClassProgressGrid.ItemsSource is System.Collections.IEnumerable classes)
                        {
                            foreach (var item in classes)
                            {
                                var prop = item.GetType().GetProperties();
                                string className = prop.FirstOrDefault(p => p.Name == "ClassName")?.GetValue(item)?.ToString() ?? "";
                                int studentCount = (int)(prop.FirstOrDefault(p => p.Name == "StudentCount")?.GetValue(item) ?? 0);
                                double avgGrade = (double)(prop.FirstOrDefault(p => p.Name == "AvgGrade")?.GetValue(item) ?? 0);
                                double successRate = (double)(prop.FirstOrDefault(p => p.Name == "SuccessRate")?.GetValue(item) ?? 0);

                                gfx.DrawString(className, fontNormal, XBrushes.Black, new XRect(20, y, 60, 20), XStringFormats.TopLeft);
                                gfx.DrawString(studentCount.ToString(), fontNormal, XBrushes.Black, new XRect(90, y, 50, 20), XStringFormats.TopLeft);
                                gfx.DrawString(avgGrade.ToString("F1"), fontNormal, XBrushes.Black, new XRect(150, y, 50, 20), XStringFormats.TopLeft);
                                gfx.DrawString(successRate.ToString("F1") + "%", fontNormal, XBrushes.Black, new XRect(210, y, 60, 20), XStringFormats.TopLeft);
                                y += 20;

                                if (y > 270)
                                {
                                    // Новая страница
                                    gfx.Dispose();
                                    page = document.AddPage();
                                    page.Width = XUnit.FromMillimeter(210);
                                    page.Height = XUnit.FromMillimeter(297);
                                    gfx = XGraphics.FromPdfPage(page);
                                    y = 30;
                                }
                            }
                        }

                        gfx.Dispose();
                        document.Save(saveDialog.FileName);
                    }

                    MessageBox.Show("PDF успешно сохранён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения PDF: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateInfo(List<ClassProgress> classProgress, List<SubjectProgress> subjectProgress, string classFilter, string subjectFilter, string gradeFilter)
        {
            string filterText = "";
            if (!string.IsNullOrEmpty(classFilter)) filterText += $", класс: {classFilter}";
            if (!string.IsNullOrEmpty(subjectFilter)) filterText += $", предмет: {subjectFilter}";
            if (!string.IsNullOrEmpty(gradeFilter)) filterText += $", оценки: {gradeFilter}";
            if (!string.IsNullOrEmpty(filterText)) filterText = " (фильтр" + filterText + ")";

            int totalStudents = classProgress.Sum(c => c.StudentCount);
            int studentsWithGrades = classProgress.Sum(c => c.StudentsWithGrades);
            int totalSubjects = subjectProgress.Count;
            int subjectsWithGrades = subjectProgress.Count(s => s.TopicsWithGrades > 0);

            if (totalStudents == 0 && studentsWithGrades == 0 && totalSubjects == 0)
            {
                InfoTextBlock.Text = "📌 Отчёт пуст. Нет данных по выбранным фильтрам.";
                TimeStampTextBlock.Text = $"🕐 {DateTime.Now:HH:mm}";
                return;
            }

            string infoText = $"📌 Отчёт сформирован{filterText}. " +
                             $"Учеников с оценками: {studentsWithGrades} из {totalStudents}, " +
                             $"предметов с оценками: {subjectsWithGrades} из {totalSubjects}.";

            if (studentsWithGrades < totalStudents)
                infoText += " ⚠️ Данные неполные!";

            InfoTextBlock.Text = infoText;
            TimeStampTextBlock.Text = $"🕐 {DateTime.Now:HH:mm}";
        }

        /// <summary>
        /// Возвращает SQL-условие для фильтра по оценке (например: " AND sp.Grade = 5")
        /// </summary>
        private string GetGradeCondition(string gradeFilter)
        {
            if (string.IsNullOrEmpty(gradeFilter)) return "";

            switch (gradeFilter)
            {
                case "5": return " AND sp.Grade = 5";
                case "4": return " AND sp.Grade = 4";
                case "3": return " AND sp.Grade = 3";
                case "2": return " AND sp.Grade = 2";
                case "1": return " AND sp.Grade = 1";
                case "5-4": return " AND sp.Grade IN (5, 4)";
                case "4-3": return " AND sp.Grade IN (4, 3)";
                case "3-1": return " AND sp.Grade IN (3, 2, 1)";
                default: return "";
            }
        }

        private int GetTotalStudents(SqlConnection connection, string classFilter, string gradeFilter)
        {
            string query = @"
        SELECT COUNT(DISTINCT s.Id) 
        FROM Students s
        LEFT JOIN StudentProgress sp ON s.Id = sp.StudentId
        WHERE s.IsActive = 1";

            if (!string.IsNullOrEmpty(classFilter))
                query += $" AND s.Class = '{classFilter}'";

            query += GetGradeCondition(gradeFilter);

            using (var cmd = new SqlCommand(query, connection))
                return (int)cmd.ExecuteScalar();
        }

        private int GetTotalSubjects(SqlConnection connection, string subjectFilter)
        {
            string query = "SELECT COUNT(*) FROM Subjects WHERE IsActive = 1";
            if (!string.IsNullOrEmpty(subjectFilter))
                query += $" AND Name = '{subjectFilter}'";
            using (var cmd = new SqlCommand(query, connection))
                return (int)cmd.ExecuteScalar();
        }

        private double GetAvgGrade(SqlConnection connection, string classFilter, string subjectFilter, string gradeFilter)
        {
            string query = @"
        SELECT AVG(CAST(sp.Grade AS FLOAT))
        FROM StudentProgress sp
        JOIN Students s ON sp.StudentId = s.Id
        JOIN Topics t ON sp.TopicId = t.Id
        JOIN Subjects sub ON t.SubjectId = sub.Id
        WHERE sp.Grade IS NOT NULL";

            if (!string.IsNullOrEmpty(classFilter))
                query += $" AND s.Class = '{classFilter}'";
            if (!string.IsNullOrEmpty(subjectFilter))
                query += $" AND sub.Name = '{subjectFilter}'";
            query += GetGradeCondition(gradeFilter);

            using (var cmd = new SqlCommand(query, connection))
            {
                var result = cmd.ExecuteScalar();
                return result == DBNull.Value ? 0 : Convert.ToDouble(result);
            }
        }

        private List<ClassProgress> GetClassProgress(SqlConnection connection, string classFilter, string subjectFilter, string gradeFilter)
        {
            var result = new List<ClassProgress>();

            string query = @"
        SELECT 
            s.Class,
            COUNT(DISTINCT s.Id) as StudentCount,
            COUNT(DISTINCT CASE WHEN sp.Grade IS NOT NULL THEN s.Id END) as StudentsWithGrades,
            AVG(CAST(sp.Grade AS FLOAT)) as AvgGrade,
            CASE 
                WHEN COUNT(CASE WHEN sp.Grade IS NOT NULL THEN 1 END) = 0 THEN 0
                ELSE (CAST(SUM(CASE WHEN sp.Grade >= 4 THEN 1 ELSE 0 END) AS FLOAT) / COUNT(CASE WHEN sp.Grade IS NOT NULL THEN 1 END)) * 100
            END as SuccessRate
        FROM Students s
        LEFT JOIN StudentProgress sp ON s.Id = sp.StudentId
        LEFT JOIN Topics t ON sp.TopicId = t.Id
        LEFT JOIN Subjects sub ON t.SubjectId = sub.Id
        WHERE s.IsActive = 1";

            if (!string.IsNullOrEmpty(classFilter))
                query += $" AND s.Class = '{classFilter}'";

            if (!string.IsNullOrEmpty(subjectFilter))
                query += $" AND (sub.Name = '{subjectFilter}' OR sub.Name IS NULL)";

            query += GetGradeCondition(gradeFilter);

            query += " GROUP BY s.Class ORDER BY s.Class";

            using (var cmd = new SqlCommand(query, connection))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    result.Add(new ClassProgress
                    {
                        ClassName = reader.GetString(0),
                        StudentCount = reader.GetInt32(1),
                        StudentsWithGrades = reader.GetInt32(2),
                        AvgGrade = reader.IsDBNull(3) ? 0 : reader.GetDouble(3),
                        SuccessRate = reader.IsDBNull(4) ? 0 : reader.GetDouble(4)
                    });
                }
            }
            return result;
        }

        private List<SubjectProgress> GetSubjectProgress(SqlConnection connection, string classFilter, string subjectFilter, string gradeFilter)
        {
            var result = new List<SubjectProgress>();

            string query = @"
        SELECT 
            sub.Name,
            COUNT(DISTINCT CASE WHEN sp.Grade IS NOT NULL THEN t.Id END) as TopicsWithGrades,
            AVG(CAST(sp.Grade AS FLOAT)) as AvgGrade,
            CASE 
                WHEN COUNT(CASE WHEN sp.Grade IS NOT NULL THEN 1 END) = 0 THEN 0
                ELSE (CAST(SUM(CASE WHEN sp.Grade >= 4 THEN 1 ELSE 0 END) AS FLOAT) / COUNT(CASE WHEN sp.Grade IS NOT NULL THEN 1 END)) * 100
            END as SuccessRate
        FROM Subjects sub
        LEFT JOIN Topics t ON sub.Id = t.SubjectId
        LEFT JOIN StudentProgress sp ON t.Id = sp.TopicId
        LEFT JOIN Students s ON sp.StudentId = s.Id
        WHERE sub.IsActive = 1";

            if (!string.IsNullOrEmpty(classFilter))
                query += $" AND (s.Class = '{classFilter}' OR s.Class IS NULL)";

            if (!string.IsNullOrEmpty(subjectFilter))
                query += $" AND sub.Name = '{subjectFilter}'";

            query += GetGradeCondition(gradeFilter);

            query += " GROUP BY sub.Name ORDER BY sub.Name";

            using (var cmd = new SqlCommand(query, connection))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    result.Add(new SubjectProgress
                    {
                        SubjectName = reader.GetString(0),
                        TopicsWithGrades = reader.GetInt32(1),
                        AvgGrade = reader.IsDBNull(2) ? 0 : reader.GetDouble(2),
                        SuccessRate = reader.IsDBNull(3) ? 0 : reader.GetDouble(3)
                    });
                }
            }
            return result;
        }

        private List<Debtor> GetDebtors(SqlConnection connection, string classFilter, string subjectFilter)
        {
            var result = new List<Debtor>();

            string query = @"
        SELECT 
            s.LastName + ' ' + s.FirstName AS StudentName,
            sub.Name AS SubjectName,
            t.Name AS TopicName,
            sp.Grade
        FROM StudentProgress sp
        JOIN Students s ON sp.StudentId = s.Id
        JOIN Topics t ON sp.TopicId = t.Id
        JOIN Subjects sub ON t.SubjectId = sub.Id
        WHERE sp.Grade < 3 AND s.IsActive = 1";

            if (!string.IsNullOrEmpty(classFilter))
                query += $" AND s.Class = '{classFilter}'";

            // ✅ ДОБАВЛЯЕМ ФИЛЬТР ПО ПРЕДМЕТУ
            if (!string.IsNullOrEmpty(subjectFilter))
                query += $" AND sub.Name = '{subjectFilter}'";

            query += " ORDER BY s.LastName, sub.Name";

            using (var cmd = new SqlCommand(query, connection))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    result.Add(new Debtor
                    {
                        StudentName = reader.GetString(0),
                        SubjectName = reader.GetString(1),
                        TopicName = reader.GetString(2),
                        Grade = reader.GetInt32(3)
                    });
                }
            }
            return result;
        }

        private void ExportExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ExcelPackage.License.SetNonCommercialPersonal("School_Project");
                var saveDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Excel файлы (*.xlsx)|*.xlsx",
                    FileName = $"Отчёт_{DateTime.Now:yyyy-MM-dd}"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    using (var package = new ExcelPackage())
                    {
                        var sheet = package.Workbook.Worksheets.Add("Отчёт");

                        sheet.Cells["A1"].Value = "📊 Отчёт по успеваемости";
                        sheet.Cells["A1"].Style.Font.Size = 16;
                        sheet.Cells["A1"].Style.Font.Bold = true;
                        sheet.Cells["A2"].Value = $"Дата: {DateTime.Now:dd.MM.yyyy HH:mm}";

                        sheet.Cells["A4"].Value = "Всего учеников:";
                        sheet.Cells["B4"].Value = TotalStudentsText.Text;
                        sheet.Cells["A5"].Value = "Всего предметов:";
                        sheet.Cells["B5"].Value = TotalSubjectsText.Text;
                        sheet.Cells["A6"].Value = "Средний балл:";
                        sheet.Cells["B6"].Value = AvgGradeTotalText.Text;

                        int row = 8;
                        sheet.Cells[$"A{row}"].Value = "Успеваемость по классам";
                        sheet.Cells[$"A{row}"].Style.Font.Bold = true;
                        row++;
                        sheet.Cells[$"A{row}"].Value = "Класс";
                        sheet.Cells[$"B{row}"].Value = "Учеников";
                        sheet.Cells[$"C{row}"].Value = "С оценками";
                        sheet.Cells[$"D{row}"].Value = "Средний балл";
                        sheet.Cells[$"E{row}"].Value = "Успеваемость";
                        row++;

                        foreach (var item in ClassProgressGrid.ItemsSource as List<ClassProgress>)
                        {
                            sheet.Cells[$"A{row}"].Value = item.ClassName;
                            sheet.Cells[$"B{row}"].Value = item.StudentCount;
                            sheet.Cells[$"C{row}"].Value = item.StudentsWithGrades;
                            sheet.Cells[$"D{row}"].Value = item.AvgGrade;
                            sheet.Cells[$"E{row}"].Value = item.SuccessRate.ToString("F1") + "%";
                            row++;
                        }

                        File.WriteAllBytes(saveDialog.FileName, package.GetAsByteArray());
                        MessageBox.Show("Отчёт успешно экспортирован в Excel!", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class ClassProgress
    {
        public string ClassName { get; set; }
        public int StudentCount { get; set; }
        public int StudentsWithGrades { get; set; }
        public double AvgGrade { get; set; }
        public double SuccessRate { get; set; }
    }

    public class SubjectProgress
    {
        public string SubjectName { get; set; }
        public int TopicsWithGrades { get; set; }
        public double AvgGrade { get; set; }
        public double SuccessRate { get; set; }
    }

    public class Debtor
    {
        public string StudentName { get; set; }
        public string SubjectName { get; set; }
        public string TopicName { get; set; }
        public int Grade { get; set; }
    }
}