using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VeloDriveApp
{
    /// <summary>Пользователь системы.</summary>
    public class UserInfo
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string RoleName { get; set; }
    }

    /// <summary>Элемент справочника (код + название) для выпадающих списков.</summary>
    public class Lookup
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    /// <summary>
    /// Текущий сеанс работы: кто вошёл в систему и какие у него права.
    /// </summary>
    public static class Session
    {
        public const string AdminRole = "Администратор";
        public const string ManagerRole = "Менеджер";

        /// <summary>Вошедший пользователь; null означает гостя.</summary>
        public static UserInfo CurrentUser { get; set; }

        public static bool IsAdmin
        {
            get { return CurrentUser != null && CurrentUser.RoleName == AdminRole; }
        }

        public static bool IsManager
        {
            get { return CurrentUser != null && CurrentUser.RoleName == ManagerRole; }
        }

        /// <summary>Менеджер и администратор могут искать, сортировать и фильтровать.</summary>
        public static bool CanManage
        {
            get { return IsAdmin || IsManager; }
        }

        /// <summary>ФИО для правого верхнего угла окон.</summary>
        public static string DisplayName
        {
            get { return CurrentUser == null ? "Гость" : CurrentUser.FullName; }
        }
    }

    /// <summary>Товар.</summary>
    public class Product
    {
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string ProductName { get; set; }
        public int UnitId { get; set; }
        public string UnitName { get; set; }
        public decimal Price { get; set; }
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }
        public int ManufacturerId { get; set; }
        public string ManufacturerName { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public int Discount { get; set; }
        public int Stock { get; set; }
        public string Description { get; set; }

        /// <summary>Относительный путь к фото (например, Images/1.jpg) или null.</summary>
        public string Photo { get; set; }

        public string Header
        {
            get { return CategoryName + " | " + ProductName; }
        }

        public bool HasDiscount
        {
            get { return Discount > 0; }
        }

        /// <summary>Цена с учётом скидки.</summary>
        public decimal FinalPrice
        {
            get { return Math.Round(Price * (100 - Discount) / 100m, 2); }
        }

        public string PriceText
        {
            get { return Price.ToString("N2") + " руб."; }
        }

        public string FinalPriceText
        {
            get { return FinalPrice.ToString("N2") + " руб."; }
        }

        public string DiscountText
        {
            get { return Discount + "%"; }
        }

        public BitmapImage PhotoImage
        {
            get { return ImageHelper.Load(Photo); }
        }

        /// <summary>Фон строки: нет на складе имеет приоритет над скидкой.</summary>
        public Brush RowBrush
        {
            get
            {
                if (Stock <= 0)
                {
                    return AppStyle.NoStockBrush;
                }

                if (Discount > AppStyle.DiscountThreshold)
                {
                    return AppStyle.DiscountBrush;
                }

                return Brushes.White;
            }
        }

        public Brush RowForeground
        {
            get
            {
                if (Stock <= 0)
                {
                    return Brushes.Black;
                }

                if (Discount > AppStyle.DiscountThreshold)
                {
                    return AppStyle.DiscountForeground;
                }

                return Brushes.Black;
            }
        }
    }

    /// <summary>Заказ.</summary>
    public class Order
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime DeliveryDate { get; set; }
        public int PickupPointId { get; set; }
        public string Address { get; set; }
        public int UserId { get; set; }
        public string ClientName { get; set; }
        public int PickupCode { get; set; }
        public int OrderStatusId { get; set; }
        public string StatusName { get; set; }

        /// <summary>Состав заказа в виде "артикул, количество, артикул, количество".</summary>
        public string Composition { get; set; }

        public string CompositionText
        {
            get { return "Артикул заказа: " + Composition; }
        }

        public string StatusText
        {
            get { return "Статус заказа: " + StatusName; }
        }

        public string AddressText
        {
            get { return "Адрес пункта выдачи: " + Address; }
        }

        public string OrderDateText
        {
            get { return "Дата заказа: " + OrderDate.ToString("dd.MM.yyyy"); }
        }

        public string DeliveryDateText
        {
            get { return "Дата доставки: " + DeliveryDate.ToString("dd.MM.yyyy"); }
        }
    }
}
