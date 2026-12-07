using System.Globalization;     // פורמט אחיד לתאריכים
using Microsoft.Data.Sqlite;    // העבודה מול SQLite
using SafeLearning.Models;      // StudyTask

namespace SafeLearning.Data
{
    // אחראית על כל הפעולות מול טבלת Tasks
    public class TaskRepository
    {
        // תאריך יעד נשמר בלי שעה: שנה-חודש-יום
        private const string DateFormat = "yyyy-MM-dd";

        // מוסיפה מטלה חדשה
        public void Add(string title, int subjectId, DateTime dueDate, int priority)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                INSERT INTO Tasks (Title, SubjectId, DueDate, Priority, IsDone)
                VALUES ($title, $subjectId, $dueDate, $priority, 0);";
            command.Parameters.AddWithValue("$title", title);
            command.Parameters.AddWithValue("$subjectId", subjectId);
            command.Parameters.AddWithValue("$dueDate", ToText(dueDate));
            command.Parameters.AddWithValue("$priority", priority);

            command.ExecuteNonQuery();
        }

        // מעדכנת מטלה קיימת (עריכה)
        public void Update(int id, string title, int subjectId, DateTime dueDate, int priority)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                UPDATE Tasks
                SET Title = $title, SubjectId = $subjectId,
                    DueDate = $dueDate, Priority = $priority
                WHERE Id = $id;";
            command.Parameters.AddWithValue("$title", title);
            command.Parameters.AddWithValue("$subjectId", subjectId);
            command.Parameters.AddWithValue("$dueDate", ToText(dueDate));
            command.Parameters.AddWithValue("$priority", priority);
            command.Parameters.AddWithValue("$id", id);

            command.ExecuteNonQuery();
        }

        // מסמנת מטלה כבוצעה או כלא בוצעה
        public void SetDone(int id, bool isDone)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "UPDATE Tasks SET IsDone = $isDone WHERE Id = $id;";
            command.Parameters.AddWithValue("$isDone", isDone ? 1 : 0);
            command.Parameters.AddWithValue("$id", id);

            command.ExecuteNonQuery();
        }

        // מוחקת מטלה
        public void Delete(int id)
        {
            using var connection = DatabaseHelper.GetConnection();

            // טרנזקציה: שתי הפעולות מתבצעות יחד
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;

            // סשנים שהיו משויכים למטלה נשארים, רק בלי שיוך (TaskId = NULL),
            // ואז אפשר למחוק את המטלה בלי להפר את המפתח הזר
            command.CommandText = @"
                UPDATE Sessions SET TaskId = NULL WHERE TaskId = $id;
                DELETE FROM Tasks WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", id);

            command.ExecuteNonQuery();
            transaction.Commit();
        }

        // מחזירה את כל המטלות עם שם המקצוע.
        // קודם המטלות שלא בוצעו, ובתוכן לפי תאריך היעד הקרוב ביותר
        public List<StudyTask> GetAll()
        {
            var tasks = new List<StudyTask>();

            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            // JOIN: מחבר כל מטלה לשורה של המקצוע שלה, כדי לקבל את שם המקצוע
            command.CommandText = @"
                SELECT t.Id, t.Title, t.SubjectId, t.DueDate, t.Priority, t.IsDone, s.Name
                FROM Tasks t
                JOIN Subjects s ON s.Id = t.SubjectId
                ORDER BY t.IsDone, t.DueDate;";

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                tasks.Add(new StudyTask
                {
                    Id = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    SubjectId = reader.GetInt32(2),
                    DueDate = DateTime.ParseExact(reader.GetString(3), DateFormat, CultureInfo.InvariantCulture),
                    Priority = reader.GetInt32(4),
                    IsDone = reader.GetInt32(5) == 1,
                    SubjectName = reader.GetString(6)
                });
            }

            return tasks;
        }

        // הופכת תאריך לטקסט בפורמט אחיד
        private static string ToText(DateTime date)
        {
            return date.ToString(DateFormat, CultureInfo.InvariantCulture);
        }
    }
}