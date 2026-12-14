using System.Windows;            // RoutedEventArgs, MessageBox
using System.Windows.Controls;   // UserControl, ComboBoxItem
using System.Windows.Threading;  // DispatcherTimer
using SafeLearning.Models;       // Subject
using SafeLearning.Services;     // SessionService, SubjectService, SettingsService, AppBlocker

namespace SafeLearning.Views
{
    // הדף הראשי: טיימר סשן הלימוד, חסימת התוכנות והתקדמות ליעד היומי
    public partial class HomePage : UserControl
    {
        // שכבות הלוגיקה
        private readonly SessionService _sessionService = new();
        private readonly SubjectService _subjectService = new();
        private readonly SettingsService _settingsService = new();

        // רכיב החסימה: סוגר תוכנות חסומות בזמן סשן
        private readonly AppBlocker _appBlocker = new();

        // טיימר שמתקתק פעם בשנייה
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

        // כמה זמן תוכנן לסשן, וכמה כבר נלמד בפועל
        private TimeSpan _plannedTime;
        private TimeSpan _studiedTime;

        // האם הסשן מושהה
        private bool _isPaused;

        // האם יש כרגע סשן פתוח (לשימוש החלון הראשי לפני יציאה)
        public bool IsSessionRunning => _sessionService.IsRunning;

        public HomePage()
        {
            InitializeComponent();

            // בכל תקתוק של הטיימר תרוץ הפעולה Timer_Tick
            _timer.Tick += Timer_Tick;

            // כשרכיב החסימה סוגר תוכנה, מציגים הודעה
            _appBlocker.AppBlocked += AppBlocker_AppBlocked;

            // בכל פעם שהדף מוצג: רענון המקצועות, המשך והסיכום היומי
            Loaded += HomePage_Loaded;

            UpdateButtons();
        }

        // רצה כשהדף מוצג
        private void HomePage_Loaded(object sender, RoutedEventArgs e)
        {
            // בזמן סשן לא משנים את הבחירות
            if (!_sessionService.IsRunning)
            {
                LoadSubjects();
                SelectDefaultDuration();
            }

            UpdateTodaySummary();
        }

        // "התחל": פותחת סשן, מפעילה את הטיימר ואת החסימה
        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // המקצוע שנבחר. as מחזיר null אם לא נבחר כלום
                var subject = SubjectComboBox.SelectedItem as Subject;

                string? error = _sessionService.StartSession(subject?.Id);
                ErrorTextBlock.Text = error ?? "";
                if (error != null)
                    return;

                // מאפסת את הזמנים ומתחילה לספור
                _plannedTime = TimeSpan.FromMinutes(GetSelectedMinutes());
                _studiedTime = TimeSpan.Zero;
                _isPaused = false;
                _timer.Start();

                // מתחילה לחסום תוכנות, ומתעדת את החסימות בסשן הזה
                _appBlocker.Start(_sessionService.CurrentSessionId!.Value);

