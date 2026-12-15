using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;

namespace VeloDriveApp
{
    /// <summary>
    /// Форма добавления и редактирования заказа (только для администратора).
    /// </summary>
    public partial class OrderEditWindow : Window
    {
        private readonly Order order;
        private readonly bool isNew;

        public OrderEditWindow(Order existing)
        {
            InitializeComponent();
            isNew = existing == null;
            order = existing ?? new Order();
            Title = (isNew ? "Добавление заказа — " : "Редактирование заказа — ") + AppStyle.CompanyName;
            LoadLookups();
            FillFields();
        }

        private void LoadLookups()
        {
            try
            {
                StatusComboBox.ItemsSource = Db.GetLookup("OrderStatus", "OrderStatusId", "OrderStatusName");
                PickupComboBox.ItemsSource = Db.GetLookup("PickupPoint", "PickupPointId", "Address");
                ClientComboBox.ItemsSource = Db.GetUsers();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка загрузки справочников заказа: " + ex);
                MessageBox.Show("Не удалось загрузить списки из базы данных.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>Подгружает данные выбранного заказа в поля формы.</summary>
        private void FillFields()
        {
            if (isNew)
            {
                IdPanel.Visibility = Visibility.Collapsed;
                OrderDatePicker.SelectedDate = DateTime.Today;
                return;
            }

            IdTextBox.Text = order.OrderId.ToString();
            CompositionTextBox.Text = order.Composition;
            StatusComboBox.SelectedValue = order.OrderStatusId;
            PickupComboBox.SelectedValue = order.PickupPointId;
            ClientComboBox.SelectedValue = order.UserId;
            OrderDatePicker.SelectedDate = order.OrderDate;
            DeliveryDatePicker.SelectedDate = order.DeliveryDate;
        }

        /// <summary>
        /// Разбирает строку «артикул, количество, ...». При ошибке возвращает текст сообщения.
        /// </summary>
        private static string ParseComposition(string text, List<KeyValuePair<string, int>> items)
        {
            string[] parts = text.Split(',');
            if (text.Trim().Length == 0 || parts.Length % 2 != 0)
            {
                return "Артикул заказа нужно указать в формате «артикул, количество, артикул, количество», " +
                       "например: A112T4, 2, G843H5, 1.";
            }

            HashSet<string> used = new HashSet<string>();
            for (int i = 0; i < parts.Length; i += 2)
            {
                string article = parts[i].Trim();
                int quantity;
                if (article.Length == 0 || !int.TryParse(parts[i + 1].Trim(), out quantity) || quantity <= 0)
                {
                    return "После артикула «" + article + "» должно стоять целое количество больше нуля.";
                }

                if (!used.Add(article))
                {
                    return "Артикул «" + article + "» указан в заказе дважды. Объедините количество в одну позицию.";
                }

                items.Add(new KeyValuePair<string, int>(article, quantity));
            }

            return null;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>();
            string error = ParseComposition(CompositionTextBox.Text, items);
            if (error == null && StatusComboBox.SelectedValue == null)
            {
                error = "Выберите статус заказа из списка.";
            }

            if (error == null && PickupComboBox.SelectedValue == null)
            {
                error = "Выберите адрес пункта выдачи из списка.";
            }

            if (error == null && ClientComboBox.SelectedValue == null)
            {
                error = "Выберите клиента из списка.";
            }

            if (error == null && (OrderDatePicker.SelectedDate == null || DeliveryDatePicker.SelectedDate == null))
            {
                error = "Укажите дату заказа и дату выдачи.";
            }

            if (error == null && DeliveryDatePicker.SelectedDate < OrderDatePicker.SelectedDate)
            {
                error = "Дата выдачи не может быть раньше даты заказа. Исправьте даты.";
            }

            if (error != null)
            {
                MessageBox.Show(error, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            order.OrderStatusId = (int)StatusComboBox.SelectedValue;
            order.PickupPointId = (int)PickupComboBox.SelectedValue;
            order.UserId = (int)ClientComboBox.SelectedValue;
            order.OrderDate = OrderDatePicker.SelectedDate.Value;
            order.DeliveryDate = DeliveryDatePicker.SelectedDate.Value;

            try
            {
                Db.SaveOrder(order, items);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message + " Проверьте артикулы в списке товаров.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка сохранения заказа: " + ex);
                MessageBox.Show("Не удалось сохранить заказ.\n\n" + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBox.Show("Заказ успешно сохранён.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
