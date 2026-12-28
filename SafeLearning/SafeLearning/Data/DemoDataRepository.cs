using System.Globalization;     // פורמט אחיד לתאריכים

namespace SafeLearning.Data
{
    // סשן אחד של נתוני הדגמה, לפני שהוא נשמר
    // record: מחלקה קצרה שכל מה שיש בה זה נתונים
    public record DemoSession(int SubjectId, DateTime StartTime, int DurationMinutes, int BlockedAttempts);

    // פעולות מסד נתונים שמצב ההדגמה צריך
    public class DemoDataRepository
    {
        // אותו פורמט כמו בטבלת Sessions
        private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

        // האם יש כבר סשנים במסד הנתונים
        public bool HasSessions()
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Sessions;";
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        }

        // האם יש סשן פתוח (שעוד לא הסתיים). אז אסור להחליף מסד נתונים
        public bool HasOpenSession()
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Sessions WHERE EndTime IS NULL;";
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        }

        // שומרת את כל הסשנים בבת אחת, בתוך טרנזקציה אחת (מהיר הרבה יותר)
        public void InsertSessions(List<DemoSession> sessions)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var transaction = connection.BeginTransaction();

            foreach (DemoSession session in sessions)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = @"
                    INSERT INTO Sessions (SubjectId, StartTime, EndTime, DurationMinutes, BlockedAttempts)
                    VALUES ($subject, $start, $end, $minutes, $blocked);";

                DateTime end = session.StartTime.AddMinutes(session.DurationMinutes);

                command.Parameters.AddWithValue("$subject", session.SubjectId);
                command.Parameters.AddWithValue("$start", session.StartTime.ToString(DateFormat, CultureInfo.InvariantCulture));
                command.Parameters.AddWithValue("$end", end.ToString(DateFormat, CultureInfo.InvariantCulture));
                command.Parameters.AddWithValue("$minutes", session.DurationMinutes);
                command.Parameters.AddWithValue("$blocked", session.BlockedAttempts);
                command.ExecuteNonQuery();
            }

            transaction.Commit();
        }
    }
}