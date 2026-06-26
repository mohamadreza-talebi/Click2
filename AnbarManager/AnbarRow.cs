namespace AnbarManager
{
    public class AnbarRow
    {
        public string? GrohAsli  { get; set; }   // گروه اصلي
        public string? GrohFari  { get; set; }   // گروه فرعي
        public string  KodKala   { get; set; } = ""; // كد كالا
        public string? NamKala   { get; set; }   // نام كالا
        public string? Mojodi    { get; set; }   // موجودي
    }
}
