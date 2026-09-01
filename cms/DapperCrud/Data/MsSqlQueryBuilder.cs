using DapperCrud.InterfaceCRUD;
using System;
using System.Collections.Generic;
using System.Text;

namespace DapperCrud.Data
{
    public sealed class MsSqlQueryBuilder : QueryBuilder
    {
        public MsSqlQueryBuilder(ISQLTemplate template, ITableNameResolver tblresolver, IColumnNameResolver colresolver)
          : base(template, tblresolver, colresolver)
        {
        }
        public MsSqlQueryBuilder(ISQLTemplate template)
         : base(template)
        {
        }
    }
}
