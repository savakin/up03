
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace RestaurantMenu.Windows
{
    public partial class UsersWindow : Window
    {
        private List<UserListItem> allUsers;

        public UsersWindow(string roleName)
        {
            InitializeComponent();

            // Проверка прав доступа
            if (roleName != "Администратор")
            {
                MessageBox.Show(
                    "Доступ к управлению пользователями разрешён " +
                    "только администратору.");

                Close();
                return;
            }

            LoadUsers();
        }

        // Загрузка пользователей
        private void LoadUsers()
        {
            try
            {
                using (user41_dbEntities db =
                       new user41_dbEntities())
                {
                    var data =
                        (from u in db.Users_MENU
                         join r in db.Roles_MENU
                         on u.RoleID equals r.ID
                         orderby u.LastName
                         select new
                         {
                             u.ID,
                             u.LastName,
                             u.FirstName,
                             u.Patronymic,
                             u.Login,
                             RoleName = r.Name
                         }).ToList();

                    allUsers = data
                        .Select(u => new UserListItem
                        {
                            ID = u.ID,
                            LastName = u.LastName,
                            FirstName = u.FirstName,
                            Patronymic = u.Patronymic,
                            Login = u.Login,
                            RoleName = u.RoleName
                        })
                        .ToList();
                }

                ApplySearch();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить пользователей:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Поиск пользователей
        private void ApplySearch()
        {
            if (allUsers == null)
                return;

            string search = SearchTextBox.Text.Trim()
                .ToLower();

            List<UserListItem> result = allUsers
                .Where(u =>
                    u.LastName.ToLower().Contains(search) ||
                    u.FirstName.ToLower().Contains(search) ||
                    (!string.IsNullOrEmpty(u.Patronymic) &&
                     u.Patronymic.ToLower().Contains(search)) ||
                    u.Login.ToLower().Contains(search) ||
                    u.RoleName.ToLower().Contains(search))
                .ToList();

            UsersDataGrid.ItemsSource = result;

            CountText.Text =
                "Количество пользователей: " + result.Count;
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

        // Выбор пользователя
        private void UsersDataGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            EditButton.IsEnabled =
                UsersDataGrid.SelectedItem != null;
        }

        // Добавление пользователя
        private void AddButton_Click(
            object sender, RoutedEventArgs e)
        {
            UserEditWindow window =
                new UserEditWindow();

            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadUsers();
        }

        // Редактирование пользователя
        private void EditButton_Click(
            object sender, RoutedEventArgs e)
        {
            UserListItem selected =
                UsersDataGrid.SelectedItem as UserListItem;

            if (selected == null)
                return;

            UserEditWindow window =
                new UserEditWindow(selected.ID);

            window.Owner = this;

            if (window.ShowDialog() == true)
                LoadUsers();
        }

        private void CloseButton_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    // Модель строки таблицы пользователей
    public class UserListItem
    {
        public int ID { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string Patronymic { get; set; }
        public string Login { get; set; }
        public string RoleName { get; set; }
    }
}
