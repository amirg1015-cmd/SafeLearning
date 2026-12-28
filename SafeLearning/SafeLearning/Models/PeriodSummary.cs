namespace SafeLearning.Models
{
    // סוגי התקופות בדף הסטטיסטיקה
    public enum StatsPeriod
    {
        Week,
        Month,
        Year
    }

    // סיכום של תקופה אחת: שבוע, חודש או שנה
    public class PeriodSummary
    {
        // סך דקות הלמידה בתקופה
        public int TotalMinutes { get; set; }

        // בכמה ימים למדו לפחות דקה אחת
        public int StudyDays { get; set; }

        // בכמה ימים עמדו ביעד היומי
        public int GoalDays { get; set; }

        // כמה סשנים היו בתקופה
        public int SessionCount { get; set; }

        // כמה פעמים נחסמה תוכנה בתקופה
        public int BlockedAttempts { get; set; }

        // כמה ימים יש בתקופה (או כמה עברו, אם היא עוד לא נגמרה)
        public int DaysInPeriod { get; set; }

        // ממוצע דקות ביום שבו למדו. אין ימי למידה: 0, כדי לא לחלק ב-0
        public int AverageMinutesPerStudyDay => StudyDays == 0 ? 0 : TotalMinutes / StudyDays;
    }
}