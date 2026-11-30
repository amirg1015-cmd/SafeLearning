using Microsoft.Data.Sqlite;    // העבודה מול SQLite
using SafeLearning.Models;      // כדי להשתמש במחלקה BlockedApp

namespace SafeLearning.Data
{
    // אחראית על כל הפעולות מול טבלת BlockedApps
    public class BlockedAppRepository
    {
        // מוסיפה תוכנה לרשימת החסימה
        public void Add(string title, string processName)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
                INSERT INTO BlockedApps (Title, ProcessName)
                VALUES ($title, $processName);";
            command.Parameters.AddWithValue("$title", title);
            command.Parameters.AddWithValue("$processName", processName);

            command.ExecuteNonQuery();
        }

        // מחזירה את כל התוכנות החסומות, ממוינות לפי שם
        public List<BlockedApp> GetAll()
        {
            var apps = new List<BlockedApp>();

            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Title, ProcessName FROM BlockedApps ORDER BY Title;";

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                // הופכת כל שורה בטבלה לאובייקט BlockedApp
                apps.Add(new BlockedApp
                {
                    Id = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    ProcessName = reader.GetString(2)
                });
            }

            return apps;
        }

        // בודקת אם התוכנה כבר נמצאת ברשימה
        public bool Exists(string processName)
        {
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();

            // COLLATE NOCASE: "Discord" ו-"discord" נחשבים אותו דבר
            command.CommandText =
                "SELECT COUNT(*) FROM BlockedApps WHERE ProcessName = $processName COLLATE NOCASE;";
            command.Parameters.AddWithValue("$processName", processName);

            return Convert.ToInt64(command.ExecuteScalar()) > 0;
        }

        // מוחקת תוכנה מהרשימה
        public void Delete(int id)
        {
            using var connection = DatabaseHelper.GetConnection();

            // טרנזקציה: שתי המחיקות מתבצעות יחד, או שאף אחת לא מתבצעת
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;

            // קודם מוחקת את תיעוד החסימות של התוכנה (טבלת הקישור),
            // כי המפתח הזר לא מאפשר למחוק תוכנה שיש לה תיעוד
            command.CommandText = @"
                DELETE FROM SessionBlocks WHERE BlockedAppId = $id;
                DELETE FROM BlockedApps WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", id);

            command.ExecuteNonQuery();
            transaction.Commit();
        }
    }
}