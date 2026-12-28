using System.Globalization;     // פורמט אחיד לתאריכים
using Microsoft.Data.Sqlite;    // העבודה מול SQLite
using SafeLearning.Models;      // ChartBar

namespace SafeLearning.Data
{
    // שולפת נתונים מסוכמים לדף הסטטיסטיקה
    public class StatisticsRepository
    {
        // אותו פורמט כמו בטבלת Sessions
        private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

        // מחזירה כמה דקות נלמדו בכל יום בטווח התאריכים
        // המפתח הוא התאריך, והערך הוא סך הדקות
        public Dictionary<DateTime, int> GetMinutesByDay(DateTime from, DateTime to)
        {
            var result = new Dictionary<DateTime, int>();

            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            // substr(StartTime, 1, 10) לוקח רק את התאריך (10 התווים הראשונים)
            // GROUP BY מקבץ את כל הסשנים של אותו יום, ו-SUM סוכם את הדקות שלהם
            command.CommandText = @"
                SELECT substr(StartTime, 1, 10), SUM(DurationMinutes)
                FROM Sessions
                WHERE StartTime >= $from AND StartTime < $to
                GROUP BY substr(StartTime, 1, 10);";
            command.Parameters.AddWithValue("$from", ToText(from));
            command.Parameters.AddWithValue("$to", ToText(to));

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                DateTime day = DateTime.ParseExact(reader.GetString(0), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                result[day] = reader.GetInt32(1);
            }

            return result;
        }

        // מחזירה כמה דקות נלמדו בכל מקצוע בטווח התאריכים, מהגבוה לנמוך
        public List<ChartBar> GetMinutesBySubject(DateTime from, DateTime to)
        {
            var result = new List<ChartBar>();

            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            // JOIN לשם המקצוע, GROUP BY לפי מקצוע, ורק מקצועות שנלמדו בהם דקות
            command.CommandText = @"
                SELECT s.Name, SUM(se.DurationMinutes) AS Total
                FROM Sessions se
                JOIN Subjects s ON s.Id = se.SubjectId
                WHERE se.StartTime >= $from AND se.StartTime < $to
                GROUP BY s.Id, s.Name
                HAVING Total > 0
                ORDER BY Total DESC;";
            command.Parameters.AddWithValue("$from", ToText(from));
            command.Parameters.AddWithValue("$to", ToText(to));

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new ChartBar
                {
                    Label = reader.GetString(0),
                    Minutes = reader.GetInt32(1)
                });
            }

            return result;
        }

        // מחזירה כמה סשנים היו בטווח התאריכים (רק סשנים שנלמדה בהם לפחות דקה)
        public int GetSessionCount(DateTime from, DateTime to)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT COUNT(*)
                FROM Sessions
                WHERE StartTime >= $from AND StartTime < $to AND DurationMinutes > 0;";
            command.Parameters.AddWithValue("$from", ToText(from));
            command.Parameters.AddWithValue("$to", ToText(to));

            return Convert.ToInt32(command.ExecuteScalar());
        }

        // מחזירה כמה מטלות יש בסך הכול, וכמה מהן בוצעו
        public (int Total, int Done) GetTaskCounts()
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            // IsDone שווה 1 למטלה שבוצעה, ולכן SUM שלו הוא מספר המטלות שבוצעו
            command.CommandText = "SELECT COUNT(*), COALESCE(SUM(IsDone), 0) FROM Tasks;";

            using var reader = command.ExecuteReader();
            reader.Read();
            return (reader.GetInt32(0), reader.GetInt32(1));
        }

        // מחזירה כמה ניסיונות הסחה היו בטווח התאריכים
        public int GetBlockedAttempts(DateTime from, DateTime to)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT COALESCE(SUM(BlockedAttempts), 0)
                FROM Sessions
                WHERE StartTime >= $from AND StartTime < $to;";
            command.Parameters.AddWithValue("$from", ToText(from));
            command.Parameters.AddWithValue("$to", ToText(to));

            return Convert.ToInt32(command.ExecuteScalar());
        }

        // הופכת תאריך לטקסט בפורמט אחיד
        private static string ToText(DateTime date)
        {
            return date.ToString(DateFormat, CultureInfo.InvariantCulture);
        }
    }
}