using System;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ShoeStore.Services;

namespace ShoeStore
{
    public partial class MainWindow : Window
    {
        private readonly AuthService auth = new AuthService();
        private readonly CatalogService catalog = new CatalogService();
        private readonly CrudService crud = new CrudService();

        private DataTable catalogTable;
        private DataTable currentTable;
        private AppUser current;
        private bool initializingFilters;

        public MainWindow()
        {
            InitializeComponent();

            StockSortCombo.ItemsSource = new[]
            {
                "Без сортировки",
                "Остаток: по возрастанию",
                "Остаток: по убыванию"
            };

            StockSortCombo.SelectedIndex = 0;
        }

        private bool IsAdmin
        {
            get { return current != null && current.IsAdmin; }
        }

        private bool CanManageCatalog
        {
            get { return current != null && (current.IsAdmin || current.IsManager); }
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var user = auth.Login(LoginBox.Text.Trim(), PasswordBox.Password);

                if (user == null)
                {
                    MessageBox.Show(
                        "Проверьте логин и пароль. Если данные верны, обратитесь к администратору для проверки учётной записи.",
                        "Ошибка авторизации",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                current = user;
                OpenApp();
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            current = null;
            OpenApp();
        }

        private void OpenApp()
        {
            LoginPanel.Visibility = Visibility.Collapsed;
            CatalogPanel.Visibility = Visibility.Visible;
            OrdersPanel.Visibility = Visibility.Collapsed;
            CrudPanel.Visibility = Visibility.Collapsed;
            LogoutButton.Visibility = Visibility.Visible;

            UserText.Text = current == null
                ? "Гость"
                : current.FullName + " (" + current.RoleName + ")";

            CatalogFilterPanel.Visibility = CanManageCatalog
                ? Visibility.Visible
                : Visibility.Collapsed;

            SearchBox.Clear();

            if (SupplierFilterCombo.Items.Count > 0)
                SupplierFilterCombo.SelectedIndex = 0;

            StockSortCombo.SelectedIndex = 0;

            OrdersButton.Visibility = CanManageCatalog
                ? Visibility.Visible
                : Visibility.Collapsed;

            DbButton.Visibility = IsAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            TestLibraryButton.Visibility = IsAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            AddProductButton.Visibility = IsAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            EditProductButton.Visibility = IsAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            DeleteProductButton.Visibility = IsAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            AddOrderButton.Visibility = IsAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            EditOrderButton.Visibility = IsAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            DeleteOrderButton.Visibility = IsAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            LoadCatalog();
            LoadSupplierFilter();
        }

        private void LoadCatalog()
        {
            try
            {
                catalogTable = catalog.GetProducts();
                ProductsGrid.ItemsSource = catalogTable.DefaultView;
                ApplyCatalogFilters();
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void LoadSupplierFilter()
        {
            try
            {
                initializingFilters = true;

                SupplierFilterCombo.ItemsSource = catalog.GetSupplierNames();
                SupplierFilterCombo.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
            finally
            {
                initializingFilters = false;
            }
        }

        private void ApplyCatalogFilters()
        {
            if (catalogTable == null)
                return;

            try
            {
                DataView view = catalogTable.DefaultView;

                if (!CanManageCatalog)
                {
                    view.RowFilter = string.Empty;
                    view.Sort = "[Наименование] ASC";
                    ProductsCountText.Text = "Товаров: " + view.Count;
                    return;
                }

                string search = EscapeLike(SearchBox.Text.Trim());
                string supplier = SupplierFilterCombo.SelectedItem as string;

                var filters = new System.Collections.Generic.List<string>();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    string[] columns =
                    {
                        "Артикул",
                        "Наименование",
                        "Категория",
                        "Производитель",
                        "Поставщик",
                        "Описание",
                        "Ед.",
                        "Размерный ряд",
                        "Фото"
                    };

                    filters.Add("(" + string.Join(" OR ", columns.Select(c =>
                        "CONVERT([" + c + "], 'System.String') LIKE '%" + search + "%'")) + ")");
                }

                if (!string.IsNullOrWhiteSpace(supplier) && supplier != "Все поставщики")
                {
                    filters.Add("[Поставщик] = '" + supplier.Replace("'", "''") + "'");
                }

                view.RowFilter = string.Join(" AND ", filters);

                int sortIndex = StockSortCombo.SelectedIndex;

                if (sortIndex == 1)
                    view.Sort = "[Остаток] ASC, [Наименование] ASC";
                else if (sortIndex == 2)
                    view.Sort = "[Остаток] DESC, [Наименование] ASC";
                else
                    view.Sort = "[Наименование] ASC";

                ProductsCountText.Text = "Найдено товаров: " + view.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось применить поиск или фильтр. Измените поисковый запрос и повторите попытку.\n\n" + ex.Message,
                    "Ошибка фильтрации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private static string EscapeLike(string value)
        {
            return value.Replace("[", "[[]")
                .Replace("%", "[%]")
                .Replace("*", "[*]")
                .Replace("'", "''");
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyCatalogFilters();
        }

        private void SupplierFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!initializingFilters)
                ApplyCatalogFilters();
        }

        private void StockSortCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyCatalogFilters();
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Clear();

            if (SupplierFilterCombo.Items.Count > 0)
                SupplierFilterCombo.SelectedIndex = 0;

            StockSortCombo.SelectedIndex = 0;
            ApplyCatalogFilters();
        }

        private void CatalogButton_Click(object sender, RoutedEventArgs e)
        {
            OrdersPanel.Visibility = Visibility.Collapsed;
            CrudPanel.Visibility = Visibility.Collapsed;
            CatalogPanel.Visibility = Visibility.Visible;

            LoadCatalog();
        }

        private void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin)
            {
                MessageBox.Show(
                    "Добавлять товары может только администратор.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                var editor = new ProductEditorWindow { Owner = this };

                if (editor.ShowDialog() == true)
                    RefreshAfterProductChange();
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void EditProduct_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedProduct();
        }

        private void ProductsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (IsAdmin)
                EditSelectedProduct();
        }

        private void EditSelectedProduct()
        {
            if (!IsAdmin)
            {
                MessageBox.Show(
                    "Редактировать товары может только администратор.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var row = ProductsGrid.SelectedItem as DataRowView;

            if (row == null)
            {
                MessageBox.Show(
                    "Сначала выберите товар в списке.",
                    "Товар не выбран",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            string article = Convert.ToString(row["Артикул"]);

            try
            {
                var editor = new ProductEditorWindow(article) { Owner = this };

                if (editor.ShowDialog() == true)
                    RefreshAfterProductChange();
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void DeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin)
            {
                MessageBox.Show(
                    "Удалять товары может только администратор.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var row = ProductsGrid.SelectedItem as DataRowView;

            if (row == null)
            {
                MessageBox.Show(
                    "Выберите товар, который необходимо удалить.",
                    "Товар не выбран",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            string article = Convert.ToString(row["Артикул"]);
            string name = Convert.ToString(row["Наименование"]);

            if (MessageBox.Show(
                "Удалить товар \"" + name + "\"?\nЭто действие нельзя отменить.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new ShoeStoreEntities())
                {
                    var product = db.Products.FirstOrDefault(p => p.Article == article);

                    if (product == null)
                    {
                        MessageBox.Show(
                            "Товар уже отсутствует в базе данных. Обновите каталог.",
                            "Товар не найден",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        LoadCatalog();
                        return;
                    }

                    if (db.OrderItems.Any(x => x.Article == article))
                    {
                        MessageBox.Show(
                            "Удаление невозможно: товар присутствует в одном или нескольких заказах. Сначала измените или удалите связанные заказы.",
                            "Товар используется в заказе",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    string photo = product.Photo;

                    var sizes = db.ProductSizes
                        .Where(x => x.Article == article)
                        .ToList();

                    foreach (var size in sizes)
                        db.ProductSizes.Remove(size);

                    db.Products.Remove(product);
                    db.SaveChanges();

                    DeleteManagedPhoto(photo);
                }

                RefreshAfterProductChange();

                MessageBox.Show(
                    "Товар успешно удалён.",
                    "Удаление выполнено",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private static void DeleteManagedPhoto(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return;

            bool managed =
                relativePath.StartsWith("Resources/Products/", StringComparison.OrdinalIgnoreCase) ||
                relativePath.StartsWith("Resources\\Products\\", StringComparison.OrdinalIgnoreCase);

            if (!managed)
                return;

            string path = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));

            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }

        private void RefreshAfterProductChange()
        {
            LoadCatalog();
            LoadSupplierFilter();
            ApplyCatalogFilters();
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            if (current == null || (!IsAdmin && !current.IsManager))
            {
                MessageBox.Show(
                    "Просматривать заказы могут только менеджер и администратор.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            CatalogPanel.Visibility = Visibility.Collapsed;
            CrudPanel.Visibility = Visibility.Collapsed;
            OrdersPanel.Visibility = Visibility.Visible;

            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                using (var db = new ShoeStoreEntities())
                {
                    var orders = db.Orders
                        .Include("Customer")
                        .Include("PickupPoint")
                        .OrderByDescending(o => o.OrderDate)
                        .ThenByDescending(o => o.OrderID)
                        .ToList();

                    var lines = db.OrderItems.ToList();

                    var table = new DataTable();

                    table.Columns.Add("Номер заказа", typeof(int));
                    table.Columns.Add("Артикулы", typeof(string));
                    table.Columns.Add("Количество", typeof(int));
                    table.Columns.Add("Статус", typeof(string));
                    table.Columns.Add("Пункт выдачи", typeof(string));
                    table.Columns.Add("Покупатель", typeof(string));
                    table.Columns.Add("Дата заказа", typeof(string));
                    table.Columns.Add("Дата выдачи", typeof(string));

                    foreach (var order in orders)
                    {
                        var orderLines = lines
                            .Where(x => x.OrderID == order.OrderID)
                            .ToList();

                        string articles = string.Join(
                            ", ",
                            orderLines.Select(x => x.Article));

                        int quantity = orderLines.Sum(x => x.Quantity);

                        table.Rows.Add(
                            order.OrderID,
                            articles,
                            quantity,
                            order.Status ?? "",
                            order.PickupPoint == null ? "" : order.PickupPoint.Address,
                            order.Customer == null ? "" : order.Customer.FullName,
                            order.OrderDate.HasValue
                                ? order.OrderDate.Value.ToString("dd.MM.yyyy")
                                : "",
                            order.DeliveryDate.HasValue
                                ? order.DeliveryDate.Value.ToString("dd.MM.yyyy")
                                : "");
                    }

                    OrdersGrid.ItemsSource = table.DefaultView;
                    OrdersCountText.Text = "Всего заказов: " + table.Rows.Count;
                }
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void AddOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin)
            {
                MessageBox.Show(
                    "Добавлять заказы может только администратор.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                var editor = new OrderEditorWindow { Owner = this };

                if (editor.ShowDialog() == true)
                    LoadOrders();
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void EditOrder_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedOrder();
        }

        private void OrdersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (IsAdmin)
                EditSelectedOrder();
        }

        private void EditSelectedOrder()
        {
            if (!IsAdmin)
            {
                MessageBox.Show(
                    "Редактировать заказы может только администратор.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var row = OrdersGrid.SelectedItem as DataRowView;

            if (row == null)
            {
                MessageBox.Show(
                    "Выберите заказ для редактирования.",
                    "Заказ не выбран",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            int id = Convert.ToInt32(row["Номер заказа"]);

            try
            {
                var editor = new OrderEditorWindow(id) { Owner = this };

                if (editor.ShowDialog() == true)
                    LoadOrders();
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void DeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin)
            {
                MessageBox.Show(
                    "Удалять заказы может только администратор.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var row = OrdersGrid.SelectedItem as DataRowView;

            if (row == null)
            {
                MessageBox.Show(
                    "Выберите заказ для удаления.",
                    "Заказ не выбран",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            int id = Convert.ToInt32(row["Номер заказа"]);

            if (MessageBox.Show(
                "Удалить заказ №" + id + "?\nЭто действие нельзя отменить.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new ShoeStoreEntities())
                {
                    var lines = db.OrderItems
                        .Where(x => x.OrderID == id)
                        .ToList();

                    foreach (var line in lines)
                        db.OrderItems.Remove(line);

                    var order = db.Orders.FirstOrDefault(x => x.OrderID == id);

                    if (order != null)
                        db.Orders.Remove(order);

                    db.SaveChanges();
                }

                LoadOrders();

                MessageBox.Show(
                    "Заказ удалён.",
                    "Удаление выполнено",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void DbButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdmin)
                return;

            try
            {
                CatalogPanel.Visibility = Visibility.Collapsed;
                OrdersPanel.Visibility = Visibility.Collapsed;
                CrudPanel.Visibility = Visibility.Visible;

                currentTable = null;
                CrudGrid.ItemsSource = null;

                TablesCombo.ItemsSource = crud.GetTables();

                if (TablesCombo.Items.Count > 0)
                    TablesCombo.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void TablesCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadCurrentTable();
        }

        private void LoadCurrentTable()
        {
            if (TablesCombo.SelectedItem == null)
            {
                currentTable = null;
                CrudGrid.ItemsSource = null;
                return;
            }

            try
            {
                currentTable = crud.Load(TablesCombo.SelectedItem.ToString());

                CrudGrid.ItemsSource = currentTable == null
                    ? null
                    : currentTable.DefaultView;
            }
            catch (Exception ex)
            {
                currentTable = null;
                CrudGrid.ItemsSource = null;

                ShowDbError(ex);
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (currentTable == null)
                {
                    MessageBox.Show(
                        "Сначала выберите таблицу.",
                        "Таблица не выбрана",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                DataRow row = currentTable.NewRow();
                currentTable.Rows.Add(row);

                DataRowView view = currentTable.DefaultView[
                    currentTable.DefaultView.Count - 1];

                CrudGrid.SelectedItem = view;
                CrudGrid.ScrollIntoView(view);
                CrudGrid.BeginEdit();
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (currentTable == null || TablesCombo.SelectedItem == null)
                {
                    MessageBox.Show(
                        "Сначала выберите таблицу.",
                        "Таблица не выбрана",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                var view = CrudGrid.SelectedItem as DataRowView;

                if (view == null)
                {
                    MessageBox.Show(
                        "Выберите строку для удаления.",
                        "Запись не выбрана",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                if (MessageBox.Show(
                    "Удалить выбранную запись? Это действие нельзя отменить.",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;

                if (view.Row.RowState == DataRowState.Added)
                {
                    currentTable.Rows.Remove(view.Row);
                    return;
                }

                crud.DeleteSelected(
                    TablesCombo.SelectedItem.ToString(),
                    view.Row);

                currentTable.Rows.Remove(view.Row);

                MessageBox.Show(
                    "Запись удалена.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (currentTable == null || TablesCombo.SelectedItem == null)
                {
                    MessageBox.Show(
                        "Сначала выберите таблицу.",
                        "Таблица не выбрана",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                CrudGrid.CommitEdit(DataGridEditingUnit.Cell, true);
                CrudGrid.CommitEdit(DataGridEditingUnit.Row, true);

                crud.Save(
                    TablesCombo.SelectedItem.ToString(),
                    currentTable);

                MessageBox.Show(
                    "Изменения сохранены.",
                    "Сохранение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadCurrentTable();
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            current = null;
            currentTable = null;
            catalogTable = null;

            LoginPanel.Visibility = Visibility.Visible;
            CatalogPanel.Visibility = Visibility.Collapsed;
            OrdersPanel.Visibility = Visibility.Collapsed;
            CrudPanel.Visibility = Visibility.Collapsed;
            CatalogFilterPanel.Visibility = Visibility.Collapsed;

            OrdersButton.Visibility = Visibility.Collapsed;
            DbButton.Visibility = Visibility.Collapsed;
            TestLibraryButton.Visibility = Visibility.Collapsed;
            LogoutButton.Visibility = Visibility.Collapsed;

            AddProductButton.Visibility = Visibility.Collapsed;
            EditProductButton.Visibility = Visibility.Collapsed;
            DeleteProductButton.Visibility = Visibility.Collapsed;

            AddOrderButton.Visibility = Visibility.Collapsed;
            EditOrderButton.Visibility = Visibility.Collapsed;
            DeleteOrderButton.Visibility = Visibility.Collapsed;

            LoginBox.Clear();
            PasswordBox.Clear();
            UserText.Text = "";

            SearchBox.Clear();
            SupplierFilterCombo.ItemsSource = null;
            StockSortCombo.SelectedIndex = 0;

            ProductsGrid.ItemsSource = null;
            OrdersGrid.ItemsSource = null;
            CrudGrid.ItemsSource = null;
        }

        private void OpenLibraryTest_Click(object sender, RoutedEventArgs e)
        {
            var window = new TestLibraryWindow
            {
                Owner = this
            };

            window.ShowDialog();
        }

        private void ShowDbError(Exception ex)
        {
            string message = "";
            Exception currentException = ex;

            while (currentException != null)
            {
                message += currentException.Message
                    + Environment.NewLine
                    + Environment.NewLine;

                currentException = currentException.InnerException;
            }

            MessageBox.Show(
                "Операция не выполнена. Проверьте подключение к SQL Server, наличие необходимых записей и корректность введённых данных.\n\n" + message,
                "Ошибка приложения",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}