
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Data;

namespace RestaurantMenu.Windows
{
    public partial class OrderCreateWindow : Window
    {
        private int currentUserID;

        private ObservableCollection<OrderCartItem> cart;

        public OrderCreateWindow(int userID)
        {
            InitializeComponent();

            currentUserID = userID;

            cart = new ObservableCollection<OrderCartItem>();

            CartDataGrid.ItemsSource = cart;

            LoadMenu();
            UpdateTotal();
        }

        // Загрузка меню ресторана
        private void LoadMenu()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    var dishes = db.Dishes_MENU
                        .OrderBy(d => d.Name)
                        .ToList();

                    var recipes =
                        (from r in db.Recipes_MENU
                         join i in db.Ingredients_MENU
                         on r.IngredientID equals i.ID
                         select new
                         {
                             r.DishID,
                             IngredientName = i.Name,
                             RequiredQuantity = r.Quantity,
                             Stock = i.Quantity,
                             i.ExpirationDate
                         }).ToList();

                    List<DishMenuItem> menu =
                        new List<DishMenuItem>();

                    foreach (Dishes_MENU dish in dishes)
                    {
                        var dishRecipes = recipes
                            .Where(r => r.DishID == dish.ID)
                            .ToList();

                        bool canOrder = true;
                        string availability;

                        if (!dish.Status)
                        {
                            canOrder = false;

                            availability =
                                "Заблокировано: " +
                                dish.BlockReason;
                        }
                        else if (dishRecipes.Count == 0)
                        {
                            canOrder = false;

                            availability = "Нет рецептуры";
                        }
                        else
                        {
                            var expired = dishRecipes
                                .FirstOrDefault(r =>
                                    r.ExpirationDate.HasValue &&
                                    r.ExpirationDate.Value.Date <
                                    DateTime.Today);

                            var insufficient = dishRecipes
                                .FirstOrDefault(r =>
                                    r.Stock < r.RequiredQuantity);

                            if (expired != null)
                            {
                                canOrder = false;

                                availability =
                                    "Просрочен продукт: " +
                                    expired.IngredientName;
                            }
                            else if (insufficient != null)
                            {
                                canOrder = false;

                                availability =
                                    "Недостаточно: " +
                                    insufficient.IngredientName;
                            }
                            else
                            {
                                availability = "Доступно";
                            }
                        }

                        menu.Add(new DishMenuItem
                        {
                            ID = dish.ID,
                            Name = dish.Name,
                            Description = dish.Description,
                            Price = dish.Price,
                            CanOrder = canOrder,
                            AvailabilityText = availability
                        });
                    }

                    MenuDataGrid.ItemsSource = menu;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить меню:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Выбор блюда
        private void MenuDataGrid_SelectionChanged(
            object sender,
            System.Windows.Controls.SelectionChangedEventArgs e)
        {
            DishMenuItem selected =
                MenuDataGrid.SelectedItem as DishMenuItem;

            AddToCartButton.IsEnabled =
                selected != null && selected.CanOrder;
        }

        // Добавление блюда в корзину
        private void AddToCartButton_Click(
            object sender, RoutedEventArgs e)
        {
            DishMenuItem selected =
                MenuDataGrid.SelectedItem as DishMenuItem;

            if (selected == null || !selected.CanOrder)
                return;

            int quantity;

            if (!int.TryParse(
                QuantityTextBox.Text.Trim(),
                out quantity) ||
                quantity <= 0 ||
                quantity > 999)
            {
                MessageBox.Show(
                    "Введите количество порций от 1 до 999.");

                QuantityTextBox.Focus();
                return;
            }

            OrderCartItem existing = cart
                .FirstOrDefault(i => i.DishID == selected.ID);

