
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;

namespace RestaurantMenu.Windows
{
    public partial class OrdersWindow : Window
    {
        private int currentUserID;
        private string currentRole;

        public OrdersWindow(int userID, string roleName)
        {
            InitializeComponent();

            currentUserID = userID;
            currentRole = roleName;

            // Заказы могут оформлять администратор и пользователь
            bool canCreate =
                currentRole == "Администратор" ||
                currentRole == "Пользователь";

            CreateOrderButton.Visibility = canCreate
                ? Visibility.Visible
                : Visibility.Collapsed;

            LoadOrders();
        }

        // Загрузка заказов
        private void LoadOrders()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    var query =
                        from o in db.Orders_MENU
                        join u in db.Users_MENU
                        on o.UserID equals u.ID
                        select new
                        {
                            o.ID,
                            o.UserID,
                            o.OrderDate,
                            o.TotalPrice,
                            UserName = u.LastName + " " +
                                       u.FirstName
                        };

                    // Обычный пользователь видит только свои заказы
                    if (currentRole == "Пользователь")
                    {
                        query = query.Where(
                            o => o.UserID == currentUserID);
                    }

                    var data = query
                        .OrderByDescending(o => o.OrderDate)
                        .ToList();

                    List<OrderListItem> orders = data
                        .Select(o => new OrderListItem
                        {
                            ID = o.ID,
                            UserName = o.UserName,
                            OrderDate = o.OrderDate,
                            TotalPrice = o.TotalPrice
                        })
                        .ToList();

                    OrdersDataGrid.ItemsSource = orders;

                    CountText.Text =
                        "Количество заказов: " + orders.Count;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить заказы:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Выбор заказа
        private void OrdersDataGrid_SelectionChanged(
            object sender,
            System.Windows.Controls.SelectionChangedEventArgs e)
        {
            DetailsButton.IsEnabled =
                OrdersDataGrid.SelectedItem != null;
        }

        // Создание заказа
        private void CreateOrderButton_Click(
            object sender, RoutedEventArgs e)
        {
            OrderCreateWindow window =
                new OrderCreateWindow(currentUserID);

            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadOrders();
        }

        // Просмотр состава заказа без отдельного окна
        private void DetailsButton_Click(
            object sender, RoutedEventArgs e)
        {
            OrderListItem selected =
                OrdersDataGrid.SelectedItem as OrderListItem;

            if (selected == null)
                return;

            try
            {
                using (user41_dbEntities db = new user41_dbEntities())
                {
                    Orders_MENU order = db.Orders_MENU.Find(selected.ID);
                    if (order == null)
                    {
                        MessageBox.Show("Заказ не найден.");
                        return;
                    }

                    var items =
                        (from item in db.OrderItems_MENU
                         join dish in db.Dishes_MENU
                             on item.DishID equals dish.ID
                         where item.OrderID == selected.ID
                         select new
                         {
                             DishName = dish.Name,
                             item.Quantity,
                             item.Price
                         }).ToList();

                    StringBuilder text = new StringBuilder();
                    text.AppendLine("Заказ №" + order.ID);
                    text.AppendLine("Дата: " + order.OrderDate.ToString("dd.MM.yyyy HH:mm"));
                    text.AppendLine("Позиции:");
                    text.AppendLine();

                    foreach (var item in items)
                    {
                        text.AppendLine(item.DishName + " — " +
                            item.Quantity + " x " + item.Price.ToString("N2") +
                            " = " + (item.Quantity * item.Price).ToString("N2") + " руб.");
                    }

                    text.AppendLine();
                    text.AppendLine("Итого: " + order.TotalPrice.ToString("N2") + " руб.");

                    MessageBox.Show(
                        text.ToString(),
                        "Состав заказа",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить состав заказа:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CloseButton_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    // Модель строки заказа
    public class OrderListItem
    {
        public int ID { get; set; }
        public string UserName { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal TotalPrice { get; set; }
    }
}
