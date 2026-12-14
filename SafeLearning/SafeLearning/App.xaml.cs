using System.Windows;           // הספרייה של WPF
using SafeLearning.Data;        // כדי להשתמש ב-DatabaseHelper
using SafeLearning.Services;    // כדי להשתמש ב-SessionService

namespace SafeLearning
{
    // המחלקה הראשית של התוכנה
    public partial class App : Application
    {
        // פעולה שרצה אוטומטית כשהתוכנה נפתחת
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                // מכינה את מסד הנתונים והטבלאות
                DatabaseHelper.Initialize();

                // משחזרת סשנים שלא נסגרו כראוי בפעם הקודמת
                int recovered = new SessionService().RecoverUnfinishedSessions();
                if (recovered > 0)
                {
                    MessageBox.Show(
                        "נמצא סשן שלא הסתיים כראוי. זמן הלימוד שנשמר עד אז נשמר בהיסטוריה.",
                        "שחזור סשן");
                }
            }
            catch (Exception ex)
            {
                // אם הייתה תקלה: מציגה הודעה וסוגרת את התוכנה
                MessageBox.Show($"לא ניתן לפתוח את מסד הנתונים:\n{ex.Message}", "שגיאה");
                Shutdown();
            }
        }
    }
}