            if (existing != null)
            {
                if (existing.Quantity + quantity > 999)
                {
                    MessageBox.Show(
                        "Максимальное количество одного блюда — 999 порций.");

                    return;
                }

                existing.Quantity += quantity;
            }
            else
            {
                cart.Add(new OrderCartItem
                {
                    DishID = selected.ID,
                    Name = selected.Name,
                    Price = selected.Price,
                    Quantity = quantity
                });
            }

            CartDataGrid.Items.Refresh();

            UpdateTotal();
        }

        // Обновление итоговой стоимости
        private void UpdateTotal()
        {
            decimal total = cart.Sum(
                i => i.Price * i.Quantity);

            TotalText.Text =
                "Итого: " +
                total.ToString("N2") +
                " руб.";
        }

        // Удаление позиции
        private void RemoveFromCartButton_Click(
            object sender, RoutedEventArgs e)
        {
            OrderCartItem selected =
                CartDataGrid.SelectedItem as OrderCartItem;

            if (selected == null)
            {
                MessageBox.Show(
                    "Выберите позицию для удаления.");

                return;
            }

            cart.Remove(selected);

            UpdateTotal();
        }

        // Очистка корзины
        private void ClearCartButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (cart.Count == 0)
                return;

            MessageBoxResult result = MessageBox.Show(
                "Очистить корзину заказа?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            cart.Clear();

            UpdateTotal();
        }

        // Оформление заказа
        private void CreateOrderButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (cart.Count == 0)
            {
                MessageBox.Show(
                    "Добавьте хотя бы одно блюдо в заказ.");

                return;
            }

