using PgrogrammingClass.Core.Utilitty;
using System.ComponentModel.DataAnnotations;

namespace ProgrammingClassFinal.Models.ViewModel
{
    public class ProductCommentCreateViewModel
    {
        [Display(Name = "نام و نام خانوادگی")]
        [MaxLength(100, ErrorMessage = ErrMsgCore.MaxLenghtMsg)]
        [Required(AllowEmptyStrings = false, ErrorMessage = ErrMsgCore.RequierdMsg)]
        public string NameAndFamily { get; set; }

        [Display(Name = "شماره موبایل")]
        [MaxLength(15, ErrorMessage = ErrMsgCore.MaxLenghtMsg)]
        [Required(AllowEmptyStrings = false, ErrorMessage = ErrMsgCore.RequierdMsg)]
        public string PhoneNumber { get; set; }

        [Display(Name = "ایمیل")]
        [EmailAddress(ErrorMessage = "ایمیل معتبر نیست")]
        [MaxLength(100, ErrorMessage = ErrMsgCore.MaxLenghtMsg)]
        public string? Email { get; set; }

        [Display(Name = "امتیاز")]
        [Range(1, 5, ErrorMessage = "امتیاز باید بین ۱ تا ۵ باشد")]
        public int Rating { get; set; } = 5;

        [Display(Name = "متن نظر")]
        [MaxLength(1000, ErrorMessage = ErrMsgCore.MaxLenghtMsg)]
        [Required(AllowEmptyStrings = false, ErrorMessage = ErrMsgCore.RequierdMsg)]
        public string Comment { get; set; }

        [Required(ErrorMessage = ErrMsgCore.RequierdMsg)]
        [Range(1, int.MaxValue, ErrorMessage = "محصول نامعتبر است")]
        public int ProductId { get; set; }
    }
}