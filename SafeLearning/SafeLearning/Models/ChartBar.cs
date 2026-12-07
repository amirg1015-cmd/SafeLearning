namespace SafeLearning.Models
{
    // עמודה אחת בגרף: למשל יום בשבוע, או מקצוע
    public class ChartBar
    {
        // הטקסט מתחת לעמודה, למשל "א'" או "מתמטיקה"
        public string Label { get; set; } = "";

        // מספר הדקות שהעמודה מייצגת
        public int Minutes { get; set; }

        // גובה העמודה בפיקסלים. מחושב בשכבת הלוגיקה
        public double BarHeight { get; set; }
    }
}