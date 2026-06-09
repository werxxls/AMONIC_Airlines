using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace AMONIC_Airlines
{
    public partial class SearchForFlights : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private int userId;
        private DataTable outboundFlights;
        private DataTable returnFlights;
        private int selectedOutboundId = -1;
        private int selectedReturnId = -1;
        private bool isLoaded = false;

        public SearchForFlights(int userId)
        {
            InitializeComponent();
            this.userId = userId;
            LoadAirports();
            LoadClassTypes();
            isLoaded = true;
        }

        private void LoadAirports()
        {
            try
            {
                string query = "SELECT AirportId, IATACode, Name FROM Airport ORDER BY IATACode";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string code = reader["IATACode"].ToString();
                                string name = reader["Name"].ToString();
                                string display = $"{code} - {name}";
                                FromAirport.Items.Add(new ComboBoxItem { Content = display, Tag = code });
                                ToAirport.Items.Add(new ComboBoxItem { Content = display, Tag = code });
                            }
                        }
                    }
                }

                if (FromAirport.Items.Count > 0) FromAirport.SelectedIndex = 0;
                if (ToAirport.Items.Count > 1) ToAirport.SelectedIndex = 1;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки аэропортов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadClassTypes()
        {
            ClassType.Items.Add(new ComboBoxItem { Content = "Economy", Tag = 1, IsSelected = true });
            ClassType.Items.Add(new ComboBoxItem { Content = "Business", Tag = 2 });
            ClassType.Items.Add(new ComboBoxItem { Content = "First", Tag = 3 });
            ClassType.SelectedIndex = 0;
        }

        private void LoadAvailableOutboundDates()
        {
            if (FromAirport.SelectedItem == null || ToAirport.SelectedItem == null) return;

            string fromCode = ((ComboBoxItem)FromAirport.SelectedItem).Tag.ToString();
            string toCode = ((ComboBoxItem)ToAirport.SelectedItem).Tag.ToString();

            try
            {
                string query = @"SELECT DISTINCT CONVERT(varchar(10), s.Date, 104) as DateStr, s.Date
                                 FROM Schedule s
                                 INNER JOIN Route r ON s.RouteId = r.RouteId
                                 INNER JOIN Airport a1 ON r.Airport1Id = a1.AirportId
                                 INNER JOIN Airport a2 ON r.Airport2Id = a2.AirportId
                                 WHERE a1.IATACode = @FromCode AND a2.IATACode = @ToCode
                                 AND s.ConfirmedId = 1
                                 ORDER BY s.Date";

                DateOutbound.Items.Clear();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FromCode", fromCode);
                        cmd.Parameters.AddWithValue("@ToCode", toCode);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string dateStr = reader["DateStr"].ToString();
                                DateTime date = Convert.ToDateTime(reader["Date"]);
                                DateOutbound.Items.Add(new ComboBoxItem
                                {
                                    Content = dateStr,
                                    Tag = date
                                });
                            }
                        }
                    }
                }

                if (DateOutbound.Items.Count > 0)
                {
                    DateOutbound.SelectedIndex = 0;
                }
                else
                {
                    DateOutbound.Items.Add(new ComboBoxItem { Content = "Нет рейсов", Tag = null });
                    DateOutbound.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки дат вылета: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadAvailableReturnDates()
        {
            if (FromAirport.SelectedItem == null || ToAirport.SelectedItem == null) return;
            if (DateOutbound.SelectedItem == null) return;

            ComboBoxItem selectedOutboundItem = (ComboBoxItem)DateOutbound.SelectedItem;
            if (selectedOutboundItem.Tag == null)
            {
                DateReturn.Items.Clear();
                DateReturn.Items.Add(new ComboBoxItem { Content = "-", Tag = null });
                DateReturn.SelectedIndex = 0;
                return;
            }

            DateTime outboundDate = Convert.ToDateTime(selectedOutboundItem.Tag);

            string fromCode = ((ComboBoxItem)FromAirport.SelectedItem).Tag.ToString();
            string toCode = ((ComboBoxItem)ToAirport.SelectedItem).Tag.ToString();

            try
            {
                string query = @"SELECT DISTINCT CONVERT(varchar(10), s.Date, 104) as DateStr, s.Date
                                 FROM Schedule s
                                 INNER JOIN Route r ON s.RouteId = r.RouteId
                                 INNER JOIN Airport a1 ON r.Airport1Id = a1.AirportId
                                 INNER JOIN Airport a2 ON r.Airport2Id = a2.AirportId
                                 WHERE a1.IATACode = @FromCode AND a2.IATACode = @ToCode
                                 AND s.ConfirmedId = 1
                                 ORDER BY s.Date";

                DateReturn.Items.Clear();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FromCode", toCode);
                        cmd.Parameters.AddWithValue("@ToCode", fromCode);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string dateStr = reader["DateStr"].ToString();
                                DateTime date = Convert.ToDateTime(reader["Date"]);
                                DateReturn.Items.Add(new ComboBoxItem
                                {
                                    Content = dateStr,
                                    Tag = date
                                });
                            }
                        }
                    }
                }

                if (DateReturn.Items.Count > 0)
                {
                    DateReturn.SelectedIndex = 0;
                }
                else
                {
                    DateReturn.Items.Add(new ComboBoxItem { Content = "Нет рейсов", Tag = null });
                    DateReturn.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки дат возвращения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FromAirport_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isLoaded && FromAirport.SelectedItem != null && ToAirport.SelectedItem != null)
            {
                LoadAvailableOutboundDates();
            }
        }

        private void ToAirport_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isLoaded && FromAirport.SelectedItem != null && ToAirport.SelectedItem != null)
            {
                LoadAvailableOutboundDates();
            }
        }

        private void DateOutbound_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isLoaded && RoundTrip.IsChecked == true && DateOutbound.SelectedItem != null)
            {
                LoadAvailableReturnDates();
            }
        }

        private void RoundTrip_Checked(object sender, RoutedEventArgs e)
        {
            if (isLoaded && DateOutbound.SelectedItem != null)
            {
                LoadAvailableReturnDates();
            }
        }

        private void RoundTrip_Unchecked(object sender, RoutedEventArgs e)
        {
            DateReturn.Items.Clear();
            DateReturn.SelectedIndex = -1;
        }

        private void ApplyFilterButton_Click(object sender, RoutedEventArgs e)
        {
            if (FromAirport.SelectedItem == null || ToAirport.SelectedItem == null)
            {
                MessageBox.Show("Выберите аэропорты отправления и прибытия", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DateOutbound.SelectedItem == null)
            {
                MessageBox.Show("Выберите дату вылета", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ComboBoxItem outboundItem = (ComboBoxItem)DateOutbound.SelectedItem;
            if (outboundItem.Tag == null)
            {
                MessageBox.Show("Нет доступных рейсов на выбранном маршруте", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string fromCode = ((ComboBoxItem)FromAirport.SelectedItem).Tag.ToString();
            string toCode = ((ComboBoxItem)ToAirport.SelectedItem).Tag.ToString();

            if (fromCode == toCode)
            {
                MessageBox.Show("Аэропорты отправления и прибытия не могут быть одинаковыми", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime departureDate = Convert.ToDateTime(outboundItem.Tag);

            bool isRoundTrip = RoundTrip.IsChecked == true;
            DateTime? returnDate = null;

            if (isRoundTrip)
            {
                if (DateReturn.SelectedItem == null)
                {
                    MessageBox.Show("Выберите дату возвращения", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                ComboBoxItem returnItem = (ComboBoxItem)DateReturn.SelectedItem;
                if (returnItem.Tag == null)
                {
                    MessageBox.Show("Нет доступных обратных рейсов", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                returnDate = Convert.ToDateTime(returnItem.Tag);
            }

            bool expandOutbound = ExpandOutbound.IsChecked == true;
            bool expandReturn = ExpandReturn.IsChecked == true;

            string classType = ((ComboBoxItem)ClassType.SelectedItem).Content.ToString();

            LoadOutboundFlights(fromCode, toCode, departureDate, expandOutbound, classType);

            if (isRoundTrip && returnDate.HasValue)
            {
                LoadReturnFlights(toCode, fromCode, returnDate.Value, expandReturn, classType);
            }
            else
            {
                ReturnFlightsGrid.ItemsSource = null;
                returnFlights = null;
            }
        }

        private void LoadOutboundFlights(string fromCode, string toCode, DateTime date, bool expand, string classType)
        {
            try
            {
                string dateFilter = expand ?
                    "AND s.Date BETWEEN DATEADD(DAY, -3, @Date) AND DATEADD(DAY, 3, @Date)" :
                    "AND s.Date = @Date";

                string query = $@"SELECT s.ScheduleId, s.FlightNumber, s.Date, s.Time, 
                                         a1.IATACode as [From], a2.IATACode as [To],
                                         s.EconomyPrice, s.ConfirmedId, ac.Name as Aircraft
                                  FROM Schedule s
                                  INNER JOIN Route r ON s.RouteId = r.RouteId
                                  INNER JOIN Airport a1 ON r.Airport1Id = a1.AirportId
                                  INNER JOIN Airport a2 ON r.Airport2Id = a2.AirportId
                                  INNER JOIN Aircraft ac ON s.AircraftId = ac.AircraftId
                                  WHERE a1.IATACode = @FromCode AND a2.IATACode = @ToCode
                                  {dateFilter}
                                  AND s.ConfirmedId = 1
                                  ORDER BY s.Date, s.Time";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FromCode", fromCode);
                        cmd.Parameters.AddWithValue("@ToCode", toCode);
                        cmd.Parameters.AddWithValue("@Date", date.Date);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            outboundFlights = new DataTable();
                            outboundFlights.Load(reader);
                        }
                    }
                }

                if (!outboundFlights.Columns.Contains("Price"))
                    outboundFlights.Columns.Add("Price", typeof(decimal));

                foreach (DataRow row in outboundFlights.Rows)
                {
                    decimal economyPrice = Convert.ToDecimal(row["EconomyPrice"]);
                    row["Price"] = CalculatePrice(economyPrice, classType);
                }

                OutboundFlightsGrid.ItemsSource = outboundFlights.DefaultView;
                selectedOutboundId = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки рейсов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadReturnFlights(string fromCode, string toCode, DateTime date, bool expand, string classType)
        {
            try
            {
                string dateFilter = expand ?
                    "AND s.Date BETWEEN DATEADD(DAY, -3, @Date) AND DATEADD(DAY, 3, @Date)" :
                    "AND s.Date = @Date";

                string query = $@"SELECT s.ScheduleId, s.FlightNumber, s.Date, s.Time, 
                                         a1.IATACode as [From], a2.IATACode as [To],
                                         s.EconomyPrice, s.ConfirmedId, ac.Name as Aircraft
                                  FROM Schedule s
                                  INNER JOIN Route r ON s.RouteId = r.RouteId
                                  INNER JOIN Airport a1 ON r.Airport1Id = a1.AirportId
                                  INNER JOIN Airport a2 ON r.Airport2Id = a2.AirportId
                                  INNER JOIN Aircraft ac ON s.AircraftId = ac.AircraftId
                                  WHERE a1.IATACode = @FromCode AND a2.IATACode = @ToCode
                                  {dateFilter}
                                  AND s.ConfirmedId = 1
                                  ORDER BY s.Date, s.Time";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FromCode", fromCode);
                        cmd.Parameters.AddWithValue("@ToCode", toCode);
                        cmd.Parameters.AddWithValue("@Date", date.Date);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            returnFlights = new DataTable();
                            returnFlights.Load(reader);
                        }
                    }
                }

                if (!returnFlights.Columns.Contains("Price"))
                    returnFlights.Columns.Add("Price", typeof(decimal));

                foreach (DataRow row in returnFlights.Rows)
                {
                    decimal economyPrice = Convert.ToDecimal(row["EconomyPrice"]);
                    row["Price"] = CalculatePrice(economyPrice, classType);
                }

                ReturnFlightsGrid.ItemsSource = returnFlights.DefaultView;
                selectedReturnId = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки рейсов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private decimal CalculatePrice(decimal economyPrice, string classType)
        {
            if (classType == "Economy")
                return economyPrice;
            else if (classType == "Business")
                return Math.Floor(economyPrice * 1.35m);
            else
                return Math.Floor(economyPrice * 1.35m * 1.30m);
        }

        private void OutboundFlightsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (OutboundFlightsGrid.SelectedItem != null)
            {
                DataRowView row = (DataRowView)OutboundFlightsGrid.SelectedItem;
                selectedOutboundId = Convert.ToInt32(row["ScheduleId"]);
            }
        }

        private void ReturnFlightsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ReturnFlightsGrid.SelectedItem != null)
            {
                DataRowView row = (DataRowView)ReturnFlightsGrid.SelectedItem;
                selectedReturnId = Convert.ToInt32(row["ScheduleId"]);
            }
        }

        private void BookButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedOutboundId == -1)
            {
                MessageBox.Show("Выберите рейс вылета", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isRoundTrip = RoundTrip.IsChecked == true;
            if (isRoundTrip && selectedReturnId == -1)
            {
                MessageBox.Show("Выберите обратный рейс", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView outboundRow = (DataRowView)OutboundFlightsGrid.SelectedItem;
            DataRowView returnRow = isRoundTrip ? (DataRowView)ReturnFlightsGrid.SelectedItem : null;

            BookingConfirmation bookingWindow = new BookingConfirmation(
                userId,
                selectedOutboundId,
                selectedReturnId,
                outboundRow,
                returnRow,
                ((ComboBoxItem)ClassType.SelectedItem).Content.ToString()
            );

            bookingWindow.Owner = this;
            if (bookingWindow.ShowDialog() == true)
            {
                this.Close();
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void ExpandOutbound_Checked(object sender, RoutedEventArgs e)
        {
            if (FromAirport.SelectedItem != null && ToAirport.SelectedItem != null &&
                DateOutbound.SelectedItem != null)
            {
                ApplyFilterButton_Click(sender, e);
            }
        }

        private void ExpandReturn_Checked(object sender, RoutedEventArgs e)
        {
            if (RoundTrip.IsChecked == true && FromAirport.SelectedItem != null &&
                ToAirport.SelectedItem != null && DateReturn.SelectedItem != null)
            {
                ApplyFilterButton_Click(sender, e);
            }
        }
    }
}