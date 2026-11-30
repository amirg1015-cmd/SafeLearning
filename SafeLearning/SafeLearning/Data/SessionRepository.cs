using System.Globalization;     // פורמט אחיד לתאריכים
using Microsoft.Data.Sqlite;    // העבודה מול SQLite

namespace SafeLearning.Data
{
    // אחראית על כל הפעולות מול טבלת Sessions
    public class SessionRepository
    {
        // הפורמט שבו נשמרים תאריכים: שנה-חודש-יום שעה:דקה:שנייה
        private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

        // פותחת סשן חדש ומחזירה את המזהה שלו
        public int Start(int subjectId, DateTime startTime)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            // מוסיפה שורה, ומיד שולפת את ה-Id שנוצר לה
            command.CommandText = @"
                INSERT INTO Sessions (SubjectId, StartTime)
                VALUES ($subjectId, $startTime);
                SELECT last_insert_rowid();";
            command.Parameters.AddWithValue("$subjectId", subjectId);
            command.Parameters.AddWithValue("$startTime", ToText(startTime));

            return Convert.ToInt32(command.ExecuteScalar());
        }

        // סוגרת סשן: שומרת את שעת הסיום ואת משך הלימוד בדקות
        public void End(int sessionId, DateTime endTime, int durationMinutes)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                UPDATE Sessions
                SET EndTime = $endTime, DurationMinutes = $duration
                WHERE Id = $id;";
            command.Parameters.AddWithValue("$endTime", ToText(endTime));
            command.Parameters.AddWithValue("$duration", durationMinutes);
            command.Parameters.AddWithValue("$id", sessionId);

            command.ExecuteNonQuery();
        }

        // מחזירה כמה דקות נלמדו ביום מסוים
        public int GetTotalMinutesForDay(DateTime day)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            // סוכמת את כל הסשנים שהתחילו מתחילת היום ועד תחילת היום הבא
            command.CommandText = @"
                SELECT COALESCE(SUM(DurationMinutes), 0)
                FROM Sessions
                WHERE StartTime >= $from AND StartTime < $to;";
            command.Parameters.AddWithValue("$from", ToText(day.Date));
            command.Parameters.AddWithValue("$to", ToText(day.Date.AddDays(1)));

            return Convert.ToInt32(command.ExecuteScalar());
        }

        // הופכת תאריך לטקסט בפורמט אחיד, כדי שאפשר יהיה להשוות ולמיין
        private static string ToText(DateTime date)
        {
            return date.ToString(DateFormat, CultureInfo.InvariantCulture);
        }
    }
}