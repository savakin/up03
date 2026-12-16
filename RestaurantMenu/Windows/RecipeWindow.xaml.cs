
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace RestaurantMenu.Windows
{
    public partial class RecipeWindow : Window
    {
        private int currentDishID;
        private string currentDishName;
        private string currentRole;

        private List<RecipeListItem> allRecipes;

        public RecipeWindow(
            int dishID,
            string dishName,
            string roleName)
        {
            InitializeComponent();

            currentDishID = dishID;
            currentDishName = dishName;
            currentRole = roleName;

            DishNameText.Text =
                "Блюдо: " + currentDishName;

            bool canEdit =
                currentRole == "Администратор" ||
                currentRole == "Повар";

            AddButton.Visibility = canEdit
                ? Visibility.Visible
                : Visibility.Collapsed;

            EditButton.Visibility = canEdit
                ? Visibility.Visible
                : Visibility.Collapsed;

            DeleteButton.Visibility = canEdit
                ? Visibility.Visible
                : Visibility.Collapsed;

            LoadRecipes();
        }

        // Загрузка рецептуры
        private void LoadRecipes()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    allRecipes =
                        (from r in db.Recipes_MENU
                         join i in db.Ingredients_MENU
                         on r.IngredientID equals i.ID
                         join u in db.Units_MENU
                         on i.UnitID equals u.ID
                         where r.DishID == currentDishID
                         orderby i.Name
                         select new RecipeListItem
                         {
                             ID = r.ID,
                             IngredientID = i.ID,
                             IngredientName = i.Name,
                             Quantity = r.Quantity,
                             UnitName = u.Name,
                             Stock = i.Quantity,
                             ExpirationDate = i.ExpirationDate
                         }).ToList();
                }

                RecipeDataGrid.ItemsSource = allRecipes;

                CountText.Text =
                    "Количество ингредиентов: " +
                    allRecipes.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить рецептуру:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Выбор строки
        private void RecipeDataGrid_SelectionChanged(
            object sender,
            System.Windows.Controls.SelectionChangedEventArgs e)
        {
            bool hasSelection =
                RecipeDataGrid.SelectedItem != null;

            EditButton.IsEnabled = hasSelection;
            DeleteButton.IsEnabled = hasSelection;
        }

        // Добавление ингредиента
        private void AddButton_Click(
            object sender, RoutedEventArgs e)
        {
            RecipeEditWindow window =
                new RecipeEditWindow(
                    currentDishID,
                    currentDishName);

            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadRecipes();
        }

        // Редактирование ингредиента
        private void EditButton_Click(
            object sender, RoutedEventArgs e)
        {
            RecipeListItem selected =
                RecipeDataGrid.SelectedItem
                as RecipeListItem;

            if (selected == null)
                return;

            RecipeEditWindow window =
                new RecipeEditWindow(
                    currentDishID,
                    currentDishName,
                    selected.ID);

            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadRecipes();
        }

        // Удаление ингредиента из рецептуры
        private void DeleteButton_Click(
            object sender, RoutedEventArgs e)
        {
            RecipeListItem selected =
                RecipeDataGrid.SelectedItem
                as RecipeListItem;

            if (selected == null)
                return;

            MessageBoxResult result = MessageBox.Show(
                "Удалить ингредиент «" +
                selected.IngredientName +
                "» из рецептуры блюда?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    Recipes_MENU recipe =
                        db.Recipes_MENU.Find(selected.ID);

                    if (recipe != null &&
                        recipe.DishID == currentDishID)
                    {
                        db.Recipes_MENU.Remove(recipe);
                        db.SaveChanges();
                    }
                }

                LoadRecipes();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось удалить ингредиент:\n" +
                    ex.Message,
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

    // Модель строки рецептуры
    public class RecipeListItem
    {
        public int ID { get; set; }
        public int IngredientID { get; set; }
        public string IngredientName { get; set; }
        public decimal Quantity { get; set; }
        public string UnitName { get; set; }
        public decimal Stock { get; set; }
        public DateTime? ExpirationDate { get; set; }
    }
}
