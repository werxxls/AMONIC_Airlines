using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace AMONIC_Airlines
{
    public partial class BookingConfirmation : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private int userId;
        private int outboundScheduleId;
        private int returnScheduleId;
        private string classType;
        private DataTable passengersTable;
        private decimal ticketPrice;

        public BookingConfirmation(int userId, int outboundScheduleId, int returnScheduleId,
                                   DataRowView outboundRow, DataRowView returnRow, string classType)
        {
            InitializeComponent();
            this.userId = userId;
            this.outboundScheduleId = outboundScheduleId;
            this.returnScheduleId = returnScheduleId;
            this.classType = classType;

            InitializePassengersTable();
            LoadFlightInfo(outboundRow, returnRow);
            CalculateTicketPrice();
        }

        private void InitializePassengersTable()
        {
            passengersTable = new DataTable();
            passengersTable.Columns.Add("Firstname", typeof(string));
            passengersTable.Columns.Add("Lastname", typeof(string));
            passengersTable.Columns.Add("Date", typeof(string));
            passengersTable.Columns.Add("PasNumber", typeof(string));
            passengersTable.Columns.Add("Country", typeof(string));
            passengersTable.Columns.Add("Phone", typeof(string));

            PassengersGrid.ItemsSource = passengersTable.DefaultView;
        }

        private void LoadFlightInfo(DataRowView outboundRow, DataRowView returnRow)
        {
            FromAir.Text = outboundRow["From"].ToString();
            ToAir.Text = outboundRow["To"].ToString();
            DateFlight.Text = Convert.ToDateTime(outboundRow["Date"]).ToString("dd.MM.yyyy");
            NumberFlight.Text = outboundRow["FlightNumber"].ToString();
            Air.Text = "Boeing 737";

            if (returnRow != null)
            {
                FromAirR.Text = returnRow["From"].ToString();
                ToAirR.Text = returnRow["To"].ToString();
                DateFlightR.Text = Convert.ToDateTime(returnRow["Date"]).ToString("dd.MM.yyyy");
                NumberFlightR.Text = returnRow["FlightNumber"].ToString();
                AirR.Text = "Boeing 737";
            }
            else
            {
                FromAirR.Text = "-";
                ToAirR.Text = "-";
                DateFlightR.Text = "-";
                NumberFlightR.Text = "-";
                AirR.Text = "-";
            }
        }

        private void CalculateTicketPrice()
        {
            try
            {
                string query = "SELECT EconomyPrice FROM Schedule WHERE ScheduleId = @ScheduleId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ScheduleId", outboundScheduleId);
                        decimal economyPrice = Convert.ToDecimal(cmd.ExecuteScalar());

                        if (classType.ToLower() == "economy")
                            ticketPrice = economyPrice;
                        else if (classType.ToLower() == "business")
                            ticketPrice = Math.Floor(economyPrice * 1.35m);
                        else
                            ticketPrice = Math.Floor(economyPrice * 1.35m * 1.30m);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при расчете цены: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Firstname.Text) ||
                string.IsNullOrWhiteSpace(Lastname.Text) ||
                string.IsNullOrWhiteSpace(Date.Text) ||
                string.IsNullOrWhiteSpace(PasNumber.Text) ||
                string.IsNullOrWhiteSpace(Country.Text) ||
                string.IsNullOrWhiteSpace(Phone.Text))
            {
                MessageBox.Show("Пожалуйста, заполните все поля", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime birthDate;
            if (!DateTime.TryParseExact(Date.Text, "dd.MM.yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out birthDate))
            {
                MessageBox.Show("Неверный формат даты. Используйте ДД.ММ.ГГГГ", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            passengersTable.Rows.Add(
                Firstname.Text.Trim(),
                Lastname.Text.Trim(),
                Date.Text.Trim(),
                PasNumber.Text.Trim(),
                Country.Text.Trim(),
                Phone.Text.Trim()
            );

            ClearPassengerFields();
        }

        private void ClearPassengerFields()
        {
            Firstname.Text = "";
            Lastname.Text = "";
            Date.Text = "00/00/00";
            PasNumber.Text = "";
            Country.Text = "";
            Phone.Text = "";
            Firstname.Focus();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (PassengersGrid.SelectedItem != null)
            {
                DataRowView row = (DataRowView)PassengersGrid.SelectedItem;
                row.Delete();
            }
            else
            {
                MessageBox.Show("Выберите пассажира для удаления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BookButton_Click(object sender, RoutedEventArgs e)
        {
            if (passengersTable.Rows.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы одного пассажира", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                PaymentWindow paymentWindow = new PaymentWindow(
                    passengersTable,
                    outboundScheduleId,
                    returnScheduleId,
                    classType,
                    userId,
                    ticketPrice
                );

                paymentWindow.Owner = this;
                if (paymentWindow.ShowDialog() == true)
                {
                    this.DialogResult = true;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании бронирования: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}