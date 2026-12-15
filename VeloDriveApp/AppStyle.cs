using System.Windows.Media;

namespace VeloDriveApp
{
    /// <summary>
    /// Константы оформления из руководства по стилю.
    /// </summary>
    public static class AppStyle
    {
        /// <summary>Название компании для заголовков окон.</summary>
        public const string CompanyName = "ВелосипедДрайв";

        /// <summary>Скидка, больше которой строка подсвечивается (в процентах).</summary>
        public const int DiscountThreshold = 15;

        /// <summary>Фон строки с большой скидкой.</summary>
        public static readonly Brush DiscountBrush = MakeBrush("#483D8B");

        /// <summary>Цвет текста на фоне большой скидки.</summary>
        public static readonly Brush DiscountForeground = MakeBrush("#FFFFFF");

        /// <summary>Фон строки товара, которого нет на складе.</summary>
        public static readonly Brush NoStockBrush = MakeBrush("#D3D3D3");

        private static Brush MakeBrush(string hex)
        {
            SolidColorBrush brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            brush.Freeze();
            return brush;
        }
    }
}
