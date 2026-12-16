
using System;
using System.Linq;
using System.Windows;

namespace RestaurantMenu.Windows
{
    public partial class UserEditWindow : Window
    {
        private int? userID;

        // Добавление пользователя
        public UserEditWindow()
        {
            InitializeComponent();

            WindowTitleText.Text = "Добавление пользователя";
            Title = "Добавление пользователя";

            PasswordLabel.Text = "Пароль";
            PasswordHintText.Text =
                "Введите пароль для новой учётной записи.";

            LoadRoles();
        }

        // Редактирование пользователя
        public UserEditWindow(int id)
        {
            InitializeComponent();

            userID = id;

            WindowTitleText.Text = "Редактирование пользователя";
            Title = "Редактирование пользователя";

            PasswordLabel.Text = "Новый пароль (необязательно)";

            PasswordHintText.Text =
                "Оставьте поле пустым, чтобы сохранить текущий пароль.";

            LoadRoles();
            LoadUser();
        }

        // Загрузка списка ролей
        private void LoadRoles()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    var roles = db.Roles_MENU
                        .OrderBy(r => r.ID)
                        .Select(r => new RoleComboItem
                        {
                            ID = r.ID,
                            Name = r.Name
                        })
                        .ToList();

                    RoleComboBox.ItemsSource = roles;

                    if (roles.Count > 0)
                        RoleComboBox.SelectedIndex = 0;
                    else
                    {
                        MessageBox.Show(
                            "В базе данных отсутствуют роли.");

                        Close();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить роли:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Close();
            }
        }

        // Загрузка данных пользователя
        private void LoadUser()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    Users_MENU user =
                        db.Users_MENU.Find(userID.Value);

                    if (user == null)
                    {
                        MessageBox.Show(
                            "Пользователь не найден.");

                        DialogResult = false;
                        Close();
                        return;
                    }

                    LastNameTextBox.Text = user.LastName;
                    FirstNameTextBox.Text = user.FirstName;
                    PatronymicTextBox.Text = user.Patronymic;
                    LoginTextBox.Text = user.Login;

                    RoleComboBox.SelectedValue = user.RoleID;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки пользователя:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                DialogResult = false;
                Close();
            }
        }

        // Сохранение пользователя
        private void SaveButton_Click(
            object sender, RoutedEventArgs e)
        {
            string lastName = LastNameTextBox.Text.Trim();
            string firstName = FirstNameTextBox.Text.Trim();
            string patronymic = PatronymicTextBox.Text.Trim();
            string login = LoginTextBox.Text.Trim();

            // Пароль не обрезаем, чтобы не изменять его символы
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(lastName))
            {
                MessageBox.Show("Введите фамилию.");
                LastNameTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(firstName))
            {
                MessageBox.Show("Введите имя.");
                FirstNameTextBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(login))
            {
                MessageBox.Show("Введите логин.");
                LoginTextBox.Focus();
                return;
            }

            if (!userID.HasValue &&
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Введите пароль для нового пользователя.");

                PasswordBox.Focus();
                return;
            }

            if (lastName.Length > 50 ||
                firstName.Length > 50 ||
                patronymic.Length > 50 ||
                login.Length > 50 ||
                password.Length > 255)
            {
                MessageBox.Show(
                    "Проверьте длину введённых данных.\n\n" +
                    "Фамилия, имя, отчество и логин — до 50 символов.\n" +
                    "Пароль — до 255 символов.");

                return;
            }

            if (RoleComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите роль.");
                return;
            }

            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    // Проверка уникальности логина
                    bool duplicate = db.Users_MENU.Any(u =>
                        u.Login == login &&
                        (!userID.HasValue ||
                         u.ID != userID.Value));

                    if (duplicate)
                    {
                        MessageBox.Show(
                            "Пользователь с таким логином уже существует.");

                        LoginTextBox.Focus();
                        return;
                    }

                    Users_MENU user;

                    if (userID.HasValue)
                    {
                        user = db.Users_MENU.Find(userID.Value);

                        if (user == null)
                        {
                            MessageBox.Show(
                                "Пользователь не найден.");

                            return;
                        }
                    }
                    else
                    {
                        user = new Users_MENU();

                        db.Users_MENU.Add(user);
                    }

                    user.LastName = lastName;
                    user.FirstName = firstName;

                    user.Patronymic =
                        string.IsNullOrWhiteSpace(patronymic)
                        ? null
                        : patronymic;

                    user.Login = login;

                    user.RoleID =
                        (int)RoleComboBox.SelectedValue;

                    // Новый пользователь получает указанный пароль.
                    // При редактировании пустое поле не изменяет пароль.
                    if (!userID.HasValue ||
                        !string.IsNullOrEmpty(password))
                    {
                        user.Password = password;
                    }

                    db.SaveChanges();
                }

                MessageBox.Show(
                    userID.HasValue
                        ? "Данные пользователя успешно изменены."
                        : "Пользователь успешно зарегистрирован.",
                    "Сохранение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить пользователя:\n" +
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

    // Элемент списка ролей
    public class RoleComboItem
    {
        public int ID { get; set; }
        public string Name { get; set; }
    }
}
