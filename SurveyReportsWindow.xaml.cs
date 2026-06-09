using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AMONIC_Airlines
{
    public partial class SurveyReportsWindow : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private DataTable reportData;

        public SurveyReportsWindow()
        {
            InitializeComponent();
            LoadReport();
        }

        private void LoadReport()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    reportData = new DataTable();

                    reportData.Columns.Add("Question", typeof(string));
                    reportData.Columns.Add("Total", typeof(int));
                    reportData.Columns.Add("Male", typeof(int));
                    reportData.Columns.Add("Female", typeof(int));
                    reportData.Columns.Add("Age18_24", typeof(int));
                    reportData.Columns.Add("Age25_39", typeof(int));
                    reportData.Columns.Add("Age40_59", typeof(int));
                    reportData.Columns.Add("Age60Plus", typeof(int));
                    reportData.Columns.Add("Economy", typeof(int));
                    reportData.Columns.Add("Business", typeof(int));
                    reportData.Columns.Add("First", typeof(int));
                    reportData.Columns.Add("AUH", typeof(int));
                    reportData.Columns.Add("BAH", typeof(int));
                    reportData.Columns.Add("DOH", typeof(int));
                    reportData.Columns.Add("RYU", typeof(int));
                    reportData.Columns.Add("CAI", typeof(int));

                    string[] questions = { "Q1", "Q2", "Q3", "Q4" };
                    string[] ratings = { "Outstanding", "Very Good", "Good", "Adequate", "Needs Improvement", "Poor", "Don't know" };

                    for (int q = 0; q < questions.Length; q++)
                    {
                        for (int rating = 1; rating <= 7; rating++)
                        {
                            DataRow row = reportData.NewRow();
                            row["Question"] = $"{questions[q]}: {ratings[rating - 1]}";

                            string query = $@"
                                SELECT 
                                    COUNT(*) as Total,
                                    SUM(CASE WHEN s.Gender IN ('M', 'Male') THEN 1 ELSE 0 END) as Male,
                                    SUM(CASE WHEN s.Gender IN ('F', 'Female') THEN 1 ELSE 0 END) as Female,
                                    SUM(CASE WHEN s.Age BETWEEN 18 AND 24 THEN 1 ELSE 0 END) as Age18_24,
                                    SUM(CASE WHEN s.Age BETWEEN 25 AND 39 THEN 1 ELSE 0 END) as Age25_39,
                                    SUM(CASE WHEN s.Age BETWEEN 40 AND 59 THEN 1 ELSE 0 END) as Age40_59,
                                    SUM(CASE WHEN s.Age >= 60 THEN 1 ELSE 0 END) as Age60Plus,
                                    SUM(CASE WHEN s.CabinTypeId = 1 THEN 1 ELSE 0 END) as Economy,
                                    SUM(CASE WHEN s.CabinTypeId = 2 THEN 1 ELSE 0 END) as Business,
                                    SUM(CASE WHEN s.CabinTypeId = 3 THEN 1 ELSE 0 END) as First
                                FROM Questions q
                                INNER JOIN Survey s ON q.SurveyId = s.SurveyId
                                WHERE q.Question = @Question AND q.Value = @Rating";

                            using (SqlCommand cmd = new SqlCommand(query, conn))
                            {
                                cmd.Parameters.AddWithValue("@Question", questions[q]);
                                cmd.Parameters.AddWithValue("@Rating", rating);

                                using (var r = cmd.ExecuteReader())
                                {
                                    if (r.Read())
                                    {
                                        row["Total"] = GetSafeInt(r["Total"]);
                                        row["Male"] = GetSafeInt(r["Male"]);
                                        row["Female"] = GetSafeInt(r["Female"]);
                                        row["Age18_24"] = GetSafeInt(r["Age18_24"]);
                                        row["Age25_39"] = GetSafeInt(r["Age25_39"]);
                                        row["Age40_59"] = GetSafeInt(r["Age40_59"]);
                                        row["Age60Plus"] = GetSafeInt(r["Age60Plus"]);
                                        row["Economy"] = GetSafeInt(r["Economy"]);
                                        row["Business"] = GetSafeInt(r["Business"]);
                                        row["First"] = GetSafeInt(r["First"]);
                                    }
                                }
                            }

                            string airportQuery = $@"
                                SELECT a.IATACode, COUNT(*) as Cnt
                                FROM Questions q
                                INNER JOIN Survey s ON q.SurveyId = s.SurveyId
                                INNER JOIN Airport a ON s.Airport2Id = a.AirportId
                                WHERE q.Question = @Question AND q.Value = @Rating
                                GROUP BY a.IATACode";

                            using (SqlCommand cmd = new SqlCommand(airportQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@Question", questions[q]);
                                cmd.Parameters.AddWithValue("@Rating", rating);

                                using (var r = cmd.ExecuteReader())
                                {
                                    while (r.Read())
                                    {
                                        string code = r["IATACode"].ToString();
                                        int count = Convert.ToInt32(r["Cnt"]);

                                        switch (code)
                                        {
                                            case "AUH": row["AUH"] = count; break;
                                            case "BAH": row["BAH"] = count; break;
                                            case "DOH": row["DOH"] = count; break;
                                            case "RYU": row["RYU"] = count; break;
                                            case "CAI": row["CAI"] = count; break;
                                        }
                                    }
                                }
                            }

                            reportData.Rows.Add(row);
                        }
                    }

                    SurveyDataGrid.ItemsSource = reportData.DefaultView;
                    ApplyRowColors();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyRowColors()
        {
            SurveyDataGrid.LoadingRow += (s, e) =>
            {
                if (e.Row.Item is DataRowView rowView)
                {
                    int index = reportData.Rows.IndexOf(rowView.Row);

                    if (index % 2 == 0)
                    {
                        e.Row.Background = new SolidColorBrush(Color.FromRgb(255, 253, 245));
                    }
                    else
                    {
                        e.Row.Background = new SolidColorBrush(Colors.White);
                    }
                }
            };
        }

        private int GetSafeInt(object value)
        {
            return value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }

        private void SummaryButton_Click(object sender, RoutedEventArgs e)
        {
            SurveyInfoWindow infoWindow = new SurveyInfoWindow();
            infoWindow.Owner = this;
            infoWindow.ShowDialog();
        }

        private void DetailedButton_Click(object sender, RoutedEventArgs e)
        {
            LoadReport();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}