using System;
using System.Data.SqlClient;
using System.Windows;

namespace AMONIC_Airlines
{
    public partial class EditRole : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private int userId;
        private string email;

        public EditRole(int userId, string email, string firstname, string lastname, string office, string currentRole)
        {
            InitializeComponent();
            this.userId = userId;
            this.email = email;

            EmailTextBox.Text = email;
            FirstnameTextBox.Text = firstname;
            LastnameTextBox.Text = lastname;
            OfficeTextBox.Text = office;

            if (currentRole.ToLower() == "administrator")
            {
                AdminRoleRadio.IsChecked = true;
            }
            else
            {
                UserRoleRadio.IsChecked = true;
            }
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int newRoleId = AdminRoleRadio.IsChecked == true ? 1 : 2;

                string query = @"
                    IF EXISTS (SELECT 1 FROM User_Role WHERE UserId = @UserId)
                        UPDATE User_Role SET RoleId = @RoleId WHERE UserId = @UserId
                    ELSE
                        INSERT INTO User_Role (UserId, RoleId) VALUES (@UserId, @RoleId)";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@RoleId", newRoleId);
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Роль пользователя успешно изменена", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}