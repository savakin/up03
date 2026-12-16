
using System;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace RestaurantMenu.Windows
{
    public partial class RecipeEditWindow : Window
    {
        private int dishID;
        private int? recipeID;

        public RecipeEditWindow(
            int dishID,
            string dishName)
        {
            InitializeComponent();

            this.dishID = dishID;

            WindowTitleText.Text =
                "Добавление ингредиента";

            DishNameText.Text =
                "Блюдо: " + dishName;

            LoadIngredients();
        }

        public RecipeEditWindow(
            int dishID,
            string dishName,
            int recipeID)
        {
            InitializeComponent();

            this.dishID = dishID;
            this.recipeID = recipeID;

            WindowTitleText.Text =
                "Редактирование рецептуры";

            DishNameText.Text =
                "Блюдо: " + dishName;

            LoadIngredients();
            LoadRecipe();
        }

        // Загрузка ингредиентов
        private void LoadIngredients()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    var ingredients =
                        (from i in db.Ingredients_MENU
                         join u in db.Units_MENU
                         on i.UnitID equals u.ID
                         orderby i.Name
                         select new RecipeIngredientComboItem
                         {
                             ID = i.ID,
                             Name = i.Name,
                             UnitName = u.Name
                         }).ToList();

                    IngredientComboBox.ItemsSource =
                        ingredients;

                    if (ingredients.Count > 0)
                    {
                        IngredientComboBox.SelectedIndex = 0;
                    }
                    else
                    {
                        MessageBox.Show(
                            "Сначала добавьте ингредиенты в справочник.");

                        IngredientComboBox.IsEnabled = false;
                        SaveButtonState(false);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки ингредиентов:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                SaveButtonState(false);
            }
        }

        // Загрузка существующей строки рецептуры
        private void LoadRecipe()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    Recipes_MENU recipe =
                        db.Recipes_MENU.Find(recipeID.Value);

                    if (recipe == null ||
                        recipe.DishID != dishID)
                    {
                        MessageBox.Show(
                            "Строка рецептуры не найдена.");

                        SaveButtonState(false);
                        return;
                    }

                    IngredientComboBox.SelectedValue =
                        recipe.IngredientID;

                    QuantityTextBox.Text =
                        recipe.Quantity.ToString(
                            CultureInfo.CurrentCulture);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки рецептуры:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                SaveButtonState(false);
            }
        }

        // Управление кнопкой сохранения
        private void SaveButtonState(bool enabled)
        {
            SaveButton.IsEnabled = enabled;
        }

        // Сохранение рецептуры
        private void SaveButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (IngredientComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите ингредиент.");
                return;
            }

            decimal quantity;

            string input =
                QuantityTextBox.Text.Trim();

            bool validQuantity =
                decimal.TryParse(
                    input,
                    NumberStyles.Number,
                    CultureInfo.CurrentCulture,
                    out quantity)
                ||
                decimal.TryParse(
                    input.Replace(',', '.'),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out quantity);

            if (!validQuantity ||
                quantity <= 0 ||
                quantity > 9999999.999m ||
                decimal.Round(quantity, 3) != quantity)
            {
                MessageBox.Show(
                    "Введите корректное количество больше нуля.\n" +
                    "Допускается не более трёх знаков после запятой.");

                QuantityTextBox.Focus();
                return;
            }

            int ingredientID =
                (int)IngredientComboBox.SelectedValue;

            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    // Проверка наличия ингредиента в рецептуре
                    bool duplicate =
                        db.Recipes_MENU.Any(r =>
                            r.DishID == dishID &&
                            r.IngredientID == ingredientID &&
                            (!recipeID.HasValue ||
                             r.ID != recipeID.Value));

                    if (duplicate)
                    {
                        MessageBox.Show(
                            "Этот ингредиент уже добавлен в рецептуру.");

                        return;
                    }

                    Recipes_MENU recipe;

                    if (recipeID.HasValue)
                    {
                        recipe =
                            db.Recipes_MENU.Find(recipeID.Value);

                        if (recipe == null ||
                            recipe.DishID != dishID)
                        {
                            MessageBox.Show(
                                "Строка рецептуры не найдена.");

                            return;
                        }
                    }
                    else
                    {
                        recipe = new Recipes_MENU();

                        recipe.DishID = dishID;

                        db.Recipes_MENU.Add(recipe);
                    }

                    recipe.IngredientID = ingredientID;
                    recipe.Quantity = quantity;

                    db.SaveChanges();
                }

                MessageBox.Show(
                    "Рецептура успешно сохранена.",
                    "Сохранение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить рецептуру:\n" +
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

    // Элемент списка ингредиентов
    public class RecipeIngredientComboItem
    {
        public int ID { get; set; }
        public string Name { get; set; }
        public string UnitName { get; set; }

        public string DisplayName
        {
            get
            {
                return Name + " (" + UnitName + ")";
            }
        }
    }
}
