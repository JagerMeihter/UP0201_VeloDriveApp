using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace VeloDriveApp
{
    /// <summary>
    /// Форма добавления и редактирования товара (только для администратора).
    /// </summary>
    public partial class ProductEditWindow : Window
    {
        /// <summary>Открыто ли сейчас окно редактирования (чтобы нельзя было открыть второе).</summary>
        public static bool IsOpen { get; private set; }

        private readonly Product product;
        private readonly bool isNew;
        private string newPhotoSourceFile;

        public ProductEditWindow(Product existing)
        {
            InitializeComponent();
            IsOpen = true;
            Closed += (sender, args) => IsOpen = false;

            isNew = existing == null;
            product = existing ?? new Product();
            Title = (isNew ? "Добавление товара — " : "Редактирование товара — ") + AppStyle.CompanyName;
            LoadLookups();
            FillFields();
        }

        /// <summary>Заполняет выпадающие списки из базы данных.</summary>
        private void LoadLookups()
        {
            try
            {
                CategoryComboBox.ItemsSource = Db.GetLookup("Category", "CategoryId", "CategoryName");
                SupplierComboBox.ItemsSource = Db.GetLookup("Supplier", "SupplierId", "SupplierName");
                ManufacturerComboBox.ItemsSource = Db.GetLookup("Manufacturer", "ManufacturerId", "ManufacturerName").Select(l => l.Name).ToList();
                UnitComboBox.ItemsSource = Db.GetLookup("Unit", "UnitId", "UnitName").Select(l => l.Name).ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка загрузки справочников: " + ex);
                MessageBox.Show("Не удалось загрузить списки из базы данных.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>Подгружает данные выбранного товара в поля формы.</summary>
        private void FillFields()
        {
            PhotoImage.Source = ImageHelper.Load(product.Photo);
            if (isNew)
            {
                // ID при добавлении не показываем: его выдаёт база данных
                IdPanel.Visibility = Visibility.Collapsed;
                return;
            }

            IdTextBox.Text = product.ProductId.ToString();
            ArticleTextBox.Text = product.Article;
            NameTextBox.Text = product.ProductName;
            CategoryComboBox.SelectedValue = product.CategoryId;
            DescriptionTextBox.Text = product.Description;
            ManufacturerComboBox.Text = product.ManufacturerName;
            SupplierComboBox.SelectedValue = product.SupplierId;
            PriceTextBox.Text = product.Price.ToString("0.00");
            UnitComboBox.Text = product.UnitName;
            StockTextBox.Text = product.Stock.ToString();
            DiscountTextBox.Text = product.Discount.ToString();
        }

        private void ChoosePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Выберите изображение товара";
            dialog.Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png";
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                BitmapImage image = ImageHelper.LoadFile(dialog.FileName);
                if (image.PixelWidth > ImageHelper.MaxWidth || image.PixelHeight > ImageHelper.MaxHeight)
                {
                    MessageBox.Show("Размер выбранного изображения " + image.PixelWidth + "×" + image.PixelHeight +
                                    " пикселей превышает допустимый " + ImageHelper.MaxWidth + "×" + ImageHelper.MaxHeight +
                                    ". Уменьшите изображение и выберите файл снова.",
                        "Слишком большое изображение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                newPhotoSourceFile = dialog.FileName;
                PhotoImage.Source = image;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка чтения изображения: " + ex);
                MessageBox.Show("Не удалось открыть файл как изображение. Выберите файл JPG или PNG.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>Проверяет поля; при ошибке возвращает текст сообщения, иначе null.</summary>
        private string Validate(out decimal price, out int stock, out int discount)
        {
            price = 0;
            stock = 0;
            discount = 0;

            if (ArticleTextBox.Text.Trim().Length == 0)
            {
                return "Укажите артикул товара.";
            }

            if (NameTextBox.Text.Trim().Length == 0)
            {
                return "Укажите наименование товара.";
            }

            if (CategoryComboBox.SelectedValue == null)
            {
                return "Выберите категорию товара из списка.";
            }

            if (ManufacturerComboBox.Text.Trim().Length == 0)
            {
                return "Укажите производителя.";
            }

            if (SupplierComboBox.SelectedValue == null)
            {
                return "Выберите поставщика из списка.";
            }

            if (UnitComboBox.Text.Trim().Length == 0)
            {
                return "Укажите единицу измерения.";
            }

            string priceText = PriceTextBox.Text.Trim().Replace('.', ',');
            if (!decimal.TryParse(priceText, NumberStyles.Number, new CultureInfo("ru-RU"), out price))
            {
                return "Цена должна быть числом, например 1250,50.";
            }

            if (price < 0)
            {
                return "Цена не может быть отрицательной. Введите значение 0 или больше.";
            }

            if (Math.Round(price, 2) != price || price > 99999999.99m)
            {
                return "Цена может содержать не более двух знаков после запятой и не более 99 999 999,99.";
            }

            if (!int.TryParse(StockTextBox.Text.Trim(), out stock) || stock < 0)
            {
                return "Количество на складе должно быть целым числом не меньше 0.";
            }

            if (!int.TryParse(DiscountTextBox.Text.Trim(), out discount) || discount < 0 || discount > 100)
            {
                return "Скидка должна быть целым числом от 0 до 100.";
            }

            return null;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            decimal price;
            int stock;
            int discount;
            string error = Validate(out price, out stock, out discount);
            if (error != null)
            {
                MessageBox.Show(error, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string oldPhoto = product.Photo;
            string newPhoto = null;
            try
            {
                if (newPhotoSourceFile != null)
                {
                    newPhoto = ImageHelper.SaveCopy(newPhotoSourceFile);
                    product.Photo = newPhoto;
                }

                product.Article = ArticleTextBox.Text.Trim();
                product.ProductName = NameTextBox.Text.Trim();
                product.CategoryId = (int)CategoryComboBox.SelectedValue;
                product.Description = DescriptionTextBox.Text.Trim();
                product.ManufacturerName = ManufacturerComboBox.Text.Trim();
                product.SupplierId = (int)SupplierComboBox.SelectedValue;
                product.Price = price;
                product.UnitName = UnitComboBox.Text.Trim();
                product.Stock = stock;
                product.Discount = discount;

                Db.SaveProduct(product);
            }
            catch (SqlException ex)
            {
                product.Photo = oldPhoto;
                ImageHelper.DeleteFile(newPhoto);
                Debug.WriteLine("Ошибка сохранения товара: " + ex);
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    MessageBox.Show("Товар с артикулом «" + ArticleTextBox.Text.Trim() + "» уже существует. Укажите другой артикул.",
                        "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                else
                {
                    MessageBox.Show("Не удалось сохранить товар.\n\n" + ex.Message,
                        "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                return;
            }
            catch (Exception ex)
            {
                product.Photo = oldPhoto;
                ImageHelper.DeleteFile(newPhoto);
                Debug.WriteLine("Ошибка сохранения товара: " + ex);
                MessageBox.Show("Не удалось сохранить товар.\n\n" + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Старое фото удаляем только после успешного сохранения
            if (newPhoto != null)
            {
                ImageHelper.DeleteFile(oldPhoto);
            }

            MessageBox.Show("Товар успешно сохранён.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
