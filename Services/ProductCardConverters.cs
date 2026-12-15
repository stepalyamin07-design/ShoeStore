using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace ShoeStore.Services
{
    public class ProductCardBackgroundConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            int stock = ToInt(values.Length > 0 ? values[0] : null);
            decimal discount = ToDecimal(values.Length > 1 ? values[1] : null);

            if (stock <= 0)
                return new SolidColorBrush(Color.FromRgb(173, 216, 230));

            if (discount > 15)
                return new SolidColorBrush(Color.FromRgb(46, 139, 87));

            return Brushes.White;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }

        private static int ToInt(object value)
        {
            int result;
            return int.TryParse(System.Convert.ToString(value), out result) ? result : 0;
        }

        private static decimal ToDecimal(object value)
        {
            decimal result;
            return decimal.TryParse(System.Convert.ToString(value), NumberStyles.Number, CultureInfo.CurrentCulture, out result) ? result : 0m;
        }
    }

    public class DiscountVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            decimal discount;
            return decimal.TryParse(System.Convert.ToString(value), NumberStyles.Number, CultureInfo.CurrentCulture, out discount) && discount > 0
                ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class NoDiscountVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            decimal discount;
            return decimal.TryParse(System.Convert.ToString(value), NumberStyles.Number, CultureInfo.CurrentCulture, out discount) && discount > 0
                ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class DiscountedPriceConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            decimal price = ToDecimal(values.Length > 0 ? values[0] : null);
            decimal discount = ToDecimal(values.Length > 1 ? values[1] : null);
            return (price * (100m - discount) / 100m).ToString("N2", culture) + " руб.";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }

        private static decimal ToDecimal(object value)
        {
            decimal result;
            return decimal.TryParse(System.Convert.ToString(value), NumberStyles.Number, CultureInfo.CurrentCulture, out result) ? result : 0m;
        }
    }
}
