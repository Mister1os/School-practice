using System;
using System.Collections.ObjectModel;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace dnevnik
{
    public partial class Window2 : Window
    {
        private bool isMenuOpen = false;
        int id_учителя;
        private bool darkMode = false;
        Class1 database = new Class1();
        private bool isInitialized = false;
        private int selectedClassId = 0;
        private int selectedStudentId = 0;
        private int selectedSubjectId = 0;
        private string currentFilterColumn = "";
        private bool filterAscending = true;

        // Свойство для отсортированных классов
        public ObservableCollection<ClassItem> SortedClasses { get; set; }

        // Переменные для хранения информации о выбранном ученике
        private string selectedStudentFIO = "";
        private string selectedStudentClass = "";

        // Переменная для отслеживания состояния фильтрации оценок
        private bool showOnlyGradesWithMarks = false;

        public Window2()
        {
            InitializeComponent();
            SortedClasses = new ObservableCollection<ClassItem>();
        }

        public Window2(string id)
        {
            InitializeComponent();
            SortedClasses = new ObservableCollection<ClassItem>();

            if (!string.IsNullOrEmpty(id) && int.TryParse(id, out int teacherId))
            {
                id_учителя = teacherId;
                CheckTeacherSubjects();
                LoadData();
                isInitialized = true;
            }
            else
            {
                MessageBox.Show("Неверный ID учителя");
            }
        }

        public void InitializeWithTeacherId(string id)
        {
            if (!isInitialized && !string.IsNullOrEmpty(id) && int.TryParse(id, out int teacherId))
            {
                id_учителя = teacherId;
                CheckTeacherSubjects();
                LoadData();
                isInitialized = true;
            }
        }

        public class ClassItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string DisplayName => Name;
        }

        // Метод для обновления заголовка над DataGrid
        private void UpdateStudentInfoHeader()
        {
            if (!string.IsNullOrEmpty(selectedStudentFIO) && !string.IsNullOrEmpty(selectedStudentClass))
            {
                studentInfoTextBlock.Text = $"Ученик: {selectedStudentFIO} | Класс: {selectedStudentClass}";
                studentInfoTextBlock.Visibility = Visibility.Visible;

                // Обновляем текст кнопки фильтрации
                UpdateFilterButtonText();
                filterButton.Visibility = Visibility.Visible;
            }
            else
            {
                studentInfoTextBlock.Text = "Выберите ученика для просмотра оценок";
                studentInfoTextBlock.Visibility = Visibility.Visible;
                filterButton.Visibility = Visibility.Collapsed;
            }
        }

        // Метод для обновления текста кнопки фильтрации
        private void UpdateFilterButtonText()
        {
            if (showOnlyGradesWithMarks)
            {
                filterButton.Content = "Показать все оценки";
                filterButton.ToolTip = "Нажмите чтобы показать все записи (включая пустые оценки)";
            }
            else
            {
                filterButton.Content = "Показать только с оценками";
                filterButton.ToolTip = "Нажмите чтобы показать только записи с выставленными оценками";
            }
        }

        private void CheckTeacherSubjects()
        {
            try
            {
                database.openConnection();

                string getFIOQuery = @"SELECT Фамилия, Имя, Отчество 
                      FROM Учителя 
                      WHERE id_учителя = @TeacherId";

                SqlCommand fioCommand = new SqlCommand(getFIOQuery, database.GetConnection());
                fioCommand.Parameters.AddWithValue("@TeacherId", id_учителя);

                SqlDataReader fioReader = fioCommand.ExecuteReader();
                string фамилия = "", имя = "", отчество = "";

                if (fioReader.Read())
                {
                    фамилия = fioReader["Фамилия"]?.ToString() ?? "";
                    имя = fioReader["Имя"]?.ToString() ?? "";
                    отчество = fioReader["Отчество"]?.ToString() ?? "";
                }
                fioReader.Close();

                if (string.IsNullOrEmpty(фамилия) || string.IsNullOrEmpty(имя))
                {
                    MessageBox.Show("Данные учителя не найдены.");
                    return;
                }

                string query = @"SELECT COUNT(DISTINCT id_предмета) as subject_count 
                FROM Учителя 
                WHERE Фамилия = @Фамилия 
                AND Имя = @Имя 
                AND Отчество = @Отчество";

                SqlCommand command = new SqlCommand(query, database.GetConnection());
                command.Parameters.AddWithValue("@Фамилия", фамилия);
                command.Parameters.AddWithValue("@Имя", имя);
                command.Parameters.AddWithValue("@Отчество", отчество);

                var result = command.ExecuteScalar();
                int subjectCount = result != null ? Convert.ToInt32(result) : 0;

                if (subjectCount >= 2)
                {
                    LoadTeacherSubjects();
                }
                else if (subjectCount == 1)
                {
                    LoadSingleSubjectData();
                }
                else
                {
                    MessageBox.Show("У вас нет назначенных предметов для преподавания.");
                    lessons.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка проверки предметов учителя: {ex.Message}");
            }
            finally
            {
                database.closeConnection();
            }
        }

        private void LoadTeacherSubjects()
        {
            try
            {
                database.openConnection();

                string getFIOQuery = @"SELECT Фамилия, Имя, Отчество 
                              FROM Учителя 
                              WHERE id_учителя = @TeacherId";

                SqlCommand fioCommand = new SqlCommand(getFIOQuery, database.GetConnection());
                fioCommand.Parameters.AddWithValue("@TeacherId", id_учителя);

                SqlDataReader fioReader = fioCommand.ExecuteReader();
                string фамилия = "", имя = "", отчество = "";

                if (fioReader.Read())
                {
                    фамилия = fioReader["Фамилия"]?.ToString() ?? "";
                    имя = fioReader["Имя"]?.ToString() ?? "";
                    отчество = fioReader["Отчество"]?.ToString() ?? "";
                }
                fioReader.Close();

                if (string.IsNullOrEmpty(фамилия) || string.IsNullOrEmpty(имя))
                {
                    MessageBox.Show("Данные учителя не найдены.");
                    return;
                }

                string query = @"SELECT p.id_предмета, p.название 
                        FROM Учителя u
                        INNER JOIN Предметы p ON u.id_предмета = p.id_предмета
                        WHERE u.Фамилия = @Фамилия 
                        AND u.Имя = @Имя 
                        AND u.Отчество = @Отчество";

                SqlCommand command = new SqlCommand(query, database.GetConnection());
                command.Parameters.AddWithValue("@Фамилия", фамилия);
                command.Parameters.AddWithValue("@Имя", имя);
                command.Parameters.AddWithValue("@Отчество", отчество);

                SqlDataAdapter adapter = new SqlDataAdapter(command);
                DataTable subjectsTable = new DataTable();
                adapter.Fill(subjectsTable);

                lessons.ItemsSource = subjectsTable.DefaultView;
                lessons.DisplayMemberPath = "название";
                lessons.SelectedValuePath = "id_предмета";

                if (subjectsTable.Rows.Count > 0)
                {
                    lessons.SelectedIndex = 0;
                    if (lessons.SelectedValue != null && lessons.SelectedValue != DBNull.Value)
                    {
                        selectedSubjectId = Convert.ToInt32(lessons.SelectedValue);
                    }
                }
                else
                {
                    selectedSubjectId = 0;
                    MessageBox.Show("У вас нет назначенных предметов.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки предметов: {ex.Message}");
            }
            finally
            {
                database.closeConnection();
            }
        }

        private void LoadSingleSubjectData()
        {
            try
            {
                database.openConnection();

                string getFIOQuery = @"SELECT Фамилия, Имя, Отчество 
                      FROM Учителя 
                      WHERE id_учителя = @TeacherId";

                SqlCommand fioCommand = new SqlCommand(getFIOQuery, database.GetConnection());
                fioCommand.Parameters.AddWithValue("@TeacherId", id_учителя);

                SqlDataReader fioReader = fioCommand.ExecuteReader();
                string фамилия = "", имя = "", отчество = "";

                if (fioReader.Read())
                {
                    фамилия = fioReader["Фамилия"]?.ToString() ?? "";
                    имя = fioReader["Имя"]?.ToString() ?? "";
                    отчество = fioReader["Отчество"]?.ToString() ?? "";
                }
                fioReader.Close();

                if (string.IsNullOrEmpty(фамилия) || string.IsNullOrEmpty(имя))
                {
                    MessageBox.Show("Данные учителя не найдены.");
                    return;
                }

                string query = @"SELECT p.id_предмета, p.название 
                FROM Учителя u
                INNER JOIN Предметы p ON u.id_предмета = p.id_предмета
                WHERE u.Фамилия = @Фамилия 
                AND u.Имя = @Имя 
                AND u.Отчество = @Отчество";

                SqlCommand command = new SqlCommand(query, database.GetConnection());
                command.Parameters.AddWithValue("@Фамилия", фамилия);
                command.Parameters.AddWithValue("@Имя", имя);
                command.Parameters.AddWithValue("@Отчество", отчество);

                SqlDataReader reader = command.ExecuteReader();
                if (reader.Read())
                {
                    int subjectId = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                    string subjectName = reader.IsDBNull(1) ? "" : reader.GetString(1);

                    if (subjectId > 0 && !string.IsNullOrEmpty(subjectName))
                    {
                        DataTable singleSubjectTable = new DataTable();
                        singleSubjectTable.Columns.Add("id_предмета", typeof(int));
                        singleSubjectTable.Columns.Add("название", typeof(string));
                        singleSubjectTable.Rows.Add(subjectId, subjectName);

                        lessons.ItemsSource = singleSubjectTable.DefaultView;
                        lessons.DisplayMemberPath = "название";
                        lessons.SelectedValuePath = "id_предмета";

                        if (singleSubjectTable.Rows.Count > 0)
                        {
                            lessons.SelectedIndex = 0;
                            selectedSubjectId = subjectId;
                        }
                        else
                        {
                            selectedSubjectId = 0;
                        }

                        // Блокируем выбор для одного предмета
                        lessons.IsEnabled = false;
                        lessons.Background = System.Windows.Media.Brushes.LightGray;
                    }
                    else
                    {
                        selectedSubjectId = 0;
                        MessageBox.Show("Данные предмета недействительны.");
                    }
                }
                else
                {
                    selectedSubjectId = 0;
                    MessageBox.Show("Предмет не найден для данного учителя.");
                }
                reader.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных по предмету: {ex.Message}");
            }
            finally
            {
                database.closeConnection();
            }
        }

        private void LoadData()
        {
            LoadClasses();
        }

        private void LoadClasses()
        {
            try
            {
                database.openConnection();

                string query = @"SELECT DISTINCT k.id_класса, k.Название 
                        FROM Класс k";

                SqlCommand command = new SqlCommand(query, database.GetConnection());

                SqlDataAdapter adapter = new SqlDataAdapter(command);
                DataTable classesTable = new DataTable();
                adapter.Fill(classesTable);

                var classList = new System.Collections.Generic.List<ClassItem>();

                foreach (DataRow row in classesTable.Rows)
                {
                    if (row["id_класса"] != DBNull.Value && row["Название"] != DBNull.Value)
                    {
                        classList.Add(new ClassItem
                        {
                            Id = Convert.ToInt32(row["id_класса"]),
                            Name = row["Название"]?.ToString() ?? ""
                        });
                    }
                }

                var sortedClasses = classList.OrderBy(c => {
                    if (string.IsNullOrEmpty(c.Name)) return 0;
                    string numbers = new string(c.Name.TakeWhile(char.IsDigit).ToArray());
                    return int.TryParse(numbers, out int num) ? num : 0;
                }).ThenBy(c => {
                    if (string.IsNullOrEmpty(c.Name)) return "";
                    string letters = new string(c.Name.SkipWhile(char.IsDigit).ToArray());
                    return letters;
                }).ToList();

                SortedClasses.Clear();
                foreach (var classItem in sortedClasses)
                {
                    SortedClasses.Add(classItem);
                }

                _class.ItemsSource = SortedClasses;
                _class.DisplayMemberPath = "DisplayName";
                _class.SelectedValuePath = "Id";

                if (SortedClasses.Count > 0)
                {
                    _class.SelectedIndex = 0;
                }
                else
                {
                    selectedClassId = 0;
                    MessageBox.Show("Нет доступных классов для отображения.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки классов: {ex.Message}");
            }
            finally
            {
                database.closeConnection();
            }
        }

        private void LoadPupils(int classId)
        {
            try
            {
                if (classId <= 0)
                {
                    MessageBox.Show("Неверный ID класса");
                    return;
                }

                database.openConnection();

                string query = @"SELECT id_учащегося, Фамилия, Имя, Отчество 
                                FROM Учащиеся 
                                WHERE id_класса = @ClassId
                                ORDER BY Фамилия, Имя";

                SqlCommand command = new SqlCommand(query, database.GetConnection());
                command.Parameters.AddWithValue("@ClassId", classId);

                SqlDataAdapter adapter = new SqlDataAdapter(command);
                DataTable pupilsTable = new DataTable();
                adapter.Fill(pupilsTable);

                // Заполняем DataGrid учениками (скрываем ID)
                studentsDataGrid.ItemsSource = pupilsTable.DefaultView;

                // Сохраняем выбранный класс
                selectedClassId = classId;

                // Сбрасываем информацию об ученике при смене класса
                selectedStudentFIO = "";
                selectedStudentClass = "";
                UpdateStudentInfoHeader();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки учеников: {ex.Message}");
            }
            finally
            {
                database.closeConnection();
            }
        }

        // Метод для получения названия класса по ID
        private string GetClassNameById(int classId)
        {
            try
            {
                database.openConnection();
                string query = @"SELECT Название FROM Класс WHERE id_класса = @ClassId";
                SqlCommand command = new SqlCommand(query, database.GetConnection());
                command.Parameters.AddWithValue("@ClassId", classId);

                var result = command.ExecuteScalar();
                return result?.ToString() ?? "";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения названия класса: {ex.Message}");
                return "";
            }
            finally
            {
                database.closeConnection();
            }
        }

        private void LoadStudentGrades(int studentId, int subjectId)
        {
            try
            {
                if (studentId <= 0 || subjectId <= 0)
                {
                    return;
                }

                database.openConnection();

                // Используем алиасы в SQL-запросе для правильного отображения названий столбцов
                string query = @"SELECT Дата, Отметка, Домашнее_задание as [Домашнее задание]
                        FROM учебный_день 
                        WHERE id_учащегося = @StudentId 
                        AND id_предмета = @SubjectId
                        ORDER BY Дата";

                SqlCommand command = new SqlCommand(query, database.GetConnection());
                command.Parameters.AddWithValue("@StudentId", studentId);
                command.Parameters.AddWithValue("@SubjectId", subjectId);

                SqlDataAdapter adapter = new SqlDataAdapter(command);
                DataTable gradesTable = new DataTable();
                adapter.Fill(gradesTable);

                // Заполняем основной DataGrid оценками
                marks.ItemsSource = gradesTable.DefaultView;

                // Настраиваем форматирование даты после установки ItemsSource
                ConfigureDateColumnFormat();

                // Сбрасываем все фильтры при загрузке новых данных
                showOnlyGradesWithMarks = false;
                currentFilterColumn = "";
                filterAscending = true;

                // Обновляем текст кнопки фильтрации
                UpdateFilterButtonText();

                // Сохраняем выбранного ученика
                selectedStudentId = studentId;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки оценок: {ex.Message}");
            }
            finally
            {
                database.closeConnection();
            }
        }

        // Метод для настройки форматирования столбца даты
        private void ConfigureDateColumnFormat()
        {
            if (marks.Columns.Count > 0)
            {
                foreach (DataGridColumn column in marks.Columns)
                {
                    if (column is DataGridTextColumn textColumn && textColumn.Header?.ToString() == "Дата")
                    {
                        // Устанавливаем форматирование даты
                        textColumn.Binding = new System.Windows.Data.Binding("Дата")
                        {
                            StringFormat = "dd.MM.yyyy"
                        };
                    }
                }
            }
        }

        // Обработчик автоматического создания столбцов DataGrid
        private void Marks_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            // Меняем заголовки столбцов при их автоматическом создании
            if (e.PropertyName == "Домашнее_задание")
            {
                e.Column.Header = "Домашнее задание";
            }

            // Форматируем столбец даты
            if (e.PropertyName == "Дата" && e.Column is DataGridTextColumn dateColumn)
            {
                dateColumn.Binding = new System.Windows.Data.Binding("Дата")
                {
                    StringFormat = "dd.MM.yyyy"
                };
            }
        }

        // Обработчик нажатия на заголовок столбца
        private void DataGridColumnHeader_Click(object sender, RoutedEventArgs e)
        {
            if (sender is DataGridColumnHeader header && header.Column?.Header != null)
            {
                string columnName = header.Column.Header.ToString();

                if (columnName == currentFilterColumn)
                {
                    // Если нажали на тот же столбец - меняем направление сортировки
                    filterAscending = !filterAscending;
                }
                else
                {
                    // Если нажали на другой столбец - сбрасываем направление
                    currentFilterColumn = columnName;
                    filterAscending = true;
                }

                ApplyColumnFilter();
            }
        }

        // Обработчик кнопки фильтрации
        private void FilterButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleGradesFilter();
        }

        // Метод для переключения фильтрации оценок
        private void ToggleGradesFilter()
        {
            showOnlyGradesWithMarks = !showOnlyGradesWithMarks;
            ApplyGradesFilter();
            UpdateFilterButtonText();

            // Показываем подсказку о текущем состоянии фильтра
            string filterMessage = showOnlyGradesWithMarks ?
                "Показаны только строки с оценками" :
                "Показаны все строки";

            // Можно убрать MessageBox если он мешает, оставил для демонстрации
            // MessageBox.Show(filterMessage, "Фильтр оценок", 
            //     MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // Метод применения фильтрации оценок
        private void ApplyGradesFilter()
        {
            if (marks.ItemsSource is DataView dataView)
            {
                if (showOnlyGradesWithMarks)
                {
                    // Фильтруем: показываем только строки с оценками (не пустые и не NULL)
                    dataView.RowFilter = "Отметка IS NOT NULL AND Отметка <> ''";
                }
                else
                {
                    // Сбрасываем фильтр - показываем все строки
                    dataView.RowFilter = "";
                }
            }
        }

        private void ApplyColumnFilter()
        {
            if (marks.ItemsSource is DataView dataView && dataView.Table != null)
            {
                string sortDirection = filterAscending ? "ASC" : "DESC";

                switch (currentFilterColumn)
                {
                    case "Дата":
                        if (dataView.Table.Columns.Contains("Дата"))
                            dataView.Sort = $"Дата {sortDirection}";
                        break;
                    case "Отметка":
                        if (dataView.Table.Columns.Contains("Отметка"))
                            dataView.Sort = $"Отметка {sortDirection}";
                        break;
                    case "Домашнее задание":
                        // Для сортировки используем оригинальное имя столбца из БД
                        if (dataView.Table.Columns.Contains("Домашнее задание"))
                            dataView.Sort = $"[Домашнее задание] {sortDirection}";
                        break;
                    default:
                        if (dataView.Table.Columns.Contains("Дата"))
                            dataView.Sort = $"Дата {sortDirection}";
                        break;
                }

                // После применения сортировки сохраняем фильтрацию по оценкам
                if (showOnlyGradesWithMarks)
                {
                    ApplyGradesFilter();
                }
            }
        }

        // Обработчик выбора строки в DataGrid
        private void marks_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (marks.SelectedItem is DataRowView selectedRow)
            {
                // Заполняем TextBox выбранными данными
                DateTime dateValue = (DateTime)selectedRow["Дата"];
                editDate.Text = dateValue.ToString("dd.MM.yyyy"); // Форматируем только дату без времени
                editGrade.Text = selectedRow["Отметка"]?.ToString() ?? "";
                editHomework.Text = selectedRow["Домашнее задание"]?.ToString() ?? "";
            }
        }

        // Обработчик кнопки обновления
        private void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            if (marks.SelectedItem is DataRowView selectedRow && selectedStudentId > 0 && selectedSubjectId > 0)
            {
                try
                {
                    DateTime date = ((DateTime)selectedRow["Дата"]).Date; // Берем только дату без времени
                    string newGrade = editGrade.Text.Trim();
                    string newHomework = editHomework.Text.Trim();

                    // Проверяем валидность оценки
                    if (!string.IsNullOrEmpty(newGrade) && !IsValidGrade(newGrade))
                    {
                        MessageBox.Show("Оценка должна быть от 1 до 10 или 'Н'", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    database.openConnection();

                    // Проверяем существование записи
                    string checkQuery = @"SELECT COUNT(*) FROM учебный_день 
                                        WHERE id_учащегося = @StudentId 
                                        AND id_предмета = @SubjectId 
                                        AND CAST(Дата AS DATE) = @Date";

                    SqlCommand checkCmd = new SqlCommand(checkQuery, database.GetConnection());
                    checkCmd.Parameters.AddWithValue("@StudentId", selectedStudentId);
                    checkCmd.Parameters.AddWithValue("@SubjectId", selectedSubjectId);
                    checkCmd.Parameters.AddWithValue("@Date", date);

                    int recordCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (recordCount > 0)
                    {
                        // Обновляем существующую запись
                        string updateQuery = @"UPDATE учебный_день 
                                             SET Отметка = @Grade, Домашнее_задание = @Homework 
                                             WHERE id_учащегося = @StudentId 
                                             AND id_предмета = @SubjectId 
                                             AND CAST(Дата AS DATE) = @Date";

                        SqlCommand updateCmd = new SqlCommand(updateQuery, database.GetConnection());
                        updateCmd.Parameters.AddWithValue("@Grade", string.IsNullOrEmpty(newGrade) ? DBNull.Value : (object)newGrade);
                        updateCmd.Parameters.AddWithValue("@Homework", string.IsNullOrEmpty(newHomework) ? DBNull.Value : (object)newHomework);
                        updateCmd.Parameters.AddWithValue("@StudentId", selectedStudentId);
                        updateCmd.Parameters.AddWithValue("@SubjectId", selectedSubjectId);
                        updateCmd.Parameters.AddWithValue("@Date", date);

                        int result = updateCmd.ExecuteNonQuery();

                        if (result > 0)
                        {
                            // Обновляем отображение
                            LoadStudentGrades(selectedStudentId, selectedSubjectId);
                            MessageBox.Show("Данные успешно обновлены!", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                    else
                    {
                        // Создаем новую запись
                        string insertQuery = @"INSERT INTO учебный_день 
                                             (id_учащегося, id_предмета, Дата, Отметка, Домашнее_задание) 
                                             VALUES (@StudentId, @SubjectId, @Date, @Grade, @Homework)";

                        SqlCommand insertCmd = new SqlCommand(insertQuery, database.GetConnection());
                        insertCmd.Parameters.AddWithValue("@StudentId", selectedStudentId);
                        insertCmd.Parameters.AddWithValue("@SubjectId", selectedSubjectId);
                        insertCmd.Parameters.AddWithValue("@Date", date);
                        insertCmd.Parameters.AddWithValue("@Grade", string.IsNullOrEmpty(newGrade) ? DBNull.Value : (object)newGrade);
                        insertCmd.Parameters.AddWithValue("@Homework", string.IsNullOrEmpty(newHomework) ? DBNull.Value : (object)newHomework);

                        int result = insertCmd.ExecuteNonQuery();

                        if (result > 0)
                        {
                            // Обновляем отображение
                            LoadStudentGrades(selectedStudentId, selectedSubjectId);
                            MessageBox.Show("Новая запись успешно создана!", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при обновлении данных: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    database.closeConnection();
                }
            }
            else
            {
                MessageBox.Show("Выберите запись для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Проверка валидности оценки для 10-балльной системы
        private bool IsValidGrade(string grade)
        {
            // Пустая строка допустима (удаление оценки)
            if (string.IsNullOrEmpty(grade))
                return true;

            // Убираем пробелы и приводим к верхнему регистру
            grade = grade.Trim().ToUpper();

            // "Н" - отметка об отсутствии
            if (grade == "Н" || grade == "Н")
                return true;

            // Пытаемся распарсить как число
            if (int.TryParse(grade, out int numericGrade))
            {
                // Проверяем что число в диапазоне 1-10
                return numericGrade >= 1 && numericGrade <= 10;
            }

            // Если не число и не "Н" - невалидная оценка
            return false;
        }

        // Добавление новой строки с текущей датой
        private void AddNewRow_Click(object sender, RoutedEventArgs e)
        {
            if (selectedStudentId <= 0 || selectedSubjectId <= 0)
            {
                MessageBox.Show("Сначала выберите ученика и предмет");
                return;
            }

            try
            {
                // Создаем новую строку с текущей датой
                DataTable currentTable = ((DataView)marks.ItemsSource).Table;
                DataRow newRow = currentTable.NewRow();
                newRow["Дата"] = DateTime.Today.Date; // Только дата без времени
                newRow["Отметка"] = DBNull.Value;
                newRow["Домашнее задание"] = DBNull.Value;

                currentTable.Rows.Add(newRow);

                // Обновляем DataGrid
                marks.ItemsSource = currentTable.DefaultView;

                MessageBox.Show("Добавлена новая строка с текущей датой. Заполните данные и нажмите Enter для сохранения.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении строки: {ex.Message}");
            }
        }

        // Удаление выбранной строки
        private void DeleteRow_Click(object sender, RoutedEventArgs e)
        {
            if (marks.SelectedItem == null)
            {
                MessageBox.Show("Выберите строку для удаления");
                return;
            }

            try
            {
                var row = marks.SelectedItem as DataRowView;
                DateTime date = ((DateTime)row["Дата"]).Date; // Берем только дату без времени

                database.openConnection();

                string deleteQuery = @"DELETE FROM учебный_день 
                                     WHERE id_учащегося = @StudentId 
                                     AND id_предмета = @SubjectId 
                                     AND CAST(Дата AS DATE) = @Date";

                SqlCommand deleteCmd = new SqlCommand(deleteQuery, database.GetConnection());
                deleteCmd.Parameters.AddWithValue("@StudentId", selectedStudentId);
                deleteCmd.Parameters.AddWithValue("@SubjectId", selectedSubjectId);
                deleteCmd.Parameters.AddWithValue("@Date", date);

                int result = deleteCmd.ExecuteNonQuery();

                if (result > 0)
                {
                    // Обновляем отображение
                    LoadStudentGrades(selectedStudentId, selectedSubjectId);
                    MessageBox.Show("Запись успешно удалена!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении записи: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                database.closeConnection();
            }
        }

        // Сброс фильтра по двойному клику
        private void marks_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            ResetFilter();
        }

        private void ResetFilter()
        {
            currentFilterColumn = "";
            filterAscending = true;
            showOnlyGradesWithMarks = false;

            if (marks.ItemsSource is DataView dataView)
            {
                dataView.RowFilter = "";
                if (dataView.Table.Columns.Contains("Дата"))
                {
                    dataView.Sort = "Дата ASC";
                }
            }

            // Обновляем текст кнопки фильтрации
            UpdateFilterButtonText();
        }

        private void ShowButton_Click(object sender, RoutedEventArgs e)
        {
            if (!isMenuOpen)
            {
                sidebar.Visibility = Visibility.Visible;
                overlay.Visibility = Visibility.Visible;

                Storyboard slideIn = (Storyboard)FindResource("SlideInMenu");
                Storyboard fadeIn = (Storyboard)FindResource("FadeInOverlay");

                slideIn.Begin(sidebar);
                fadeIn.Begin(overlay);

                isMenuOpen = true;
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            if (isMenuOpen)
            {
                Storyboard slideOut = (Storyboard)FindResource("SlideOutMenu");
                Storyboard fadeOut = (Storyboard)FindResource("FadeOutOverlay");

                slideOut.Completed += (s, args) =>
                {
                    sidebar.Visibility = Visibility.Collapsed;
                };

                fadeOut.Completed += (s, args) =>
                {
                    overlay.Visibility = Visibility.Collapsed;
                };

                slideOut.Begin(sidebar);
                fadeOut.Begin(overlay);

                isMenuOpen = false;
            }
        }

        private void Overlay_MouseDown(object sender, MouseButtonEventArgs e)
        {
            CloseButton_Click(null, null);
        }

        private void lessons_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lessons.SelectedValue != null && isInitialized && lessons.SelectedValue != DBNull.Value)
            {
                selectedSubjectId = Convert.ToInt32(lessons.SelectedValue);

                // Если выбран ученик, обновляем оценки
                if (selectedStudentId > 0 && selectedSubjectId > 0)
                {
                    LoadStudentGrades(selectedStudentId, selectedSubjectId);
                }
            }
            else
            {
                selectedSubjectId = 0;
            }
        }

        private void _class_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_class.SelectedValue != null && isInitialized && _class.SelectedValue is int classIdValue)
            {
                selectedClassId = classIdValue;
                LoadPupils(selectedClassId);
            }
            else
            {
                selectedClassId = 0;
            }
        }

        private void studentsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (studentsDataGrid.SelectedItem is DataRowView row && row.Row != null && selectedSubjectId > 0)
            {
                if (row.Row.Table.Columns.Contains("id_учащегося") && row["id_учащегося"] != DBNull.Value)
                {
                    int studentId = Convert.ToInt32(row["id_учащегося"]);

                    string фамилия = row["Фамилия"]?.ToString() ?? "";
                    string имя = row["Имя"]?.ToString() ?? "";
                    string отчество = row["Отчество"]?.ToString() ?? "";

                    selectedStudentFIO = $"{фамилия} {имя} {отчество}".Trim();

                    selectedStudentClass = GetClassNameById(selectedClassId);

                    UpdateStudentInfoHeader();

                    LoadStudentGrades(studentId, selectedSubjectId);
                }
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            database?.closeConnection();
            base.OnClosed(e);
        }
    }
}