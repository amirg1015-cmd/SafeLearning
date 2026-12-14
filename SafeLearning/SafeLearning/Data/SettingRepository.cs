using Microsoft.Data.Sqlite;    // העבודה מול SQLite

namespace SafeLearning.Data
{
    // אחראית על טבלת Settings: כל הגדרה היא זוג של שם וערך
    public class SettingRepository
    {
        // מחזירה את הערך של הגדרה, או null אם היא עוד לא נשמרה
        public string? Get(string key)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "SELECT Value FROM Settings WHERE Key = $key;";
            command.Parameters.AddWithValue("$key", key);

            // ExecuteScalar מחזיר null אם לא נמצאה שורה
            return command.ExecuteScalar() as string;
        }

        // שומרת הגדרה: מוסיפה אותה אם היא חדשה, או מעדכנת אם היא כבר קיימת
        public void Set(string key, string value)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            // Key מוגדר UNIQUE בטבלה, ולכן אם ההגדרה קיימת יש "התנגשות"
            // ON CONFLICT ... DO UPDATE: במקרה כזה רק מעדכנים את הערך
            command.CommandText = @"
                INSERT INTO Settings (Key, Value)
                VALUES ($key, $value)
                ON CONFLICT (Key) DO UPDATE SET Value = excluded.Value;";
            command.Parameters.AddWithValue("$key", key);
            command.Parameters.AddWithValue("$value", value);

            command.ExecuteNonQuery();
        }
    }
}