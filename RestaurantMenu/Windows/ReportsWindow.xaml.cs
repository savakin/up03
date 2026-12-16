
using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Windows;
using Microsoft.Win32;

namespace RestaurantMenu.Windows
{
    public partial class ReportsWindow : Window
    {
        private DataTable currentTable;

        private string currentReportTitle;
        private string currentReportSubtitle;

        public ReportsWindow(string roleName)
        {
            InitializeComponent();

            // Проверка доступа
            if (roleName != "Администратор" &&
                roleName != "Повар")
            {
                MessageBox.Show(
                    "Доступ к отчётам разрешён только администратору и повару.");

                Close();
                return;
            }

            // Период по умолчанию — последний месяц
            StartDatePicker.SelectedDate =
                DateTime.Today.AddMonths(-1);

            EndDatePicker.SelectedDate =
                DateTime.Today;

            LoadDishes();

            ReportTypeComboBox.SelectedIndex = 0;

            UpdateFilterVisibility();
        }

        // =============================================
        // ЗАГРУЗКА СПИСКА БЛЮД
        // =============================================

        private void LoadDishes()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    var dishes = db.Dishes_MENU
                        .OrderBy(d => d.Name)
                        .ToList()
                        .Select(d => new DishReportComboItem
                        {
                            ID = d.ID,
                            Name = d.Name
                        })
                        .ToList();

                    DishComboBox.ItemsSource = dishes;

                    if (dishes.Count > 0)
                    {
                        DishComboBox.SelectedIndex = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить список блюд:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }


        private void ReportTypeComboBox_SelectionChanged(
            object sender,
            System.Windows.Controls.SelectionChangedEventArgs e)
        {
            UpdateFilterVisibility();
        }

        private void UpdateFilterVisibility()
        {
            if (DateFilterPanel == null ||
                DishFilterPanel == null)
            {
                return;
            }

            int index = ReportTypeComboBox.SelectedIndex;

            DateFilterPanel.Visibility =
                index == 2 || index == 3
                ? Visibility.Visible
                : Visibility.Collapsed;

            DishFilterPanel.Visibility =
                index == 1
                ? Visibility.Visible
                : Visibility.Collapsed;

            currentTable = null;

            ReportDataGrid.ItemsSource = null;

            ReportSummaryText.Text = "";

            CountText.Text = "Отчёт не сформирован";

            ExportCsvButton.IsEnabled = false;
        }


        private void GenerateButton_Click(
            object sender, RoutedEventArgs e)
        {
            GenerateReport();
        }

