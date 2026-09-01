using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModelEntities.SystemManageModel
{
    [Table("Users")]
    public class Users
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FacebookUserId { get; set; }

        [Required]
        public string AccessToken { get; set; }

        public string LongLivedToken { get; set; }

        public DateTime? TokenExpiryDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public List<UserPage> UserPages { get; set; }
    }
}
