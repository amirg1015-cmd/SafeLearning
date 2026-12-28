using System.Windows;            // RoutedEventArgs, Visibility, DataTemplate
using System.Windows.Controls;   // UserControl
using SafeLearning.Models;       // ChartBar, StatCard, StatsPeriod
using SafeLearning.Services;     // StatisticsService

namespace SafeLearning.Views
{
    // דף הסטטיסטיקה: בחירת תקופה, כרטיסי השוואה וגרפים
    public partial class StatisticsPage : UserControl
    {
        // צבעי השינוי: ירוק לשיפור, אדום לירידה
        private const string GoodColor = "#16A34A";
        private const string BadColor = "#DC2626";

        private readonly StatisticsService _service = new();

        // התקופה שמוצגת כרגע, ויום בתוכה
        private StatsPeriod _period = StatsPeriod.Month;
        private DateTime _anchor = DateTime.Today;

        public StatisticsPage()
        {
            InitializeComponent();

            // בחירת "חודש" מפעילה את Period_Checked, שטוען את הנתונים
            MonthRadio.IsChecked = true;
        }

        // בחירה בכפתור "שבוע" או "חודש": חוזרים לתקופה הנוכחית
        private void Period_Checked(object sender, RoutedEventArgs e)
        {
            _period = sender == WeekRadio ? StatsPeriod.Week : StatsPeriod.Month;
            _anchor = DateTime.Today;
            LoadStatistics();
        }

        // "הקודם": תקופה אחת אחורה
        private void PrevButton_Click(object sender, RoutedEventArgs e)
        {
            _anchor = StatisticsService.Shift(_period, _anchor, -1);
            LoadStatistics();
        }

        // "הבא": תקופה אחת קדימה
        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            _anchor = StatisticsService.Shift(_period, _anchor, 1);
            LoadStatistics();
        }

        // טוענת ומציגה את כל הנתונים של התקופה
        private void LoadStatistics()
        {
            try
            {
                // כותרת התקופה
                PeriodTitleTextBlock.Text = StatisticsService.GetTitle(_period, _anchor);

                // אי אפשר לעבור לתקופה שעוד לא התחילה
                var (nextFrom, _) = StatisticsService.GetRange(_period, StatisticsService.Shift(_period, _anchor, 1));
                NextButton.IsEnabled = nextFrom <= DateTime.Today;

                // הסבר על ההשוואה
                string previousName = StatisticsService.GetPreviousName(_period, _anchor);
                CompareTextBlock.Text = StatisticsService.IsInProgress(_period, _anchor)
                    ? $"השינויים מחושבים לעומת {previousName}, באותו מספר ימים מתחילת התקופה."
                    : $"השינויים מחושבים לעומת {previousName}.";

                // כרטיסי הסיכום
                var (current, previous) = _service.GetSummaries(_period, _anchor);

                CardsControl.ItemsSource = new List<StatCard>
                {
                    MakePercentCard("זמן למידה", FormatMinutes(current.TotalMinutes),
                                    current.TotalMinutes, previous.TotalMinutes, false),
                    MakeDaysCard("ימי למידה", $"{current.StudyDays} מתוך {current.DaysInPeriod}",
                                 current.StudyDays, previous.StudyDays),
                    MakePercentCard("ממוצע ליום למידה", FormatMinutes(current.AverageMinutesPerStudyDay),
                                    current.AverageMinutesPerStudyDay, previous.AverageMinutesPerStudyDay, false),
                    MakeDaysCard("ימים שעמדת ביעד", current.GoalDays.ToString(),
                                 current.GoalDays, previous.GoalDays),
                    MakePercentCard("סשנים", current.SessionCount.ToString(),
                                    current.SessionCount, previous.SessionCount, false),
                    // בניסיונות הסחה, ירידה היא שיפור
                    MakePercentCard("ניסיונות הסחה", current.BlockedAttempts.ToString(),
                                    current.BlockedAttempts, previous.BlockedAttempts, true)
                };

                TasksTextBlock.Text = $"מטלות שבוצעו (מכל הזמנים): {_service.GetTaskDonePercent()}%";

                // גרף לפי יום: עמודות רחבות לשבוע, צרות לחודש
                bool isWeek = _period == StatsPeriod.Week;
                DayChart.ItemTemplate = (DataTemplate)FindResource(isWeek ? "BarTemplate" : "SmallBarTemplate");
                DayChart.ItemsSource = _service.GetDayBars(_period, _anchor);
                DayChartTitle.Text = isWeek ? "דקות למידה לפי יום" : "דקות למידה בכל יום בחודש";

                // גרף לפי מקצוע. אם אין נתונים, מוצגת הודעה
                List<ChartBar> subjectBars = _service.GetSubjectBars(_period, _anchor);
                SubjectChart.ItemsSource = subjectBars;
                NoSubjectsTextBlock.Visibility = subjectBars.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                ErrorTextBlock.Text = "";
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בטעינת הסטטיסטיקה: {ex.Message}";
            }
        }

        // כרטיס עם שינוי באחוזים, למשל "▲ 18%"
        // lowerIsBetter: true כשירידה היא שיפור (ניסיונות הסחה)
        private static StatCard MakePercentCard(string title, string value, int current, int previous, bool lowerIsBetter)
        {
            var card = new StatCard { Title = title, Value = value };
            int? percent = StatisticsService.PercentChange(current, previous);

            if (percent == null)
            {
                // אין נתונים בתקופה הקודמת
                card.ChangeText = current == 0 ? "ללא שינוי" : "אין נתונים להשוואה";
            }
            else if (percent == 0)
            {
                card.ChangeText = "ללא שינוי";
            }
            else
            {
                bool up = percent > 0;
                card.ChangeText = up ? $"▲ {percent}%" : $"▼ {-percent}%";
                card.ChangeColor = up != lowerIsBetter ? GoodColor : BadColor;
            }

            return card;
        }

        // כרטיס עם שינוי בימים, למשל "▲ 3 ימים"
        private static StatCard MakeDaysCard(string title, string value, int current, int previous)
        {
            var card = new StatCard { Title = title, Value = value };
            int diff = current - previous;

            if (diff == 0)
            {
                card.ChangeText = "ללא שינוי";
            }
            else
            {
                int days = Math.Abs(diff);
                string daysText = days == 1 ? "יום אחד" : $"{days} ימים";
                card.ChangeText = diff > 0 ? $"▲ {daysText}" : $"▼ {daysText}";
                card.ChangeColor = diff > 0 ? GoodColor : BadColor;
            }

            return card;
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