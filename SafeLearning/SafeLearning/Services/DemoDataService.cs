using System.IO;            // File: מחיקת קובץ ההדגמה
using SafeLearning.Data;    // DatabaseHelper והמאגרים

namespace SafeLearning.Services
{
    // מצב הדגמה: מעבר למסד נתונים נפרד עם נתונים מומצאים לתצוגה
    public class DemoDataService
    {
        // כמה ימים אחורה ממציאים נתונים (בערך 15 חודשים)
        private const int DemoDays = 450;

        // היעד היומי במצב הדגמה: שעה
        private const int DemoDailyGoal = 60;

        private const string OpenSessionError = "אי אפשר להחליף נתונים בזמן סשן פעיל. סיים את הסשן קודם.";

        // הסיכוי ללמוד בכל יום בשבוע: ראשון עד שבת
        private static readonly double[] DayChance = { 0.85, 0.8, 0.9, 0.75, 0.7, 0.3, 0.2 };

        // שעות התחלה אפשריות. שעות שמופיעות כמה פעמים נבחרות יותר
        private static readonly int[] StartHours = { 9, 10, 11, 14, 16, 17, 18, 19, 19, 20, 20, 20, 21, 21, 22, 23 };

        // אורכי סשן אפשריים בדקות
        private static readonly int[] Durations = { 25, 25, 45, 45, 60 };

        private readonly DemoDataRepository _repository = new();

        // עוברת למצב הדגמה. בפעם הראשונה ממלאת את הקובץ בנתונים
        // מחזירה הודעת שגיאה, או null אם הכול הצליח
        public string? EnterDemoMode()
        {
            if (_repository.HasOpenSession())
                return OpenSessionError;

            DatabaseHelper.UseDatabaseFile(DatabaseHelper.DemoDatabasePath);
            DatabaseHelper.Initialize();

            if (!_repository.HasSessions())
                GenerateDemoData();

            return null;
        }

        // חוזרת לנתונים האמיתיים של המשתמש
        public string? ExitDemoMode()
        {
            if (_repository.HasOpenSession())
                return OpenSessionError;

            DatabaseHelper.UseDatabaseFile(DatabaseHelper.RealDatabasePath);
            return null;
        }

        // מוחקת את נתוני ההדגמה ויוצרת אותם מחדש
        public string? ResetDemoData()
        {
            if (_repository.HasOpenSession())
                return OpenSessionError;

            File.Delete(DatabaseHelper.DemoDatabasePath);
            DatabaseHelper.Initialize();
            GenerateDemoData();
            return null;
        }

        // ממלאת את מסד ההדגמה: הגדרות, מקצועות, תוכנות חסומות, מטלות וסשנים
        private void GenerateDemoData()
        {
            // הגדרות: יעד של שעה ביום וסשן של 25 דקות
            new SettingsService().SaveSettings(DemoDailyGoal, 25);

            // מקצועות
            var subjectRepository = new SubjectRepository();
            foreach (string name in new[] { "מתמטיקה", "תכנות", "היסטוריה", "אנגלית" })
            {
                if (!subjectRepository.Exists(name))
                    subjectRepository.Add(name);
            }

            // מילון: שם המקצוע ← המזהה שלו
            Dictionary<string, int> ids = subjectRepository.GetAll().ToDictionary(s => s.Name, s => s.Id);

            // תוכנות חסומות
            var appRepository = new BlockedAppRepository();
            if (!appRepository.Exists("WhatsApp.Root")) appRepository.Add("וואטסאפ", "WhatsApp.Root");
            if (!appRepository.Exists("chrome")) appRepository.Add("Chrome", "chrome");
            if (!appRepository.Exists("Discord")) appRepository.Add("Discord", "Discord");

            // מטלות, ושתיים מהן מסומנות כבוצעו
            var taskRepository = new TaskRepository();
            taskRepository.Add("תרגיל בית 7 במתמטיקה", ids["מתמטיקה"], DateTime.Today.AddDays(2), 3);
            taskRepository.Add("עבודה בהיסטוריה", ids["היסטוריה"], DateTime.Today.AddDays(5), 2);
            taskRepository.Add("פרויקט גמר בתכנות", ids["תכנות"], DateTime.Today.AddDays(20), 3);
            taskRepository.Add("חיבור באנגלית", ids["אנגלית"], DateTime.Today.AddDays(-3), 1);
            taskRepository.Add("סיכום פרק 3", ids["היסטוריה"], DateTime.Today.AddDays(-10), 2);

            foreach (var task in taskRepository.GetAll())
            {
                if (task.Title == "תרגיל בית 7 במתמטיקה" || task.Title == "סיכום פרק 3")
                    taskRepository.SetDone(task.Id, true);
            }

            // סשנים
            _repository.InsertSessions(BuildSessions(ids));
        }

        // ממציאה סשנים לפי דפוסים הגיוניים, כדי שיהיה מה להסיק מהסטטיסטיקה
        private static List<DemoSession> BuildSessions(Dictionary<string, int> ids)
        {
            // מספר קבוע (2026): בכל פעם נוצרים בדיוק אותם נתונים
            var random = new Random(2026);
            var sessions = new List<DemoSession>();
            DateTime firstDay = DateTime.Today.AddDays(-DemoDays);

            for (int i = 0; i < DemoDays; i++)
            {
                DateTime day = firstDay.AddDays(i);

                // התקדמות מ-0 (תחילת התקופה) עד 1 (אתמול): עם הזמן לומדים יותר
                double progress = (double)i / DemoDays;
                double chance = DayChance[(int)day.DayOfWeek] * (0.7 + 0.4 * progress);

                if (day.Month == 1 || day.Month == 6)
                    chance += 0.15;     // תקופת מבחנים
                if (day.Month == 8)
                    chance *= 0.4;      // חופש

                // היום הזה לא לומדים
                if (random.NextDouble() > chance)
                    continue;

                // 1 עד 3 סשנים ביום
                int count = 1;
                if (random.NextDouble() < 0.3 + 0.3 * progress) count++;
                if (random.NextDouble() < 0.15) count++;

                bool lastMonth = day >= DateTime.Today.AddDays(-30);

                for (int s = 0; s < count; s++)
                {
                    int hour = StartHours[random.Next(StartHours.Length)];
                    DateTime start = day.AddHours(hour).AddMinutes(random.Next(60));

                    // 10% מהסשנים נעצרים מוקדם
                    int minutes = random.NextDouble() < 0.1
                        ? random.Next(10, 25)
                        : Durations[random.Next(Durations.Length)];

                    // מאוחר בלילה מוסחים יותר, ובערב (19-21) הכי פחות
                    int blocked = hour >= 22 ? random.Next(1, 5)
                                : hour >= 19 ? (random.NextDouble() < 0.2 ? 1 : 0)
                                : random.Next(0, 3);

                    sessions.Add(new DemoSession(PickSubject(random, ids, lastMonth), start, minutes, blocked));
                }
            }

            return sessions;
        }

        // בוחרת מקצוע לפי חלוקה קבועה. בחודש האחרון כמעט לא לומדים אנגלית
        private static int PickSubject(Random random, Dictionary<string, int> ids, bool lastMonth)
        {
            double r = random.NextDouble();
            double english = lastMonth ? 0.03 : 0.15;

            if (r < english) return ids["אנגלית"];
            if (r < english + 0.2) return ids["היסטוריה"];
            if (r < english + 0.5) return ids["תכנות"];
            return ids["מתמטיקה"];
        }
    }
}