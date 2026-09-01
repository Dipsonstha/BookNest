using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace DapperCrud.InterfaceCRUD
{
    public interface IColumnNameResolver
    {
        string ResolveColumnName(PropertyInfo propertyInfo);
    }
}
