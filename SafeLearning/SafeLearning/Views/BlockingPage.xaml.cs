using System.Diagnostics;       // Process: התוכנות שרצות במחשב
using System.Windows;           // RoutedEventArgs, MessageBox
using System.Windows.Controls;  // UserControl, Button
using SafeLearning.Services;    // BlockedAppService

namespace SafeLearning.Views
{
    // דף החסימה: ניהול רשימת התוכנות החסומות
    public partial class BlockingPage : UserControl
    {
        // שכבת הלוגיקה של רשימת החסימה
        private readonly BlockedAppService _service = new();

        public BlockingPage()
        {
            InitializeComponent();
            LoadApps();
            LoadRunningApps();
        }

        // "הוסף לחסימה"
        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string? error = _service.AddApp(TitleTextBox.Text, ProcessTextBox.Text);
                ErrorTextBlock.Text = error ?? "";

                // אם הצליח: מנקה את השדות ומרעננת את הרשימה
                if (error == null)
                {
                    TitleTextBox.Clear();
                    ProcessTextBox.Clear();
                    RunningAppsComboBox.SelectedIndex = -1;
                    LoadApps();
                }
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בשמירה: {ex.Message}";
            }
        }

        // "מחק" באחת השורות
        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            // הכפתור שנלחץ שומר ב-Tag את ה-Id של התוכנה
            if (sender is not Button { Tag: int id })
                return;

            // מבקשת אישור לפני מחיקה
            var answer = MessageBox.Show("למחוק את התוכנה מרשימת החסימה?",
                                         "אישור מחיקה", MessageBoxButton.YesNo);
            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                _service.DeleteApp(id);
                LoadApps();
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה במחיקה: {ex.Message}";
            }
        }

        // בחירת תוכנה פתוחה: ממלאת את השדות לבד
        private void RunningAppsComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RunningAppsComboBox.SelectedItem is string processName)
            {
                ProcessTextBox.Text = processName;
                TitleTextBox.Text = processName;
            }
        }

        // "רענן": טוענת מחדש את רשימת התוכנות הפתוחות
        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadRunningApps();
        }

        // טוענת את רשימת החסימה ממסד הנתונים
        private void LoadApps()
        {
            try
            {
                AppsListBox.ItemsSource = _service.GetApps();
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בטעינה: {ex.Message}";
            }
        }

        // טוענת את שמות התוכנות שפתוחות עכשיו ויש להן חלון
        private void LoadRunningApps()
        {
            var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (Process process in Process.GetProcesses())
            {
                using (process)
                {
                    // רק תוכנות עם חלון שהמשתמש רואה
                    if (process.MainWindowHandle == IntPtr.Zero)
                        continue;

                    // מדלגים על תוכנות מוגנות, כדי שלא יהיה אפשר לבחור בהן
                    if (BlockedAppService.IsProtected(process.ProcessName))
                        continue;

                    names.Add(process.ProcessName);
                }
            }

            RunningAppsComboBox.ItemsSource = names;
        }
    }
}