using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;

namespace AMONIC_Airlines
{
    public partial class PaymentWindow : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private DataTable passengers;
        private int outboundScheduleId;
        private int returnScheduleId;
        private string classType;
        private int userId;
        private decimal ticketPrice;

        public PaymentWindow(DataTable passengers, int outboundScheduleId, int returnScheduleId,
                             string classType, int userId, decimal ticketPrice)
        {
            InitializeComponent();
            this.passengers = passengers;
            this.outboundScheduleId = outboundScheduleId;
            this.returnScheduleId = returnScheduleId;
            this.classType = classType;
            this.userId = userId;
            this.ticketPrice = ticketPrice;

            CalculateTotal();
        }

        private void CalculateTotal()
        {
            int multiplier = (returnScheduleId > 0) ? 2 : 1;
            decimal totalAmount = ticketPrice * passengers.Rows.Count * multiplier;
            TotalAmount.Text = totalAmount.ToString("0.00");
        }

        private void IssueTicketsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string bookingRef = GenerateBookingRef();
                int cabinTypeId = GetCabinTypeId(classType);
                int confirmedId = 3;
                int paymentMethodId = GetPaymentMethodId();

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlTransaction transaction = conn.BeginTransaction();

                    try
                    {
                        int paymentId = CreatePaymentRecord(conn, transaction, paymentMethodId);

                        foreach (DataRow row in passengers.Rows)
                        {
                            InsertTicket(conn, transaction, bookingRef, row,
                                outboundScheduleId, cabinTypeId, confirmedId, paymentId);

                            if (returnScheduleId > 0)
                            {
                                InsertTicket(conn, transaction, bookingRef, row,
                                    returnScheduleId, cabinTypeId, confirmedId, paymentId);
                            }
                        }

                        transaction.Commit();

                        MessageBox.Show($"Билеты успешно выпущены!\nНомер бронирования: {bookingRef}",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                        this.DialogResult = true;
                        this.Close();

                        MyTicketsWindow myTicketsWindow = new MyTicketsWindow(userId);
                        myTicketsWindow.ShowDialog();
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
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int CreatePaymentRecord(SqlConnection conn, SqlTransaction transaction, int paymentMethodId)
        {
            string query = @"INSERT INTO Payment (UserId, PaymentMethodId, Amount, PaymentDate) 
                             OUTPUT INSERTED.PaymentId
                             VALUES (@UserId, @PaymentMethodId, @Amount, @PaymentDate)";

            using (SqlCommand cmd = new SqlCommand(query, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@PaymentMethodId", paymentMethodId);
                cmd.Parameters.AddWithValue("@Amount", decimal.Parse(TotalAmount.Text));
                cmd.Parameters.AddWithValue("@PaymentDate", DateTime.Now);

                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private void InsertTicket(SqlConnection conn, SqlTransaction transaction, string bookingRef,
                                  DataRow passenger, int scheduleId, int cabinTypeId,
                                  int confirmedId, int paymentId)
        {
            string query = @"INSERT INTO Ticket (UserId, ScheduleId, CabinTypeId, Email, Firstname, Lastname, 
                              Phone, PassportNumber, PassportCountryId, Cost, ConfirmedId, PaymentId, BookingRef) 
                             VALUES (@UserId, @ScheduleId, @CabinTypeId, @Email, @Firstname, @Lastname, 
                              @Phone, @PassportNumber, 1, @Cost, @ConfirmedId, @PaymentId, @BookingRef)";

            using (SqlCommand cmd = new SqlCommand(query, conn, transaction))
            {
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@ScheduleId", scheduleId);
                cmd.Parameters.AddWithValue("@CabinTypeId", cabinTypeId);
                cmd.Parameters.AddWithValue("@Email", "");
                cmd.Parameters.AddWithValue("@Firstname", passenger["Firstname"]);
                cmd.Parameters.AddWithValue("@Lastname", passenger["Lastname"]);
                cmd.Parameters.AddWithValue("@Phone", passenger["Phone"]);
                cmd.Parameters.AddWithValue("@PassportNumber", passenger["PasNumber"]);
                cmd.Parameters.AddWithValue("@Cost", ticketPrice);
                cmd.Parameters.AddWithValue("@ConfirmedId", confirmedId);
                cmd.Parameters.AddWithValue("@PaymentId", paymentId);
                cmd.Parameters.AddWithValue("@BookingRef", bookingRef);
                cmd.ExecuteNonQuery();
            }
        }

        private string GenerateBookingRef()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            Random random = new Random();
            return new string(Enumerable.Repeat(chars, 6).Select(s => s[random.Next(s.Length)]).ToArray());
        }

        private int GetCabinTypeId(string classType)
        {
            if (classType.ToLower() == "business") return 2;
            if (classType.ToLower() == "first") return 3;
            return 1;
        }

        private int GetPaymentMethodId()
        {
            if (CardPayment.IsChecked == true) return 1;
            if (CashPayment.IsChecked == true) return 2;
            if (VoucherPayment.IsChecked == true) return 3;
            return 1;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}