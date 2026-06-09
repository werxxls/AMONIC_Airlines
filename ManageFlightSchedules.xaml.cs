using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace AMONIC_Airlines
{
    public partial class ManageFlightSchedules : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private DataTable flightsTable;
        private int selectedScheduleId = -1;

        public ManageFlightSchedules()
        {
            InitializeComponent();
            LoadAirports();
            LoadFilterOptions();
            LoadFlights();
        }

        private void LoadAirports()
        {
            try
            {
                string query = "SELECT AirportId, IATACode, Name FROM Airport ORDER BY Name";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string display = $"{reader["IATACode"]} - {reader["Name"]}";
                                FilterFrom.Items.Add(new ComboBoxItem { Content = display, Tag = reader["IATACode"] });
                                FilterTo.Items.Add(new ComboBoxItem { Content = display, Tag = reader["IATACode"] });
                            }
                        }
                    }
                }

                FilterFrom.Items.Insert(0, new ComboBoxItem { Content = "Все аэропорты", IsSelected = true });
                FilterTo.Items.Insert(0, new ComboBoxItem { Content = "Все аэропорты", IsSelected = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки аэропортов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadFilterOptions()
        {
            try
            {
                FilterDate.Items.Clear();
                FilterFlightNumber.Items.Clear();
                FilterType.Items.Clear();

                string dateQuery = @"SELECT DISTINCT CONVERT(varchar(10), Date, 104) as DateDisplay 
                                    FROM Schedule 
                                    ORDER BY CONVERT(varchar(10), Date, 104)";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(dateQuery, conn))
                    {
                        FilterDate.Items.Add(new ComboBoxItem { Content = "Все даты", IsSelected = true });

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                FilterDate.Items.Add(new ComboBoxItem { Content = reader["DateDisplay"].ToString() });
                            }
                        }
                    }
                }

                string flightQuery = @"SELECT DISTINCT FlightNumber 
                                      FROM Schedule 
                                      ORDER BY FlightNumber";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(flightQuery, conn))
                    {
                        FilterFlightNumber.Items.Add(new ComboBoxItem { Content = "Все рейсы", IsSelected = true });

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                FilterFlightNumber.Items.Add(new ComboBoxItem { Content = reader["FlightNumber"].ToString() });
                            }
                        }
                    }
                }

                FilterType.Items.Add(new ComboBoxItem { Content = "Все", IsSelected = true });
                FilterType.Items.Add(new ComboBoxItem { Content = "Подтвержденные" });
                FilterType.Items.Add(new ComboBoxItem { Content = "Отмененные" });

                FilterType.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки фильтров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadFlights()
        {
            try
            {
                string query = @"SELECT s.ScheduleId, 
                                        CONVERT(varchar(10), s.Date, 104) as Date,
                                        CONVERT(varchar(8), s.Time, 108) as Time,
                                        s.FlightNumber,
                                        a1.IATACode as FromAirport, 
                                        a2.IATACode as ToAirport,
                                        ac.Name as AircraftName,
                                        s.EconomyPrice,
                                        FLOOR(s.EconomyPrice * 1.35) as BusinessPrice,
                                        FLOOR(s.EconomyPrice * 1.35 * 1.30) as FirstPrice,
                                        c.Title as ConfirmedTitle,
                                        s.ConfirmedId
                                 FROM Schedule s
                                 INNER JOIN Route r ON s.RouteId = r.RouteId
                                 INNER JOIN Airport a1 ON r.Airport1Id = a1.AirportId
                                 INNER JOIN Airport a2 ON r.Airport2Id = a2.AirportId
                                 INNER JOIN Aircraft ac ON s.AircraftId = ac.AircraftId
                                 INNER JOIN Confirmed c ON s.ConfirmedId = c.ConfirmedId
                                 ORDER BY s.Date, s.Time";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    flightsTable = new DataTable();
                    adapter.Fill(flightsTable);
                }

                FlightsGrid.ItemsSource = flightsTable.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки рейсов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FlightsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (FlightsGrid.SelectedItem != null)
            {
                DataRowView row = (DataRowView)FlightsGrid.SelectedItem;
                selectedScheduleId = Convert.ToInt32(row["ScheduleId"]);
            }
        }

        private void ApplyFilterButton_Click(object sender, RoutedEventArgs e)
        {
            string filter = "";

            if (FilterFrom.SelectedItem != null)
            {
                ComboBoxItem item = (ComboBoxItem)FilterFrom.SelectedItem;
                if (item.Content.ToString() != "Все аэропорты")
                {
                    string airportCode = item.Content.ToString().Split(' ')[0];
                    filter += $"FromAirport = '{airportCode}'";
                }
            }

            if (FilterTo.SelectedItem != null)
            {
                ComboBoxItem item = (ComboBoxItem)FilterTo.SelectedItem;
                if (item.Content.ToString() != "Все аэропорты")
                {
                    string airportCode = item.Content.ToString().Split(' ')[0];
                    if (!string.IsNullOrEmpty(filter)) filter += " AND ";
                    filter += $"ToAirport = '{airportCode}'";
                }
            }

            if (FilterDate.SelectedItem != null)
            {
                ComboBoxItem item = (ComboBoxItem)FilterDate.SelectedItem;
                if (item.Content.ToString() != "Все даты")
                {
                    string dateFilter = item.Content.ToString();
                    if (!string.IsNullOrEmpty(filter)) filter += " AND ";
                    filter += $"Date = '{dateFilter}'";
                }
            }

            if (FilterFlightNumber.SelectedItem != null)
            {
                ComboBoxItem item = (ComboBoxItem)FilterFlightNumber.SelectedItem;
                if (item.Content.ToString() != "Все рейсы")
                {
                    string flightNumber = item.Content.ToString();
                    if (!string.IsNullOrEmpty(filter)) filter += " AND ";
                    filter += $"FlightNumber = '{flightNumber}'";
                }
            }

            if (FilterType.SelectedItem != null)
            {
                ComboBoxItem item = (ComboBoxItem)FilterType.SelectedItem;
                string filterType = item.Content.ToString();

                if (filterType == "Подтвержденные")
                {
                    if (!string.IsNullOrEmpty(filter)) filter += " AND ";
                    filter += "ConfirmedTitle <> 'CANCELLED'";
                }
                else if (filterType == "Отмененные")
                {
                    if (!string.IsNullOrEmpty(filter)) filter += " AND ";
                    filter += "ConfirmedTitle = 'CANCELLED'";
                }
            }

            if (!string.IsNullOrEmpty(filter))
            {
                flightsTable.DefaultView.RowFilter = filter;
            }
            else
            {
                flightsTable.DefaultView.RowFilter = "";
            }
        }

        private void CancelFlightButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedScheduleId == -1)
            {
                MessageBox.Show("Выберите рейс", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                DataRowView selectedRow = (DataRowView)FlightsGrid.SelectedItem;
                int currentConfirmedId = Convert.ToInt32(selectedRow["ConfirmedId"]);

                int newConfirmedId = (currentConfirmedId == 1) ? 4 : 1;

                string query = "UPDATE Schedule SET ConfirmedId = @ConfirmedId WHERE ScheduleId = @ScheduleId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ConfirmedId", newConfirmedId);
                        cmd.Parameters.AddWithValue("@ScheduleId", selectedScheduleId);
                        cmd.ExecuteNonQuery();
                    }
                }

                LoadFlights();
                LoadFilterOptions();
                MessageBox.Show("Статус рейса изменен", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EditFlightButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedScheduleId == -1)
            {
                MessageBox.Show("Выберите рейс", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView row = (DataRowView)FlightsGrid.SelectedItem;

            DateTime flightDate;
            if (!DateTime.TryParseExact(row["Date"].ToString(), "dd.MM.yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out flightDate))
            {
                flightDate = DateTime.Now;
            }

            ScheduleEdit editWindow = new ScheduleEdit(
                selectedScheduleId,
                row["FromAirport"].ToString(),
                row["ToAirport"].ToString(),
                row["AircraftName"].ToString(),
                flightDate,
                row["Time"].ToString(),
                Convert.ToDecimal(row["EconomyPrice"])
            );

            editWindow.Owner = this;
            if (editWindow.ShowDialog() == true)
            {
                LoadFlights();
                LoadFilterOptions();
            }
        }
    }
}