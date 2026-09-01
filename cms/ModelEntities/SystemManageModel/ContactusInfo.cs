using DapperCrud.Attribute;
using ModelEntities.CommonEntities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace ModelEntities.SystemManageModel
{
    [Table("ContactUs")]
    public sealed class ContactusInfo: CrudCommonInfo
    {
        [Key]
        public Guid Id { get; set; }
        [Required]
        public string FirstName { get; set; }
        [Required]
        public string LastName { get; set; }
        
        public string FullName { get; set; }
        [Required]
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public string Subject { get; set; }
        public string Message { get; set; }
        public string Reply { get; set; }
        [IgnoreAll]
        public string captach {  get; set; } 
    }
    public sealed class SummaryContactUs
    {
        public IEnumerable<ContactusInfo> ListContactUs { get; set; }
        public NewFilterInfo Filter { get; set; } = new NewFilterInfo(); 
    }

}
