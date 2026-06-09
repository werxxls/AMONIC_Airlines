using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;

namespace AMONIC_Airlines
{
    public partial class MainMenuForUser : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private int userId;
        private string userFirstname;
        private string userLastname;
        private int currentTrackingId;

        public MainMenuForUser(int userId, string firstname, string lastname)
        {
            InitializeComponent();
            this.userId = userId;
            this.userFirstname = firstname;
            this.userLastname = lastname;

            currentTrackingId = RecordLogin(userId);
            LoadUserInfo();
            LoadTrackingHistory();
        }

        private int RecordLogin(int userId)
        {
            try
            {
                DateTime now = DateTime.Now;
                string query = @"INSERT INTO Tracking (UserId, BeginTime, EndTime, TimeSpentOfSystem, Date) 
                                OUTPUT INSERTED.TrackingId
                                VALUES (@UserId, @BeginTime, NULL, 0, @Date)";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@BeginTime", now);
                        cmd.Parameters.AddWithValue("@Date", now.Date);
                        object result = cmd.ExecuteScalar();
                        return result != null ? Convert.ToInt32(result) : -1;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка записи входа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return -1;
            }
        }

        private void LoadUserInfo()
        {
            WelcomeUser.Text = $"Добро пожаловать, {userFirstname} {userLastname}!";

            try
            {
                string timeQuery = @"SELECT ISNULL(SUM(ISNULL(TimeSpentOfSystem, 0)), 0) as TotalTime
                                     FROM Tracking WHERE UserId = @UserId AND Date >= DATEADD(DAY, -30, GETDATE()) AND EndTime IS NOT NULL";

                string crashQuery = @"SELECT COUNT(*) as CrashCount FROM Tracking 
                                      WHERE UserId = @UserId AND ReasonForLogout IS NOT NULL 
                                      AND CAST(ReasonForLogout AS VARCHAR(500)) <> 'Нормальный выход'
                                      AND CAST(ReasonForLogout AS VARCHAR(500)) <> ''
                                      AND Date >= DATEADD(DAY, -30, GETDATE())";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand timeCmd = new SqlCommand(timeQuery, conn))
                    {
                        timeCmd.Parameters.AddWithValue("@UserId", userId);
                        int totalMinutes = Convert.ToInt32(timeCmd.ExecuteScalar());
                        int hours = totalMinutes / 60;
                        int minutes = totalMinutes % 60;
                        TimeSpent.Text = $"{hours:D2}:{minutes:D2}:00";
                    }

                    using (SqlCommand crashCmd = new SqlCommand(crashQuery, conn))
                    {
                        crashCmd.Parameters.AddWithValue("@UserId", userId);
                        int crashCount = Convert.ToInt32(crashCmd.ExecuteScalar());
                        CrashCount.Text = crashCount.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки информации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTrackingHistory()
        {
            try
            {
                string query = @"SELECT CONVERT(varchar(10), Date, 104) as Date,
                                        CONVERT(varchar(19), BeginTime, 120) as LoginTime,
                                        CASE WHEN TrackingId = @CurrentTrackingId THEN 'Активна'
                                        ELSE ISNULL(CONVERT(varchar(19), EndTime, 120), '-') END as LogoutTime,
                                        ISNULL(TimeSpentOfSystem, 0) as TimeSpent,
                                        ISNULL(NULLIF(CAST(ReasonForLogout AS VARCHAR(500)), ''), 'Нормальный выход') as ExitReason
                                 FROM Tracking WHERE UserId = @UserId ORDER BY Date DESC, BeginTime DESC";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@CurrentTrackingId", currentTrackingId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DataTable dt = new DataTable();
                            dt.Load(reader);
                            UserGrid.ItemsSource = dt.DefaultView;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки истории: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchFlightsButton_Click(object sender, RoutedEventArgs e)
        {
            SearchForFlights searchWindow = new SearchForFlights(userId);
            searchWindow.Owner = this;
            searchWindow.Show();
        }

        private void MyTicketsButton_Click(object sender, RoutedEventArgs e)
        {
            MyTicketsWindow ticketsWindow = new MyTicketsWindow(userId);
            ticketsWindow.Owner = this;
            ticketsWindow.ShowDialog();
        }

        private void PurchaseServicesButton_Click(object sender, RoutedEventArgs e)
        {
            PurchaseAmentities servicesWindow = new PurchaseAmentities(userId);
            servicesWindow.Owner = this;
            servicesWindow.ShowDialog();
        }

        private void SurveyButton_Click(object sender, RoutedEventArgs e)
        {
            SurveyWindow surveyWindow = new SurveyWindow(userId);
            surveyWindow.Owner = this;
            surveyWindow.ShowDialog();
        }

        private void LogoutReasonButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentTrackingId == -1)
            {
                MessageBox.Show("Не найдена активная сессия", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            ReasonForLogout logoutWindow = new ReasonForLogout(currentTrackingId, userId, DateTime.Now);
            logoutWindow.Owner = this;
            if (logoutWindow.ShowDialog() == true)
            {
                LoginWindow loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            RecordLogout(currentTrackingId, "Нормальный выход");
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }

        private void RecordLogout(int trackingId, string reason)
        {
            try
            {
                DateTime now = DateTime.Now;
                string query = @"UPDATE Tracking SET EndTime = @EndTime, 
                                    TimeSpentOfSystem = DATEDIFF(MINUTE, BeginTime, @EndTime),
                                    ReasonForLogout = @Reason WHERE TrackingId = @TrackingId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@TrackingId", trackingId);
                        cmd.Parameters.AddWithValue("@EndTime", now);
                        cmd.Parameters.AddWithValue("@Reason", reason);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка записи выхода: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}