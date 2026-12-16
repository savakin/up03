
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace RestaurantMenu.Windows
{
    public partial class DishesWindow : Window
    {
        private string currentRole;
        private List<DishListItem> allDishes;

        public DishesWindow(string roleName)
        {
            InitializeComponent();

            currentRole = roleName;

            bool canEdit = currentRole == "Администратор" ||
                           currentRole == "Повар";

            AddButton.Visibility = canEdit
                ? Visibility.Visible
                : Visibility.Collapsed;

            EditButton.Visibility = canEdit
                ? Visibility.Visible
                : Visibility.Collapsed;

            BlockButton.Visibility = canEdit
                ? Visibility.Visible
                : Visibility.Collapsed;

            RecipeButton.Visibility = canEdit
    ? Visibility.Visible
    : Visibility.Collapsed;

            LoadDishes();
        }

        private void LoadDishes()
        {
            try
            {
                using (user41_dbEntities db = new user41_dbEntities())
                {
                    allDishes = db.Dishes_MENU
                        .OrderBy(d => d.Name)
                        .ToList()
                        .Select(d => new DishListItem
                        {
                            ID = d.ID,
                            Name = d.Name,
                            Description = d.Description,
                            Price = d.Price,
                            Status = d.Status,
                            StatusText = d.Status
                                ? "Доступно"
                                : "Заблокировано",
                            BlockReason = d.BlockReason
                        })
                        .ToList();
                }

                ApplySearch();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить список блюд:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ApplySearch()
        {
            if (allDishes == null)
                return;

            string search = SearchTextBox.Text.Trim()
                .ToLower();

            List<DishListItem> result = allDishes
                .Where(d => d.Name.ToLower().Contains(search))
                .ToList();

            DishesDataGrid.ItemsSource = result;
        }

        private void SearchTextBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            ApplySearch();
        }

        private void ResetSearchButton_Click(
            object sender, RoutedEventArgs e)
        {
            SearchTextBox.Clear();
        }

        private void DishesDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            DishListItem selected =
                DishesDataGrid.SelectedItem as DishListItem;

            bool hasSelection = selected != null;

            EditButton.IsEnabled = hasSelection;
            BlockButton.IsEnabled = hasSelection;
            RecipeButton.IsEnabled = hasSelection;
            if (hasSelection)
            {
                BlockButton.Content = selected.Status
                    ? "Блокировать"
                    : "Разблокировать";
            }
        }

        private void AddButton_Click(
            object sender, RoutedEventArgs e)
        {
            DishEditWindow window = new DishEditWindow();
            window.Owner = this;

            if (window.ShowDialog() == true)
            {
                LoadDishes();
            }
        }

        private void EditButton_Click(
            object sender, RoutedEventArgs e)
        {
            DishListItem selected =
                DishesDataGrid.SelectedItem as DishListItem;

            if (selected == null)
                return;

            DishEditWindow window =
                new DishEditWindow(selected.ID);

            window.Owner = this;

            if (window.ShowDialog() == true)
            {
                LoadDishes();
            }
        }

        private void BlockButton_Click(
            object sender, RoutedEventArgs e)
        {
            DishListItem selected =
                DishesDataGrid.SelectedItem as DishListItem;

            if (selected == null)
                return;

            if (selected.Status)
            {
                DishEditWindow window =
                    new DishEditWindow(selected.ID, true);

                window.Owner = this;
                if (window.ShowDialog() == true)
                    LoadDishes();

                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Разблокировать блюдо «" + selected.Name + "»?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (user41_dbEntities db = new user41_dbEntities())
                {
                    Dishes_MENU dish = db.Dishes_MENU.Find(selected.ID);
                    if (dish == null)
                        return;

                    dish.Status = true;
                    dish.BlockReason = null;
                    db.SaveChanges();
                }

                LoadDishes();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось разблокировать блюдо:\n" + ex.Message,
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

        private void RecipeButton_Click(
            object sender, RoutedEventArgs e)
        {
            DishListItem selected =
                DishesDataGrid.SelectedItem as DishListItem;

            if (selected == null)
                return;

            RecipeWindow window = new RecipeWindow(
                selected.ID,
                selected.Name,
                currentRole);

            window.Owner = this;
            window.ShowDialog();
        }
    }

    public class DishListItem
    {
        public int ID { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public bool Status { get; set; }
        public string StatusText { get; set; }
        public string BlockReason { get; set; }
    }
}
