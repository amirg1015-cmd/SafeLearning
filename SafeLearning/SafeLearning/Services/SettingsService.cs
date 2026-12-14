using SafeLearning.Data;    // SettingRepository

namespace SafeLearning.Services
{
    // הלוגיקה של ההגדרות: ערכי ברירת מחדל ובדיקת ערכים
    public class SettingsService
    {
        // שמות ההגדרות בטבלה
        private const string DailyGoalKey = "DailyGoalMinutes";
        private const string DefaultDurationKey = "DefaultSessionMinutes";

        // ערכי ברירת מחדל, כשההגדרה עוד לא נשמרה
        private const int DefaultDailyGoal = 120;
        private const int DefaultSessionDuration = 25;

        // משכי הסשן שאפשר לבחור (זהים לרשימה בדף הראשי)
        private static readonly int[] AllowedDurations = { 1, 25, 45, 60 };

        private readonly SettingRepository _repository = new();

        // מחזירה את יעד הלמידה היומי בדקות
        public int GetDailyGoalMinutes()
        {
            return GetInt(DailyGoalKey, DefaultDailyGoal);
        }

        // מחזירה את משך הסשן שנבחר כברירת מחדל
        public int GetDefaultDurationMinutes()
        {
            return GetInt(DefaultDurationKey, DefaultSessionDuration);
        }

        // שומרת את ההגדרות. מחזירה הודעת שגיאה, או null אם הכול הצליח
        public string? SaveSettings(int dailyGoalMinutes, int defaultDurationMinutes)
        {
            // בדיקה: יעד יומי הגיוני, בין 10 דקות ל-10 שעות
            if (dailyGoalMinutes < 10 || dailyGoalMinutes > 600)
                return "היעד היומי צריך להיות בין 10 דקות ל-10 שעות.";

            // בדיקה: משך שנמצא ברשימה המותרת
            if (!AllowedDurations.Contains(defaultDurationMinutes))
                return "יש לבחור משך סשן מהרשימה.";

            _repository.Set(DailyGoalKey, dailyGoalMinutes.ToString());
            _repository.Set(DefaultDurationKey, defaultDurationMinutes.ToString());
            return null;
        }

        // קוראת הגדרה מספרית. אם היא לא קיימת או לא תקינה, מחזירה ברירת מחדל
        private int GetInt(string key, int defaultValue)
        {
            string? value = _repository.Get(key);

            // int.TryParse מנסה להפוך טקסט למספר, ומחזיר false אם לא הצליח
            return int.TryParse(value, out int result) ? result : defaultValue;
        }
    }
}