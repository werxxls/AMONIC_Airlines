using System;
using System.Data.SqlClient;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace AMONIC_Airlines
{
    public partial class ApplyScheduleChangesWindow : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private string selectedFilePath = "";
        private int successfulCount = 0;
        private int duplicateCount = 0;
        private int missingFieldsCount = 0;

        public ApplyScheduleChangesWindow()
        {
            InitializeComponent();
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt|All files (*.*)|*.*";

            if (openFileDialog.ShowDialog() == true)
            {
                selectedFilePath = openFileDialog.FileName;
                FilePathTextBox.Text = selectedFilePath;
            }
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(selectedFilePath) || !File.Exists(selectedFilePath))
            {
                MessageBox.Show("Выберите файл", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            successfulCount = 0;
            duplicateCount = 0;
            missingFieldsCount = 0;

            try
            {
                string[] lines = File.ReadAllLines(selectedFilePath);

                int startIndex = 0;
                if (lines.Length > 0 && (lines[0].Contains("Action") || lines[0].Contains("action")))
                {
                    startIndex = 1;
                }

                for (int i = startIndex; i < lines.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(lines[i]))
                    {
                        ProcessLine(lines[i]);
                    }
                }

                UpdateResults();
                MessageBox.Show($"Применение завершено!\nУспешно: {successfulCount}\nДубликаты: {duplicateCount}\nПропущено: {missingFieldsCount}",
                    "Результат", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обработке файла: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ProcessLine(string line)
        {
            string[] fields = line.Split(',');

            if (fields.Length < 9)
            {
                missingFieldsCount++;
                return;
            }

            string action = fields[0].Trim().ToUpper();
            string dateStr = fields[1].Trim();
            string timeStr = fields[2].Trim();
            string flightNumber = fields[3].Trim();
            string fromAirport = fields[4].Trim();
            string toAirport = fields[5].Trim();
            string aircraftCode = fields[6].Trim();
            string basePriceStr = fields[7].Trim();
            string confirmation = fields[8].Trim().ToUpper();

            if (string.IsNullOrEmpty(dateStr) || string.IsNullOrEmpty(timeStr) ||
                string.IsNullOrEmpty(flightNumber) || string.IsNullOrEmpty(fromAirport) ||
                string.IsNullOrEmpty(toAirport) || string.IsNullOrEmpty(aircraftCode) ||
                string.IsNullOrEmpty(basePriceStr))
            {
                missingFieldsCount++;
                return;
            }

            DateTime flightDate;
            if (!DateTime.TryParse(dateStr, out flightDate))
            {
                missingFieldsCount++;
                return;
            }

            decimal basePrice;
            if (!decimal.TryParse(basePriceStr, out basePrice))
            {
                missingFieldsCount++;
                return;
            }

            try
            {
                if (action == "ADD")
                {
                    AddSchedule(flightDate, timeStr, flightNumber, fromAirport, toAirport, aircraftCode, basePrice, confirmation);
                }
                else if (action == "EDIT")
                {
                    EditSchedule(flightDate, timeStr, flightNumber, fromAirport, toAirport, aircraftCode, basePrice, confirmation);
                }
                else
                {
                    missingFieldsCount++;
                }
            }
            catch (Exception)
            {
                missingFieldsCount++;
            }
        }

        private void AddSchedule(DateTime date, string time, string flightNumber, string fromAirport,
                                string toAirport, string aircraftCode, decimal basePrice, string confirmation)
        {
            if (ScheduleExists(date, flightNumber))
            {
                duplicateCount++;
                return;
            }

            string query = @"INSERT INTO Schedule (Date, Time, FlightNumber, RouteId, AircraftId, EconomyPrice, ConfirmedId)
                            VALUES (@Date, @Time, @FlightNumber, 
                                    (SELECT TOP 1 r.RouteId FROM Route r 
                                     INNER JOIN Airport a1 ON r.Airport1Id = a1.AirportId 
                                     INNER JOIN Airport a2 ON r.Airport2Id = a2.AirportId 
                                     WHERE a1.IATACode = @FromAirport AND a2.IATACode = @ToAirport),
                                    (SELECT TOP 1 AircraftId FROM Aircraft WHERE Code = @AircraftCode),
                                    @EconomyPrice,
                                    (SELECT TOP 1 ConfirmedId FROM Confirmed WHERE Title = @Confirmation))";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Date", date);
                    cmd.Parameters.AddWithValue("@Time", TimeSpan.Parse(time));
                    cmd.Parameters.AddWithValue("@FlightNumber", flightNumber);
                    cmd.Parameters.AddWithValue("@FromAirport", fromAirport);
                    cmd.Parameters.AddWithValue("@ToAirport", toAirport);
                    cmd.Parameters.AddWithValue("@AircraftCode", aircraftCode);
                    cmd.Parameters.AddWithValue("@EconomyPrice", basePrice);
                    cmd.Parameters.AddWithValue("@Confirmation", confirmation);

                    int rowsAffected = cmd.ExecuteNonQuery();
                    if (rowsAffected > 0)
                        successfulCount++;
                    else
                        missingFieldsCount++;
                }
            }
        }

        private void EditSchedule(DateTime date, string time, string flightNumber, string fromAirport,
                                 string toAirport, string aircraftCode, decimal basePrice, string confirmation)
        {
            string query = @"UPDATE Schedule 
                            SET Time = @Time, 
                                AircraftId = (SELECT TOP 1 AircraftId FROM Aircraft WHERE Code = @AircraftCode),
                                EconomyPrice = @EconomyPrice,
                                ConfirmedId = (SELECT TOP 1 ConfirmedId FROM Confirmed WHERE Title = @Confirmation)
                            WHERE ScheduleId IN (
                                SELECT s.ScheduleId FROM Schedule s
                                INNER JOIN Route r ON s.RouteId = r.RouteId
                                INNER JOIN Airport a1 ON r.Airport1Id = a1.AirportId
                                INNER JOIN Airport a2 ON r.Airport2Id = a2.AirportId
                                WHERE s.Date = @Date AND s.FlightNumber = @FlightNumber
                                AND a1.IATACode = @FromAirport AND a2.IATACode = @ToAirport
                            )";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Date", date);
                    cmd.Parameters.AddWithValue("@Time", TimeSpan.Parse(time));
                    cmd.Parameters.AddWithValue("@FlightNumber", flightNumber);
                    cmd.Parameters.AddWithValue("@FromAirport", fromAirport);
                    cmd.Parameters.AddWithValue("@ToAirport", toAirport);
                    cmd.Parameters.AddWithValue("@AircraftCode", aircraftCode);
                    cmd.Parameters.AddWithValue("@EconomyPrice", basePrice);
                    cmd.Parameters.AddWithValue("@Confirmation", confirmation);

                    int rowsAffected = cmd.ExecuteNonQuery();
                    if (rowsAffected > 0)
                        successfulCount++;
                    else
                        missingFieldsCount++;
                }
            }
        }

        private bool ScheduleExists(DateTime date, string flightNumber)
        {
            string query = "SELECT COUNT(*) FROM Schedule WHERE Date = @Date AND FlightNumber = @FlightNumber";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Date", date.Date);
                    cmd.Parameters.AddWithValue("@FlightNumber", flightNumber);
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }

        private void UpdateResults()
        {
            SuccessfulCount.Text = successfulCount.ToString();
            DuplicateCount.Text = duplicateCount.ToString();
            MissingFieldsCount.Text = missingFieldsCount.ToString();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}