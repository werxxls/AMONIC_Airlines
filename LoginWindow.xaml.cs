using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Threading;

namespace AMONIC_Airlines
{
    public partial class LoginWindow : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private int failedAttempts = 0;
        private DateTime lockoutTime;
        private DispatcherTimer lockoutTimer;

        public LoginWindow()
        {
            InitializeComponent();
            InitializeLockoutTimer();
        }

        private void InitializeLockoutTimer()
        {
            lockoutTimer = new DispatcherTimer();
            lockoutTimer.Interval = TimeSpan.FromSeconds(1);
            lockoutTimer.Tick += LockoutTimer_Tick;
        }

        private void LockoutTimer_Tick(object sender, EventArgs e)
        {
            TimeSpan remaining = lockoutTime - DateTime.Now;
            if (remaining.TotalSeconds <= 0)
            {
                lockoutTimer.Stop();
                failedAttempts = 0;
                LoginButton.IsEnabled = true;
                this.Title = "AMONIC Airlines - Вход";
            }
            else
            {
                this.Title = $"AMONIC Airlines - Вход (попробуйте через {Math.Ceiling(remaining.TotalSeconds)} сек)";
            }
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string email = EmailTextBox.Text.Trim();
            string password = PasswordTextBox.Password;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите email и пароль", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (failedAttempts >= 3)
            {
                MessageBox.Show("Слишком много неудачных попыток. Подождите 10 секунд.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string query = @"SELECT u.UserId, u.Firstname, u.Lastname, u.Active,
                                    ISNULL(r.Title, 'User') AS RoleTitle
                             FROM Users u
                             LEFT JOIN User_Role ur ON u.UserId = ur.UserId
                             LEFT JOIN Role r ON ur.RoleId = r.RoleId
                             WHERE u.Email = @Email AND u.Password = @Password";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Email", email);
                        cmd.Parameters.AddWithValue("@Password", password);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string activeValue = reader["Active"].ToString();
                                bool isActive = (activeValue == "1");

                                if (!isActive)
                                {
                                    MessageBox.Show("Ваш аккаунт заблокирован. Обратитесь к администратору.",
                                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                                    return;
                                }

                                int userId = Convert.ToInt32(reader["UserId"]);
                                string firstName = reader["Firstname"].ToString();
                                string lastName = reader["Lastname"].ToString();
                                string roleTitle = reader["RoleTitle"].ToString();

                                if (roleTitle.ToLower() == "administrator")
                                {
                                    MainMenuForAdministrator adminMenu =
                                        new MainMenuForAdministrator(userId, firstName, lastName);
                                    adminMenu.Show();
                                }
                                else
                                {
                                    MainMenuForUser userMenu =
                                        new MainMenuForUser(userId, firstName, lastName);
                                    userMenu.Show();
                                }

                                this.Close();
                            }
                            else
                            {
                                failedAttempts++;

                                if (failedAttempts >= 3)
                                {
                                    lockoutTime = DateTime.Now.AddSeconds(10);
                                    lockoutTimer.Start();
                                    LoginButton.IsEnabled = false;
                                    MessageBox.Show("Слишком много неудачных попыток. Подождите 10 секунд.",
                                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                                }
                                else
                                {
                                    MessageBox.Show($"Неверный email или пароль. Осталось попыток: {3 - failedAttempts}",
                                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}