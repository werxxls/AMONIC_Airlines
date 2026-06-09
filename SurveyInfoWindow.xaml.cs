using System;
using System.Data.SqlClient;
using System.Windows;

namespace AMONIC_Airlines
{
    public partial class SurveyInfoWindow : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";

        public SurveyInfoWindow()
        {
            InitializeComponent();
            LoadSummary();
        }

        private void LoadSummary()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string countQuery = "SELECT COUNT(*) FROM Survey";
                    using (SqlCommand cmd = new SqlCommand(countQuery, conn))
                    {
                        int totalCount = Convert.ToInt32(cmd.ExecuteScalar());
                        SampleSize.Text = $"Размер выборки: {totalCount} взрослых";
                    }

                    string query = @"SELECT 
                        SUM(CASE WHEN Gender IN ('M', 'Male') THEN 1 ELSE 0 END) as Male,
                        SUM(CASE WHEN Gender IN ('F', 'Female') THEN 1 ELSE 0 END) as Female,
                        SUM(CASE WHEN Age BETWEEN 18 AND 24 THEN 1 ELSE 0 END) as Age18_24,
                        SUM(CASE WHEN Age BETWEEN 25 AND 39 THEN 1 ELSE 0 END) as Age25_39,
                        SUM(CASE WHEN Age BETWEEN 40 AND 59 THEN 1 ELSE 0 END) as Age40_59,
                        SUM(CASE WHEN Age >= 60 THEN 1 ELSE 0 END) as Age60Plus,
                        SUM(CASE WHEN CabinTypeId = 1 THEN 1 ELSE 0 END) as Economy,
                        SUM(CASE WHEN CabinTypeId = 2 THEN 1 ELSE 0 END) as Business,
                        SUM(CASE WHEN CabinTypeId = 3 THEN 1 ELSE 0 END) as First
                        FROM Survey";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (var r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                MaleCount.Text = GetSafeValue(r["Male"]);
                                FemaleCount.Text = GetSafeValue(r["Female"]);
                                Age18_24.Text = GetSafeValue(r["Age18_24"]);
                                Age25_39.Text = GetSafeValue(r["Age25_39"]);
                                Age40_59.Text = GetSafeValue(r["Age40_59"]);
                                Age60Plus.Text = GetSafeValue(r["Age60Plus"]);
                                EconomyCount.Text = GetSafeValue(r["Economy"]);
                                BusinessCount.Text = GetSafeValue(r["Business"]);
                                FirstCount.Text = GetSafeValue(r["First"]);
                            }
                        }
                    }

                    LoadAirportCounts(conn);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadAirportCounts(SqlConnection conn)
        {
            string query = @"SELECT 
                a.IATACode,
                COUNT(*) as Cnt
                FROM Survey s
                INNER JOIN Airport a ON s.Airport2Id = a.AirportId
                GROUP BY a.IATACode";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string code = r["IATACode"].ToString();
                        string count = r["Cnt"].ToString();

                        switch (code)
                        {
                            case "AUH": AUHCount.Text = count; break;
                            case "BAH": BAHCount.Text = count; break;
                            case "ADE": ADECount.Text = count; break;
                            case "DOH": DOHCount.Text = count; break;
                            case "RUH": RUHCount.Text = count; break;
                            case "CAI": CAICount.Text = count; break;
                        }
                    }
                }
            }
        }

        private string GetSafeValue(object value)
        {
            return value == DBNull.Value ? "0" : value.ToString();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}