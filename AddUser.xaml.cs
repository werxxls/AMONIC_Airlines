using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Text.RegularExpressions;

namespace AMONIC_Airlines
{
    public partial class AddUser : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";

        public AddUser()
        {
            InitializeComponent();
            LoadOffices();
        }

        private void LoadOffices()
        {
            try
            {
                string query = "SELECT OfficeId, Title FROM Office ORDER BY Title";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                OfficeComboBox.Items.Add(new ComboBoxItem
                                {
                                    Content = reader["Title"].ToString(),
                                    Tag = reader["OfficeId"]
                                });
                            }
                        }
                    }
                }

                if (OfficeComboBox.Items.Count > 0)
                    OfficeComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки офисов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string email = EmailTextBox.Text.Trim();
            string password = PasswordTextBox.Text;
            string firstname = FirstnameTextBox.Text.Trim();
            string lastname = LastnameTextBox.Text.Trim();
            DateTime? birthDate = BirthDatePicker.SelectedDate;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) ||
                string.IsNullOrEmpty(firstname) || string.IsNullOrEmpty(lastname) ||
                birthDate == null)
            {
                MessageBox.Show("Заполните все обязательные поля", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                MessageBox.Show("Неверный формат email", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (EmailExists(email))
            {
                MessageBox.Show("Пользователь с таким email уже существует", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlTransaction transaction = conn.BeginTransaction();

                    try
                    {
                        string userQuery = @"INSERT INTO Users (Email, Password, Firstname, Lastname, Bdate, Active) 
                                           VALUES (@Email, @Password, @Firstname, @Lastname, @Bdate, '1');
                                           SELECT SCOPE_IDENTITY();";

                        int newUserId;
                        using (SqlCommand userCmd = new SqlCommand(userQuery, conn, transaction))
                        {
                            userCmd.Parameters.AddWithValue("@Email", email);
                            userCmd.Parameters.AddWithValue("@Password", password);
                            userCmd.Parameters.AddWithValue("@Firstname", firstname);
                            userCmd.Parameters.AddWithValue("@Lastname", lastname);
                            userCmd.Parameters.AddWithValue("@Bdate", birthDate.Value);

                            newUserId = Convert.ToInt32(userCmd.ExecuteScalar());
                        }

                        string roleQuery = "INSERT INTO User_Role (UserId, RoleId) VALUES (@UserId, 2)";
                        using (SqlCommand roleCmd = new SqlCommand(roleQuery, conn, transaction))
                        {
                            roleCmd.Parameters.AddWithValue("@UserId", newUserId);
                            roleCmd.ExecuteNonQuery();
                        }

                        if (OfficeComboBox.SelectedItem != null)
                        {
                            ComboBoxItem selectedOffice = (ComboBoxItem)OfficeComboBox.SelectedItem;
                            int officeId = Convert.ToInt32(selectedOffice.Tag);

                            string officeQuery = "INSERT INTO User_Office (UserId, OfficeId) VALUES (@UserId, @OfficeId)";
                            using (SqlCommand officeCmd = new SqlCommand(officeQuery, conn, transaction))
                            {
                                officeCmd.Parameters.AddWithValue("@UserId", newUserId);
                                officeCmd.Parameters.AddWithValue("@OfficeId", officeId);
                                officeCmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();

                        MessageBox.Show("Пользователь успешно добавлен!", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        this.DialogResult = true;
                        this.Close();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool EmailExists(string email)
        {
            string query = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}