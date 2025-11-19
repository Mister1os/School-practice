using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace dnevnik
{
    public partial class MainWindow : Window
    {
        Class1 database = new Class1();
        private bool darkMode = false;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            // Проверка на пустые поля или значения по умолчанию
            if (string.IsNullOrEmpty(username.Text) || username.Text == "Логин" ||
                string.IsNullOrEmpty(password.Text) || password.Text == "Пароль")
            {
                MessageBox.Show("Введите логин и пароль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return; // Добавлен return чтобы не продолжать выполнение
            }

            try
            {
                database.openConnection();
                string query = "SELECT id_учащегося FROM Авторизация WHERE Логин=@login AND Пароль=@password";
                SqlCommand cmd = new SqlCommand(query, database.GetConnection());
                string query1 = "SELECT id_учителя FROM Авторизация WHERE Логин=@login AND Пароль=@password";
                SqlCommand cmd1 = new SqlCommand(query1, database.GetConnection());
                cmd.Parameters.AddWithValue("@login", username.Text);
                cmd.Parameters.AddWithValue("@password", password.Text);
                cmd1.Parameters.AddWithValue("@login", username.Text);
                cmd1.Parameters.AddWithValue("@password", password.Text);

                object result = cmd.ExecuteScalar();
                object result1 = cmd1.ExecuteScalar();

                if (result != null || result1 != null)
                {
                    string userId = result.ToString();
                    string teacherId = result1.ToString();

                    // Проверяем, является ли пользователь учеником или администратором
                    if (!string.IsNullOrEmpty(userId))
                    {
                        // Если есть id_учащегося - открываем окно ученика
                        Window1 studentForm = new Window1(userId);
                        studentForm.Show();
                        this.Hide();
                    }
                    else
                    {
                        // Если id_учащегося нет или пустой - открываем окно администратора
                        Window2 adminForm = new Window2(teacherId);
                        adminForm.Show();
                        this.Hide();
                    }
                }
                else
                {
                    MessageBox.Show("Неверный логин или пароль!", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                database.closeConnection();
            }
        }

        // Дополнительные методы для улучшения UX
        private void username_GotFocus(object sender, RoutedEventArgs e)
        {
            if (username.Text == "Логин")
            {
                username.Text = "";
                username.Foreground = Brushes.Black;
            }
        }

        private void username_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(username.Text))
            {
                username.Text = "Логин";
                username.Foreground = Brushes.Gray;
            }
        }

        private void password_GotFocus(object sender, RoutedEventArgs e)
        {
            if (password.Text == "Пароль")
            {
                password.Text = "";
                password.Foreground = Brushes.Black;
            }
        }

        private void password_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(password.Text))
            {
                password.Text = "Пороль";
                password.Foreground = Brushes.Gray;
            }
        }

        // Обработка нажатия Enter в поле пароля
        private void password_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                Button_Click(sender, e);
            }
        }
    }
}