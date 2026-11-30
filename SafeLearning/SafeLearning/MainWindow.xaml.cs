using System.Windows;           // הספרייה של WPF
using SafeLearning.Services;    // כדי להשתמש ב-SubjectService

namespace SafeLearning
{
    // הקוד של החלון הראשי
    public partial class MainWindow : Window
    {
        // שכבת הלוגיקה של המקצועות
        private readonly SubjectService _subjectService = new();

        public MainWindow()
        {
            // בונה את החלון לפי קובץ ה-XAML
            InitializeComponent();

            // טוענת את המקצועות השמורים כשהחלון נפתח
            LoadSubjects();
        }

        // רצה בלחיצה על "הוסף" או על Enter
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