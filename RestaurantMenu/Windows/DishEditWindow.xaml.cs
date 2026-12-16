
using System;
using System.Globalization;
using System.Windows;

namespace RestaurantMenu.Windows
{
    public partial class DishEditWindow : Window
    {
        private int? dishID;

        public DishEditWindow()
        {
            InitializeComponent();

            dishID = null;
            WindowTitleText.Text = "Добавление блюда";
            Title = "Добавление блюда";
        }

        public DishEditWindow(int id)
            : this(id, false)
        {
        }

        public DishEditWindow(int id, bool blockOnly)
        {
            InitializeComponent();

            dishID = id;

            WindowTitleText.Text = blockOnly
                ? "Блокировка блюда"
                : "Редактирование блюда";
            Title = WindowTitleText.Text;

            LoadDish();

            if (blockOnly)
            {
                NameTextBox.IsEnabled = false;
                DescriptionTextBox.IsEnabled = false;
                PriceTextBox.IsEnabled = false;
                StatusCheckBox.IsChecked = false;
                BlockReasonTextBox.Clear();
            }
        }

        private void LoadDish()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    Dishes_MENU dish =
                        db.Dishes_MENU.Find(dishID.Value);

                    if (dish == null)
                    {
                        MessageBox.Show(
                            "Блюдо не найдено.",
                            "Ошибка",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        DialogResult = false;
                        Close();
                        return;
                    }

                    NameTextBox.Text = dish.Name;
                    DescriptionTextBox.Text = dish.Description;
                    PriceTextBox.Text = dish.Price.ToString(
                        CultureInfo.CurrentCulture);

                    StatusCheckBox.IsChecked = dish.Status;
                    BlockReasonTextBox.Text = dish.BlockReason;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки блюда:\n" + ex.Message,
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
            string description =
                DescriptionTextBox.Text.Trim();

            string priceText = PriceTextBox.Text.Trim();

            bool status = StatusCheckBox.IsChecked == true;

            string blockReason =
                BlockReasonTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(
                    "Введите название блюда.");

                NameTextBox.Focus();
                return;
            }

            if (!decimal.TryParse(
                priceText,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out decimal price) || price < 0)
            {
                MessageBox.Show(
                    "Введите корректную цену.");

                PriceTextBox.Focus();
                return;
            }

            if (name.Length > 100)
            {
                MessageBox.Show(
                    "Название не должно превышать 100 символов.");
                return;
            }

            if (description.Length > 500)
            {
                MessageBox.Show(
                    "Описание не должно превышать 500 символов.");
                return;
            }

            if (blockReason.Length > 300)
            {
                MessageBox.Show(
                    "Причина блокировки не должна превышать 300 символов.");
                return;
            }

            if (!status &&
                string.IsNullOrWhiteSpace(blockReason))
            {
                MessageBox.Show(
                    "Укажите причину блокировки блюда.");

                BlockReasonTextBox.Focus();
                return;
            }

            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    Dishes_MENU dish;

                    if (dishID.HasValue)
                    {
                        dish = db.Dishes_MENU.Find(dishID.Value);

                        if (dish == null)
                        {
                            MessageBox.Show(
                                "Блюдо не найдено.");

                            return;
                        }
                    }
                    else
                    {
                        dish = new Dishes_MENU();
                        db.Dishes_MENU.Add(dish);
                    }

                    dish.Name = name;
                    dish.Description =
                        string.IsNullOrWhiteSpace(description)
                        ? null
                        : description;

                    dish.Price = price;
                    dish.Status = status;

                    dish.BlockReason = status
                        ? null
                        : blockReason;

                    db.SaveChanges();
                }

                MessageBox.Show(
                    "Блюдо успешно сохранено.",
                    "Сохранение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить блюдо:\n" + ex.Message,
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
}
