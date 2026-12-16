
using System.Linq;
using System.Windows;
using RestaurantMenu;

namespace RestaurantMenu.Windows
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Заполните логин и пароль.",
                    "Авторизация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                using (user41_dbEntities db = new user41_dbEntities())
                {
                    Users_MENU user = db.Users_MENU
                        .FirstOrDefault(u =>
                            u.Login == login &&
                            u.Password == password);

                    if (user == null)
                    {
                        MessageBox.Show(
                            "Неверный логин или пароль.",
                            "Ошибка авторизации",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }

                    Roles_MENU role = db.Roles_MENU
                        .FirstOrDefault(r => r.ID == user.RoleID);

                    if (role == null)
                    {
                        MessageBox.Show(
                            "Для пользователя не назначена роль.",
                            "Ошибка",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }

                    string fullName = user.LastName + " " +
                                      user.FirstName + " " +
                                      user.Patronymic;

                    MainWindow mainWindow = new MainWindow(
                        user.ID,
                        fullName,
                        role.Name);

                    mainWindow.Show();
                    this.Close();
                }
            }
            catch (System.Exception ex)
            {
                MessageBox.Show(
                    "Ошибка подключения к базе данных:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
