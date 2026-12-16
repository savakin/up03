using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace RestaurantMenu.Windows
{
    public partial class MovementWindow : Window
    {
        private readonly bool isIncome;
        private List<MovementListItem> allMovements;

        public MovementWindow(string roleName, bool isIncome)
        {
            InitializeComponent();

            this.isIncome = isIncome;

            if (roleName != "Администратор" && roleName != "Повар")
            {
                MessageBox.Show("Доступ к складским операциям разрешён только администратору и повару.");
                Close();
                return;
            }

            string operation = isIncome ? "Поступление" : "Расход";
            Title = operation + " ингредиентов";
            WindowTitleText.Text = operation + " ингредиентов";
            AddButton.Content = isIncome ? "Добавить поступление" : "Добавить расход";
            MovementsDataGrid.Columns[4].Header = isIncome ? "Комментарий" : "Причина расхода";

            LoadMovements();
        }

        private void LoadMovements()
        {
            try
            {
                using (user41_dbEntities db = new user41_dbEntities())
                {
                    if (isIncome)
                    {
                        allMovements =
                            (from item in db.Income_MENU
                             join ingredient in db.Ingredients_MENU
                                 on item.IngredientID equals ingredient.ID
                             join unit in db.Units_MENU
                                 on ingredient.UnitID equals unit.ID
                             orderby item.IncomeDate descending
                             select new MovementListItem
                             {
                                 ID = item.ID,
                                 IngredientName = ingredient.Name,
                                 Quantity = item.Quantity,
                                 UnitName = unit.Name,
                                 MovementDate = item.IncomeDate,
                                 Note = item.Comment
                             }).ToList();
                    }
                    else
                    {
                        allMovements =
                            (from item in db.Expense_MENU
                             join ingredient in db.Ingredients_MENU
                                 on item.IngredientID equals ingredient.ID
                             join unit in db.Units_MENU
                                 on ingredient.UnitID equals unit.ID
                             orderby item.ExpenseDate descending
                             select new MovementListItem
                             {
                                 ID = item.ID,
                                 IngredientName = ingredient.Name,
                                 Quantity = item.Quantity,
                                 UnitName = unit.Name,
                                 MovementDate = item.ExpenseDate,
                                 Note = item.Reason
                             }).ToList();
                    }
                }

                ApplySearch();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить операции:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplySearch()
        {
            if (allMovements == null)
                return;

            string search = SearchTextBox.Text.Trim();

            List<MovementListItem> result = allMovements
                .Where(x => x.IngredientName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            (!string.IsNullOrEmpty(x.Note) &&
                             x.Note.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
                .ToList();

            MovementsDataGrid.ItemsSource = result;
            CountText.Text = "Количество операций: " + result.Count;
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplySearch();
        }

        private void ResetSearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Clear();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            MovementAddWindow window = new MovementAddWindow(isIncome);
            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadMovements();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    public class MovementListItem
    {
        public int ID { get; set; }
        public string IngredientName { get; set; }
        public decimal Quantity { get; set; }
        public string UnitName { get; set; }
        public DateTime MovementDate { get; set; }
        public string Note { get; set; }
    }
}
