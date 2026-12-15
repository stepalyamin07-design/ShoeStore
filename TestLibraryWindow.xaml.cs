
using System;
using System.Globalization;
using System.Windows;

namespace ShoeStore
{
    public partial class TestLibraryWindow : Window
    {
        public TestLibraryWindow()
        {
            InitializeComponent();
        }

        private void CalculateButton_Click(object sender, RoutedEventArgs e)
        {
            decimal count;
            decimal reserve;
            int package;

            if (!decimal.TryParse(CountBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out count))
            {
                MessageBox.Show("Введите корректное количество товара.");
                return;
            }

            if (!decimal.TryParse(ReserveBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out reserve))
            {
                MessageBox.Show("Введите корректный процент страхового запаса.");
                return;
            }

            if (!int.TryParse(PackageBox.Text, out package))
            {
                MessageBox.Show("Введите корректное количество единиц в упаковке.");
                return;
            }

            if (count < 0 || reserve < 0 || package <= 0)
            {
                MessageBox.Show("Количество и запас не могут быть отрицательными. Размер упаковки должен быть больше нуля.");
                return;
            }

            decimal countWithReserve = count * (1 + reserve / 100);
            decimal totalCount = Math.Ceiling(countWithReserve);
            decimal packageCount = Math.Ceiling(totalCount / package);
            decimal totalPurchase = packageCount * package;

            ResultText.Text =
                "Результат расчёта:\n\n" +
                "Исходное количество: " + count + "\n" +
                "Количество со страховым запасом: " + totalCount + "\n" +
                "Количество упаковок: " + packageCount + "\n" +
                "Итоговое количество к закупке: " + totalPurchase;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
