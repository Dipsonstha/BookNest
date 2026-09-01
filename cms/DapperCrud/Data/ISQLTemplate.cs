using System;
using System.Collections.Generic;
using System.Text;

namespace DapperCrud.Data
{
    public interface ISQLTemplate
    {
        string Select { get; }
        string IdentitySql { get; }
        string IdentityGuidSql { get; }
        string PaginatedSql { get; }
        string Encapsulation { get; }
    }
}
