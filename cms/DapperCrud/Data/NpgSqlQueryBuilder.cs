using DapperCrud.InterfaceCRUD;
using System;
using System.Collections.Generic;
using System.Text;

namespace DapperCrud.Data
{
    public sealed class NpgSqlQueryBuilder : QueryBuilder
    {
        public NpgSqlQueryBuilder(ISQLTemplate template, ITableNameResolver tblresolver, IColumnNameResolver colresolver)
          : base(template, tblresolver, colresolver)
        {
        }
        public NpgSqlQueryBuilder(ISQLTemplate template)
            : base(template)
        {
        }
    }
}