            MessageBoxResult confirmation =
                MessageBox.Show(
                    "Оформить заказ на сумму " +
                    cart.Sum(i => i.Price * i.Quantity)
                        .ToString("N2") +
                    " руб.?",
                    "Подтверждение заказа",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

            if (confirmation != MessageBoxResult.Yes)
                return;

            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                using (var transaction =
                       db.Database.BeginTransaction(
                           IsolationLevel.Serializable))
                {
                    List<int> dishIDs = cart
                        .Select(i => i.DishID)
                        .Distinct()
                        .ToList();

                    // Повторная проверка блюд по базе данных
                    List<Dishes_MENU> dishes =
                        db.Dishes_MENU
                        .Where(d => dishIDs.Contains(d.ID))
                        .ToList();

                    if (dishes.Count != dishIDs.Count)
                    {
                        throw new InvalidOperationException(
                            "Одно или несколько блюд больше не существуют.");
                    }

                    foreach (Dishes_MENU dish in dishes)
                    {
                        if (!dish.Status)
                        {
                            throw new InvalidOperationException(
                                "Блюдо «" + dish.Name +
                                "» больше недоступно для заказа.");
                        }
                    }

                    // Получение рецептур
                    List<Recipes_MENU> recipes =
                        db.Recipes_MENU
                        .Where(r => dishIDs.Contains(r.DishID))
                        .ToList();

                    // Суммарная потребность в ингредиентах
                    Dictionary<int, decimal> requiredIngredients =
                        new Dictionary<int, decimal>();

                    foreach (OrderCartItem cartItem in cart)
                    {
                        List<Recipes_MENU> dishRecipes =
                            recipes
                            .Where(r => r.DishID == cartItem.DishID)
                            .ToList();

                        if (dishRecipes.Count == 0)
                        {
                            throw new InvalidOperationException(
                                "У блюда «" + cartItem.Name +
                                "» отсутствует рецептура.");
                        }

                        foreach (Recipes_MENU recipe in dishRecipes)
                        {
                            decimal requiredQuantity =
                                recipe.Quantity * cartItem.Quantity;

                            if (requiredIngredients.ContainsKey(
                                recipe.IngredientID))
                            {
                                requiredIngredients[
                                    recipe.IngredientID] +=
                                    requiredQuantity;
                            }
                            else
                            {
                                requiredIngredients.Add(
                                    recipe.IngredientID,
                                    requiredQuantity);
                            }
                        }
                    }

                    // Проверка остатков и сроков годности
                    Dictionary<int, Ingredients_MENU> ingredients =
                        new Dictionary<int, Ingredients_MENU>();

                    foreach (var required in requiredIngredients)
                    {
                        Ingredients_MENU ingredient =
                            db.Ingredients_MENU.Find(required.Key);

                        if (ingredient == null)
                        {
                            throw new InvalidOperationException(
                                "Один из ингредиентов не найден.");
                        }

                        if (ingredient.ExpirationDate.HasValue &&
                            ingredient.ExpirationDate.Value.Date <
                            DateTime.Today)
                        {
                            throw new InvalidOperationException(
                                "Ингредиент «" + ingredient.Name +
                                "» просрочен. Оформление заказа невозможно.");
                        }

                        if (ingredient.Quantity < required.Value)
                        {
                            Units_MENU unit =
                                db.Units_MENU.Find(ingredient.UnitID);

                            throw new InvalidOperationException(
                                "Недостаточно ингредиента: " +
                                ingredient.Name + "\n" +
                                "Требуется: " +
                                required.Value.ToString("0.###") +
                                " " + unit.Name + "\n" +
                                "Доступно: " +
                                ingredient.Quantity.ToString("0.###") +
                                " " + unit.Name);
                        }

                        ingredients.Add(
                            ingredient.ID,
                            ingredient);
                    }

                    // Пересчёт стоимости по актуальным ценам
                    decimal totalPrice = 0;

                    foreach (OrderCartItem cartItem in cart)
                    {
                        Dishes_MENU dish = dishes
                            .First(d => d.ID == cartItem.DishID);

                        totalPrice +=
                            dish.Price * cartItem.Quantity;
                    }

                    // Создание заказа
                    Orders_MENU order = new Orders_MENU
                    {
                        UserID = currentUserID,
                        OrderDate = DateTime.Now,
                        TotalPrice = totalPrice
                    };

                    db.Orders_MENU.Add(order);

                    db.SaveChanges();

                    // Добавление позиций заказа
                    foreach (OrderCartItem cartItem in cart)
                    {
                        Dishes_MENU dish = dishes
                            .First(d => d.ID == cartItem.DishID);

                        OrderItems_MENU orderItem =
                            new OrderItems_MENU
                            {
                                OrderID = order.ID,
                                DishID = dish.ID,
                                Quantity = cartItem.Quantity,
                                Price = dish.Price
                            };

                        db.OrderItems_MENU.Add(orderItem);
                    }

                    // Списание ингредиентов
                    foreach (var required in requiredIngredients)
                    {
                        Ingredients_MENU ingredient =
                            ingredients[required.Key];

                        ingredient.Quantity -= required.Value;

                        Expense_MENU expense = new Expense_MENU
                        {
                            IngredientID = ingredient.ID,
                            Quantity = required.Value,
                            ExpenseDate = DateTime.Now,
                            Reason = "Приготовление заказа №" +
                                     order.ID
                        };

                        db.Expense_MENU.Add(expense);
                    }

                    db.SaveChanges();

                    transaction.Commit();

                    MessageBox.Show(
                        "Заказ №" + order.ID +
                        " успешно оформлен.\n\n" +
                        "Сумма заказа: " +
                        totalPrice.ToString("N2") +
                        " руб.\n\n" +
                        "Ингредиенты списаны со склада.",
                        "Заказ оформлен",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    DialogResult = true;
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось оформить заказ:\n\n" +
                    ex.Message +
                    "\n\nЗаказ и списание не были сохранены.",
                    "Ошибка оформления",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void CancelButton_Click(
            object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    // Элемент меню
    public class DishMenuItem
    {
        public int ID { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public bool CanOrder { get; set; }
        public string AvailabilityText { get; set; }
    }

    // Позиция корзины
    public class OrderCartItem
    {
        public int DishID { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }

        public decimal Subtotal
        {
            get
            {
                return Price * Quantity;
            }
        }
    }
}
