using System.Globalization;     // פורמט אחיד לתאריכים
using Microsoft.Data.Sqlite;    // העבודה מול SQLite

namespace SafeLearning.Data
{
    // אחראית על תיעוד החסימות: טבלת SessionBlocks
    public class SessionBlockRepository
    {
        // אותו פורמט תאריך כמו בטבלת Sessions
        private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

        // מתעדת שתוכנה נסגרה בזמן סשן
        public void RecordClose(int sessionId, int blockedAppId, DateTime closedAt)
        {
            using var connection = DatabaseHelper.GetConnection();

            // טרנזקציה: שני העדכונים מתבצעים יחד
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;

            // 1. בטבלת SessionBlocks:
            //    אם אין עדיין שורה לסשן ולתוכנה האלה, מוסיפה שורה עם CloseCount = 1.
            //    אם כבר יש שורה (ON CONFLICT), מעלה את CloseCount ב-1 ומעדכנת את זמן הסגירה האחרון.
            // 2. בטבלת Sessions: מעלה ב-1 את מספר ניסיונות ההסחה של הסשן.
            command.CommandText = @"
                INSERT INTO SessionBlocks (SessionId, BlockedAppId, BlockedAt, CloseCount)
                VALUES ($sessionId, $blockedAppId, $closedAt, 1)
                ON CONFLICT (SessionId, BlockedAppId)
                DO UPDATE SET CloseCount = CloseCount + 1, BlockedAt = excluded.BlockedAt;

                UPDATE Sessions
                SET BlockedAttempts = BlockedAttempts + 1
                WHERE Id = $sessionId;";
            command.Parameters.AddWithValue("$sessionId", sessionId);
            command.Parameters.AddWithValue("$blockedAppId", blockedAppId);
            command.Parameters.AddWithValue("$closedAt",
                closedAt.ToString(DateFormat, CultureInfo.InvariantCulture));

            command.ExecuteNonQuery();
            transaction.Commit();
        }
    }
}