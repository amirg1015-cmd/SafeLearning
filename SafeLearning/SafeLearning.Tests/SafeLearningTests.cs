using System.IO;                // Path, File: עבודה עם הקובץ הזמני
using SafeLearning.Data;        // DatabaseHelper
using SafeLearning.Services;    // השירותים שאותם בודקים

// כל הבדיקות משתמשות באותו DatabaseHelper, לכן מריצים אותן אחת אחרי השנייה ולא במקביל
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace SafeLearning.Tests
{
    // בדיקות היחידה של Safe Learning
    // לפני כל בדיקה נוצר מסד נתונים זמני וריק, ואחריה הוא נמחק
    // כך הבדיקות לא נוגעות בנתונים האמיתיים, ולא משפיעות אחת על השנייה
    public class SafeLearningTests : IDisposable
    {
        // הנתיב של קובץ מסד הנתונים הזמני
        private readonly string _testDbPath;

        // מזהה של מקצוע שנוצר לכל בדיקה
        private readonly int _subjectId;

        // הבנאי רץ לפני כל בדיקה
        public SafeLearningTests()
        {
            // שם ייחודי לקובץ, בתיקיית הקבצים הזמניים של Windows
            _testDbPath = Path.Combine(Path.GetTempPath(), $"SafeLearningTest_{Guid.NewGuid()}.db");

            DatabaseHelper.UseDatabaseFile(_testDbPath);
            DatabaseHelper.Initialize();

            // יוצרים מקצוע אחד, כי סשנים ומטלות חייבים להיות שייכים למקצוע
            var subjectService = new SubjectService();
            subjectService.AddSubject("מתמטיקה");
            _subjectId = subjectService.GetSubjects().First().Id;
        }

        // Dispose רץ אחרי כל בדיקה: מוחקים את הקובץ הזמני
        public void Dispose()
        {
            if (File.Exists(_testDbPath))
                File.Delete(_testDbPath);
        }

        // בדיקה 1: פתיחת סשן יוצרת רשומה עם שעת התחלה
        [Fact]
        public void StartSession_CreatesSessionWithStartTime()
        {
            var service = new SessionService();

            string? error = service.StartSession(_subjectId);

            Assert.Null(error);
            Assert.True(service.IsRunning);

            // בודקים ישירות במסד הנתונים שנשמרה שעת התחלה
            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT StartTime FROM Sessions WHERE Id = $id";
            command.Parameters.AddWithValue("$id", service.CurrentSessionId!.Value);
            string? startTime = command.ExecuteScalar() as string;

            Assert.False(string.IsNullOrEmpty(startTime));
        }

        // בדיקה 2: סיום סשן מחשב ושומר את משך הלימוד
        [Fact]
        public void EndSession_SavesDuration()
        {
            var service = new SessionService();
            service.StartSession(_subjectId);
            int sessionId = service.CurrentSessionId!.Value;

            int minutes = service.EndSession(TimeSpan.FromMinutes(30));

            Assert.Equal(30, minutes);
            Assert.False(service.IsRunning);

            using var connection = DatabaseHelper.GetConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT DurationMinutes FROM Sessions WHERE Id = $id";
            command.Parameters.AddWithValue("$id", sessionId);
            long savedMinutes = (long)command.ExecuteScalar()!;

            Assert.Equal(30, savedMinutes);
        }

        // בדיקה 3: תוכנה שנמצאת ברשימת החסימה מזוהה כחסומה
        [Fact]
        public void BlockedProcess_IsDetected()
        {
            new BlockedAppService().AddApp("משחק", "TestGame");
            var blocker = new AppBlocker();

            blocker.LoadBlockedApps();

            Assert.True(blocker.IsBlocked("TestGame"));
            Assert.True(blocker.IsBlocked("testgame")); // גם באותיות קטנות
        }

        // בדיקה 4: תוכנה שלא ברשימת החסימה לא מזוהה כחסומה
        [Fact]
        public void NotBlockedProcess_IsNotDetected()
        {
            new BlockedAppService().AddApp("משחק", "TestGame");
            var blocker = new AppBlocker();

            blocker.LoadBlockedApps();

            Assert.False(blocker.IsBlocked("notepad"));
        }

        // בדיקה 5: מטלה עם שם ריק מחזירה שגיאה ולא נשמרת
        [Fact]
        public void AddTask_EmptyTitle_ReturnsErrorAndNotSaved()
        {
            var service = new TaskService();

            string? error = service.AddTask("   ", _subjectId, DateTime.Today, 2);

            Assert.Equal("יש להזין שם מטלה.", error);
            Assert.Empty(service.GetTasks());
        }

        // בדיקה 6: שני סשנים של 30 דקות נותנים סך יומי של 60 דקות
        [Fact]
        public void TodayTotal_TwoSessionsOf30_Returns60()
        {
            var service = new SessionService();

            service.StartSession(_subjectId);
            service.EndSession(TimeSpan.FromMinutes(30));
            service.StartSession(_subjectId);
            service.EndSession(TimeSpan.FromMinutes(30));

            Assert.Equal(60, service.GetTodayMinutes());
        }

        // בדיקה 7: שמירה ושליפה של מטלה מחזירות את אותם נתונים
        [Fact]
        public void AddTask_ThenGetTasks_ReturnsSameData()
        {
            var service = new TaskService();
            DateTime dueDate = DateTime.Today.AddDays(3);

            string? error = service.AddTask("עבודה בהיסטוריה", _subjectId, dueDate, 3);
            var task = Assert.Single(service.GetTasks());

            Assert.Null(error);
            Assert.Equal("עבודה בהיסטוריה", task.Title);
            Assert.Equal(_subjectId, task.SubjectId);
            Assert.Equal(dueDate, task.DueDate.Date);
            Assert.Equal(3, task.Priority);
            Assert.False(task.IsDone);
        }
    }
}