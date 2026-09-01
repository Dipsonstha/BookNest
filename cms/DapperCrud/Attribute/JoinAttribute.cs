using DapperCrud.ENUM;
using System;
using System.Collections.Generic;
using System.Text;

namespace DapperCrud.Attribute
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class JoinAttribute : System.Attribute
    {
        public Type TableName { get; set; }
        public string At { get; set; }
        public JoinType JoinType { get; set; }
    }
    public class GetFromAttribute : System.Attribute
    {
        public Type TableName { get; set; }
    }
}
