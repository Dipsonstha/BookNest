using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.PageListing
{
    public class PageListed<T> : List<T>
    {
        public int Next
        {
            get; set;
        }
        public int Prev
        {
            get; set;
        }
        public int PageNumber { get; set; } // page  list 
        public int FetchNumber { get; set; } //total row of list
        public int TotalPage { get; set; } // get list by database
        public bool HasPreviousPage
        {
            get; set;
        }
        public PageListed()
        {

        }
        public PageListed(IList<T> items, int PageNumber, int FetchNumber)
        {
            this.PageNumber = PageNumber; //0-10
            this.FetchNumber = FetchNumber;  // no. of data we want
            if (items != null)
            {
                TotalListCount = items.Count;
                TotalPage = items.Count;
                this.AddRange(items);
            }
            else
            {
                TotalPage = 0;
            }
        }
        public bool HasNextPage
        {
            get; set;
        }
        public int TotalListCount { get; set; }
        public PageListed<T> CreateListForView()
        {
            var lst = new PageListed<T>(this, PageNumber, FetchNumber);

            //PageNumber = PageNumber == 0 ? 0 : PageNumber - 10;
            if (PageNumber < 0)
            {
                PageNumber = 0;
            }
            this.Prev = PageNumber == 0 ? 0 : PageNumber - (FetchNumber - 1);
            HasPreviousPage = (PageNumber != 0);
            lst.HasPreviousPage = HasPreviousPage;

            this.Next = PageNumber + TotalPage - 1;
            if (this.Next < 0)
            {
                this.Next = 0;
            }
            HasNextPage = (TotalPage == FetchNumber);
            lst.HasNextPage = HasNextPage;
            lst.Next = Next;
            lst.Prev = Prev;

            if (lst.Count != 0 && lst.Count == FetchNumber)
            {
                lst.Remove(lst[FetchNumber - 1]);
            }

            return lst;
        }
        public PageListed<T> CreateListForView(List<T> item, int PageNumber, int FetchNumber)
        {
            return new PageListed<T>(item, PageNumber, FetchNumber);
        }
    }
}
