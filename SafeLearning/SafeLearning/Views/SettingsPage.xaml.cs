using System.Windows;            // RoutedEventArgs
using System.Windows.Controls;   // UserControl, ComboBox, ComboBoxItem
using System.Windows.Media;      // Brushes: צבעי טקסט
using SafeLearning.Services;     // SubjectService, SettingsService

namespace SafeLearning.Views
{
    // דף ההגדרות: הגדרות סשן וניהול מקצועות
    public partial class SettingsPage : UserControl
    {
        // שכבות הלוגיקה
        private readonly SubjectService _subjectService = new();
        private readonly SettingsService _settingsService = new();

        public SettingsPage()
        {
            // בונה את הדף לפי קובץ ה-XAML
            InitializeComponent();

            LoadSettings();
            LoadSubjects();
        }

        // ===== הגדרות סשן =====

        // "שמור הגדרות"
        private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string? error = _settingsService.SaveSettings(
                    GetSelectedTag(DailyGoalComboBox),
                    GetSelectedTag(DefaultDurationComboBox));

                // הודעה ירוקה בהצלחה, אדומה בשגיאה
                if (error == null)
                {
                    SettingsMessageTextBlock.Text = "ההגדרות נשמרו.";
                    SettingsMessageTextBlock.Foreground = Brushes.Green;
                }
                else
                {
                    SettingsMessageTextBlock.Text = error;
                    SettingsMessageTextBlock.Foreground = Brushes.Firebrick;
                }
            }
            catch (Exception ex)
            {
                SettingsMessageTextBlock.Text = $"שגיאה בשמירת ההגדרות: {ex.Message}";
                SettingsMessageTextBlock.Foreground = Brushes.Firebrick;
            }
        }

        // טוענת את ההגדרות השמורות ובוחרת אותן ברשימות
        private void LoadSettings()
        {
            try
            {
                SelectByTag(DailyGoalComboBox, _settingsService.GetDailyGoalMinutes());
                SelectByTag(DefaultDurationComboBox, _settingsService.GetDefaultDurationMinutes());
            }
            catch (Exception ex)
            {
                SettingsMessageTextBlock.Text = $"שגיאה בטעינת ההגדרות: {ex.Message}";
                SettingsMessageTextBlock.Foreground = Brushes.Firebrick;
            }
        }

        // מחזירה את המספר ששמור ב-Tag של האפשרות שנבחרה, או 0 אם לא נבחרה
        private static int GetSelectedTag(ComboBox comboBox)
        {
            if (comboBox.SelectedItem is ComboBoxItem item)
                return int.Parse(item.Tag.ToString()!);

            return 0;
        }

        // בוחרת ברשימה את האפשרות שה-Tag שלה שווה לערך
        private static void SelectByTag(ComboBox comboBox, int value)
        {
            foreach (ComboBoxItem item in comboBox.Items)
            {
                if (item.Tag.ToString() == value.ToString())
                    comboBox.SelectedItem = item;
            }
        }

        // ===== מקצועות =====

        // רצה בלחיצה על "הוסף מקצוע" או על Enter
        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // שולחת את הקלט לשכבת הלוגיקה
                string? error = _subjectService.AddSubject(SubjectTextBox.Text);

                // מציגה שגיאה, או טקסט ריק אם הכול תקין
                ErrorTextBlock.Text = error ?? "";

                // אם הצליח: מנקה את השדה ומרעננת את הרשימה
                if (error == null)
                {
                    SubjectTextBox.Clear();
                    LoadSubjects();
                }

                // מחזירה את הסמן לשדה הקלט
                SubjectTextBox.Focus();
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בשמירה: {ex.Message}";
            }
        }

        // שולפת את המקצועות ממסד הנתונים ומציגה אותם ברשימה
        private void LoadSubjects()
        {
            try
            {
                SubjectsListBox.ItemsSource = _subjectService.GetSubjects();
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בטעינה: {ex.Message}";
            }
        }
    }
}