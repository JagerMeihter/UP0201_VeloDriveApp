using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace VeloDriveApp
{
    /// <summary>
    /// Главное окно: список товаров с поиском, сортировкой и фильтрацией.
    /// </summary>
    public partial class ProductsWindow : Window
    {
        private List<Product> allProducts = new List<Product>();
        private bool isReady;

        public ProductsWindow()
        {
            InitializeComponent();
            Title = "Список товаров — " + AppStyle.CompanyName;
            UserNameTextBlock.Text = Session.DisplayName;
            ApplyRole();
            FillSortAndFilter();
            LoadProducts();
            isReady = true;
            ApplyFilters();
        }

        /// <summary>Показывает только те элементы, которые разрешены роли.</summary>
        private void ApplyRole()
        {
            ToolPanel.Visibility = Session.CanManage ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = Session.CanManage ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            HintTextBlock.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>Заполняет списки сортировки и фильтра.</summary>
        private void FillSortAndFilter()
        {
            SortComboBox.ItemsSource = new List<string>
            {
                "Без сортировки",
                "Количество на складе: по возрастанию",
                "Количество на складе: по убыванию",
                "Цена: по возрастанию",
                "Цена: по убыванию",
                "Действующая скидка: по возрастанию",
                "Действующая скидка: по убыванию"
            };
            SortComboBox.SelectedIndex = 0;
            FilterLabel.Text = "Скидка:";
            FilterComboBox.ItemsSource = new List<Lookup>
            {
                new Lookup { Id = 0, Name = "Все диапазоны" },
                new Lookup { Id = 1, Name = "0–11,99%" },
                new Lookup { Id = 2, Name = "12–18,99%" },
                new Lookup { Id = 3, Name = "19% и более" }
            };
            FilterComboBox.SelectedIndex = 0;
        }

        /// <summary>Загружает товары из базы данных.</summary>
        private void LoadProducts()
        {
            try
            {
                allProducts = Db.GetProducts();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка загрузки товаров: " + ex);
                MessageBox.Show("Не удалось загрузить список товаров из базы данных.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                allProducts = new List<Product>();
            }
        }

        /// <summary>Применяет поиск, фильтр и сортировку вместе, без кнопки «найти».</summary>
        private void ApplyFilters()
        {
            if (!isReady)
            {
                return;
            }

            IEnumerable<Product> query = allProducts;
            if (Session.CanManage)
            {
                string text = SearchTextBox.Text.Trim();
                if (text.Length > 0)
                {
                    query = query.Where(p => Matches(p, text));
                }

                // Диапазоны скидки: 1 — до 12%, 2 — от 12% до 19%, 3 — 19% и больше
                int range = FilterComboBox.SelectedValue == null ? 0 : (int)FilterComboBox.SelectedValue;
                if (range == 1)
                {
                    query = query.Where(p => p.Discount < 12);
                }
                else if (range == 2)
                {
                    query = query.Where(p => p.Discount >= 12 && p.Discount < 19);
                }
                else if (range == 3)
                {
                    query = query.Where(p => p.Discount >= 19);
                }

                switch (SortComboBox.SelectedIndex)
                {
                    case 1:
                        query = query.OrderBy(p => p.Stock);
                        break;
                    case 2:
                        query = query.OrderByDescending(p => p.Stock);
                        break;
                    case 3:
                        query = query.OrderBy(p => p.Price);
                        break;
                    case 4:
                        query = query.OrderByDescending(p => p.Price);
                        break;
                    case 5:
                        query = query.OrderBy(p => p.Discount);
                        break;
                    case 6:
                        query = query.OrderByDescending(p => p.Discount);
                        break;
                }
            }

            ProductsListBox.ItemsSource = query.ToList();
        }

        /// <summary>Поиск по всем текстовым полям товара.</summary>
        private static bool Matches(Product product, string text)
        {
            string[] fields =
            {
                product.Article, product.ProductName, product.CategoryName, product.Description,
                product.ManufacturerName, product.SupplierName, product.UnitName
            };
            return fields.Any(f => f != null && f.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0);
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void FilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            Product selected = ProductsListBox.SelectedItem as Product;
            if (Session.IsAdmin && selected != null)
            {
                OpenEditor(selected);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditor(null);
        }

        /// <summary>Открывает форму добавления/редактирования; одновременно может быть открыта только одна.</summary>
        private void OpenEditor(Product product)
        {
            if (ProductEditWindow.IsOpen)
            {
                MessageBox.Show("Окно редактирования товара уже открыто. Закройте его, прежде чем открыть другое.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ProductEditWindow editor = new ProductEditWindow(product);
            editor.Owner = this;
            if (editor.ShowDialog() == true)
            {
                LoadProducts();
                ApplyFilters();
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Product selected = ProductsListBox.SelectedItem as Product;
            if (selected == null)
            {
                MessageBox.Show("Выберите в списке товар, который нужно удалить.",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                if (Db.IsProductInOrder(selected.ProductId))
                {
                    MessageBox.Show("Товар «" + selected.ProductName + "» присутствует в заказе, поэтому его нельзя удалить. " +
                                    "Сначала удалите или измените заказы с этим товаром.",
                        "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                MessageBoxResult answer = MessageBox.Show("Удалить товар «" + selected.ProductName + "»? Действие необратимо.",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (answer != MessageBoxResult.Yes)
                {
                    return;
                }

                Db.DeleteProduct(selected.ProductId);
                ImageHelper.DeleteFile(selected.Photo);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка удаления товара: " + ex);
                MessageBox.Show("Не удалось удалить товар.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            LoadProducts();
            ApplyFilters();
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            OrdersWindow window = new OrdersWindow();
            window.Owner = this;
            window.ShowDialog();
        }

        /// <summary>Возврат на окно входа.</summary>
        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            LoginWindow login = new LoginWindow();
            login.Show();
            Close();
        }
    }
}
