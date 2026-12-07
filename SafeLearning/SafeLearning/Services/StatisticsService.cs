using SafeLearning.Data;      // StatisticsRepository
using SafeLearning.Models;    // ChartBar

namespace SafeLearning.Services
{
    // מכינה את נתוני הסטטיסטיקה לתצוגה
    public class StatisticsService
    {
        // הגובה של העמודה הגבוהה ביותר בגרף, בפיקסלים
        private const double MaxBarHeight = 150;

        // שמות הימים בעברית, לפי הסדר של DayOfWeek (ראשון = 0)
        private static readonly string[] HebrewDays = { "א'", "ב'", "ג'", "ד'", "ה'", "ו'", "ש'" };

        private readonly StatisticsRepository _repository = new();

        // השבוע האחרון: מלפני 6 ימים ועד סוף היום
        private static DateTime WeekStart => DateTime.Today.AddDays(-6);
        private static DateTime WeekEnd => DateTime.Today.AddDays(1);

        // 7 עמודות: אחת לכל יום בשבוע האחרון
        public List<ChartBar> GetWeekBars()
        {
            Dictionary<DateTime, int> minutesByDay = _repository.GetMinutesByDay(WeekStart, WeekEnd);
            var bars = new List<ChartBar>();

            for (int i = 0; i < 7; i++)
            {
                DateTime day = WeekStart.AddDays(i);

                // יום שלא נלמד בו מקבל 0
                minutesByDay.TryGetValue(day, out int minutes);

                bars.Add(new ChartBar
                {
                    Label = HebrewDays[(int)day.DayOfWeek],
                    Minutes = minutes
                });
            }

            ScaleBars(bars);
            return bars;
        }

        // עמודה לכל מקצוע שנלמד השבוע
        public List<ChartBar> GetSubjectBars()
        {
            List<ChartBar> bars = _repository.GetMinutesBySubject(WeekStart, WeekEnd);
            ScaleBars(bars);
            return bars;
        }

        // סך הדקות שנלמדו השבוע
        public int GetWeekTotalMinutes()
        {
            return _repository.GetMinutesByDay(WeekStart, WeekEnd).Values.Sum();
        }

        // אחוז המטלות שבוצעו, מתוך כל המטלות
        public int GetTaskDonePercent()
        {
            (int total, int done) = _repository.GetTaskCounts();

            // אין מטלות: אין מה לחשב (וגם אסור לחלק ב-0)
            if (total == 0)
                return 0;

            return (int)Math.Round(done * 100.0 / total);
        }

        // ניסיונות ההסחה השבוע
        public int GetWeekBlockedAttempts()
        {
            return _repository.GetBlockedAttempts(WeekStart, WeekEnd);
        }

        // מחשבת לכל עמודה גובה, ביחס לעמודה הגבוהה ביותר
        private static void ScaleBars(List<ChartBar> bars)
        {
            int max = bars.Count > 0 ? bars.Max(b => b.Minutes) : 0;

            foreach (ChartBar bar in bars)
            {
                // העמודה הגבוהה ביותר מקבלת את הגובה המלא, והשאר באופן יחסי
                bar.BarHeight = max == 0 ? 0 : bar.Minutes * MaxBarHeight / max;

                // עמודה עם דקות לא תהיה נמוכה מדי לראות
                if (bar.Minutes > 0 && bar.BarHeight < 3)
                    bar.BarHeight = 3;
            }
        }
    }
}