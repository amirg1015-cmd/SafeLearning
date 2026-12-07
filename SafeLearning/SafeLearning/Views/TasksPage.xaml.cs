using System.Windows;            // RoutedEventArgs, MessageBox, Visibility
using System.Windows.Controls;   // UserControl, Button, CheckBox, ComboBoxItem
using SafeLearning.Models;       // StudyTask, Subject
using SafeLearning.Services;     // TaskService, SubjectService

namespace SafeLearning.Views
{
    // דף המטלות: הוספה, עריכה, מחיקה וסימון כבוצעה
    public partial class TasksPage : UserControl
    {
        // שכבות הלוגיקה
        private readonly TaskService _taskService = new();
        private readonly SubjectService _subjectService = new();

        // המטלה שנערכת כרגע. null אומר שהטופס במצב הוספה
        private int? _editingTaskId;

        public TasksPage()
        {
            InitializeComponent();

            DueDatePicker.SelectedDate = DateTime.Today;
            LoadSubjects();
            LoadTasks();
        }

        // "הוסף מטלה" או "שמור שינויים"
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var subject = SubjectComboBox.SelectedItem as Subject;
                int priority = GetSelectedPriority();

                // אם אין מטלה בעריכה: הוספה. אחרת: עדכון
                string? error = _editingTaskId == null
                    ? _taskService.AddTask(TitleTextBox.Text, subject?.Id, DueDatePicker.SelectedDate, priority)
                    : _taskService.UpdateTask(_editingTaskId.Value, TitleTextBox.Text, subject?.Id, DueDatePicker.SelectedDate, priority);

                ErrorTextBlock.Text = error ?? "";

                if (error == null)
                {
                    ClearForm();
                    LoadTasks();
                }
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בשמירה: {ex.Message}";
            }
        }

        // "ערוך": ממלאת את הטופס בפרטי המטלה
        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: int id })
                return;

            // מוצאת את המטלה ברשימה שמוצגת
            var tasks = TasksListBox.ItemsSource as List<StudyTask>;
            StudyTask? task = tasks?.FirstOrDefault(t => t.Id == id);
            if (task == null)
                return;

            TitleTextBox.Text = task.Title;
            SubjectComboBox.SelectedValue = task.SubjectId;
            DueDatePicker.SelectedDate = task.DueDate;
            SelectPriority(task.Priority);

            // עוברת למצב עריכה
            _editingTaskId = id;
            SaveButton.Content = "שמור שינויים";
            CancelEditButton.Visibility = Visibility.Visible;
            ErrorTextBlock.Text = "";
        }

        // "בטל עריכה": חוזרת למצב הוספה
        private void CancelEditButton_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        // "מחק"
        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: int id })
                return;

            var answer = MessageBox.Show("למחוק את המטלה?", "אישור מחיקה", MessageBoxButton.YesNo);
            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                _taskService.DeleteTask(id);

                // אם מחקנו את המטלה שבעריכה, מנקים את הטופס
                if (_editingTaskId == id)
                    ClearForm();

                LoadTasks();
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה במחיקה: {ex.Message}";
            }
        }

        // סימון או ביטול סימון של "בוצעה"
        private void DoneCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not CheckBox { Tag: int id } checkBox)
                return;

            try
            {
                _taskService.SetDone(id, checkBox.IsChecked == true);
                LoadTasks();
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בעדכון: {ex.Message}";
            }
        }

        // מחזירה את הטופס למצב הוספה
        private void ClearForm()
        {
            _editingTaskId = null;
            TitleTextBox.Clear();
            DueDatePicker.SelectedDate = DateTime.Today;
            PriorityComboBox.SelectedIndex = 1;
            SaveButton.Content = "הוסף מטלה";
            CancelEditButton.Visibility = Visibility.Collapsed;
        }

        // מחזירה את העדיפות שנבחרה (שמורה ב-Tag), או 0 אם לא נבחרה
        private int GetSelectedPriority()
        {
            if (PriorityComboBox.SelectedItem is ComboBoxItem item)
                return int.Parse(item.Tag.ToString()!);

            return 0;
        }

        // בוחרת ברשימה את העדיפות לפי המספר שלה
        private void SelectPriority(int priority)
        {
            foreach (ComboBoxItem item in PriorityComboBox.Items)
            {
                if (item.Tag.ToString() == priority.ToString())
                    PriorityComboBox.SelectedItem = item;
            }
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
                else
                    ErrorTextBlock.Text = "אין עדיין מקצועות. אפשר להוסיף אותם בדף הגדרות.";
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בטעינת המקצועות: {ex.Message}";
            }
        }

        // טוענת את המטלות ממסד הנתונים
        private void LoadTasks()
        {
            try
            {
                TasksListBox.ItemsSource = _taskService.GetTasks();
            }
            catch (Exception ex)
            {
                ErrorTextBlock.Text = $"שגיאה בטעינת המטלות: {ex.Message}";
            }
        }
    }
}