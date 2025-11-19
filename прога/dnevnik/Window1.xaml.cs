using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace dnevnik
{
    public partial class Window1 : Window
    {
        private bool darkMode = false;
        Class1 database = new Class1();
        int id_учащегося;
        int classId;

        public Window1(string role)
        {
            InitializeComponent();
            id_учащегося = int.Parse(role);
            LoadStudentClass();
            date.SelectedDate = DateTime.Today;
            RefreshScheduleGrid();
            LoadResults();
        }

        private void LoadResults()
        {
            try
            {
                DataTable resultsTable = new DataTable();

                // Исправленный запрос - получаем все предметы из расписания класса
                string queryString = @"SELECT 
    p.id_предмета,
    p.название as 'Предмет',
    ud.Отметка,
    ud.Дата
FROM Расписание r
INNER JOIN Предметы p ON r.id_предмета = p.id_предмета
LEFT JOIN учебный_день ud ON p.id_предмета = ud.id_предмета 
    AND ud.id_учащегося = @учащийся 
    AND ud.Отметка IS NOT NULL
WHERE r.id_класса = @classId
AND p.Название <> 'Классный час'
GROUP BY p.id_предмета, p.название, ud.Отметка, ud.Дата
ORDER BY p.название, ud.Дата";

                SqlCommand command = new SqlCommand(queryString, database.GetConnection());
                command.Parameters.AddWithValue("@учащийся", id_учащегося);
                command.Parameters.AddWithValue("@classId", classId);

                SqlDataAdapter adapter = new SqlDataAdapter(command);
                adapter.Fill(resultsTable);

                // Обрабатываем данные в C#
                DataTable displayTable = new DataTable();
                displayTable.Columns.Add("Предмет", typeof(string));
                displayTable.Columns.Add("1 четверть", typeof(string));
                displayTable.Columns.Add("2 четверть", typeof(string));
                displayTable.Columns.Add("3 четверть", typeof(string));
                displayTable.Columns.Add("4 четверть", typeof(string));
                displayTable.Columns.Add("Годовая", typeof(string));

                // Группируем по предметам
                var subjects = resultsTable.AsEnumerable()
                    .GroupBy(row => new {
                        Id = row["id_предмета"],
                        Name = row["Предмет"].ToString()
                    });

                foreach (var subjectGroup in subjects)
                {
                    DataRow newRow = displayTable.NewRow();
                    newRow["Предмет"] = subjectGroup.Key.Name;

                    // Получаем все оценки для этого предмета (исключаем NULL и DBNull)
                    var allGrades = subjectGroup.Where(row =>
                        row["Отметка"] != DBNull.Value &&
                        !string.IsNullOrEmpty(row["Отметка"]?.ToString()));

                    // Группируем оценки по четвертям (используем текущий учебный год)
                    int currentYear = DateTime.Today.Year;
                    int startYear = DateTime.Today.Month >= 9 ? currentYear : currentYear - 1;

                    var quarter1Grades = allGrades.Where(row =>
                    {
                        if (row["Дата"] == DBNull.Value) return false;
                        DateTime gradeDate = Convert.ToDateTime(row["Дата"]);
                        return gradeDate >= new DateTime(startYear, 9, 1) &&
                               gradeDate <= new DateTime(startYear, 10, 31);
                    }).Select(row => Convert.ToInt32(row["Отметка"]));

                    var quarter2Grades = allGrades.Where(row =>
                    {
                        if (row["Дата"] == DBNull.Value) return false;
                        DateTime gradeDate = Convert.ToDateTime(row["Дата"]);
                        return gradeDate >= new DateTime(startYear, 11, 1) &&
                               gradeDate <= new DateTime(startYear, 12, 31);
                    }).Select(row => Convert.ToInt32(row["Отметка"]));

                    var quarter3Grades = allGrades.Where(row =>
                    {
                        if (row["Дата"] == DBNull.Value) return false;
                        DateTime gradeDate = Convert.ToDateTime(row["Дата"]);
                        return gradeDate >= new DateTime(startYear + 1, 1, 1) &&
                               gradeDate <= new DateTime(startYear + 1, 3, 31);
                    }).Select(row => Convert.ToInt32(row["Отметка"]));

                    var quarter4Grades = allGrades.Where(row =>
                    {
                        if (row["Дата"] == DBNull.Value) return false;
                        DateTime gradeDate = Convert.ToDateTime(row["Дата"]);
                        return gradeDate >= new DateTime(startYear + 1, 4, 1) &&
                               gradeDate <= new DateTime(startYear + 1, 5, 31);
                    }).Select(row => Convert.ToInt32(row["Отметка"]));

                    // Рассчитываем средние за четверти
                    double sum = 0;
                    int count = 0;

                    if (quarter1Grades.Any())
                    {
                        int avg = (int)Math.Round(quarter1Grades.Average(), 0);
                        newRow["1 четверть"] = avg.ToString();
                        sum += avg;
                        count++;
                    }
                    else
                    {
                        newRow["1 четверть"] = "";
                    }

                    if (quarter2Grades.Any())
                    {
                        int avg = (int)Math.Round(quarter2Grades.Average(), 0);
                        newRow["2 четверть"] = avg.ToString();
                        sum += avg;
                        count++;
                    }
                    else
                    {
                        newRow["2 четверть"] = "";
                    }

                    if (quarter3Grades.Any())
                    {
                        int avg = (int)Math.Round(quarter3Grades.Average(), 0);
                        newRow["3 четверть"] = avg.ToString();
                        sum += avg;
                        count++;
                    }
                    else
                    {
                        newRow["3 четверть"] = "";
                    }

                    if (quarter4Grades.Any())
                    {
                        int avg = (int)Math.Round(quarter4Grades.Average(), 0);
                        newRow["4 четверть"] = avg.ToString();
                        sum += avg;
                        count++;
                    }
                    else
                    {
                        newRow["4 четверть"] = "";
                    }

                    // Годовая оценка
                    if (count > 0)
                    {
                        int yearlyGrade = (int)Math.Round(sum / count, 0);
                        newRow["Годовая"] = yearlyGrade.ToString();
                    }
                    else
                    {
                        newRow["Годовая"] = "";
                    }

                    displayTable.Rows.Add(newRow);
                }

                Results.ItemsSource = displayTable.DefaultView;

                // Отладочная информация
                if (displayTable.Rows.Count == 0)
                {
                    MessageBox.Show("Нет данных для отображения. Проверьте:\n" +
                        "1. Назначен ли ученик на класс\n" +
                        "2. Есть ли расписание для класса\n" +
                        "3. Есть ли оценки у ученика");
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки результатов: {ex.Message}");
            }
        }

        private void LoadStudentClass()
        {
            try
            {
                database.openConnection();
                string query = "SELECT id_класса FROM Учащиеся WHERE id_учащегося = @StudentId";
                SqlCommand command = new SqlCommand(query, database.GetConnection());
                command.Parameters.AddWithValue("@StudentId", id_учащегося);

                var result = command.ExecuteScalar();
                if (result != null)
                {
                    classId = Convert.ToInt32(result);
                }
                else
                {
                    MessageBox.Show("Класс не найден для ученика с ID: " + id_учащегося);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки класса ученика: {ex.Message}");
            }
            finally
            {
                database.closeConnection();
            }
        }

        private void RefreshScheduleGrid()
        {
            if (date.SelectedDate.HasValue && classId > 0)
            {
                RefreshScheduleGridWithDate(date.SelectedDate.Value);
            }
        }

        private void RefreshScheduleGridWithDate(DateTime selectedDate)
        {
            try
            {
                database.openConnection();

                DateTime startOfWeek = GetStartOfWeek(selectedDate);

                LoadDaySchedule("Понедельник", monday, startOfWeek);
                LoadDaySchedule("Вторник", tuesday, startOfWeek.AddDays(1));
                LoadDaySchedule("Среда", wednesday, startOfWeek.AddDays(2));
                LoadDaySchedule("Четверг", thursday, startOfWeek.AddDays(3));
                LoadDaySchedule("Пятница", friday, startOfWeek.AddDays(4));
                LoadDaySchedule("Суббота", saturday, startOfWeek.AddDays(5));

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки расписания: {ex.Message}");
            }
            finally
            {
                database.closeConnection();
            }
        }

        private void LoadDaySchedule(string dayOfWeek, DataGrid dataGrid, DateTime scheduleDate)
        {
            try
            {
                DataTable scheduleTable = new DataTable();

                string queryString = @"SELECT 
                    p.название as 'Предмет',
                    ISNULL(ud.Домашнее_задание, '') as 'Домашнее задание',
                    ISNULL(ud.Отметка, '') as 'Отметка'
                FROM Расписание r
                INNER JOIN Предметы p ON r.id_предмета = p.id_предмета
                LEFT JOIN учебный_день ud ON ud.id_предмета = r.id_предмета 
                    AND CAST(ud.Дата AS DATE) = @ScheduleDate
                    AND ud.id_учащегося = @StudentId
                WHERE r.день_недели = @DayOfWeek 
                AND r.id_класса = @classId 
                ORDER BY r.урок";

                SqlCommand command = new SqlCommand(queryString, database.GetConnection());
                command.Parameters.AddWithValue("@DayOfWeek", dayOfWeek);
                command.Parameters.AddWithValue("@ScheduleDate", scheduleDate.Date);
                command.Parameters.AddWithValue("@classId", classId);
                command.Parameters.AddWithValue("@StudentId", id_учащегося);

                SqlDataAdapter adapter = new SqlDataAdapter(command);
                adapter.Fill(scheduleTable);

                dataGrid.ItemsSource = scheduleTable.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки {dayOfWeek}: {ex.Message}");
            }
        }

        private DateTime GetStartOfWeek(DateTime date)
        {
            int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.AddDays(-1 * diff).Date;
        }

        private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (date.SelectedDate.HasValue)
            {
                RefreshScheduleGrid();
            }
        }

        // Добавим кнопку для принудительного обновления итоговых оценок
        private void RefreshResults_Click(object sender, RoutedEventArgs e)
        {
            LoadResults();
        }
    }
}