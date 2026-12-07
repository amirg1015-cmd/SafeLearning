using System.Windows;            // Visibility
using System.Windows.Controls;   // UserControl
using SafeLearning.Models;       // ChartBar
using SafeLearning.Services;     // StatisticsService

namespace SafeLearning.Views
{
    // דף הסטטיסטיקה: כרטיסי סיכום ושני גרפים
    public partial class StatisticsPage : UserControl
    {
        private readonly StatisticsService _service = new();

        public StatisticsPage()
        {
            InitializeComponent();
            LoadStatistics();
        }

        // טוענת את כל הנתונים ומציגה אותם
        private void LoadStatistics()
        {
            try
            {
                // כרטיסי הסיכום
                WeekTotalTextBlock.Text = FormatMinutes(_service.GetWeekTotalMinutes());
                DonePercentTextBlock.Text = $"{_service.GetTaskDonePercent()}%";
                BlockedTextBlock.Text = _service.GetWeekBlockedAttempts().ToString();

                // גרף לפי ימים
                WeekChart.ItemsSource = _service.GetWeekBars();

                // גרף לפי מקצועות. אם אין נתונים, מוצגת הודעה
                List<ChartBar> subjectBars = _service.GetSubjectBars();
                SubjectChart.ItemsSource = subjectBars;
                NoSubjectsTextBlock.Visibility = subjectBars.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בטעינת הסטטיסטיקה: {ex.Message}";
            }
        }

        // מציגה דקות בפורמט קריא, למשל "2 שע' 15 דק'"
        private static string FormatMinutes(int totalMinutes)
        {
            int hours = totalMinutes / 60;     // חלוקה שלמה: כמה שעות מלאות
            int minutes = totalMinutes % 60;   // שארית: כמה דקות נשארו

            return hours > 0 ? $"{hours} שע' {minutes} דק'" : $"{minutes} דק'";
        }
    }
}