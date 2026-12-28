using System.IO;                // עבודה עם תיקיות ונתיבי קבצים
using Microsoft.Data.Sqlite;    // החבילה שמאפשרת לעבוד מול SQLite

namespace SafeLearning.Data
{
    // מחלקה סטטית: משתמשים בה ישירות, בלי ליצור ממנה אובייקט
    // אחראית על החיבור למסד הנתונים ועל יצירת הטבלאות
    public static class DatabaseHelper
    {
        // התיקייה של התוכנה בתוך AppData\Local של המשתמש
        private static readonly string DefaultFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SafeLearning");

        // קובץ הנתונים האמיתי של המשתמש
        public static readonly string RealDatabasePath = Path.Combine(DefaultFolder, "SafeLearning.db");

        // קובץ נפרד לנתוני הדגמה, כדי לא לגעת בנתונים האמיתיים
        public static readonly string DemoDatabasePath = Path.Combine(DefaultFolder, "SafeLearning_Demo.db");

        // התיקייה של הקובץ שבשימוש כרגע
        private static string _databaseFolder = DefaultFolder;

        // הקובץ שבשימוש כרגע. בפתיחת התוכנה: תמיד הקובץ האמיתי
        public static string DatabasePath { get; private set; } = RealDatabasePath;

        // האם התוכנה נמצאת כרגע במצב הדגמה
        public static bool IsDemoMode => DatabasePath == DemoDatabasePath;

        // פרטי החיבור: איפה הקובץ, הפעלת בדיקת מפתחות זרים,
        // ו-Pooling=False כדי שהקובץ ייסגר מיד בסוף כל חיבור
        private static string ConnectionString =>
            $"Data Source={DatabasePath};Foreign Keys=True;Pooling=False";

        // מחליפה את קובץ מסד הנתונים (משמשת את מצב ההדגמה ואת בדיקות היחידה)
        public static void UseDatabaseFile(string path)
        {
            DatabasePath = path;
            _databaseFolder = Path.GetDirectoryName(path)!;
        }

        // פותחת חיבור חדש למסד הנתונים ומחזירה אותו
        public static SqliteConnection GetConnection()
        {
            var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        // יוצרת את התיקייה ואת הטבלאות אם הן עדיין לא קיימות
        public static void Initialize()
        {
            // יוצרת את התיקייה. אם היא כבר קיימת, לא קורה כלום
            Directory.CreateDirectory(_databaseFolder);

            // using סוגר את המשאב אוטומטית בסוף הפעולה
            using var connection = GetConnection();

            // טרנזקציה: או שכל הטבלאות נוצרות, או שאף אחת לא נוצרת
            using var transaction = connection.BeginTransaction();

            // הפקודה שתריץ את שאילתת ה-SQL
            using var command = connection.CreateCommand();
            command.Transaction = transaction;

            // IF NOT EXISTS: יוצר את הטבלה רק אם היא לא קיימת
            // PRIMARY KEY: מפתח ראשי | AUTOINCREMENT: מספר שעולה לבד
            // NOT NULL: שדה חובה | UNIQUE: ערך שלא יכול לחזור על עצמו
            // DEFAULT: ערך ברירת מחדל | FOREIGN KEY: מפתח זר לטבלה אחרת
            command.CommandText = @"
                -- טבלת מקצועות
                CREATE TABLE IF NOT EXISTS Subjects (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL UNIQUE
                );

                -- טבלת מטלות: כל מטלה שייכת למקצוע אחד
                CREATE TABLE IF NOT EXISTS Tasks (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title TEXT NOT NULL,
                    SubjectId INTEGER NOT NULL,
                    DueDate TEXT NOT NULL,
                    Priority INTEGER NOT NULL DEFAULT 0,
                    IsDone INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY (SubjectId) REFERENCES Subjects(Id)
                );

                -- טבלת סשנים: שייך למקצוע, והשיוך למטלה אינו חובה
                CREATE TABLE IF NOT EXISTS Sessions (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TaskId INTEGER,
                    SubjectId INTEGER NOT NULL,
                    StartTime TEXT NOT NULL,
                    EndTime TEXT,
                    DurationMinutes INTEGER NOT NULL DEFAULT 0,
                    BlockedAttempts INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY (TaskId) REFERENCES Tasks(Id),
                    FOREIGN KEY (SubjectId) REFERENCES Subjects(Id)
                );

                -- טבלת התוכנות החסומות
                CREATE TABLE IF NOT EXISTS BlockedApps (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title TEXT NOT NULL,
                    ProcessName TEXT NOT NULL UNIQUE
                );

                -- טבלת קישור: איזו תוכנה נסגרה, באיזה סשן, מתי וכמה פעמים
                -- UNIQUE: שורה אחת בלבד לכל צירוף של סשן ותוכנה
                CREATE TABLE IF NOT EXISTS SessionBlocks (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SessionId INTEGER NOT NULL,
                    BlockedAppId INTEGER NOT NULL,
                    BlockedAt TEXT NOT NULL,
                    CloseCount INTEGER NOT NULL DEFAULT 1,
                    UNIQUE (SessionId, BlockedAppId),
                    FOREIGN KEY (SessionId) REFERENCES Sessions(Id),
                    FOREIGN KEY (BlockedAppId) REFERENCES BlockedApps(Id)
                );

                -- טבלת הגדרות: שם הגדרה והערך שלה
                CREATE TABLE IF NOT EXISTS Settings (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Key TEXT NOT NULL UNIQUE,
                    Value TEXT NOT NULL
                );";

            // מריצה את השאילתה
            command.ExecuteNonQuery();

            // מאשרת את הטרנזקציה ושומרת את השינויים בקובץ
            transaction.Commit();
        }
    }
}