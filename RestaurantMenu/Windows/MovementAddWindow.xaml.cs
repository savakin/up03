using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace RestaurantMenu.Windows
{
    public partial class MovementAddWindow : Window
    {
        private readonly bool isIncome;

        public MovementAddWindow(bool isIncome)
        {
            InitializeComponent();

            this.isIncome = isIncome;

            string operation = isIncome ? "Поступление" : "Расход";
            Title = operation + " ингредиентов";
            WindowTitleText.Text = "Регистрация: " + operation.ToLower();
            NoteLabel.Text = isIncome ? "Комментарий (необязательно)" : "Причина расхода";

            MovementDatePicker.SelectedDate = DateTime.Today;
            TimeTextBox.Text = DateTime.Now.ToString("HH:mm");

            LoadIngredients();
        }

        private void LoadIngredients()
        {
            try
            {
                using (user41_dbEntities db = new user41_dbEntities())
                {
                    var data =
                        (from ingredient in db.Ingredients_MENU
                         join unit in db.Units_MENU
                             on ingredient.UnitID equals unit.ID
                         orderby ingredient.Name
                         select new
                         {
                             ingredient.ID,
                             ingredient.Name,
                             ingredient.Quantity,
                             ingredient.ExpirationDate,
                             UnitName = unit.Name
                         }).ToList();

                    var items = data
                        .Where(x => isIncome ||
                            (x.Quantity > 0 &&
                             (!x.ExpirationDate.HasValue ||
                              x.ExpirationDate.Value.Date >= DateTime.Today)))
                        .Select(x => new MovementIngredientItem
                        {
                            ID = x.ID,
                            Name = x.Name,
                            UnitName = x.UnitName,
                            Quantity = x.Quantity
                        })
                        .ToList();

                    IngredientComboBox.ItemsSource = items;

                    if (items.Count == 0)
                    {
                        MessageBox.Show(
                            isIncome
                                ? "Сначала добавьте ингредиенты в справочник."
                                : "Нет доступных ингредиентов для расхода.",
                            "Информация",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                        IngredientComboBox.IsEnabled = false;
                        SaveButton.IsEnabled = false;
                        return;
                    }

                    IngredientComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить ингредиенты:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                DialogResult = false;
                Close();
            }
        }

        private void IngredientComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            MovementIngredientItem item = IngredientComboBox.SelectedItem as MovementIngredientItem;
            StockText.Text = item == null
                ? "Текущий остаток: —"
                : "Текущий остаток: " + item.Quantity.ToString("0.###") + " " + item.UnitName;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            MovementIngredientItem selected = IngredientComboBox.SelectedItem as MovementIngredientItem;
            if (selected == null)
            {
                MessageBox.Show("Выберите ингредиент.");
                return;
            }

            decimal quantity;
            string quantityText = QuantityTextBox.Text.Trim();
            bool validQuantity = decimal.TryParse(quantityText, NumberStyles.Number,
                CultureInfo.CurrentCulture, out quantity) ||
                decimal.TryParse(quantityText.Replace(',', '.'), NumberStyles.Number,
                CultureInfo.InvariantCulture, out quantity);

            if (!validQuantity || quantity <= 0 || quantity > 9999999.999m ||
                decimal.Round(quantity, 3) != quantity)
            {
                MessageBox.Show("Введите количество больше нуля (не более трёх знаков после запятой).");
                QuantityTextBox.Focus();
                return;
            }

            if (!MovementDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите дату операции.");
                return;
            }

            DateTime parsedTime;
            if (!DateTime.TryParseExact(TimeTextBox.Text.Trim(), "HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedTime))
            {
                MessageBox.Show("Введите время в формате ЧЧ:ММ, например 14:30.");
                TimeTextBox.Focus();
                return;
            }

            DateTime movementDate = MovementDatePicker.SelectedDate.Value.Date
                .AddHours(parsedTime.Hour).AddMinutes(parsedTime.Minute);

            if (movementDate > DateTime.Now)
            {
                MessageBox.Show("Дата и время операции не могут быть в будущем.");
                return;
            }

            string note = NoteTextBox.Text.Trim();
            if (note.Length > 300)
            {
                MessageBox.Show("Комментарий или причина не должны превышать 300 символов.");
                return;
            }
            if (!isIncome && string.IsNullOrWhiteSpace(note))
            {
                MessageBox.Show("Укажите причину расхода.");
                NoteTextBox.Focus();
                return;
            }

            try
            {
                using (user41_dbEntities db = new user41_dbEntities())
                using (var transaction = db.Database.BeginTransaction())
                {
                    Ingredients_MENU ingredient = db.Ingredients_MENU.Find(selected.ID);
                    if (ingredient == null)
                        throw new InvalidOperationException("Ингредиент не найден.");

                    if (isIncome)
                    {
                        if (ingredient.Quantity + quantity > 9999999.999m)
                            throw new InvalidOperationException("Превышено максимально допустимое количество.");

                        ingredient.Quantity += quantity;
                        db.Income_MENU.Add(new Income_MENU
                        {
                            IngredientID = ingredient.ID,
                            Quantity = quantity,
                            IncomeDate = movementDate,
                            Comment = string.IsNullOrWhiteSpace(note) ? null : note
                        });
                    }
                    else
                    {
                        if (ingredient.ExpirationDate.HasValue &&
                            ingredient.ExpirationDate.Value.Date < DateTime.Today)
                            throw new InvalidOperationException("Ингредиент просрочен. Выполните его списание в разделе «Ингредиенты».");

                        if (ingredient.Quantity < quantity)
                            throw new InvalidOperationException(
                                "Недостаточно ингредиента. Доступно: " +
                                ingredient.Quantity.ToString("0.###") + ". Требуется: " +
                                quantity.ToString("0.###") + ".");

                        ingredient.Quantity -= quantity;
                        db.Expense_MENU.Add(new Expense_MENU
                        {
                            IngredientID = ingredient.ID,
                            Quantity = quantity,
                            ExpenseDate = movementDate,
                            Reason = note
                        });
                    }

                    db.SaveChanges();
                    transaction.Commit();
                }

                MessageBox.Show(
                    isIncome ? "Поступление успешно зарегистрировано." : "Расход успешно зарегистрирован.",
                    "Сохранение", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить операцию:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    public class MovementIngredientItem
    {
        public int ID { get; set; }
        public string Name { get; set; }
        public string UnitName { get; set; }
        public decimal Quantity { get; set; }
        public string DisplayName { get { return Name + " (" + UnitName + ")"; } }
    }
}
