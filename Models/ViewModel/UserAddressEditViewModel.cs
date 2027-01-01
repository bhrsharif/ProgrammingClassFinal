using System.ComponentModel.DataAnnotations;
namespace ProgrammingClassFinal.Models.ViewModels
{
    public class UserAddressEditViewModel
    {
        public int Id { get; set; }

        [Display(Name = "نام")]
        [Required(ErrorMessage = "نام را وارد کنید")]
        [MaxLength(200, ErrorMessage = "نام نمی‌تواند بیشتر از 200 کاراکتر باشد")]
        public string Name { get; set; }

        [Display(Name = "نام خانوادگی")]
        [Required(ErrorMessage = "نام خانوادگی را وارد کنید")]
        [MaxLength(200, ErrorMessage = "نام خانوادگی نمی‌تواند بیشتر از 200 کاراکتر باشد")]
        public string Family { get; set; }

        [Display(Name = "شماره تماس")]
        [Required(ErrorMessage = "شماره تماس را وارد کنید")]
        [RegularExpression(@"[0-9]+", ErrorMessage = "لطفا فقط کاراکتر عددی به صورت انگلیسی وارد نمایید")]
        [MinLength(11, ErrorMessage = "شماره تماس باید 11 رقم باشد")]
        [MaxLength(11, ErrorMessage = "شماره تماس باید 11 رقم باشد")]
        public string PhoneNumber { get; set; }

        [Display(Name = "ایمیل")]
        [DataType(DataType.EmailAddress)]
        [MaxLength(256, ErrorMessage = "ایمیل نمی‌تواند بیشتر از 256 کاراکتر باشد")]
        public string? Email { get; set; }

        [Display(Name = "استان")]
        [Required(ErrorMessage = "استان را انتخاب کنید")]
        public int ProvinceId { get; set; }

        [Display(Name = "شهر")]
        [Required(ErrorMessage = "شهر را انتخاب کنید")]
        public int CityId { get; set; }

        [Display(Name = "کد پستی")]
        [Required(ErrorMessage = "کد پستی را وارد کنید")]
        [RegularExpression(@"[0-9]+", ErrorMessage = "لطفا فقط کاراکتر عددی به صورت انگلیسی وارد نمایید")]
        [MinLength(10, ErrorMessage = "کد پستی باید 10 رقم باشد")]
        [MaxLength(10, ErrorMessage = "کد پستی باید 10 رقم باشد")]
        public string PostalCode { get; set; }

        [Display(Name = "آدرس")]
        [Required(ErrorMessage = "آدرس را وارد کنید")]
        [MaxLength(1000, ErrorMessage = "آدرس نمی‌تواند بیشتر از 1000 کاراکتر باشد")]
        public string Address { get; set; }
    }
}