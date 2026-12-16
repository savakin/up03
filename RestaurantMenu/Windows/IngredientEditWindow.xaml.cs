
using System;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace RestaurantMenu.Windows
{
    public partial class IngredientEditWindow : Window
    {
        private int? ingredientID;

        public IngredientEditWindow()
        {
            InitializeComponent();

            WindowTitleText.Text = "Добавление ингредиента";
            Title = "Добавление ингредиента";

            LoadUnits();
        }

        public IngredientEditWindow(int id)
        {
            InitializeComponent();

            ingredientID = id;

            WindowTitleText.Text = "Редактирование ингредиента";
            Title = "Редактирование ингредиента";

            QuantityPanel.Visibility = Visibility.Collapsed;

            LoadUnits();
            LoadIngredient();
        }

        private void LoadUnits()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    var units = db.Units_MENU
                        .OrderBy(u => u.ID)
                        .Select(u => new UnitComboItem
                        {
                            ID = u.ID,
                            Name = u.Name
                        })
                        .ToList();

                    UnitComboBox.ItemsSource = units;

                    if (units.Count > 0)
                        UnitComboBox.SelectedIndex = 0;
                }

                if (ingredientID.HasValue)
                    UnitComboBox.IsEnabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить единицы измерения:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LoadIngredient()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    Ingredients_MENU ingredient =
                        db.Ingredients_MENU.Find(
                            ingredientID.Value);

                    if (ingredient == null)
                    {
                        MessageBox.Show("Ингредиент не найден.");

                        DialogResult = false;
                        Close();
                        return;
                    }

                    NameTextBox.Text = ingredient.Name;

                    UnitComboBox.SelectedValue =
                        ingredient.UnitID;

                    ExpirationDatePicker.SelectedDate =
                        ingredient.ExpirationDate;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки ингредиента:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                DialogResult = false;
                Close();
            }
        }

        private void SaveButton_Click(
            object sender, RoutedEventArgs e)
        {
            string name = NameTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(
                    "Введите название ингредиента.");

                NameTextBox.Focus();
                return;
            }

            if (name.Length > 100)
            {
                MessageBox.Show(
                    "Название не должно превышать 100 символов.");
                return;
            }

            if (UnitComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Выберите единицу измерения.");
                return;
            }

            decimal initialQuantity = 0;

            if (!ingredientID.HasValue)
            {
                if (!decimal.TryParse(
                    QuantityTextBox.Text.Trim(),
                    NumberStyles.Number,
                    CultureInfo.CurrentCulture,
                    out initialQuantity) ||
                    initialQuantity < 0 ||
                    initialQuantity > 9999999.999m)
                {
                    MessageBox.Show(
                        "Введите корректный начальный остаток.");

                    QuantityTextBox.Focus();
                    return;
                }
            }

            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                using (var transaction =
                       db.Database.BeginTransaction())
                {
                    bool duplicate = db.Ingredients_MENU.Any(i =>
                        i.Name == name &&
                        (!ingredientID.HasValue ||
                         i.ID != ingredientID.Value));

                    if (duplicate)
                    {
                        MessageBox.Show(
                            "Ингредиент с таким названием уже существует.");

                        return;
                    }

                    Ingredients_MENU ingredient;

                    if (ingredientID.HasValue)
                    {
                        ingredient =
                            db.Ingredients_MENU.Find(
                                ingredientID.Value);

                        if (ingredient == null)
                        {
                            MessageBox.Show(
                                "Ингредиент не найден.");

                            return;
                        }

                        ingredient.Name = name;

                        ingredient.ExpirationDate =
                            ExpirationDatePicker.SelectedDate;
                    }
                    else
                    {
                        ingredient = new Ingredients_MENU
                        {
                            Name = name,
                            UnitID = (int)UnitComboBox.SelectedValue,
                            Quantity = initialQuantity,
                            ExpirationDate =
                                ExpirationDatePicker.SelectedDate
                        };

                        db.Ingredients_MENU.Add(ingredient);

                        db.SaveChanges();

                        if (initialQuantity > 0)
                        {
                            Income_MENU income = new Income_MENU
                            {
                                IngredientID = ingredient.ID,
                                Quantity = initialQuantity,
                                IncomeDate = DateTime.Now,
                                Comment = "Начальный остаток при создании ингредиента"
                            };

                            db.Income_MENU.Add(income);
                        }
                    }

                    db.SaveChanges();

                    transaction.Commit();
                }

                MessageBox.Show(
                    "Ингредиент успешно сохранён.",
                    "Сохранение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить ингредиент:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(
            object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    public class UnitComboItem
    {
        public int ID { get; set; }
        public string Name { get; set; }
    }
}
