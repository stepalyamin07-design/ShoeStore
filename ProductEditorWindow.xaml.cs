using Microsoft.Win32;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShoeStore
{
    public partial class ProductEditorWindow : Window
    {
        private readonly string originalArticle;
        private string selectedPhotoPath;
        private string originalPhotoPath;
        private bool removePhoto;

        public ProductEditorWindow(string productArticle = null)
        {
            InitializeComponent();
            originalArticle = productArticle;
            LoadDirectories();

            if (string.IsNullOrWhiteSpace(originalArticle))
            {
                WindowTitle.Text = "Добавление товара";
                Title = WindowTitle.Text;
                ArticleBox.Visibility = Visibility.Collapsed;
                ArticleLabel.Visibility = Visibility.Collapsed;
                UnitBox.Text = "шт.";
                DiscountBox.Text = "0";
                StockBox.Text = "0";
                LoadPlaceholder();
            }
            else
            {
                WindowTitle.Text = "Редактирование товара";
                Title = WindowTitle.Text;
                LoadProduct();
            }
        }

        private void LoadDirectories()
        {
            using (var db = new ShoeStoreEntities())
            {
                CategoryCombo.ItemsSource = db.Categories.OrderBy(x => x.CategoryName).ToList();
                ManufacturerCombo.ItemsSource = db.Manufacturers.OrderBy(x => x.ManufacturerName).ToList();
                SupplierCombo.ItemsSource = db.Suppliers.OrderBy(x => x.SupplierName).ToList();
            }
        }

        private void LoadProduct()
        {
            using (var db = new ShoeStoreEntities())
            {
                var product = db.Products.FirstOrDefault(x => x.Article == originalArticle);
                if (product == null)
                {
                    MessageBox.Show("Выбранный товар не найден. Обновите список товаров и повторите попытку.",
                        "Товар не найден", MessageBoxButton.OK, MessageBoxImage.Warning);
                    DialogResult = false;
                    Close();
                    return;
                }

                ArticleBox.Text = product.Article;
                NameBox.Text = product.ProductName;
                UnitBox.Text = product.Unit;
                PriceBox.Text = product.Price.ToString(CultureInfo.CurrentCulture);
                SupplierCombo.SelectedValue = product.SupplierID;
                ManufacturerCombo.SelectedValue = product.ManufacturerID;
                CategoryCombo.SelectedValue = product.CategoryID;
                DiscountBox.Text = product.DiscountPercent.ToString(CultureInfo.CurrentCulture);
                SizeRangeBox.Text = product.SizeRange;
                DescriptionBox.Text = product.ProductDescription;

                var stockRows = db.ProductSizes.Where(s => s.Article == product.Article).ToList();
                StockBox.Text = stockRows.Sum(s => s.StockQuantity).ToString();

                originalPhotoPath = product.Photo;
                LoadPhoto(originalPhotoPath);
            }
        }

        private void LoadPlaceholder()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "picture.png");
            if (File.Exists(path))
                LoadPhotoFromFile(path);
        }

        private void LoadPhoto(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                LoadPlaceholder();
                return;
            }

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                relativePath.Replace('/', Path.DirectorySeparatorChar));

            if (File.Exists(path))
                LoadPhotoFromFile(path);
            else
                LoadPlaceholder();
        }

        private void LoadPhotoFromFile(string path)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.DecodePixelWidth = 300;
            image.EndInit();
            image.Freeze();
            PhotoPreview.Source = image;
        }

        private void ChoosePhoto_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите фотографию товара",
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp",
                Multiselect = false
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    selectedPhotoPath = dialog.FileName;
                    removePhoto = false;
                    LoadPhotoFromFile(selectedPhotoPath);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось открыть изображение. Выберите другой файл.\n\n" + ex.Message,
                        "Ошибка изображения", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void RemovePhoto_Click(object sender, RoutedEventArgs e)
        {
            selectedPhotoPath = null;
            removePhoto = true;
            LoadPlaceholder();
        }

        private string SaveResizedPhoto()
        {
            if (string.IsNullOrWhiteSpace(selectedPhotoPath))
                return removePhoto ? null : originalPhotoPath;

            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Products");
            Directory.CreateDirectory(folder);

            string fileName = Guid.NewGuid().ToString("N") + ".jpg";
            string fullPath = Path.Combine(folder, fileName);

            var source = new BitmapImage();
            source.BeginInit();
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.UriSource = new Uri(selectedPhotoPath, UriKind.Absolute);
            source.EndInit();

            // Масштабируем изображение с сохранением пропорций и помещаем его в холст 300x200.
            double scale = Math.Min(300.0 / source.PixelWidth, 200.0 / source.PixelHeight);
            double width = source.PixelWidth * scale;
            double height = source.PixelHeight * scale;

            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawRectangle(Brushes.White, null, new Rect(0, 0, 300, 200));
                context.DrawImage(source, new Rect((300 - width) / 2, (200 - height) / 2, width, height));
            }

            var bitmap = new RenderTargetBitmap(300, 200, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var encoder = new JpegBitmapEncoder();
            encoder.QualityLevel = 85;
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using (var stream = File.Create(fullPath))
                encoder.Save(stream);

            return "Resources/Products/" + fileName;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            decimal price;
            decimal discount;
            int quantity;

            if (string.IsNullOrWhiteSpace(NameBox.Text) ||
                string.IsNullOrWhiteSpace(UnitBox.Text) ||
                !TryParseDecimal(PriceBox.Text, out price) ||
                price < 0 ||
                !int.TryParse(StockBox.Text, out quantity) ||
                quantity < 0 ||
                !TryParseDecimal(string.IsNullOrWhiteSpace(DiscountBox.Text) ? "0" : DiscountBox.Text, out discount) ||
                discount < 0 || discount > 100 ||
                CategoryCombo.SelectedValue == null ||
                ManufacturerCombo.SelectedValue == null ||
                SupplierCombo.SelectedValue == null)
            {
                MessageBox.Show(
                    "Проверьте заполнение формы:\n• укажите наименование и единицу измерения;\n• цена должна быть числом не меньше нуля;\n• количество должно быть целым числом не меньше нуля;\n• скидка должна быть от 0 до 100%;\n• выберите категорию, производителя и поставщика.",
                    "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string newPhoto = null;
            try
            {
                newPhoto = SaveResizedPhoto();

                using (var db = new ShoeStoreEntities())
                {
                    Product product;
                    if (string.IsNullOrWhiteSpace(originalArticle))
                    {
                        product = new Product();
                        product.Article = GenerateArticle(db);
                        db.Products.Add(product);
                    }
                    else
                    {
                        product = db.Products.FirstOrDefault(x => x.Article == originalArticle);
                        if (product == null)
                            throw new InvalidOperationException("Товар был удалён другим пользователем. Закройте форму и обновите список.");

                        product.Article = originalArticle;
                    }

                    string oldPhoto = product.Photo;
                    product.ProductName = NameBox.Text.Trim();
                    product.Unit = UnitBox.Text.Trim();
                    product.Price = price;
                    product.SupplierID = Convert.ToInt32(SupplierCombo.SelectedValue);
                    product.ManufacturerID = Convert.ToInt32(ManufacturerCombo.SelectedValue);
                    product.CategoryID = Convert.ToInt32(CategoryCombo.SelectedValue);
                    product.DiscountPercent = discount;
                    product.SizeRange = SizeRangeBox.Text.Trim();
                    product.ProductDescription = DescriptionBox.Text.Trim();
                    product.Photo = newPhoto;

                    var sizes = db.ProductSizes.Where(s => s.Article == product.Article).OrderBy(s => s.Size).ToList();
                    if (sizes.Count == 0)
                    {
                        db.ProductSizes.Add(new ProductSize
                        {
                            Article = product.Article,
                            Size = string.IsNullOrWhiteSpace(product.SizeRange) ? "Общий" : product.SizeRange,
                            StockQuantity = quantity
                        });
                    }
                    else
                    {
                        int oldTotal = sizes.Sum(x => x.StockQuantity);
                        int assigned = 0;
                        for (int i = 0; i < sizes.Count; i++)
                        {
                            int newQuantity;
                            if (i == sizes.Count - 1)
                            {
                                newQuantity = quantity - assigned;
                            }
                            else if (oldTotal > 0)
                            {
                                newQuantity = (int)Math.Floor((double)quantity * sizes[i].StockQuantity / oldTotal);
                            }
                            else
                            {
                                newQuantity = 0;
                            }

                            sizes[i].StockQuantity = newQuantity;
                            assigned += newQuantity;
                        }
                    }

                    db.SaveChanges();

                    if (!string.IsNullOrWhiteSpace(oldPhoto) &&
                        !string.Equals(oldPhoto, product.Photo, StringComparison.OrdinalIgnoreCase) &&
                        IsManagedPhoto(oldPhoto))
                    {
                        string oldPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                            oldPhoto.Replace('/', Path.DirectorySeparatorChar));
                        if (File.Exists(oldPath))
                            File.Delete(oldPath);
                    }
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить товар. Проверьте подключение к базе данных и повторите попытку.\n\n" + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static bool TryParseDecimal(string value, out decimal result)
        {
            if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out result))
                return true;

            return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out result);
        }

        private static string GenerateArticle(ShoeStoreEntities db)
        {
            var articles = db.Products.Select(p => p.Article).ToList();
            int max = 0;
            foreach (string value in articles)
            {
                int number;
                if (int.TryParse(value, out number) && number > max)
                    max = number;
            }

            string candidate = (max + 1).ToString(CultureInfo.InvariantCulture);
            while (articles.Contains(candidate))
            {
                max++;
                candidate = (max + 1).ToString(CultureInfo.InvariantCulture);
            }

            return candidate;
        }

        private static bool IsManagedPhoto(string relativePath)
        {
            return relativePath.StartsWith("Resources/Products/", StringComparison.OrdinalIgnoreCase) ||
                   relativePath.StartsWith("Resources\\Products\\", StringComparison.OrdinalIgnoreCase);
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
