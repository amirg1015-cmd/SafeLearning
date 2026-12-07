namespace SafeLearning.Models
{
    // מטלה (טבלת Tasks)
    public class StudyTask
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public int SubjectId { get; set; }
        public DateTime DueDate { get; set; }

        // עדיפות: 1 = נמוכה, 2 = בינונית, 3 = גבוהה
        public int Priority { get; set; }

        public bool IsDone { get; set; }

        // ---- מאפיינים לתצוגה בלבד, לא נשמרים בטבלה ----

        // שם המקצוע, נשלף מטבלת Subjects בעזרת JOIN
        public string SubjectName { get; set; } = "";

        // העדיפות כטקסט
        public string PriorityText => Priority switch
        {
            3 => "גבוהה",
            2 => "בינונית",
            _ => "נמוכה"
        };

        // האם עבר תאריך היעד והמטלה עוד לא בוצעה
        public bool IsOverdue => !IsDone && DueDate.Date < DateTime.Today;
    }
}