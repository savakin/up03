
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace RestaurantMenu.Windows
{
    public partial class IngredientsWindow : Window
    {
        private List<IngredientListItem> allIngredients;

        public IngredientsWindow(string roleName)
        {
            InitializeComponent();

            bool canEdit = roleName == "Администратор" ||
                           roleName == "Повар";

            AddButton.Visibility = canEdit
                ? Visibility.Visible
                : Visibility.Collapsed;

            EditButton.Visibility = canEdit
                ? Visibility.Visible
                : Visibility.Collapsed;

            WriteOffButton.Visibility = canEdit
                ? Visibility.Visible
                : Visibility.Collapsed;

            LoadIngredients();
        }

        private void LoadIngredients()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    var data =
                        (from i in db.Ingredients_MENU
                         join u in db.Units_MENU
                         on i.UnitID equals u.ID
                         orderby i.Name
                         select new
                         {
                             i.ID,
                             i.Name,
                             i.Quantity,
                             i.ExpirationDate,
                             UnitName = u.Name
                         }).ToList();

                    allIngredients = data.Select(i =>
                    {
                        string status;

                        if (i.ExpirationDate.HasValue &&
                            i.ExpirationDate.Value.Date <
                            DateTime.Today)
                        {
                            status = "Просрочен";
                        }
                        else if (i.Quantity == 0)
                        {
                            status = "Нет остатка";
                        }
                        else if (i.ExpirationDate.HasValue &&
                                 i.ExpirationDate.Value.Date <=
                                 DateTime.Today.AddDays(7))
                        {
                            status = "Скоро истекает";
                        }
                        else
                        {
                            status = "В наличии";
                        }

                        return new IngredientListItem
                        {
                            ID = i.ID,
                            Name = i.Name,
                            Quantity = i.Quantity,
                            ExpirationDate = i.ExpirationDate,
                            UnitName = i.UnitName,
                            StatusText = status
                        };
                    }).ToList();
                }

                ApplySearch();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить ингредиенты:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ApplySearch()
        {
            if (allIngredients == null)
                return;

            string search = SearchTextBox.Text.Trim()
                .ToLower();

            List<IngredientListItem> result =
                allIngredients
                .Where(i => i.Name.ToLower().Contains(search))
                .ToList();

            IngredientsDataGrid.ItemsSource = result;

            CountText.Text = "Количество ингредиентов: " +
                             result.Count;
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

        private void IngredientsDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            EditButton.IsEnabled =
                IngredientsDataGrid.SelectedItem != null;
        }

        private void AddButton_Click(
            object sender, RoutedEventArgs e)
        {
            IngredientEditWindow window =
                new IngredientEditWindow();

            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadIngredients();
        }

        private void EditButton_Click(
            object sender, RoutedEventArgs e)
        {
            IngredientListItem selected =
                IngredientsDataGrid.SelectedItem
                as IngredientListItem;

            if (selected == null)
                return;

            IngredientEditWindow window =
                new IngredientEditWindow(selected.ID);

            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadIngredients();
        }

        private void WriteOffButton_Click(
            object sender, RoutedEventArgs e)
        {
            List<IngredientListItem> expired =
                allIngredients
                .Where(i =>
                    i.ExpirationDate.HasValue &&
                    i.ExpirationDate.Value.Date < DateTime.Today &&
                    i.Quantity > 0)
                .ToList();

            if (expired.Count == 0)
            {
                MessageBox.Show(
                    "Просроченных ингредиентов с остатком нет.",
                    "Списание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            string message =
                "Будут списаны следующие ингредиенты:\n\n";

            foreach (IngredientListItem item in expired)
            {
                message += item.Name + " — " +
                           item.Quantity.ToString("0.###") +
                           " " + item.UnitName + "\n";
            }

            message += "\nПродолжить списание?";

            MessageBoxResult result = MessageBox.Show(
                message,
                "Подтверждение списания",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                using (var transaction =
                       db.Database.BeginTransaction())
                {

                    List<Ingredients_MENU> items =
                        db.Ingredients_MENU
                        .Where(i =>
                            i.ExpirationDate.HasValue &&
                            i.ExpirationDate.Value < DateTime.Today &&
                            i.Quantity > 0)
                        .ToList();


                    foreach (Ingredients_MENU item in items)
                    {
                        decimal quantity = item.Quantity;

                        Expense_MENU expense = new Expense_MENU
                        {
                            IngredientID = item.ID,
                            Quantity = quantity,
                            ExpenseDate = DateTime.Now,
                            Reason = "Автоматическое списание просроченного ингредиента"
                        };

                        db.Expense_MENU.Add(expense);

                        item.Quantity = 0;
                    }

                    db.SaveChanges();
                    transaction.Commit();
                }

                MessageBox.Show(
                    "Просроченные ингредиенты успешно списаны.",
                    "Списание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadIngredients();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка при списании ингредиентов:\n" +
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

    public class IngredientListItem
    {
        public int ID { get; set; }
        public string Name { get; set; }
        public string UnitName { get; set; }
        public decimal Quantity { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public string StatusText { get; set; }
    }
}
