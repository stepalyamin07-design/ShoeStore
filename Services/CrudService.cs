
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Reflection;

namespace ShoeStore.Services
{
    public class CrudService
    {
        private static readonly string[] TableNames =
        {
            "Categories",
            "Customers",
            "Manufacturers",
            "OrderItems",
            "Orders",
            "PickupPoints",
            "Products",
            "ProductSizes",
            "Roles",
            "Suppliers",
            "Users"
        };

       
        public List<string> GetTables()
        {
            return TableNames.ToList();
        }

       
        public DataTable Load(string table)
        {
            CheckTable(table);

            using (var db = new ShoeStoreEntities())
            {
                Type entityType = GetEntityType(table);

                DbSet set = db.Set(entityType);

                
                List<object> items =
                    ((IEnumerable)set).Cast<object>().ToList();

                List<PropertyInfo> properties =
                    GetScalarProperties(entityType);

                DataTable result = new DataTable(table);

               
                foreach (PropertyInfo property in properties)
                {
                    Type columnType =
                        Nullable.GetUnderlyingType(property.PropertyType)
                        ?? property.PropertyType;

                    DataColumn column = new DataColumn(
                        property.Name,
                        columnType);

                    column.AllowDBNull = true;

                    result.Columns.Add(column);
                }

        
                foreach (object item in items)
                {
                    DataRow row = result.NewRow();

                    foreach (PropertyInfo property in properties)
                    {
                        object value = property.GetValue(item, null);

                        row[property.Name] =
                            value ?? DBNull.Value;
                    }

                    result.Rows.Add(row);
                }

                result.AcceptChanges();

                return result;
            }
        }


        public void Save(string table, DataTable data)
        {
            CheckTable(table);

            if (data == null)
            {
                throw new ArgumentNullException(
                    "data",
                    "Таблица для сохранения не загружена.");
            }

            using (var db = new ShoeStoreEntities())
            {
                Type entityType = GetEntityType(table);

                DbSet set = db.Set(entityType);

                List<PropertyInfo> properties =
                    GetScalarProperties(entityType);

                List<PropertyInfo> keys =
                    GetKeyProperties(table, entityType);

                foreach (DataRow row in data.Rows)
                {
                    if (row.RowState == DataRowState.Unchanged ||
                        row.RowState == DataRowState.Detached)
                    {
                        continue;
                    }

               
                    if (row.RowState == DataRowState.Deleted)
                    {
                        object deletedEntity = FindEntity(
                            set,
                            keys,
                            row,
                            DataRowVersion.Original);

                        if (deletedEntity != null)
                        {
                            set.Remove(deletedEntity);
                        }

                        continue;
                    }

               
                    if (row.RowState == DataRowState.Added)
                    {
                        object newEntity =
                            Activator.CreateInstance(entityType);

                        CopyValues(
                            row,
                            newEntity,
                            properties,
                            DataRowVersion.Current);

                        set.Add(newEntity);
                    }

            
                    else if (row.RowState == DataRowState.Modified)
                    {
                        object existingEntity = FindEntity(
                            set,
                            keys,
                            row,
                            DataRowVersion.Original);

                        if (existingEntity == null)
                        {
                            throw new Exception(
                                "Не найдена запись для изменения в таблице "
                                + table);
                        }

                        CopyValues(
                            row,
                            existingEntity,
                            properties,
                            DataRowVersion.Current);
                    }
                }

                db.SaveChanges();
            }

            data.AcceptChanges();
        }

 
        public void DeleteSelected(string table, DataRow row)
        {
            CheckTable(table);

            if (row == null)
            {
                throw new ArgumentNullException("row");
            }

            using (var db = new ShoeStoreEntities())
            {
                Type entityType = GetEntityType(table);

                DbSet set = db.Set(entityType);

                List<PropertyInfo> keys =
                    GetKeyProperties(table, entityType);

                object entity = FindEntity(
                    set,
                    keys,
                    row,
                    DataRowVersion.Current);

                if (entity == null)
                {
                    throw new Exception(
                        "Запись не найдена в таблице " + table);
                }

                set.Remove(entity);

                db.SaveChanges();
            }
        }

