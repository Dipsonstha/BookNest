using System;
using System.Collections.Generic;
using System.Text;

namespace DapperCrud.InterfaceCRUD
{
    public interface ITableNameResolver
    {
        string ResolveTableName(Type type);
    }
}
