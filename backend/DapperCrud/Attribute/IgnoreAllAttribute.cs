using System;
using System.Collections.Generic;
using System.Text;

namespace DapperCrud.Attribute
{
    [AttributeUsage(AttributeTargets.Property)]
    public class IgnoreAllAttribute : System.Attribute
    {
    }
}
