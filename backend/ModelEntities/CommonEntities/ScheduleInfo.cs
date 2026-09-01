using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DapperCrud.Attribute;

namespace ModelEntities.CommonEntities
{
    [Table("Schedule")]
    public sealed class ScheduleInfo : CrudCommonInfo
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [UpcomingDateValidation(ErrorMessage = "VisitDate must be an upcoming date.")]
        public DateTime VisitDate { get; set; }

        [Required]
        public string FullName { get; set; }

        [Required]
        public string PhoneNumber { get; set; }

        [Required]
        public string Email { get; set; }

        public string InfoOption { get; set; } = string.Empty;

        public string VisitedRemarks { get; set; } = string.Empty;
        //[IgnoreAll]
        //public string captach { get; set; }

    }

    public sealed class AdminScheduleInfo
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public DateTime VisitDate { get; set; }
        public bool IsActive { get; set; }

        public string VisitedRemarks { get; set; } = string.Empty;
    }


    public sealed class SummarySchedule
    {
        public IEnumerable<ScheduleInfo> List { get; set; }
        public FilterInfo Filter { get; set; } = new();
    }

    public class UpcomingDateValidation : ValidationAttribute
    {
        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value is DateTime date && date.Date <= DateTime.Now.Date)
            {
                return new ValidationResult(ErrorMessage ?? "The date must be in the future.");
            }
            return ValidationResult.Success;
        }
    }
}
