using SafeLearning.Data;      // כדי להשתמש ב-BlockedAppRepository
using SafeLearning.Models;    // כדי להשתמש במחלקה BlockedApp

namespace SafeLearning.Services
{
    // הלוגיקה של רשימת החסימה: בודקת קלט ומגינה על תוכנות מערכת
    public class BlockedAppService
    {
        // האורך המקסימלי של שם
        private const int MaxNameLength = 50;

        // תוכנות שאסור לחסום: חלקים חיוניים של Windows, וגם התוכנה שלנו
        // StringComparer.OrdinalIgnoreCase: ההשוואה לא מבחינה בין אותיות גדולות וקטנות
        private static readonly HashSet<string> ProtectedProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            // ליבת Windows
            "explorer", "svchost", "csrss", "winlogon", "wininit", "lsass",
            "services", "smss", "dwm", "System", "taskmgr", "conhost",
            "RuntimeBroker", "sihost", "ctfmon", "fontdrvhost",

            // ממשק Windows: תפריט התחל, חיפוש, מקלדת, הגדרות ואפליקציות מה-Store
            "ApplicationFrameHost", "TextInputHost", "SystemSettings",
            "ShellExperienceHost", "StartMenuExperienceHost",
            "SearchHost", "SearchApp", "LockApp",

            // התוכנה שלנו וסביבת הפיתוח
            "SafeLearning", "devenv"
        };

        // האובייקט שעובד מול טבלת BlockedApps
        private readonly BlockedAppRepository _repository = new();

        // בודקת אם תוכנה מוגנת. static: אפשר לקרוא לה בלי ליצור אובייקט
        public static bool IsProtected(string processName)
        {
            return ProtectedProcesses.Contains(processName);
        }

        // מוסיפה תוכנה לרשימה. מחזירה הודעת שגיאה, או null אם הכול הצליח
        public string? AddApp(string title, string processName)
        {
            title = title.Trim();
            processName = processName.Trim();

            // אם המשתמש כתב "discord.exe", מורידים את הסיומת
            if (processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                processName = processName[..^4];

            // בדיקה: שם התהליך לא ריק
            if (processName.Length == 0)
                return "יש להזין את שם התהליך של התוכנה.";

            // אם לא הוזן שם תצוגה, משתמשים בשם התהליך
            if (title.Length == 0)
                title = processName;

            // בדיקה: השמות לא ארוכים מדי
            if (title.Length > MaxNameLength || processName.Length > MaxNameLength)
                return $"השם יכול להכיל עד {MaxNameLength} תווים.";

            // בדיקה: לא תוכנה מוגנת
            if (IsProtected(processName))
                return "אי אפשר לחסום תוכנה חיונית של המערכת.";

            // בדיקה: התוכנה עוד לא ברשימה
            if (_repository.Exists(processName))
                return "התוכנה הזו כבר נמצאת ברשימה.";

            _repository.Add(title, processName);
            return null;
        }

        // מחזירה את כל התוכנות החסומות
        public List<BlockedApp> GetApps()
        {
            return _repository.GetAll();
        }

        // מוחקת תוכנה מהרשימה
        public void DeleteApp(int id)
        {
            _repository.Delete(id);
        }
    }
}