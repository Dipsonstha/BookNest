using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Text;

namespace DapperCrud.Components
{
    public abstract class KachuwaViewComponent: ViewComponent
    {
        public abstract string DisplayName { get; }

        public abstract bool IsVisibleOnUI { get; }
    }
}
