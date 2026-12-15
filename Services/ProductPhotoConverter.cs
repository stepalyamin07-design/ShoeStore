using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace ShoeStore.Services
{
    public class ProductPhotoConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string photo = value as string;
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            string path = string.IsNullOrWhiteSpace(photo)
                ? Path.Combine(basePath, "Resources", "picture.png")
                : Path.Combine(basePath, photo.Replace('/', Path.DirectorySeparatorChar));

            if (!File.Exists(path))
                path = Path.Combine(basePath, "Resources", "picture.png");

            if (!File.Exists(path))
                return null;

            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.DecodePixelWidth = 300;
            image.EndInit();
            image.Freeze();
            return image;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
