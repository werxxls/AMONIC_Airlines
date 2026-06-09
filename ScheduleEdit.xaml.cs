using System;
using System.Data.SqlClient;
using System.Windows;

namespace AMONIC_Airlines
{
    public partial class ScheduleEdit : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private int scheduleId;

        public ScheduleEdit(int scheduleId, string fromAirport, string toAirport, string aircraft,
                           DateTime date, string time, decimal economyPrice)
        {
            InitializeComponent();
            this.scheduleId = scheduleId;

            FromAir.Text = fromAirport;
            ToAir.Text = toAirport;
            Air.Text = aircraft;
            DateSchedule.Text = date.ToString("dd.MM.yyyy");
            TimeSchedule.Text = time;
            PriceSchedule.Text = economyPrice.ToString("0.00");
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DateTime newDate = DateTime.ParseExact(DateSchedule.Text, "dd.MM.yyyy",
                    System.Globalization.CultureInfo.InvariantCulture);

                TimeSpan newTime = TimeSpan.Parse(TimeSchedule.Text);

                decimal newPrice = Convert.ToDecimal(PriceSchedule.Text);

                string query = @"UPDATE Schedule 
                                SET Date = @Date, Time = @Time, EconomyPrice = @Price
                                WHERE ScheduleId = @ScheduleId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Date", newDate);
                        cmd.Parameters.AddWithValue("@Time", newTime);
                        cmd.Parameters.AddWithValue("@Price", newPrice);
                        cmd.Parameters.AddWithValue("@ScheduleId", scheduleId);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Рейс успешно обновлен", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}