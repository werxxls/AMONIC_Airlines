using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace AMONIC_Airlines
{
    public partial class TrackingHistoryWindow : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";

        public TrackingHistoryWindow()
        {
            InitializeComponent();
            LoadUsers();
            LoadTrackingData();
        }

        private void LoadUsers()
        {
            try
            {
                string query = "SELECT UserId, Firstname + ' ' + Lastname as FullName FROM Users ORDER BY Lastname, Firstname";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                UserFilter.Items.Add(new ComboBoxItem
                                {
                                    Content = $"{reader["UserId"]} - {reader["FullName"]}",
                                    Tag = reader["UserId"]
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTrackingData()
        {
            try
            {
                string query = @"SELECT 
                                    t.TrackingId,
                                    t.UserId,
                                    u.Firstname + ' ' + u.Lastname as UserName,
                                    CONVERT(varchar(10), t.Date, 104) as Date,
                                    CONVERT(varchar(19), t.BeginTime, 120) as BeginTime,
                                    ISNULL(CONVERT(varchar(19), t.EndTime, 120), '-') as EndTime,
                                    ISNULL(t.TimeSpentOfSystem, 0) as TimeSpent,
                                    ISNULL(CAST(t.ReasonForLogout AS varchar(500)), 'Нормальный выход') as ReasonForLogout
                                 FROM Tracking t
                                 INNER JOIN Users u ON t.UserId = u.UserId
                                 WHERE 1=1";

                if (UserFilter.SelectedItem != null)
                {
                    ComboBoxItem item = (ComboBoxItem)UserFilter.SelectedItem;
                    if (item.Content.ToString() != "Все пользователи" && item.Tag != null)
                    {
                        query += $" AND t.UserId = {item.Tag}";
                    }
                }

                if (ReasonFilter.SelectedItem != null)
                {
                    ComboBoxItem item = (ComboBoxItem)ReasonFilter.SelectedItem;
                    string reason = item.Content.ToString();

                    if (reason != "Все причины")
                    {
                        query += $" AND (CAST(t.ReasonForLogout AS varchar(500)) LIKE '{reason}%')";
                    }
                }

                query += " ORDER BY t.Date DESC, t.BeginTime DESC";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DataTable dt = new DataTable();
                            dt.Load(reader);
                            TrackingGrid.ItemsSource = dt.DefaultView;

                            UpdateStatistics(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateStatistics(DataTable dt)
        {
            if (dt == null) return;

            TotalRecords.Text = dt.Rows.Count.ToString();

            int normalCount = 0;
            int crashCount = 0;

            foreach (DataRow row in dt.Rows)
            {
                string reason = row["ReasonForLogout"].ToString();
                if (reason == "Нормальный выход")
                    normalCount++;
                else
                    crashCount++;
            }

            NormalExits.Text = normalCount.ToString();
            CrashExits.Text = crashCount.ToString();
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded)
            {
                LoadTrackingData();
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadTrackingData();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}