        private static object FindEntity(
            DbSet set,
            List<PropertyInfo> keys,
            DataRow row,
            DataRowVersion version)
        {
            List<object> items =
                ((IEnumerable)set).Cast<object>().ToList();

            foreach (object item in items)
            {
                bool match = true;

                foreach (PropertyInfo key in keys)
                {
                    if (!row.Table.Columns.Contains(key.Name))
                    {
                        match = false;
                        break;
                    }

                    object expected = row[key.Name, version];

                    if (expected == DBNull.Value)
                    {
                        match = false;
                        break;
                    }

                    object actual = key.GetValue(item, null);

                    object converted = ConvertValue(
                        expected,
                        key.PropertyType);

                    if (!Equals(converted, actual))
                    {
                        match = false;
                        break;
                    }
                }

                if (match)
                {
                    return item;
                }
            }

            return null;
        }

      
        private static void CopyValues(
            DataRow row,
            object entity,
            List<PropertyInfo> properties,
            DataRowVersion version)
        {
            foreach (PropertyInfo property in properties)
            {
                if (!row.Table.Columns.Contains(property.Name))
                    continue;

                if (!property.CanWrite)
                    continue;

                object value = row[property.Name, version];

                if (value == DBNull.Value)
                {
                    Type underlying =
                        Nullable.GetUnderlyingType(property.PropertyType);

                    if (underlying != null ||
                        !property.PropertyType.IsValueType)
                    {
                        property.SetValue(entity, null, null);
                    }

                    continue;
                }

                object converted = ConvertValue(
                    value,
                    property.PropertyType);

                property.SetValue(entity, converted, null);
            }
        }

 
        private static object ConvertValue(
            object value,
            Type targetType)
        {
            if (value == null || value == DBNull.Value)
                return null;

            Type actualType =
                Nullable.GetUnderlyingType(targetType)
                ?? targetType;

            if (actualType.IsEnum)
            {
                return Enum.ToObject(actualType, value);
            }

            if (actualType == typeof(Guid))
            {
                return value is Guid
                    ? value
                    : Guid.Parse(value.ToString());
            }

            if (actualType == typeof(DateTime))
            {
                return Convert.ToDateTime(value);
            }

            if (actualType == typeof(string))
            {
                return Convert.ToString(value);
            }

            return Convert.ChangeType(value, actualType);
        }

        private static Type GetEntityType(string table)
        {
            string entityName;

            switch (table)
            {
                case "Categories":
                    entityName = "Category";
                    break;

                case "Customers":
                    entityName = "Customer";
                    break;

                case "Manufacturers":
                    entityName = "Manufacturer";
                    break;

                case "OrderItems":
                    entityName = "OrderItem";
                    break;

                case "Orders":
                    entityName = "Order";
                    break;

                case "PickupPoints":
                    entityName = "PickupPoint";
                    break;

                case "Products":
                    entityName = "Product";
                    break;

                case "ProductSizes":
                    entityName = "ProductSize";
                    break;

                case "Roles":
                    entityName = "Role";
                    break;

                case "Suppliers":
                    entityName = "Supplier";
                    break;

                case "Users":
                    entityName = "User";
                    break;

                default:
                    throw new Exception(
                        "Неизвестная таблица: " + table);
            }

            Type type = typeof(ShoeStoreEntities)
                .Assembly
                .GetTypes()
                .FirstOrDefault(t =>
                    t.Namespace == "ShoeStore" &&
                    t.Name == entityName);

            if (type == null)
            {
                throw new Exception(
                    "Не найдена сущность модели: " + entityName);
            }

            return type;
        }

        
        private static List<PropertyInfo> GetScalarProperties(Type type)
        {
            return type.GetProperties(
                    BindingFlags.Public | BindingFlags.Instance)
                .Where(p =>
                    p.CanRead &&
                    p.CanWrite &&
                    (
                        p.PropertyType.IsPrimitive ||
                        p.PropertyType.IsEnum ||
                        p.PropertyType == typeof(string) ||
                        p.PropertyType == typeof(decimal) ||
                        p.PropertyType == typeof(DateTime) ||
                        p.PropertyType == typeof(Guid) ||
                        Nullable.GetUnderlyingType(p.PropertyType) != null
                    ))
                .ToList();
        }

        private static List<PropertyInfo> GetKeyProperties(
            string table,
            Type type)
        {
            string[] names;

            switch (table)
            {
                case "Products":
                    names = new[] { "Article" };
                    break;

                case "ProductSizes":
                    names = new[] { "Article", "Size" };
                    break;

                case "OrderItems":
                    names = new[] { "OrderID", "Article" };
                    break;

                default:
                    names = new[] { type.Name + "ID" };
                    break;
            }

            List<PropertyInfo> keys = names
                .Select(name => type.GetProperty(name))
                .Where(property => property != null)
                .ToList();

            if (keys.Count != names.Length)
            {
                throw new Exception(
                    "Не удалось определить первичный ключ таблицы "
                    + table);
            }

            return keys;
        }

        private static void CheckTable(string table)
        {
            if (string.IsNullOrWhiteSpace(table) ||
                !TableNames.Contains(table))
            {
                throw new ArgumentException(
                    "Таблица не входит в модель ShoeStore.");
            }
        }
    }
}