                UpdateButtons();
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בפתיחת הסשן: {ex.Message}";
            }
        }

        // "השהה" / "המשך": עוצרת או ממשיכה את הטיימר ואת החסימה
        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isPaused)
            {
                _timer.Start();
                _appBlocker.Start(_sessionService.CurrentSessionId!.Value);
                _isPaused = false;
                PauseButton.Content = "השהה";
            }
            else
            {
                // בהפסקה מותר לפתוח תוכנות
                _timer.Stop();
                _appBlocker.Stop();
                _isPaused = true;
                PauseButton.Content = "המשך";
            }
        }

        // "סיים": סוגרת את הסשן לפני הזמן
        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            FinishSession(completed: false);
        }

        // רצה פעם בשנייה כשהטיימר פועל
        private void Timer_Tick(object? sender, EventArgs e)
        {
            _studiedTime += TimeSpan.FromSeconds(1);

            // שמירה שוטפת: כל דקה שלמה נשמרת במסד הנתונים
            if ((int)_studiedTime.TotalSeconds % 60 == 0)
                SaveProgress();

            TimeSpan remaining = _plannedTime - _studiedTime;
            ShowTime(remaining);

            // נגמר הזמן: הסשן הושלם
            if (remaining <= TimeSpan.Zero)
                FinishSession(completed: true);
        }

        // שומרת את זמן הלימוד עד עכשיו. תקלה בשמירה לא עוצרת את הטיימר
        private void SaveProgress()
        {
            try
            {
                _sessionService.SaveProgress(_studiedTime);
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בשמירה השוטפת: {ex.Message}";
            }
        }

        // רצה כשרכיב החסימה סגר תוכנה
        private void AppBlocker_AppBlocked(string appTitle)
        {
            ErrorTextBlock.Text = $"התוכנה {appTitle} נחסמה. זה זמן ללמוד!";
        }

        // סוגרת את הסשן בזמן יציאה מהתוכנה, בלי הודעות
        public void EndSessionOnExit()
        {
            _timer.Stop();
            _appBlocker.Stop();

            try
            {
                _sessionService.EndSession(_studiedTime);
            }
            catch (Exception)
            {
                // אם השמירה נכשלה, השחזור בפתיחה הבאה ישמור את הזמן האחרון
            }
        }

        // סוגרת את הסשן, שומרת אותו ומחזירה את המסך למצב התחלתי
        private void FinishSession(bool completed)
        {
            _timer.Stop();
            _appBlocker.Stop();

            try
            {
                int minutes = _sessionService.EndSession(_studiedTime);

                string message = completed
                    ? $"כל הכבוד! סיימת סשן של {minutes} דקות."
                    : $"הסשן הסתיים. נשמרו {minutes} דקות.";
                MessageBox.Show(message, "סשן לימוד");
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בשמירת הסשן: {ex.Message}";
            }

            // איפוס המסך
            _isPaused = false;
            PauseButton.Content = "השהה";
            ErrorTextBlock.Text = "";
            ShowTime(TimeSpan.FromMinutes(GetSelectedMinutes()));
            UpdateButtons();
            UpdateTodaySummary();
        }

        // כשמשנים את המשך: מעדכנת את השעון
        private void DurationComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // בזמן טעינת הדף השעון עוד לא קיים
            if (TimerTextBlock == null)
                return;

            if (!_sessionService.IsRunning)
                ShowTime(TimeSpan.FromMinutes(GetSelectedMinutes()));
        }

        // בוחרת ברשימה את משך ברירת המחדל מההגדרות
        private void SelectDefaultDuration()
        {
            try
            {
                int defaultMinutes = _settingsService.GetDefaultDurationMinutes();

                foreach (ComboBoxItem item in DurationComboBox.Items)
                {
                    if (item.Tag.ToString() == defaultMinutes.ToString())
                        DurationComboBox.SelectedItem = item;
                }
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בטעינת ההגדרות: {ex.Message}";
            }

            ShowTime(TimeSpan.FromMinutes(GetSelectedMinutes()));
        }

        // מחזירה את מספר הדקות שנבחר (נשמר ב-Tag של כל אפשרות)
        private int GetSelectedMinutes()
        {
            if (DurationComboBox.SelectedItem is ComboBoxItem item)
                return int.Parse(item.Tag.ToString()!);

            return 25;
        }

        // מציגה זמן בפורמט דקות:שניות
        private void ShowTime(TimeSpan time)
        {
            TimerTextBlock.Text = $"{(int)time.TotalMinutes:00}:{time.Seconds:00}";
        }

        // מפעילה ומכבה כפתורים לפי מצב הסשן
        private void UpdateButtons()
        {
            bool running = _sessionService.IsRunning;

            StartButton.IsEnabled = !running;
            PauseButton.IsEnabled = running;
            StopButton.IsEnabled = running;

            // בזמן סשן אי אפשר להחליף מקצוע או משך
            SubjectComboBox.IsEnabled = !running;
            DurationComboBox.IsEnabled = !running;
        }

        // טוענת את המקצועות לרשימה הנפתחת
        private void LoadSubjects()
        {
            try
            {
                List<Subject> subjects = _subjectService.GetSubjects();
                SubjectComboBox.ItemsSource = subjects;

                if (subjects.Count > 0)
                    SubjectComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בטעינת המקצועות: {ex.Message}";
            }
        }

        // מציגה כמה דקות נלמדו היום ואת ההתקדמות לעבר היעד היומי
        private void UpdateTodaySummary()
        {
            try
            {
                int minutes = _sessionService.GetTodayMinutes();
                int goal = _settingsService.GetDailyGoalMinutes();

                // פס ההתקדמות: מ-0 עד היעד. Math.Min: לא יותר מהיעד
                GoalProgressBar.Maximum = goal;
                GoalProgressBar.Value = Math.Min(minutes, goal);

                if (minutes >= goal)
                {
                    TodayTextBlock.Text = $"כל הכבוד! הגעת ליעד היומי ({minutes} מתוך {goal} דקות)";
                }
                else
                {
                    int percent = minutes * 100 / goal;
                    TodayTextBlock.Text = $"היום למדת {minutes} מתוך {goal} דקות ({percent}%)";
                }
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בטעינת הסיכום: {ex.Message}";
            }
        }
    }
}