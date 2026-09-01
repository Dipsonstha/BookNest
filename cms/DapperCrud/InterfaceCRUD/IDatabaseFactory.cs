using DapperCrud.Data;
using DapperCrud.ENUM;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace DapperCrud.InterfaceCRUD
{
    public interface IDatabaseFactory :IDisposable
    {
        IDbConnection Db { get; }
        Dialect Dialect { get; }
        QueryBuilder QueryBuilder { get; }
        IDbConnection GetConnection();
        ILogger DbLogger { get; set; }
    }
}
