using RestaurantMenu.Windows;
using System.Windows;
using System.Windows.Controls;

namespace RestaurantMenu
{
    public partial class MainWindow : Window
    {
        private readonly int currentUserID;
        private readonly string currentRole;

        public MainWindow(int userID, string fullName, string roleName)
        {
            InitializeComponent();
            currentUserID = userID;
            currentRole = roleName;

            UserNameText.Text = fullName;
            RoleText.Text = roleName;
            ConfigureAccess();
        }

        private void ConfigureAccess()
        {
            bool isAdmin = currentRole == "Администратор";
            bool canManageStock = isAdmin || currentRole == "Повар";

            UsersButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            IngredientsButton.Visibility = canManageStock ? Visibility.Visible : Visibility.Collapsed;
            IncomeButton.Visibility = canManageStock ? Visibility.Visible : Visibility.Collapsed;
            ExpenseButton.Visibility = canManageStock ? Visibility.Visible : Visibility.Collapsed;
            ReportsButton.Visibility = canManageStock ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SectionButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button == null)
                return;

            string section = button.Tag as string;
            Window window = null;

            switch (section)
            {
                case "Пользователи":
                    window = new UsersWindow(currentRole);
                    break;
                case "Блюда":
                    window = new DishesWindow(currentRole);
                    break;
                case "Ингредиенты":
                    window = new IngredientsWindow(currentRole);
                    break;
                case "Поступление":
                    window = new MovementWindow(currentRole, true);
                    break;
                case "Расход":
                    window = new MovementWindow(currentRole, false);
                    break;
                case "Заказы":
                    window = new OrdersWindow(currentUserID, currentRole);
                    break;
                case "Отчёты":
                    window = new ReportsWindow(currentRole);
                    break;
                default:
                    MessageBox.Show("Неизвестный раздел.");
                    return;
            }

            window.Owner = this;
            window.ShowDialog();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}
