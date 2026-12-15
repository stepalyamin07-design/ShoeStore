using System;
using System.Linq;
using System.Windows;

namespace ShoeStore
{
    public partial class OrderEditorWindow : Window
    {
        private readonly int? orderId;

        public OrderEditorWindow(int? id = null)
        {
            InitializeComponent();
            orderId = id;
            LoadDirectories();

            if (orderId.HasValue)
            {
                WindowTitle.Text = "Редактирование заказа";
                Title = WindowTitle.Text;
                LoadOrder();
            }
            else
            {
                WindowTitle.Text = "Добавление заказа";
                Title = WindowTitle.Text;
                OrderIdBox.Text = GetNextOrderId().ToString();
                OrderDatePicker.SelectedDate = DateTime.Today;
                QuantityBox.Text = "1";
                if (StatusCombo.Items.Count > 0)
                    StatusCombo.SelectedIndex = 0;
            }
        }

        private void LoadDirectories()
        {
            using (var db = new ShoeStoreEntities())
            {
                ArticleCombo.ItemsSource = db.Products.OrderBy(p => p.ProductName).ToList();
                PickupPointCombo.ItemsSource = db.PickupPoints.OrderBy(p => p.Address).ToList();
                CustomerCombo.ItemsSource = db.Customers.OrderBy(c => c.FullName).ToList();
            }

            StatusCombo.ItemsSource = new[]
            {
                "Новый",
                "В обработке",
                "Готов к выдаче",
                "Выдан",
                "Отменён"
            };

            if (ArticleCombo.Items.Count > 0) ArticleCombo.SelectedIndex = 0;
            if (PickupPointCombo.Items.Count > 0) PickupPointCombo.SelectedIndex = 0;
            if (CustomerCombo.Items.Count > 0) CustomerCombo.SelectedIndex = 0;

            bool hasPickupPoints = PickupPointCombo.Items.Count > 0;
            bool hasCustomers = CustomerCombo.Items.Count > 0;
            PickupPointHint.Visibility = hasPickupPoints ? Visibility.Collapsed : Visibility.Visible;
            PickupPointHint.Text = hasPickupPoints ? "" : "Список пуст. Добавьте адрес в таблицу PickupPoints через раздел «Управление БД».";
            CustomerHint.Visibility = hasCustomers ? Visibility.Collapsed : Visibility.Visible;
            CustomerHint.Text = hasCustomers ? "" : "Список пуст. Добавьте покупателя в таблицу Customers через раздел «Управление БД».";
            SaveButton.IsEnabled = hasPickupPoints && hasCustomers && ArticleCombo.Items.Count > 0;
        }

        private int GetNextOrderId()
        {
            using (var db = new ShoeStoreEntities())
                return (db.Orders.Select(o => (int?)o.OrderID).Max() ?? 0) + 1;
        }

        private void LoadOrder()
        {
            using (var db = new ShoeStoreEntities())
            {
                var order = db.Orders.FirstOrDefault(o => o.OrderID == orderId.Value);
                if (order == null)
                {
                    MessageBox.Show("Заказ не найден. Обновите список заказов.",
                        "Заказ не найден", MessageBoxButton.OK, MessageBoxImage.Warning);
                    DialogResult = false;
                    Close();
                    return;
                }

                OrderIdBox.Text = order.OrderID.ToString();
                var statuses = StatusCombo.ItemsSource.Cast<string>().ToList();
                if (!statuses.Contains(order.Status))
                {
                    statuses.Add(order.Status);
                    StatusCombo.ItemsSource = statuses;
                }
                PickupPointCombo.SelectedValue = order.PickupPointID;
                CustomerCombo.SelectedValue = order.CustomerID;
                StatusCombo.SelectedItem = order.Status;
                OrderDatePicker.SelectedDate = order.OrderDate;
                DeliveryDatePicker.SelectedDate = order.DeliveryDate;

                var line = db.OrderItems.FirstOrDefault(x => x.OrderID == order.OrderID);
                if (line != null)
                {
                    ArticleCombo.SelectedValue = line.Article;
                    QuantityBox.Text = line.Quantity.ToString();
                }
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            int quantity;
            if (ArticleCombo.SelectedValue == null ||
                PickupPointCombo.SelectedValue == null ||
                CustomerCombo.SelectedValue == null ||
                StatusCombo.SelectedItem == null ||
                !int.TryParse(QuantityBox.Text, out quantity) ||
                quantity <= 0 ||
                !OrderDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите товар, статус, пункт выдачи и покупателя. Укажите дату заказа. Количество должно быть целым числом больше нуля.",
                    "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (OrderDatePicker.SelectedDate.HasValue &&
                DeliveryDatePicker.SelectedDate.HasValue &&
                DeliveryDatePicker.SelectedDate.Value.Date < OrderDatePicker.SelectedDate.Value.Date)
            {
                MessageBox.Show("Дата выдачи не может быть раньше даты заказа.",
                    "Некорректные даты", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new ShoeStoreEntities())
                {
                    Order order;
                    if (orderId.HasValue)
                    {
                        order = db.Orders.FirstOrDefault(o => o.OrderID == orderId.Value);
                        if (order == null)
                            throw new InvalidOperationException("Заказ уже удалён. Обновите список.");
                    }
                    else
                    {
                        order = new Order();
                        order.OrderID = (db.Orders.Select(o => (int?)o.OrderID).Max() ?? 0) + 1;
                        order.PickupCode = order.OrderID.ToString();
                        db.Orders.Add(order);
                    }

                    order.OrderDate = OrderDatePicker.SelectedDate;
                    order.DeliveryDate = DeliveryDatePicker.SelectedDate;
                    order.PickupPointID = Convert.ToInt32(PickupPointCombo.SelectedValue);
                    order.CustomerID = Convert.ToInt32(CustomerCombo.SelectedValue);
                    order.Status = StatusCombo.SelectedItem.ToString();

                    var lines = db.OrderItems.Where(x => x.OrderID == order.OrderID).ToList();
                    string selectedArticle = ArticleCombo.SelectedValue.ToString();
                    var selectedLine = lines.FirstOrDefault(x => x.Article == selectedArticle);

                    if (selectedLine != null)
                    {
                        selectedLine.Quantity = quantity;
                        if (lines.Count > 0 && !ReferenceEquals(lines[0], selectedLine))
                            db.OrderItems.Remove(lines[0]);
                    }
                    else if (lines.Count == 0)
                    {
                        db.OrderItems.Add(new OrderItem
                        {
                            OrderID = order.OrderID,
                            Article = selectedArticle,
                            Quantity = quantity
                        });
                    }
                    else
                    {
                        lines[0].Article = selectedArticle;
                        lines[0].Quantity = quantity;
                    }

                    db.SaveChanges();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить заказ. Проверьте данные и подключение к базе данных.\n\n" + ex.Message,
                    "Ошибка сохранения заказа", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
