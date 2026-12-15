using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;

namespace ShoeStore.Services
{
    public class CatalogService
    {
        public DataTable GetProducts()
        {
            using (var db = new ShoeStoreEntities())
            {
                var products = db.Products
                    .Include("Category")
                    .Include("Manufacturer")
                    .Include("Supplier")
                    .ToList();

                var stock = db.ProductSizes
                    .GroupBy(s => s.Article)
                    .Select(g => new { Article = g.Key, Quantity = g.Sum(x => x.StockQuantity) })
                    .ToList()
                    .ToDictionary(x => x.Article, x => x.Quantity);

                var table = new DataTable();
                table.Columns.Add("Артикул", typeof(string));
                table.Columns.Add("Наименование", typeof(string));
                table.Columns.Add("Категория", typeof(string));
                table.Columns.Add("Производитель", typeof(string));
                table.Columns.Add("Поставщик", typeof(string));
                table.Columns.Add("Описание", typeof(string));
                table.Columns.Add("Цена", typeof(decimal));
                table.Columns.Add("Ед.", typeof(string));
                table.Columns.Add("Скидка", typeof(decimal));
                table.Columns.Add("Остаток", typeof(int));
                table.Columns.Add("Размерный ряд", typeof(string));
                table.Columns.Add("Фото", typeof(string));

                foreach (var p in products)
                {
                    table.Rows.Add(
                        p.Article,
                        p.ProductName,
                        p.Category == null ? "" : p.Category.CategoryName,
                        p.Manufacturer == null ? "" : p.Manufacturer.ManufacturerName,
                        p.Supplier == null ? "" : p.Supplier.SupplierName,
                        p.ProductDescription ?? "",
                        p.Price,
                        p.Unit ?? "",
                        p.DiscountPercent,
                        stock.ContainsKey(p.Article) ? stock[p.Article] : 0,
                        p.SizeRange ?? "",
                        p.Photo ?? "");
                }

                return table;
            }
        }

        public List<string> GetSupplierNames()
        {
            using (var db = new ShoeStoreEntities())
            {
                var result = new List<string>();
                result.Add("Все поставщики");
                result.AddRange(db.Suppliers.OrderBy(x => x.SupplierName).Select(x => x.SupplierName).ToList());
                return result;
            }
        }
    }
}
