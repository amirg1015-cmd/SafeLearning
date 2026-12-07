using SafeLearning.Data;      // TaskRepository
using SafeLearning.Models;    // StudyTask

namespace SafeLearning.Services
{
    // הלוגיקה של המטלות: בדיקת קלט ומעבר לשכבת הנתונים
    public class TaskService
    {
        // האורך המקסימלי של שם מטלה
        private const int MaxTitleLength = 100;

        // האובייקט שעובד מול טבלת Tasks
        private readonly TaskRepository _repository = new();

        // מוסיפה מטלה. מחזירה הודעת שגיאה, או null אם הכול הצליח
        public string? AddTask(string title, int? subjectId, DateTime? dueDate, int priority)
        {
            title = title.Trim();

            // הבדיקות המשותפות להוספה ולעריכה
            string? error = Validate(title, subjectId, dueDate, priority);
            if (error != null)
                return error;

            // בדיקה נוספת למטלה חדשה: התאריך לא עבר
            if (dueDate!.Value.Date < DateTime.Today)
                return "תאריך היעד כבר עבר.";

            _repository.Add(title, subjectId!.Value, dueDate.Value, priority);
            return null;
        }

        // מעדכנת מטלה קיימת. מחזירה הודעת שגיאה, או null אם הכול הצליח
        public string? UpdateTask(int id, string title, int? subjectId, DateTime? dueDate, int priority)
        {
            title = title.Trim();

            string? error = Validate(title, subjectId, dueDate, priority);
            if (error != null)
                return error;

            _repository.Update(id, title, subjectId!.Value, dueDate!.Value, priority);
            return null;
        }

        // מסמנת מטלה כבוצעה או כלא בוצעה
        public void SetDone(int id, bool isDone)
        {
            _repository.SetDone(id, isDone);
        }

        // מוחקת מטלה
        public void DeleteTask(int id)
        {
            _repository.Delete(id);
        }

        // מחזירה את כל המטלות
        public List<StudyTask> GetTasks()
        {
            return _repository.GetAll();
        }

        // הבדיקות המשותפות. private: רק המחלקה הזו משתמשת בהן
        private static string? Validate(string title, int? subjectId, DateTime? dueDate, int priority)
        {
            if (title.Length == 0)
                return "יש להזין שם מטלה.";

            if (title.Length > MaxTitleLength)
                return $"שם המטלה יכול להכיל עד {MaxTitleLength} תווים.";

            if (subjectId == null)
                return "יש לבחור מקצוע.";

            if (dueDate == null)
                return "יש לבחור תאריך יעד.";

            if (priority < 1 || priority > 3)
                return "יש לבחור עדיפות.";

            return null;
        }
    }
}