using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace AMONIC_Airlines
{
    public partial class MyTicketsWindow : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private int userId;
        private int selectedTicketId = -1;

        public MyTicketsWindow(int userId)
        {
            InitializeComponent();
            this.userId = userId;
            LoadTickets();
        }

        private void LoadTickets()
        {
            try
            {
                string query = @"SELECT 
                                    t.TicketId,
                                    ISNULL(t.BookingRef, '-') as BookingRef,
                                    s.FlightNumber,
                                    a1.IATACode + ' → ' + a2.IATACode as Route,
                                    CONVERT(varchar(10), s.Date, 104) as FlightDate,
                                    CONVERT(varchar(5), s.Time, 108) as FlightTime,
                                    t.Firstname + ' ' + t.Lastname as PassengerName,
                                    c.Name as CabinType,
                                    t.Cost,
                                    ISNULL(conf.Title, 'Unknown') as Status
                                 FROM Ticket t
                                 INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                                 INNER JOIN Route r ON s.RouteId = r.RouteId
                                 INNER JOIN Airport a1 ON r.Airport1Id = a1.AirportId
                                 INNER JOIN Airport a2 ON r.Airport2Id = a2.AirportId
                                 INNER JOIN CabinType c ON t.CabinTypeId = c.CabinTypeId
                                 LEFT JOIN Confirmed conf ON t.ConfirmedId = conf.ConfirmedId
                                 WHERE t.UserId = @UserId
                                 ORDER BY s.Date DESC, s.Time DESC";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DataTable dt = new DataTable();
                            dt.Load(reader);
                            TicketsGrid.ItemsSource = dt.DefaultView;

                            if (dt.Rows.Count == 0)
                            {
                                MessageBox.Show("У вас пока нет билетов", "Информация",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки билетов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TicketsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TicketsGrid.SelectedItem != null)
            {
                DataRowView row = (DataRowView)TicketsGrid.SelectedItem;
                selectedTicketId = Convert.ToInt32(row["TicketId"]);
                LoadServicesForTicket(selectedTicketId);
            }
        }

        private void LoadServicesForTicket(int ticketId)
        {
            try
            {
                string query = @"SELECT 
                                    s.Name as ServiceName,
                                    ISNULL(s.Cost, 0) as Price
                                 FROM Ticket_Service ts
                                 INNER JOIN Service s ON ts.ServiceId = s.ServiceId
                                 WHERE ts.TicketId = @TicketId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@TicketId", ticketId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DataTable dt = new DataTable();
                            dt.Load(reader);
                            ServicesGrid.ItemsSource = dt.DefaultView;

                            decimal total = 0;
                            foreach (DataRow row in dt.Rows)
                            {
                                total += Convert.ToDecimal(row["Price"]);
                            }
                            ServicesTotal.Text = total.ToString("0.00");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки услуг: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PurchaseServicesButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedTicketId <= 0)
            {
                MessageBox.Show("Выберите билет для покупки услуг", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            PurchaseAmentities servicesWindow = new PurchaseAmentities(userId, selectedTicketId);
            servicesWindow.Owner = this;
            if (servicesWindow.ShowDialog() == true)
            {
                LoadServicesForTicket(selectedTicketId);
            }
        }

        private void DeleteServiceButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedTicketId <= 0)
            {
                MessageBox.Show("Выберите билет", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show("Удалить все дополнительные услуги для этого билета?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    string query = "DELETE FROM Ticket_Service WHERE TicketId = @TicketId";
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@TicketId", selectedTicketId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    MessageBox.Show("Услуги удалены", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadServicesForTicket(selectedTicketId);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления услуг: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}