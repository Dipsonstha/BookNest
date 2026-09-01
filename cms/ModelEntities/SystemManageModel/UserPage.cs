//using System;
//using System.ComponentModel.DataAnnotations;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace ModelEntities.SystemManageModel
//{
//    [Table("UserPages")]
//    public class UserPages
//    {
//        [Key]
//        public int Id { get; set; }

//        [ForeignKey("User")]
//        public int UserId { get; set; }

//        public User User { get; set; }

//        [Required]
//        [StringLength(100)]
//        public string PageId { get; set; }

//        [Required]
//        [StringLength(255)]
//        public string PageName { get; set; }

//        [Required]
//        public string PageAccessToken { get; set; }

//        public DateTime CreatedAt { get; set; } = DateTime.Now;
//    }
//}
