namespace SafeLearning.Models
{
    // כרטיס אחד בדף הסטטיסטיקה: כותרת, ערך, ושינוי לעומת התקופה הקודמת
    public class StatCard
    {
        // למשל "זמן למידה"
        public string Title { get; set; } = "";

        // למשל "12 שע' 30 דק'"
        public string Value { get; set; } = "";

        // למשל "▲ 18%"
        public string ChangeText { get; set; } = "";

        // צבע השינוי: ירוק לשיפור, אדום לירידה, אפור כשאין שינוי
        public string ChangeColor { get; set; } = "Gray";
    }
}