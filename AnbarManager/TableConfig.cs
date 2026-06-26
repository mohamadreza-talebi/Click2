using System;

namespace AnbarManager
{
    public enum TableKind { Anbar, Sales }

    /// <summary>
    /// تعریف هر جدول — نام نمایشی، نام دیتابیس، نوع، و دسترسی به تنظیمات نام فایل
    /// </summary>
    public class TableConfig
    {
        public string    DisplayName  { get; }   // نام نمایشی فارسی
        public string    TableName    { get; }   // نام جدول در SQL
        public TableKind Kind         { get; }   // انبار یا فروش/خرید
        public string    NavIcon      { get; }

        private readonly Func<string>    _getFileName;
        private readonly Action<string>  _setFileName;

        public string GetFileName()          => _getFileName();
        public void   SetFileName(string v)  => _setFileName(v);

        public TableConfig(string displayName, string tableName,
                           TableKind kind, string navIcon,
                           Func<string> getFileName, Action<string> setFileName)
        {
            DisplayName  = displayName;
            TableName    = tableName;
            Kind         = kind;
            NavIcon      = navIcon;
            _getFileName = getFileName;
            _setFileName = setFileName;
        }
    }
}
