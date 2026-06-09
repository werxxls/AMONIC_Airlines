using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AMONIC_Airlines
{
    public partial class MainMenuForAdministrator : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private DataTable usersTable;
        private int selectedUserId = -1;
        private int currentUserId;

        public MainMenuForAdministrator(int userId, string firstname, string lastname)
        {
            InitializeComponent();
            currentUserId = userId;
            LoadUsers();
            LoadOfficeFilter();
        }

        private void LoadUsers()
        {
            try
            {
                string query = @"SELECT u.UserId, u.Firstname, u.Lastname, u.Email, u.Bdate, u.Active,
                                        ISNULL(o.Title, 'Главный офис') AS Office,
                                        ISNULL(r.Title, 'User') AS Role
                                 FROM Users u
                                 LEFT JOIN User_Role ur ON u.UserId = ur.UserId
                                 LEFT JOIN Role r ON ur.RoleId = r.RoleId
                                 LEFT JOIN User_Office uo ON u.UserId = uo.UserId
                                 LEFT JOIN Office o ON uo.OfficeId = o.OfficeId
                                 ORDER BY u.Lastname, u.Firstname";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            usersTable = new DataTable();
                            usersTable.Load(reader);
                        }
                    }
                }

                if (!usersTable.Columns.Contains("Age"))
                    usersTable.Columns.Add("Age", typeof(int));

                foreach (DataRow row in usersTable.Rows)
                {
                    if (row["Bdate"] != DBNull.Value)
                    {
                        DateTime birthDate = Convert.ToDateTime(row["Bdate"]);
                        int age = DateTime.Now.Year - birthDate.Year;
                        if (DateTime.Now.DayOfYear < birthDate.DayOfYear) age--;
                        row["Age"] = age;
                    }
                    else
                    {
                        row["Age"] = 0;
                    }
                }

                UserGrid.ItemsSource = usersTable.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadOfficeFilter()
        {
            try
            {
                OfficeFilter.Items.Clear();
                OfficeFilter.Items.Add(new ComboBoxItem { Content = "Все пользователи", IsSelected = true });

                var offices = usersTable.AsEnumerable()
                    .Select(r => r["Office"]?.ToString())
                    .Where(o => !string.IsNullOrEmpty(o))
                    .Distinct()
                    .OrderBy(o => o);

                foreach (var office in offices)
                {
                    OfficeFilter.Items.Add(new ComboBoxItem { Content = office });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки фильтров: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UserGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (UserGrid.SelectedItem != null)
            {
                DataRowView row = (DataRowView)UserGrid.SelectedItem;
                selectedUserId = Convert.ToInt32(row["UserId"]);
            }
        }

        private void AddUserButton_Click(object sender, RoutedEventArgs e)
        {
            AddUser addUserWindow = new AddUser();
            addUserWindow.Owner = this;
            if (addUserWindow.ShowDialog() == true)
                LoadUsers();
        }

        private void ChangeRoleButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedUserId == -1)
            {
                MessageBox.Show("Выберите пользователя", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView row = (DataRowView)UserGrid.SelectedItem;
            string email = row["Email"].ToString();
            string firstname = row["Firstname"].ToString();
            string lastname = row["Lastname"].ToString();
            string office = row["Office"]?.ToString() ?? "";
            string currentRole = row["Role"]?.ToString() ?? "User";

            EditRole editRoleWindow = new EditRole(selectedUserId, email, firstname, lastname, office, currentRole);
            editRoleWindow.Owner = this;
            if (editRoleWindow.ShowDialog() == true)
                LoadUsers();
        }

        private void ToggleAccessButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedUserId == -1)
            {
                MessageBox.Show("Выберите пользователя", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string query = "UPDATE Users SET Active = CASE WHEN Active = '1' THEN '0' ELSE '1' END WHERE UserId = @UserId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", selectedUserId);
                        cmd.ExecuteNonQuery();
                        LoadUsers();
                        MessageBox.Show("Статус доступа изменён", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OfficeFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (usersTable == null || OfficeFilter.SelectedItem == null) return;

            ComboBoxItem selected = OfficeFilter.SelectedItem as ComboBoxItem;
            if (selected == null) return;

            string filterValue = selected.Content.ToString();

            if (filterValue == "Все пользователи")
            {
                usersTable.DefaultView.RowFilter = "";
            }
            else
            {
                usersTable.DefaultView.RowFilter = $"Office = '{filterValue}'";
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            RecordLogout(currentUserId);

            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }

        private void RecordLogout(int userId)
        {
            string query = @"UPDATE TOP (1) Tracking 
                            SET EndTime = @EndTime, TimeSpentOfSystem = DATEDIFF(MINUTE, BeginTime, @EndTime)
                            WHERE UserId = @UserId AND EndTime IS NULL";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    cmd.Parameters.AddWithValue("@EndTime", DateTime.Now);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private void ManageFlightsButton_Click(object sender, RoutedEventArgs e)
        {
            ManageFlightSchedules flightWindow = new ManageFlightSchedules();
            flightWindow.Owner = this;
            flightWindow.ShowDialog();
        }

        private void SurveyReportsButton_Click(object sender, RoutedEventArgs e)
        {
            SurveyReportsWindow reportsWindow = new SurveyReportsWindow();
            reportsWindow.Owner = this;
            reportsWindow.ShowDialog();
        }

        private void ShortSummaryButton_Click(object sender, RoutedEventArgs e)
        {
            ShortSummaryWindow summaryWindow = new ShortSummaryWindow();
            summaryWindow.Owner = this;
            summaryWindow.ShowDialog();
        }

        private void ApplyChangesButton_Click(object sender, RoutedEventArgs e)
        {
            ApplyScheduleChangesWindow applyWindow = new ApplyScheduleChangesWindow();
            applyWindow.Owner = this;
            applyWindow.ShowDialog();
        }
        private void TrackingHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            TrackingHistoryWindow historyWindow = new TrackingHistoryWindow();
            historyWindow.Owner = this;
            historyWindow.ShowDialog();
        }
    }
}