        private void GenerateReport()
        {
            try
            {
                switch (ReportTypeComboBox.SelectedIndex)
                {
                    case 0:
                        GenerateStockReport();
                        break;

                    case 1:
                        GenerateDishReport();
                        break;

                    case 2:
                        GenerateIncomeReport();
                        break;

                    case 3:
                        GenerateExpenseReport();
                        break;
                    case 4:
                        GenerateMenuReport();
                        break;

                    default:
                        MessageBox.Show(
                            "Выберите тип отчёта.");
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сформировать отчёт:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }


        private void GenerateMenuReport()
        {
            using (user41_dbEntities db = new user41_dbEntities())
            {
                var dishes = db.Dishes_MENU
                    .Where(d => d.Status)
                    .OrderBy(d => d.Name)
                    .ToList();

                DataTable table = CreateTable(
                    "Название блюда",
                    "Описание",
                    "Цена, руб.");

                foreach (Dishes_MENU dish in dishes)
                {
                    table.Rows.Add(
                        dish.Name,
                        dish.Description ?? "",
                        dish.Price.ToString("N2"));
                }

                currentReportTitle = "Меню ресторана";

                currentReportSubtitle =
                    "Актуальное меню ресторана\n" +
                    "Дата формирования: " +
                    DateTime.Now.ToString("dd.MM.yyyy HH:mm");

                SetReport(table);
            }
        }


        private DataTable CreateTable(params string[] columns)
        {
            DataTable table = new DataTable();

            foreach (string column in columns)
            {
                table.Columns.Add(column, typeof(string));
            }

            return table;
        }


        private void GenerateStockReport()
        {
            using (user41_dbEntities db =
                   new user41_dbEntities())
            {
                var ingredients =
                    (from i in db.Ingredients_MENU
                     join u in db.Units_MENU
                     on i.UnitID equals u.ID
                     orderby i.Name
                     select new
                     {
                         i.Name,
                         i.Quantity,
                         i.ExpirationDate,
                         UnitName = u.Name
                     }).ToList();

                DataTable table = CreateTable(
                    "Ингредиент",
                    "Остаток",
                    "Единица измерения",
                    "Срок годности",
                    "Состояние");

                foreach (var item in ingredients)
                {
                    string status;

                    if (item.ExpirationDate.HasValue &&
                        item.ExpirationDate.Value.Date <
                        DateTime.Today)
                    {
                        status = "Просрочен";
                    }
                    else if (item.Quantity == 0)
                    {
                        status = "Нет остатка";
                    }
                    else if (item.ExpirationDate.HasValue &&
                             item.ExpirationDate.Value.Date <=
                             DateTime.Today.AddDays(7))
                    {
                        status = "Скоро истекает";
                    }
                    else
                    {
                        status = "В наличии";
                    }

                    table.Rows.Add(
                        item.Name,
                        item.Quantity.ToString("0.###"),
                        item.UnitName,
                        item.ExpirationDate.HasValue
                            ? item.ExpirationDate.Value.ToString("dd.MM.yyyy")
                            : "Не указан",
                        status);
                }

                currentReportTitle =
                    "Остатки ингредиентов";

                currentReportSubtitle =
                    "Дата формирования: " +
                    DateTime.Now.ToString("dd.MM.yyyy HH:mm");

                SetReport(table);
            }
        }


        private void GenerateDishReport()
        {
            if (DishComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Выберите блюдо.");

                return;
            }

            int dishID = (int)DishComboBox.SelectedValue;

            using (user41_dbEntities db =
                   new user41_dbEntities())
            {
                Dishes_MENU dish =
                    db.Dishes_MENU.Find(dishID);

                if (dish == null)
                {
                    MessageBox.Show(
                        "Блюдо не найдено.");

                    return;
                }

                var recipes =
                    (from r in db.Recipes_MENU
                     join i in db.Ingredients_MENU
                     on r.IngredientID equals i.ID
                     join u in db.Units_MENU
                     on i.UnitID equals u.ID
                     where r.DishID == dishID
                     orderby i.Name
                     select new
                     {
                         IngredientName = i.Name,
                         RecipeQuantity = r.Quantity,
                         UnitName = u.Name,
                         StockQuantity = i.Quantity,
                         ExpirationDate = i.ExpirationDate
                     }).ToList();

                DataTable table = CreateTable(
                    "Ингредиент",
                    "Количество на порцию",
                    "Единица измерения",
                    "Остаток на складе",
                    "Срок годности");

                foreach (var item in recipes)
                {
                    table.Rows.Add(
                        item.IngredientName,
                        item.RecipeQuantity.ToString("0.###"),
                        item.UnitName,
                        item.StockQuantity.ToString("0.###"),
                        item.ExpirationDate.HasValue
                            ? item.ExpirationDate.Value.ToString("dd.MM.yyyy")
                            : "Не указан");
                }

                currentReportTitle =
                    "Информация о блюде: " + dish.Name;

                currentReportSubtitle =
                    "Цена: " + dish.Price.ToString("N2") +
                    " руб.\n" +
                    "Описание: " +
                    (string.IsNullOrWhiteSpace(dish.Description)
                        ? "Не указано"
                        : dish.Description) +
                    "\nСтатус: " +
                    (dish.Status ? "Доступно" : "Заблокировано") +
                    (dish.Status
                        ? ""
                        : "\nПричина блокировки: " +
                          dish.BlockReason) +
                    "\nДата формирования: " +
                    DateTime.Now.ToString("dd.MM.yyyy HH:mm");

                if (recipes.Count == 0)
                {
                    currentReportSubtitle +=
                        "\nРецептура не заполнена.";
                }

                SetReport(table);
            }
        }


        private bool TryGetDateRange(
            out DateTime startDate,
            out DateTime endDate)
        {
            startDate = DateTime.MinValue;
            endDate = DateTime.MinValue;

            if (!StartDatePicker.SelectedDate.HasValue ||
                !EndDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show(
                    "Укажите начальную и конечную даты.");

                return false;
            }

            startDate =
                StartDatePicker.SelectedDate.Value.Date;

            endDate =
                EndDatePicker.SelectedDate.Value.Date;

            if (startDate > endDate)
            {
                MessageBox.Show(
                    "Начальная дата не может быть позже конечной.");

                return false;
            }

            return true;
        }


        private void GenerateIncomeReport()
        {
            DateTime startDate;
            DateTime endDate;

            if (!TryGetDateRange(
                out startDate, out endDate))
            {
                return;
            }

            DateTime endExclusive = endDate.AddDays(1);

            using (user41_dbEntities db =
                   new user41_dbEntities())
            {
                var income =
                    (from inc in db.Income_MENU
                     join i in db.Ingredients_MENU
                     on inc.IngredientID equals i.ID
                     join u in db.Units_MENU
                     on i.UnitID equals u.ID
                     where inc.IncomeDate >= startDate &&
                           inc.IncomeDate < endExclusive
                     orderby inc.IncomeDate descending
                     select new
                     {
                         IngredientName = i.Name,
                         inc.Quantity,
                         UnitName = u.Name,
                         inc.IncomeDate,
                         inc.Comment
                     }).ToList();

                DataTable table = CreateTable(
                    "Дата и время",
                    "Ингредиент",
                    "Количество",
                    "Единица измерения",
                    "Комментарий");

                foreach (var item in income)
                {
                    table.Rows.Add(
                        item.IncomeDate.ToString("dd.MM.yyyy HH:mm"),
                        item.IngredientName,
                        item.Quantity.ToString("0.###"),
                        item.UnitName,
                        item.Comment ?? "");
                }

                currentReportTitle =
                    "Приход ингредиентов";

                currentReportSubtitle =
                    "Период: " +
                    startDate.ToString("dd.MM.yyyy") +
                    " — " +
                    endDate.ToString("dd.MM.yyyy") +
                    "\nДата формирования: " +
                    DateTime.Now.ToString("dd.MM.yyyy HH:mm");

                SetReport(table);
            }
        }


        private void GenerateExpenseReport()
        {
            DateTime startDate;
            DateTime endDate;

            if (!TryGetDateRange(
                out startDate, out endDate))
            {
                return;
            }

            DateTime endExclusive = endDate.AddDays(1);

            using (user41_dbEntities db =
                   new user41_dbEntities())
            {
                var expenses =
                    (from e in db.Expense_MENU
                     join i in db.Ingredients_MENU
                     on e.IngredientID equals i.ID
                     join u in db.Units_MENU
                     on i.UnitID equals u.ID
                     where e.ExpenseDate >= startDate &&
                           e.ExpenseDate < endExclusive
                     orderby e.ExpenseDate descending
                     select new
                     {
                         IngredientName = i.Name,
                         e.Quantity,
                         UnitName = u.Name,
                         e.ExpenseDate,
                         e.Reason
                     }).ToList();

                DataTable table = CreateTable(
                    "Дата и время",
                    "Ингредиент",
                    "Количество",
                    "Единица измерения",
                    "Причина расхода");

                foreach (var item in expenses)
                {
                    table.Rows.Add(
                        item.ExpenseDate.ToString("dd.MM.yyyy HH:mm"),
                        item.IngredientName,
                        item.Quantity.ToString("0.###"),
                        item.UnitName,
                        item.Reason ?? "");
                }

                currentReportTitle =
                    "Расход ингредиентов";

                currentReportSubtitle =
                    "Период: " +
                    startDate.ToString("dd.MM.yyyy") +
                    " — " +
                    endDate.ToString("dd.MM.yyyy") +
                    "\nДата формирования: " +
                    DateTime.Now.ToString("dd.MM.yyyy HH:mm");

                SetReport(table);
            }
        }


        private void SetReport(DataTable table)
        {
            currentTable = table;

            ReportDataGrid.ItemsSource =
                currentTable.DefaultView;

            ReportSummaryText.Text =
                currentReportTitle + "\n" +
                currentReportSubtitle;

            CountText.Text =
                "Количество записей: " +
                table.Rows.Count;

            ExportCsvButton.IsEnabled = true;
        }


        private void ExportCsvButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (currentTable == null)
            {
                MessageBox.Show(
                    "Сначала сформируйте отчёт.");

                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Title = "Сохранение отчёта",
                Filter = "CSV-файлы (*.csv)|*.csv",
                DefaultExt = ".csv",
                AddExtension = true,
                FileName =
                    CreateSafeFileName(currentReportTitle) +
                    "_" +
                    DateTime.Now.ToString("yyyyMMdd_HHmm")
            };

            if (saveDialog.ShowDialog() != true)
                return;

            try
            {
                StringBuilder csv = new StringBuilder();

                // Две информационные строки. Количество полей
                // совпадает с количеством столбцов таблицы.
                string[] metadata = new string[currentTable.Columns.Count];
                if (metadata.Length > 0)
                    metadata[0] = "Отчёт: " + currentReportTitle;
                if (metadata.Length > 1)
                    metadata[1] = "Параметры: " + (currentReportSubtitle ?? "");

                csv.AppendLine(string.Join(";", metadata.Select(EscapeCsv)));
                csv.AppendLine(string.Join(";", metadata.Select(x => EscapeCsv(""))));

                string[] headers = currentTable.Columns
                    .Cast<DataColumn>()
                    .Select(c => EscapeCsv(c.ColumnName))
                    .ToArray();

                csv.AppendLine(string.Join(";", headers));

                foreach (DataRow row in currentTable.Rows)
                {
                    string[] values = row.ItemArray
                        .Select(value =>
                            EscapeCsv(
                                value == null ||
                                value == DBNull.Value
                                    ? ""
                                    : Convert.ToString(
                                        value,
                                        CultureInfo.CurrentCulture)))
                        .ToArray();

                    csv.AppendLine(
                        string.Join(";", values));
                }

                File.WriteAllText(
                    saveDialog.FileName,
                    csv.ToString(),
                    new UTF8Encoding(true));

                MessageBox.Show(
                    "Отчёт успешно сохранён:\n\n" +
                    saveDialog.FileName,
                    "Экспорт завершён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось экспортировать отчёт:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private string EscapeCsv(string value)
        {
            if (value == null)
                value = "";

            value = value.Replace("\"", "\"\"");

            return "\"" + value + "\"";
        }

        private string CreateSafeFileName(string name)
        {
            foreach (char invalidChar in
                     System.IO.Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalidChar, '_');
            }

            return name.Trim();
        }


        private void CloseButton_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    public class DishReportComboItem
    {
        public int ID { get; set; }
        public string Name { get; set; }
    }
}
