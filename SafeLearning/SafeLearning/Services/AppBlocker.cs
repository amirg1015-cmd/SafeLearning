using System.Diagnostics;        // Process: גישה לתוכנות שרצות במחשב
using System.Windows.Threading;  // DispatcherTimer
using SafeLearning.Data;         // BlockedAppRepository, SessionBlockRepository
using SafeLearning.Models;       // BlockedApp

namespace SafeLearning.Services
{
    // רכיב החסימה: בזמן סשן סוגר תוכנות שנמצאות ברשימת החסימה
    public class AppBlocker
    {
        private readonly BlockedAppRepository _appRepository = new();
        private readonly SessionBlockRepository _blockRepository = new();

        // טיימר שבודק את התוכנות הפתוחות כל 3 שניות
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };

        // רשימת החסימה, לפי שם התהליך. מבנה מבוסס Hash: חיפוש מהיר בלי לעבור על כל הרשימה
        private Dictionary<string, BlockedApp> _blockedApps = new(StringComparer.OrdinalIgnoreCase);

        // הסשן שבו מתעדים את החסימות
        private int _sessionId;

        // אירוע: מודיע למסך שתוכנה נחסמה, כדי שיציג הודעה
        public event Action<string>? AppBlocked;

        public AppBlocker()
        {
            // בכל תקתוק בודקים את התוכנות הפתוחות
            _timer.Tick += (sender, e) => CheckProcesses();
        }

        // טוענת את רשימת החסימה ממסד הנתונים, למבנה שמאפשר חיפוש מהיר
        public void LoadBlockedApps()
        {
            _blockedApps = _appRepository.GetAll()
                .ToDictionary(app => app.ProcessName, StringComparer.OrdinalIgnoreCase);
        }

        // בודקת אם תוכנה נמצאת ברשימת החסימה (בלי הבדל בין אותיות גדולות לקטנות)
        public bool IsBlocked(string processName)
        {
            return _blockedApps.ContainsKey(processName);
        }

        // מתחילה לחסום, בתחילת סשן
        public void Start(int sessionId)
        {
            _sessionId = sessionId;
            LoadBlockedApps();
            CheckProcesses();
            _timer.Start();
        }

        // מפסיקה לחסום, בסוף סשן
        public void Stop()
        {
            _timer.Stop();
        }

        // עוברת על כל התוכנות הפתוחות וסוגרת את החסומות
        private void CheckProcesses()
        {
            // תוכנה יכולה לרוץ בכמה תהליכים. מתעדים כל תוכנה פעם אחת בכל בדיקה
            var closedThisRound = new HashSet<int>();

            foreach (Process process in Process.GetProcesses())
            {
                // using משחרר את המשאבים של התהליך בסוף
                using (process)
                {
                    // אם התהליך לא ברשימת החסימה, ממשיכים לבא
                    if (!_blockedApps.TryGetValue(process.ProcessName, out BlockedApp? app))
                        continue;

                    try
                    {
                        // סוגרת את התהליך, כולל תהליכי משנה שלו
                        process.Kill(true);

                        // מתעדת ומודיעה, פעם אחת לכל תוכנה
                        if (closedThisRound.Add(app.Id))
                        {
                            _blockRepository.RecordClose(_sessionId, app.Id, DateTime.Now);
                            AppBlocked?.Invoke(app.Title);
                        }
                    }
                    catch (Exception)
                    {
                        // התהליך כבר נסגר, או שאין הרשאה לסגור אותו: ממשיכים לבא
                    }
                }
            }
        }
    }
}