using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace AMONIC_Airlines
{
    public partial class SurveyWindow : Window
    {
        string connectionString = "Server=MariA\\MSSQLSERVER03; Database=AMONIC_Airlines; Trusted_Connection=True;";
        private int userId;

        public SurveyWindow(int userId)
        {
            InitializeComponent();
            this.userId = userId;
            LoadAirports();
        }

        private void LoadAirports()
        {
            string query = "SELECT AirportId, IATACode FROM Airport ORDER BY IATACode";
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            FromAirport.Items.Add(new ComboBoxItem { Content = r["IATACode"], Tag = r["AirportId"] });
                            ToAirport.Items.Add(new ComboBoxItem { Content = r["IATACode"], Tag = r["AirportId"] });
                        }
                    }
                }
            }

            if (FromAirport.Items.Count > 0) FromAirport.SelectedIndex = 0;
            if (ToAirport.Items.Count > 0) ToAirport.SelectedIndex = 1;
        }

        private int GetQuestionValue(RadioButton excellent, RadioButton veryGood, RadioButton good,
                                     RadioButton satisfactory, RadioButton needsImprovement,
                                     RadioButton poor, RadioButton dontKnow)
        {
            if (excellent?.IsChecked == true) return 1;
            if (veryGood?.IsChecked == true) return 2;
            if (good?.IsChecked == true) return 3;
            if (satisfactory?.IsChecked == true) return 4;
            if (needsImprovement?.IsChecked == true) return 5;
            if (poor?.IsChecked == true) return 6;
            if (dontKnow?.IsChecked == true) return 7;
            return 0;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (FromAirport.SelectedItem == null || ToAirport.SelectedItem == null || string.IsNullOrEmpty(Age.Text))
            {
                MessageBox.Show("Заполните все поля", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int fromId = Convert.ToInt32(((ComboBoxItem)FromAirport.SelectedItem).Tag);
            int toId = Convert.ToInt32(((ComboBoxItem)ToAirport.SelectedItem).Tag);
            int age;

            if (!int.TryParse(Age.Text, out age) || age < 1 || age > 120)
            {
                MessageBox.Show("Введите корректный возраст (1-120)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string gender = MaleGender.IsChecked == true ? "M" : "F";

            int cabinTypeId = EconomyClass.IsChecked == true ? 1 :
                             (BusinessClass.IsChecked == true ? 2 : 3);

            int q1 = GetQuestionValue(Q1_Excellent, Q1_VeryGood, Q1_Good, Q1_Satisfactory,
                                      Q1_NeedsImprovement, Q1_Poor, Q1_DontKnow);
            int q2 = GetQuestionValue(Q2_Excellent, Q2_VeryGood, Q2_Good, Q2_Satisfactory,
                                      Q2_NeedsImprovement, Q2_Poor, Q2_DontKnow);
            int q3 = GetQuestionValue(Q3_Excellent, Q3_VeryGood, Q3_Good, Q3_Satisfactory,
                                      Q3_NeedsImprovement, Q3_Poor, Q3_DontKnow);
            int q4 = GetQuestionValue(Q4_Excellent, Q4_VeryGood, Q4_Good, Q4_Satisfactory,
                                      Q4_NeedsImprovement, Q4_Poor, Q4_DontKnow);

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlTransaction transaction = conn.BeginTransaction();

                    try
                    {
                        string insertSurvey = @"INSERT INTO Survey (Airport1Id, Airport2Id, Age, Gender, CabinTypeId) 
                                                OUTPUT INSERTED.SurveyId 
                                                VALUES (@FromId, @ToId, @Age, @Gender, @CabinTypeId)";

                        int surveyId;
                        using (SqlCommand cmd = new SqlCommand(insertSurvey, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@FromId", fromId);
                            cmd.Parameters.AddWithValue("@ToId", toId);
                            cmd.Parameters.AddWithValue("@Age", age);
                            cmd.Parameters.AddWithValue("@Gender", gender);
                            cmd.Parameters.AddWithValue("@CabinTypeId", cabinTypeId);
                            surveyId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        string insertQ = "INSERT INTO Questions (SurveyId, Question, Value) VALUES (@SurveyId, @Question, @Value)";
                        using (SqlCommand cmd = new SqlCommand(insertQ, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@SurveyId", surveyId);

                            cmd.Parameters.AddWithValue("@Question", "Q1");
                            cmd.Parameters.AddWithValue("@Value", q1);
                            cmd.ExecuteNonQuery();

                            cmd.Parameters["@Question"].Value = "Q2";
                            cmd.Parameters["@Value"].Value = q2;
                            cmd.ExecuteNonQuery();

                            cmd.Parameters["@Question"].Value = "Q3";
                            cmd.Parameters["@Value"].Value = q3;
                            cmd.ExecuteNonQuery();

                            cmd.Parameters["@Question"].Value = "Q4";
                            cmd.Parameters["@Value"].Value = q4;
                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();

                        MessageBox.Show("Спасибо за ваш отзыв!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        this.Close();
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
                MessageBox.Show($"Ошибка сохранения опроса: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}