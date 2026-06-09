using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace AMONIC_Airlines
{
    public partial class PurchaseAmentities : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private int userId;
        private string selectedBookingRef = "";
        private int selectedTicketId = -1;
        private decimal servicesCost = 0;
        private DataTable bookingRefsTable;
        private List<int> allTicketIds = new List<int>();
        private bool isSingleTicketMode = false;

        private const int SERVICE_DRINKS = 7;         
        private const int SERVICE_WIFI_50 = 11;      
        private const int SERVICE_EMPTY_SEAT = 2;    
        private const int SERVICE_WIFI_250 = 12;     
        private const int SERVICE_EXTRA_BAG = 9;      
        private const int SERVICE_LAPTOP = 5;         

        public PurchaseAmentities(int userId, int ticketId)
        {
            InitializeComponent();
            this.userId = userId;
            this.selectedTicketId = ticketId;
            this.isSingleTicketMode = true;

            BookingSelectPanel.Visibility = Visibility.Collapsed;

            LoadTicketInfo();
        }

        public PurchaseAmentities(int userId)
        {
            InitializeComponent();
            this.userId = userId;
            LoadUserBookings();
        }

        private void LoadUserBookings()
        {
            try
            {
                string query = @"SELECT DISTINCT BookingRef
                                 FROM Ticket
                                 WHERE UserId = @UserId AND BookingRef IS NOT NULL AND BookingRef <> ''
                                 ORDER BY BookingRef";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            bookingRefsTable = new DataTable();
                            bookingRefsTable.Load(reader);
                        }
                    }
                }

                FlightSelect.ItemsSource = bookingRefsTable.DefaultView;
                FlightSelect.DisplayMemberPath = "BookingRef";
                FlightSelect.SelectedValuePath = "BookingRef";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки бронирований: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTicketInfo()
        {
            if (selectedTicketId <= 0) return;

            try
            {
                string query = @"SELECT 
                                    t.BookingRef,
                                    t.Firstname + ' ' + t.Lastname as PassengerName,
                                    s.FlightNumber,
                                    a1.IATACode + ' - ' + a2.IATACode as Route,
                                    CONVERT(varchar(10), s.Date, 104) as FlightDate,
                                    c.Name as CabinType
                                 FROM Ticket t
                                 INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                                 INNER JOIN Route r ON s.RouteId = r.RouteId
                                 INNER JOIN Airport a1 ON r.Airport1Id = a1.AirportId
                                 INNER JOIN Airport a2 ON r.Airport2Id = a2.AirportId
                                 INNER JOIN CabinType c ON t.CabinTypeId = c.CabinTypeId
                                 WHERE t.TicketId = @TicketId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@TicketId", selectedTicketId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                selectedBookingRef = reader["BookingRef"].ToString();
                                FIO.Text = reader["PassengerName"].ToString();
                                CabinType.Text = reader["CabinType"].ToString();
                                FlightInfo.Text = $"Рейс: {reader["FlightNumber"]} | {reader["Route"]} | {reader["FlightDate"]}";
                            }
                        }
                    }
                }

                LoadExistingServices();
                CalculateTotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки информации о билете: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FlightSelect_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (FlightSelect.SelectedItem != null)
            {
                DataRowView row = (DataRowView)FlightSelect.SelectedItem;
                selectedBookingRef = row["BookingRef"].ToString();
                LoadTicketsForBooking();
            }
        }

        private void LoadTicketsForBooking()
        {
            if (string.IsNullOrEmpty(selectedBookingRef)) return;

            try
            {
                string query = @"SELECT t.TicketId, t.Firstname + ' ' + t.Lastname as PassengerName,
                                        s.FlightNumber, a1.IATACode + ' - ' + a2.IATACode as Route,
                                        CONVERT(varchar(10), s.Date, 104) as FlightDate,
                                        c.Name as CabinType
                                 FROM Ticket t
                                 INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                                 INNER JOIN Route r ON s.RouteId = r.RouteId
                                 INNER JOIN Airport a1 ON r.Airport1Id = a1.AirportId
                                 INNER JOIN Airport a2 ON r.Airport2Id = a2.AirportId
                                 INNER JOIN CabinType c ON t.CabinTypeId = c.CabinTypeId
                                 WHERE t.UserId = @UserId AND t.BookingRef = @BookingRef
                                 ORDER BY s.Date, t.TicketId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@BookingRef", selectedBookingRef);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DataTable ticketsTable = new DataTable();
                            ticketsTable.Load(reader);

                            if (ticketsTable.Rows.Count > 0)
                            {
                                DataRow firstRow = ticketsTable.Rows[0];
                                FIO.Text = firstRow["PassengerName"].ToString();
                                CabinType.Text = firstRow["CabinType"].ToString();
                                FlightInfo.Text = $"Рейс: {firstRow["FlightNumber"]} | {firstRow["Route"]} | {firstRow["FlightDate"]} | Билетов: {ticketsTable.Rows.Count}";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки билетов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowServicesButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(selectedBookingRef))
            {
                MessageBox.Show("Выберите бронирование", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            LoadFirstTicketIdForBooking();

            if (selectedTicketId > 0)
            {
                LoadExistingServices();
                CalculateTotal();
            }
        }

        private void LoadFirstTicketIdForBooking()
        {
            if (string.IsNullOrEmpty(selectedBookingRef)) return;

            try
            {
                string query = @"SELECT TOP 1 TicketId
                                 FROM Ticket
                                 WHERE UserId = @UserId AND BookingRef = @BookingRef
                                 ORDER BY TicketId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@BookingRef", selectedBookingRef);
                        object result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            selectedTicketId = Convert.ToInt32(result);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения билета: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadExistingServices()
        {
            ServiceDrinks.IsChecked = false;
            ServiceWifi50.IsChecked = false;
            ServiceEmptySeat.IsChecked = false;
            ServiceWifi250.IsChecked = false;
            ServiceExtraBaggage.IsChecked = false;
            ServiceLaptop.IsChecked = false;

            if (selectedTicketId <= 0) return;

            string query = "SELECT ServiceId FROM Ticket_Service WHERE TicketId = @TicketId";
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@TicketId", selectedTicketId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int serviceId = Convert.ToInt32(reader["ServiceId"]);
                            switch (serviceId)
                            {
                                case SERVICE_DRINKS: ServiceDrinks.IsChecked = true; break;
                                case SERVICE_WIFI_50: ServiceWifi50.IsChecked = true; break;
                                case SERVICE_EMPTY_SEAT: ServiceEmptySeat.IsChecked = true; break;
                                case SERVICE_WIFI_250: ServiceWifi250.IsChecked = true; break;
                                case SERVICE_EXTRA_BAG: ServiceExtraBaggage.IsChecked = true; break;
                                case SERVICE_LAPTOP: ServiceLaptop.IsChecked = true; break;
                            }
                        }
                    }
                }
            }
        }

        private void Service_CheckedChanged(object sender, RoutedEventArgs e)
        {
            CalculateTotal();
        }

        private void CalculateTotal()
        {
            servicesCost = 0;
            string selectedItemsText = "";

            if (ServiceDrinks.IsChecked == true) { servicesCost += 0; selectedItemsText += "Soft Drinks, "; }
            if (ServiceWifi50.IsChecked == true) { servicesCost += 0; selectedItemsText += "Wi-Fi 50 mb, "; }
            if (ServiceEmptySeat.IsChecked == true) { servicesCost += 30; selectedItemsText += "Next Seat Free, "; }
            if (ServiceWifi250.IsChecked == true) { servicesCost += 25; selectedItemsText += "Wi-Fi 250 mb, "; }
            if (ServiceExtraBaggage.IsChecked == true) { servicesCost += 15; selectedItemsText += "Extra Bag, "; }
            if (ServiceLaptop.IsChecked == true) { servicesCost += 15; selectedItemsText += "Laptop Rental, "; }

            decimal taxes = servicesCost * 0.05m;
            decimal total = servicesCost + taxes;

            SelectedItems.Text = string.IsNullOrEmpty(selectedItemsText) ? "-" : selectedItemsText.TrimEnd(',', ' ');
            ServicesCost.Text = servicesCost.ToString("0.00");
            Taxes.Text = taxes.ToString("0.00");
            TotalAmount.Text = total.ToString("0.00");
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedTicketId <= 0)
            {
                MessageBox.Show("Выберите билет", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (isSingleTicketMode)
                {
                    SaveServicesForTicket(selectedTicketId);
                }
                else
                {
                    LoadAllTicketsForBooking();
                    foreach (int ticketId in allTicketIds)
                    {
                        SaveServicesForTicket(ticketId);
                    }
                }

                MessageBox.Show("Услуги успешно сохранены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveServicesForTicket(int ticketId)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();

                try
                {
                    string deleteQuery = "DELETE FROM Ticket_Service WHERE TicketId = @TicketId";
                    using (SqlCommand cmd = new SqlCommand(deleteQuery, conn, transaction))
                    {
                        cmd.Parameters.AddWithValue("@TicketId", ticketId);
                        cmd.ExecuteNonQuery();
                    }

                    string insertQuery = "INSERT INTO Ticket_Service (TicketId, ServiceId) VALUES (@TicketId, @ServiceId)";
                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn, transaction))
                    {
                        cmd.Parameters.AddWithValue("@TicketId", ticketId);

                        if (ServiceDrinks.IsChecked == true)
                        {
                            cmd.Parameters.AddWithValue("@ServiceId", SERVICE_DRINKS);
                            cmd.ExecuteNonQuery();
                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@TicketId", ticketId);
                        }
                        if (ServiceWifi50.IsChecked == true)
                        {
                            cmd.Parameters.AddWithValue("@ServiceId", SERVICE_WIFI_50);
                            cmd.ExecuteNonQuery();
                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@TicketId", ticketId);
                        }
                        if (ServiceEmptySeat.IsChecked == true)
                        {
                            cmd.Parameters.AddWithValue("@ServiceId", SERVICE_EMPTY_SEAT);
                            cmd.ExecuteNonQuery();
                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@TicketId", ticketId);
                        }
                        if (ServiceWifi250.IsChecked == true)
                        {
                            cmd.Parameters.AddWithValue("@ServiceId", SERVICE_WIFI_250);
                            cmd.ExecuteNonQuery();
                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@TicketId", ticketId);
                        }
                        if (ServiceLaptop.IsChecked == true)
                        {
                            cmd.Parameters.AddWithValue("@ServiceId", SERVICE_LAPTOP);
                            cmd.ExecuteNonQuery();
                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@TicketId", ticketId);
                        }
                        if (ServiceExtraBaggage.IsChecked == true)
                        {
                            cmd.Parameters.AddWithValue("@ServiceId", SERVICE_EXTRA_BAG);
                            cmd.ExecuteNonQuery();
                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@TicketId", ticketId);
                        }
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        private void LoadAllTicketsForBooking()
        {
            allTicketIds.Clear();

            if (string.IsNullOrEmpty(selectedBookingRef)) return;

            try
            {
                string query = "SELECT TicketId FROM Ticket WHERE UserId = @UserId AND BookingRef = @BookingRef";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@BookingRef", selectedBookingRef);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                allTicketIds.Add(Convert.ToInt32(reader["TicketId"]));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки билетов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedTicketId <= 0)
            {
                MessageBox.Show("Выберите билет", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show("Удалить все услуги для этого билета?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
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

                    LoadExistingServices();
                    CalculateTotal();
                    MessageBox.Show("Услуги удалены", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления услуг: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}