using SafeLearning.Data;      // כדי להשתמש ב-SubjectRepository
using SafeLearning.Models;    // כדי להשתמש במחלקה Subject

namespace SafeLearning.Services
{
    // הלוגיקה של המקצועות: בודקת את הקלט ומעבירה אותו לשכבת הנתונים
    public class SubjectService
    {
        // האורך המקסימלי של שם מקצוע
        private const int MaxNameLength = 50;

        // האובייקט שעובד מול טבלת Subjects
        private readonly SubjectRepository _repository = new();

        // מוסיפה מקצוע. מחזירה הודעת שגיאה, או null אם הכול הצליח
        public string? AddSubject(string name)
        {
            // Trim מסיר רווחים בהתחלה ובסוף
            name = name.Trim();

            // בדיקה: השדה לא ריק
            if (name.Length == 0)
                return "יש להזין שם מקצוע.";

            // בדיקה: השם לא ארוך מדי
            if (name.Length > MaxNameLength)
                return $"שם המקצוע יכול להכיל עד {MaxNameLength} תווים.";

            // בדיקה: המקצוע עדיין לא קיים
            if (_repository.Exists(name))
                return "המקצוע הזה כבר קיים.";

            // הקלט תקין: שומרים במסד הנתונים
            _repository.Add(name);
            return null;
        }

        // מחזירה את כל המקצועות להצגה במסך
        public List<Subject> GetSubjects()
        {
            return _repository.GetAll();
        }
    }
}