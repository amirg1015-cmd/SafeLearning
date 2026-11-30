using System.Windows;           // RoutedEventArgs
using System.Windows.Controls;  // UserControl
using SafeLearning.Services;    // כדי להשתמש ב-SubjectService

namespace SafeLearning.Views
{
    // הקוד של דף ההגדרות: ניהול המקצועות
    public partial class SettingsPage : UserControl
    {
        // שכבת הלוגיקה של המקצועות
        private readonly SubjectService _subjectService = new();

        public SettingsPage()
        {
            // בונה את הדף לפי קובץ ה-XAML
            InitializeComponent();

            // טוענת את המקצועות השמורים כשהדף נפתח
            LoadSubjects();
        }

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