using System.ComponentModel;     // CancelEventArgs: אפשרות לבטל סגירה
using System.Windows;            // Window, RoutedEventArgs, MessageBox
using System.Windows.Controls;   // Button, UserControl
using System.Windows.Media;      // צבעים
using SafeLearning.Views;        // הדפים

namespace SafeLearning
{
    // החלון הראשי: תפריט קבוע ואזור תוכן שמתחלף
    public partial class MainWindow : Window
    {
        // צבע הרקע של הכפתור שנבחר
        private readonly Brush _selectedBrush =
            new SolidColorBrush(Color.FromRgb(0xDB, 0xEA, 0xFE));

        // הדף הראשי נוצר פעם אחת בלבד, כדי שהטיימר ימשיך לרוץ
        // גם כשעוברים לדף אחר וחוזרים
        private readonly HomePage _homePage = new();

        public MainWindow()
        {
            InitializeComponent();

            // בפתיחה מוצג הדף הראשי
            ShowPage(_homePage, HomeButton);
        }

        // רצה רגע לפני שהחלון נסגר
        private void Window_Closing(object? sender, CancelEventArgs e)
        {
            // אין סשן פתוח: אפשר לסגור כרגיל
            if (!_homePage.IsSessionRunning)
                return;

            var answer = MessageBox.Show(
                "יש סשן לימוד פעיל. לסיים את הסשן, לשמור אותו ולצאת?",
                "יציאה באמצע סשן",
                MessageBoxButton.YesNo);

            if (answer == MessageBoxResult.Yes)
            {
                // שומרת את הסשן, והחלון ייסגר
                _homePage.EndSessionOnExit();
            }
            else
            {
                // מבטלת את הסגירה: הסשן ממשיך
                e.Cancel = true;
            }
        }

        // מציגה דף באזור התוכן ומסמנת את הכפתור שלו בתפריט
        private void ShowPage(UserControl page, Button selectedButton)
        {
            PageContent.Content = page;

            // מנקה את הסימון מכל הכפתורים
            Button[] buttons = { HomeButton, TasksButton, BlockingButton, StatisticsButton, SettingsButton };
            foreach (Button button in buttons)
                button.Background = Brushes.Transparent;

            // מסמנת את הכפתור שנבחר
            selectedButton.Background = _selectedBrush;
        }

        // כל כפתור בתפריט מציג את הדף שלו
        private void HomeButton_Click(object sender, RoutedEventArgs e)
            => ShowPage(_homePage, HomeButton);

        private void TasksButton_Click(object sender, RoutedEventArgs e)
            => ShowPage(new TasksPage(), TasksButton);

        private void BlockingButton_Click(object sender, RoutedEventArgs e)
            => ShowPage(new BlockingPage(), BlockingButton);

        private void StatisticsButton_Click(object sender, RoutedEventArgs e)
            => ShowPage(new StatisticsPage(), StatisticsButton);

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
            => ShowPage(new SettingsPage(), SettingsButton);
    }
}