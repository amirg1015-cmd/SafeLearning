using Microsoft.Data.Sqlite;    // העבודה מול SQLite
using SafeLearning.Models;      // כדי להשתמש במחלקה Subject

namespace SafeLearning.Data
{
    // אחראית על כל הפעולות מול טבלת Subjects
    public class SubjectRepository
    {
        // מוסיפה מקצוע חדש לטבלה
        public void Add(string name)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            // $name הוא פרמטר: הקלט לא רץ כקוד, וזה מגן מפני SQL Injection
            command.CommandText = "INSERT INTO Subjects (Name) VALUES ($name);";
            command.Parameters.AddWithValue("$name", name);

            // מריצה את הפקודה ושומרת את השורה
            command.ExecuteNonQuery();
        }

        // מחזירה את כל המקצועות, ממוינים לפי שם
        public List<Subject> GetAll()
        {
            var subjects = new List<Subject>();

            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Name FROM Subjects ORDER BY Name;";

            // קוראת את התוצאות שורה אחרי שורה
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                // הופכת כל שורה בטבלה לאובייקט Subject
                subjects.Add(new Subject
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1)
                });
            }

            return subjects;
        }

        // בודקת אם כבר קיים מקצוע בשם הזה
        public bool Exists(string name)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            // COLLATE NOCASE: מתעלם מהבדל בין אותיות גדולות וקטנות באנגלית
            command.CommandText =
                "SELECT COUNT(*) FROM Subjects WHERE Name = $name COLLATE NOCASE;";
            command.Parameters.AddWithValue("$name", name);

            return Convert.ToInt64(command.ExecuteScalar()) > 0;
        }
    }
}