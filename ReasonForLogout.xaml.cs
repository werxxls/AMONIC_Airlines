using System;
using System.Data.SqlClient;
using System.Windows;

namespace AMONIC_Airlines
{
    public partial class ReasonForLogout : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private int userId;
        private int trackingId;

        public ReasonForLogout(int trackingId, int userId, DateTime lastLoginTime)
        {
            InitializeComponent();
            this.userId = userId;
            this.trackingId = trackingId;

            DataLastLogout.Text = lastLoginTime.ToString("dd.MM.yyyy");
            LastLogoutTime.Text = lastLoginTime.ToString("HH:mm");
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            string reason = ReasonForLog.Text.Trim();
            if (string.IsNullOrEmpty(reason))
            {
                MessageBox.Show("Введите причину выхода", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string crashType = "";
            if (SoftwareCrash.IsChecked == true) crashType = "Программный сбой";
            else if (SystemCrash.IsChecked == true) crashType = "Системный сбой";

            string fullReason = string.IsNullOrEmpty(crashType) ? reason : $"{reason} ({crashType})";

            try
            {
                string query = @"UPDATE Tracking 
                                 SET EndTime = @EndTime, 
                                     TimeSpentOfSystem = DATEDIFF(MINUTE, BeginTime, @EndTime),
                                     ReasonForLogout = @Reason
                                 WHERE TrackingId = @TrackingId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@EndTime", DateTime.Now);
                        cmd.Parameters.AddWithValue("@Reason", fullReason);
                        cmd.Parameters.AddWithValue("@TrackingId", trackingId);
                        cmd.ExecuteNonQuery();
                    }
                }

                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}