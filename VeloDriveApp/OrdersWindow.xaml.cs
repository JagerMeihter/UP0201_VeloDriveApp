using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace VeloDriveApp
{
    /// <summary>
    /// Список заказов. Менеджер только просматривает, администратор ещё добавляет, изменяет и удаляет.
    /// </summary>
    public partial class OrdersWindow : Window
    {
        public OrdersWindow()
        {
            InitializeComponent();
            Title = "Заказы — " + AppStyle.CompanyName;
            UserNameTextBlock.Text = Session.DisplayName;
            AddButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            HintTextBlock.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            LoadOrders();
        }

        /// <summary>Перечитывает заказы из базы данных.</summary>
        private void LoadOrders()
        {
            try
            {
                OrdersListBox.ItemsSource = Db.GetOrders();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка загрузки заказов: " + ex);
                MessageBox.Show("Не удалось загрузить заказы из базы данных.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenEditor(Order order)
        {
            OrderEditWindow editor = new OrderEditWindow(order);
            editor.Owner = this;
            if (editor.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            Order selected = OrdersListBox.SelectedItem as Order;
            if (Session.IsAdmin && selected != null)
            {
                OpenEditor(selected);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditor(null);
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Order selected = OrdersListBox.SelectedItem as Order;
            if (selected == null)
            {
                MessageBox.Show("Выберите в списке заказ, который нужно удалить.",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBoxResult answer = MessageBox.Show("Удалить заказ №" + selected.OrderId + "? Действие необратимо.",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                Db.DeleteOrder(selected.OrderId);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка удаления заказа: " + ex);
                MessageBox.Show("Не удалось удалить заказ.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            LoadOrders();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
