using SafeLearning.Data;      // StatisticsRepository
using SafeLearning.Models;    // ChartBar, PeriodSummary, StatsPeriod

namespace SafeLearning.Services
{
    // מכינה את נתוני הסטטיסטיקה לתצוגה: תקופות, סיכומים, השוואות וגרפים
    public class StatisticsService
    {
        // הגובה של העמודה הגבוהה ביותר בגרף, בפיקסלים
        private const double MaxBarHeight = 150;

        // שמות הימים בעברית, לפי הסדר של DayOfWeek (ראשון = 0)
        private static readonly string[] HebrewDays = { "א'", "ב'", "ג'", "ד'", "ה'", "ו'", "ש'" };

        // שמות החודשים בעברית
        private static readonly string[] HebrewMonths =
        {
            "ינואר", "פברואר", "מרץ", "אפריל", "מאי", "יוני",
            "יולי", "אוגוסט", "ספטמבר", "אוקטובר", "נובמבר", "דצמבר"
        };

        private readonly StatisticsRepository _repository = new();
        private readonly SettingsService _settings = new();

        // ===== תקופות =====

        // מחזירה את טווח התאריכים של תקופה. To לא כלול בטווח
        // anchor הוא יום כלשהו בתוך התקופה (בשבוע: היום האחרון שלו)
        public static (DateTime From, DateTime To) GetRange(StatsPeriod period, DateTime anchor)
        {
            DateTime day = anchor.Date;

            return period switch
            {
                StatsPeriod.Week => (day.AddDays(-6), day.AddDays(1)),
                StatsPeriod.Month => (new DateTime(day.Year, day.Month, 1), new DateTime(day.Year, day.Month, 1).AddMonths(1)),
                _ => (new DateTime(day.Year, 1, 1), new DateTime(day.Year + 1, 1, 1))
            };
        }

        // מזיזה תקופה אחת אחורה (-1) או קדימה (1)
        public static DateTime Shift(StatsPeriod period, DateTime anchor, int direction)
        {
            return period switch
            {
                StatsPeriod.Week => anchor.AddDays(7 * direction),
                StatsPeriod.Month => anchor.AddMonths(direction),
                _ => anchor.AddYears(direction)
            };
        }

        // כותרת התקופה, למשל "דצמבר 2026"
        public static string GetTitle(StatsPeriod period, DateTime anchor)
        {
            var (from, to) = GetRange(period, anchor);

            return period switch
            {
                StatsPeriod.Week => $"{from:dd.MM} – {to.AddDays(-1):dd.MM.yyyy}",
                StatsPeriod.Month => $"{HebrewMonths[from.Month - 1]} {from.Year}",
                _ => from.Year.ToString()
            };
        }

        // השם של התקופה הקודמת, למשל "נובמבר"
        public static string GetPreviousName(StatsPeriod period, DateTime anchor)
        {
            DateTime previous = Shift(period, anchor, -1);

            return period switch
            {
                StatsPeriod.Week => "השבוע הקודם",
                StatsPeriod.Month => HebrewMonths[previous.Month - 1],
                _ => previous.Year.ToString()
            };
        }

        // האם התקופה עוד לא נגמרה (היום נמצא בתוכה)
        public static bool IsInProgress(StatsPeriod period, DateTime anchor)
        {
            var (from, to) = GetRange(period, anchor);
            DateTime tomorrow = DateTime.Today.AddDays(1);
            return from < tomorrow && to > tomorrow;
        }

        // ===== סיכומים והשוואה =====

        // מחזירה את הסיכום של התקופה ושל התקופה הקודמת
        // תקופה שעוד לא נגמרה מושווית לאותו מספר ימים מתחילת התקופה הקודמת
        public (PeriodSummary Current, PeriodSummary Previous) GetSummaries(StatsPeriod period, DateTime anchor)
        {
            var (from, to) = GetRange(period, anchor);
            var (prevFrom, prevTo) = GetRange(period, Shift(period, anchor, -1));

            if (IsInProgress(period, anchor))
            {
                // כמה ימים עברו מתחילת התקופה, כולל היום
                TimeSpan elapsed = DateTime.Today.AddDays(1) - from;
                to = from + elapsed;

                // אותו מספר ימים בתקופה הקודמת (אבל לא יותר מאורכה)
                DateTime cut = prevFrom + elapsed;
                if (cut < prevTo)
                    prevTo = cut;
            }

            return (GetSummary(from, to), GetSummary(prevFrom, prevTo));
        }

        // מחשבת את הסיכום של טווח תאריכים
        public PeriodSummary GetSummary(DateTime from, DateTime to)
        {
            Dictionary<DateTime, int> minutesByDay = _repository.GetMinutesByDay(from, to);
            int dailyGoal = _settings.GetDailyGoalMinutes();

            return new PeriodSummary
            {
                TotalMinutes = minutesByDay.Values.Sum(),
                StudyDays = minutesByDay.Values.Count(m => m > 0),
                GoalDays = minutesByDay.Values.Count(m => m >= dailyGoal),
                SessionCount = _repository.GetSessionCount(from, to),
                BlockedAttempts = _repository.GetBlockedAttempts(from, to),
                DaysInPeriod = (to - from).Days
            };
        }

        // אחוז השינוי לעומת התקופה הקודמת. למשל 60 מול 50 נותן 20
        // null: אין נתונים בתקופה הקודמת, ואי אפשר לחלק ב-0
        public static int? PercentChange(int current, int previous)
        {
            if (previous == 0)
                return null;

            return (int)Math.Round((current - previous) * 100.0 / previous);
        }

        // ===== גרפים =====

        // עמודה לכל יום בתקופה (שבוע: 7 עמודות, חודש: עד 31)
        public List<ChartBar> GetDayBars(StatsPeriod period, DateTime anchor)
        {
            var (from, to) = GetRange(period, anchor);
            Dictionary<DateTime, int> minutesByDay = _repository.GetMinutesByDay(from, to);
            var bars = new List<ChartBar>();

            for (DateTime day = from; day < to; day = day.AddDays(1))
            {
                // יום שלא נלמד בו מקבל 0
                minutesByDay.TryGetValue(day, out int minutes);

                bars.Add(new ChartBar
                {
                    // בשבוע: שם היום. בחודש: מספר היום
                    Label = period == StatsPeriod.Week ? HebrewDays[(int)day.DayOfWeek] : day.Day.ToString(),
                    Minutes = minutes
                });
            }

            ScaleBars(bars);
            return bars;
        }

        // עמודה לכל מקצוע שנלמד בתקופה
        public List<ChartBar> GetSubjectBars(StatsPeriod period, DateTime anchor)
        {
            var (from, to) = GetRange(period, anchor);
            List<ChartBar> bars = _repository.GetMinutesBySubject(from, to);
            ScaleBars(bars);
            return bars;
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