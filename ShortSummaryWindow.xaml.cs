using System;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Windows;

namespace AMONIC_Airlines
{
    public partial class ShortSummaryWindow : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";

        public ShortSummaryWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            Stopwatch sw = Stopwatch.StartNew();

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    DateTime maxDate = GetMaxDateFromSchedule(conn);

                    LoadFlightsStats(conn, maxDate);
                    LoadAvgFlightTime(conn, maxDate);
                    LoadTopCustomers(conn, maxDate);
                    LoadBusiestQuietestDays(conn, maxDate);
                    LoadTopOffices(conn, maxDate);
                    LoadRevenue(conn, maxDate);
                    LoadEmptySeats(conn, maxDate);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            sw.Stop();
            GenerationTime.Text = $"{sw.Elapsed.TotalSeconds:F3} сек";
        }

        private DateTime GetMaxDateFromSchedule(SqlConnection conn)
        {
            string query = "SELECT ISNULL(MAX(Date), GETDATE()) as MaxDate FROM Schedule";
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                object result = cmd.ExecuteScalar();
                return result != DBNull.Value ? Convert.ToDateTime(result) : DateTime.Now;
            }
        }

        private void LoadFlightsStats(SqlConnection conn, DateTime referenceDate)
        {
            string query = @"SELECT 
                SUM(CASE WHEN ConfirmedId <> 4 THEN 1 ELSE 0 END) as Confirmed,
                SUM(CASE WHEN ConfirmedId = 4 THEN 1 ELSE 0 END) as Cancelled
                FROM Schedule
                WHERE Date >= DATEADD(DAY, -30, @ReferenceDate) AND Date <= @ReferenceDate";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@ReferenceDate", referenceDate);
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        FlightsConfirmed.Text = r["Confirmed"] == DBNull.Value ? "0" : r["Confirmed"].ToString();
                        FlightsCancelled.Text = r["Cancelled"] == DBNull.Value ? "0" : r["Cancelled"].ToString();
                    }
                }
            }
        }

        private void LoadAvgFlightTime(SqlConnection conn, DateTime referenceDate)
        {
            string query = @"
                SELECT 
                    ISNULL(AVG(r.FlightTime * 1.0), 0) as AvgFlightTime
                FROM Schedule s
                INNER JOIN Route r ON s.RouteId = r.RouteId
                WHERE s.Date >= DATEADD(DAY, -30, @ReferenceDate) 
                  AND s.Date <= @ReferenceDate
                  AND s.ConfirmedId <> 4";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@ReferenceDate", referenceDate);
                object result = cmd.ExecuteScalar();
                double avgHours = result != DBNull.Value ? Convert.ToDouble(result) : 0;

                AvgDailyFlightTime.Text = $"{avgHours:F1} ч";
            }
        }

        private void LoadTopCustomers(SqlConnection conn, DateTime referenceDate)
        {
            string query = @"SELECT TOP 3 
                t.Firstname + ' ' + t.Lastname as Name, 
                COUNT(*) as Cnt 
                FROM Ticket t
                INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                WHERE t.ConfirmedId <> 4
                AND s.Date >= DATEADD(DAY, -30, @ReferenceDate) AND s.Date <= @ReferenceDate
                GROUP BY t.Firstname, t.Lastname 
                ORDER BY Cnt DESC";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@ReferenceDate", referenceDate);
                using (var r = cmd.ExecuteReader())
                {
                    int i = 1;
                    while (r.Read())
                    {
                        string text = $"{r["Name"]} ({r["Cnt"]} билетов)";
                        if (i == 1) TopCustomer1.Text = text;
                        else if (i == 2) TopCustomer2.Text = text;
                        else if (i == 3) TopCustomer3.Text = text;
                        i++;
                    }
                }
            }
        }

        private void LoadBusiestQuietestDays(SqlConnection conn, DateTime referenceDate)
        {
            string queryBusiest = @"SELECT TOP 1 
                CONVERT(varchar(10), s.Date, 104) as FlightDate,
                COUNT(t.TicketId) as PassengerCount
                FROM Schedule s
                LEFT JOIN Ticket t ON s.ScheduleId = t.ScheduleId AND t.ConfirmedId <> 4
                WHERE s.Date >= DATEADD(DAY, -30, @ReferenceDate) AND s.Date <= @ReferenceDate
                GROUP BY s.Date
                ORDER BY PassengerCount DESC";

            using (SqlCommand cmd = new SqlCommand(queryBusiest, conn))
            {
                cmd.Parameters.AddWithValue("@ReferenceDate", referenceDate);
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        BusiestDay.Text = $"{r["FlightDate"]} ({r["PassengerCount"]} пассажиров)";
                    }
                }
            }

            string queryQuietest = @"SELECT TOP 1 
                CONVERT(varchar(10), s.Date, 104) as FlightDate,
                COUNT(t.TicketId) as PassengerCount
                FROM Schedule s
                LEFT JOIN Ticket t ON s.ScheduleId = t.ScheduleId AND t.ConfirmedId <> 4
                WHERE s.Date >= DATEADD(DAY, -30, @ReferenceDate) AND s.Date <= @ReferenceDate
                GROUP BY s.Date
                ORDER BY PassengerCount ASC";

            using (SqlCommand cmd = new SqlCommand(queryQuietest, conn))
            {
                cmd.Parameters.AddWithValue("@ReferenceDate", referenceDate);
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        QuietestDay.Text = $"{r["FlightDate"]} ({r["PassengerCount"]} пассажиров)";
                    }
                }
            }
        }

        private void LoadTopOffices(SqlConnection conn, DateTime referenceDate)
        {
            string query = @"SELECT TOP 3 
                ISNULL(o.Title, 'Не указан') as OfficeName,
                COUNT(t.TicketId) as SalesCount
                FROM Ticket t
                INNER JOIN Users u ON t.UserId = u.UserId
                LEFT JOIN User_Office uo ON u.UserId = uo.UserId
                LEFT JOIN Office o ON uo.OfficeId = o.OfficeId
                INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                WHERE t.ConfirmedId <> 4
                AND s.Date >= DATEADD(DAY, -30, @ReferenceDate) AND s.Date <= @ReferenceDate
                GROUP BY o.Title
                ORDER BY SalesCount DESC";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@ReferenceDate", referenceDate);
                using (var r = cmd.ExecuteReader())
                {
                    int i = 1;
                    while (r.Read())
                    {
                        string text = $"{r["OfficeName"]} ({r["SalesCount"]} продаж)";
                        if (i == 1) TopOffice1.Text = text;
                        else if (i == 2) TopOffice2.Text = text;
                        else if (i == 3) TopOffice3.Text = text;
                        i++;
                    }
                }
            }
        }

        private void LoadRevenue(SqlConnection conn, DateTime referenceDate)
        {
            string query = @"
                SELECT 
                    CONVERT(varchar(10), DATEADD(DAY, -1, @RefDate), 104) as DateLabel,
                    ISNULL(SUM(
                        CASE t.CabinTypeId
                            WHEN 1 THEN s.EconomyPrice
                            WHEN 2 THEN FLOOR(s.EconomyPrice * 1.35)
                            WHEN 3 THEN FLOOR(s.EconomyPrice * 1.35 * 1.30)
                            ELSE s.EconomyPrice
                        END
                    ), 0) as Revenue
                FROM Ticket t
                INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                WHERE t.ConfirmedId <> 4
                AND CONVERT(date, s.Date) = CONVERT(date, DATEADD(DAY, -1, @RefDate))

                UNION ALL

                SELECT 
                    CONVERT(varchar(10), DATEADD(DAY, -2, @RefDate), 104) as DateLabel,
                    ISNULL(SUM(
                        CASE t.CabinTypeId
                            WHEN 1 THEN s.EconomyPrice
                            WHEN 2 THEN FLOOR(s.EconomyPrice * 1.35)
                            WHEN 3 THEN FLOOR(s.EconomyPrice * 1.35 * 1.30)
                            ELSE s.EconomyPrice
                        END
                    ), 0) as Revenue
                FROM Ticket t
                INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                WHERE t.ConfirmedId <> 4
                AND CONVERT(date, s.Date) = CONVERT(date, DATEADD(DAY, -2, @RefDate))

                UNION ALL

                SELECT 
                    CONVERT(varchar(10), DATEADD(DAY, -3, @RefDate), 104) as DateLabel,
                    ISNULL(SUM(
                        CASE t.CabinTypeId
                            WHEN 1 THEN s.EconomyPrice
                            WHEN 2 THEN FLOOR(s.EconomyPrice * 1.35)
                            WHEN 3 THEN FLOOR(s.EconomyPrice * 1.35 * 1.30)
                            ELSE s.EconomyPrice
                        END
                    ), 0) as Revenue
                FROM Ticket t
                INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                WHERE t.ConfirmedId <> 4
                AND CONVERT(date, s.Date) = CONVERT(date, DATEADD(DAY, -3, @RefDate))";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@RefDate", referenceDate);
                using (var r = cmd.ExecuteReader())
                {
                    int i = 1;
                    while (r.Read())
                    {
                        decimal revenue = Convert.ToDecimal(r["Revenue"]);
                        string text = $"{revenue:F2} $";
                        if (i == 1) RevenueYesterday.Text = text;
                        else if (i == 2) RevenueTwoDaysAgo.Text = text;
                        else if (i == 3) RevenueThreeDaysAgo.Text = text;
                        i++;
                    }
                }
            }
        }

        private void LoadEmptySeats(SqlConnection conn, DateTime referenceDate)
        {
            string query = @"
                DECLARE @CurrentWeekStart DATE = DATEADD(DAY, -7, @RefDate);
                DECLARE @CurrentWeekEnd DATE = @RefDate;
                DECLARE @LastWeekStart DATE = DATEADD(DAY, -14, @RefDate);
                DECLARE @LastWeekEnd DATE = DATEADD(DAY, -7, @RefDate);
                DECLARE @TwoWeeksAgoStart DATE = DATEADD(DAY, -21, @RefDate);
                DECLARE @TwoWeeksAgoEnd DATE = DATEADD(DAY, -14, @RefDate);

                -- Текущая неделя
                SELECT 
                    ISNULL(CAST(
                        (SELECT ISNULL(SUM(ac.TotalSeats), 1) 
                         FROM Schedule s 
                         INNER JOIN Aircraft ac ON s.AircraftId = ac.AircraftId
                         WHERE s.Date >= @CurrentWeekStart AND s.Date <= @CurrentWeekEnd)
                        - 
                        (SELECT COUNT(*) 
                         FROM Ticket t 
                         INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                         WHERE t.ConfirmedId <> 4
                         AND s.Date >= @CurrentWeekStart AND s.Date <= @CurrentWeekEnd)
                    AS FLOAT) / 
                    NULLIF((SELECT ISNULL(SUM(ac.TotalSeats), 1) 
                            FROM Schedule s 
                            INNER JOIN Aircraft ac ON s.AircraftId = ac.AircraftId
                            WHERE s.Date >= @CurrentWeekStart AND s.Date <= @CurrentWeekEnd), 0)
                * 100, 0) as EmptyPercent;

                -- Прошлая неделя
                SELECT 
                    ISNULL(CAST(
                        (SELECT ISNULL(SUM(ac.TotalSeats), 1) 
                         FROM Schedule s 
                         INNER JOIN Aircraft ac ON s.AircraftId = ac.AircraftId
                         WHERE s.Date >= @LastWeekStart AND s.Date < @LastWeekEnd)
                        - 
                        (SELECT COUNT(*) 
                         FROM Ticket t 
                         INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                         WHERE t.ConfirmedId <> 4
                         AND s.Date >= @LastWeekStart AND s.Date < @LastWeekEnd)
                    AS FLOAT) / 
                    NULLIF((SELECT ISNULL(SUM(ac.TotalSeats), 1) 
                            FROM Schedule s 
                            INNER JOIN Aircraft ac ON s.AircraftId = ac.AircraftId
                            WHERE s.Date >= @LastWeekStart AND s.Date < @LastWeekEnd), 0)
                * 100, 0) as EmptyPercent;

                -- Две недели назад
                SELECT 
                    ISNULL(CAST(
                        (SELECT ISNULL(SUM(ac.TotalSeats), 1) 
                         FROM Schedule s 
                         INNER JOIN Aircraft ac ON s.AircraftId = ac.AircraftId
                         WHERE s.Date >= @TwoWeeksAgoStart AND s.Date < @TwoWeeksAgoEnd)
                        - 
                        (SELECT COUNT(*) 
                         FROM Ticket t 
                         INNER JOIN Schedule s ON t.ScheduleId = s.ScheduleId
                         WHERE t.ConfirmedId <> 4
                         AND s.Date >= @TwoWeeksAgoStart AND s.Date < @TwoWeeksAgoEnd)
                    AS FLOAT) / 
                    NULLIF((SELECT ISNULL(SUM(ac.TotalSeats), 1) 
                            FROM Schedule s 
                            INNER JOIN Aircraft ac ON s.AircraftId = ac.AircraftId
                            WHERE s.Date >= @TwoWeeksAgoStart AND s.Date < @TwoWeeksAgoEnd), 0)
                * 100, 0) as EmptyPercent;";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@RefDate", referenceDate.Date);
                using (var r = cmd.ExecuteReader())
                {
                    int i = 1;
                    while (r.Read())
                    {
                        double percent = r["EmptyPercent"] == DBNull.Value ? 0 : Convert.ToDouble(r["EmptyPercent"]);
                        string text = $"{percent:F1} %";
                        if (i == 1) EmptySeatsThisWeek.Text = text;
                        else if (i == 2) EmptySeatsLastWeek.Text = text;
                        else if (i == 3) EmptySeatsTwoWeeksAgo.Text = text;
                        i++;
                    }
                }
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}