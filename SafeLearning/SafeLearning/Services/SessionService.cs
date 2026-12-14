using SafeLearning.Data;    // כדי להשתמש ב-SessionRepository

namespace SafeLearning.Services
{
    // הלוגיקה של סשן הלימוד: פתיחה, שמירה שוטפת, סגירה ושחזור
    public class SessionService
    {
        // האובייקט שעובד מול טבלת Sessions
        private readonly SessionRepository _repository = new();

        // המזהה של הסשן הפתוח כרגע. null אומר שאין סשן פתוח
        private int? _currentSessionId;

        // האם יש כרגע סשן פתוח
        public bool IsRunning => _currentSessionId != null;

        // המזהה של הסשן הפתוח, לשימוש רכיב החסימה
        public int? CurrentSessionId => _currentSessionId;

        // פותחת סשן חדש. מחזירה הודעת שגיאה, או null אם הכול הצליח
        public string? StartSession(int? subjectId)
        {
            // בדיקה: נבחר מקצוע
            if (subjectId == null)
                return "יש לבחור מקצוע לפני תחילת הסשן.";

            // בדיקה: אין כבר סשן פתוח
            if (IsRunning)
                return "כבר יש סשן פתוח.";

            // שומרת את הסשן במסד הנתונים וזוכרת את המזהה שלו
            _currentSessionId = _repository.Start(subjectId.Value, DateTime.Now);
            return null;
        }

        // שמירה שוטפת: שומרת את זמן הלימוד עד עכשיו, בלי לסגור את הסשן
        public void SaveProgress(TimeSpan studiedTime)
        {
            if (_currentSessionId == null)
                return;

            int minutes = (int)Math.Round(studiedTime.TotalMinutes);
            _repository.UpdateDuration(_currentSessionId.Value, minutes);
        }

        // סוגרת את הסשן הפתוח. מקבלת את זמן הלימוד בפועל, בלי ההפסקות
        // מחזירה כמה דקות נשמרו
        public int EndSession(TimeSpan studiedTime)
        {
            // אם אין סשן פתוח, אין מה לסגור
            if (_currentSessionId == null)
                return 0;

            // מעגלת לדקות שלמות
            int minutes = (int)Math.Round(studiedTime.TotalMinutes);

            // שומרת את שעת הסיום ואת משך הלימוד
            _repository.End(_currentSessionId.Value, DateTime.Now, minutes);

            // אין יותר סשן פתוח
            _currentSessionId = null;
            return minutes;
        }

        // משחזרת סשנים שלא נסגרו כראוי. רצה בפתיחת התוכנה
        // מחזירה כמה סשנים שוחזרו
        public int RecoverUnfinishedSessions()
        {
            return _repository.CloseUnfinished();
        }

        // מחזירה כמה דקות נלמדו היום
        public int GetTodayMinutes()
        {
            return _repository.GetTotalMinutesForDay(DateTime.Today);
        }
    }
}