using DNTCaptcha.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PgrogrammingClass.Core.Domain;
using PgrogrammingClass.Data.DataContext;
using ProgramingCalssProject.Models;
using ProgramingClassFinal.Models.Utillity;
using ProgrammingClassFinal.Models.ViewModel;

namespace ProgramingCalssProject.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IpersianDateTime _dt;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IDNTCaptchaValidatorService _dNTCaptchaValidatorService;
        private readonly DNTCaptchaOptions _dNTCaptchaOptions;

        public AccountController(
            ApplicationDbContext context,
            IpersianDateTime dt,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IDNTCaptchaValidatorService dNTCaptchaValidatorService,
            DNTCaptchaOptions dNTCaptchaOptions)
        {
            _context = context;
            _dt = dt;
            _userManager = userManager;
            _signInManager = signInManager;
            _dNTCaptchaValidatorService = dNTCaptchaValidatorService;
            _dNTCaptchaOptions = dNTCaptchaOptions;
        }


        [Authorize]
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(HttpContext.User);

            return View(currentUser);
        }


        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Index(ApplicationUser model, int Year, int Month, int Day)
        {
            var currentUser = await _userManager.GetUserAsync(HttpContext.User);

            if (Year > 0 && Month > 0 && Day > 0)
            {
                currentUser.Birthday = _dt.Gregorian(Year, Month, Day, 0, 0);
            }
            currentUser.LastIpAddress = Request.HttpContext.Connection.RemoteIpAddress.ToString();
            currentUser.Name = model.Name;
            currentUser.Gender = model.Gender;
            currentUser.Email = model.Email;
            currentUser.Family = model.Family;

            _context.Update(currentUser);
            await _context.SaveChangesAsync();

            return View(currentUser);
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model,string DNT_CaptchaInputText)
        {
            if (!ModelState.IsValid)
            {
                TempData["W"] = ErrMsg.ComplateInfo;
                return View();
            }
            if (!_dNTCaptchaValidatorService.HasRequestValidCaptchaEntry())
            {
                model.PasswordHash = "";
                model.ConfirmedPasswordHash = "";
                TempData["W"] = "کد امنیتی وارد شده صحیح نیست";
                return View(model);
            }
            var existingUser = await _userManager.FindByNameAsync(model.PhoneNumber);
            if (existingUser != null)
            {
                TempData["W"] = "شما قبلا با این شماره موبایل ثبت نام کرده‌اید";
                return View(model);
            }

            Random rnd = new Random();

            ApplicationUser applicationUser = new ApplicationUser()
            {
                LastIpAddress = Request.HttpContext.Connection.RemoteIpAddress.ToString(),
                Birthday = _dt.Gregorian(model.Year, model.Month, model.Day, 0, 0),
                CodeCounter = 1,
                MobileConfirmCode = rnd.Next(1000, 9999),
                Email = model.Email,
                SendDate = DateTime.Now,
                CreateDate = DateTime.Now,
                EmailConfirmed = false,
                Family = model.Family,
                Gender = model.Gender,
                Name = model.Name,
                ModifyDate = DateTime.Now,
                NormalizedEmail = model.Email.ToUpper(),
                UserName = model.PhoneNumber,
                PhoneNumberConfirmed = false,
                NormalizedUserName = model.PhoneNumber.ToUpper(),
                PhoneNumber = model.PhoneNumber,
                TwoFactorEnabled = false
            };

            var registerResult = await _userManager.CreateAsync(applicationUser, model.PasswordHash);
            if (!registerResult.Succeeded)
            {
                TempData["W"] = string.Join(" | ", registerResult.Errors.Select(e => e.Description));
                return View(model);
            }
            await _userManager.AddToRoleAsync(applicationUser, "USER");

            var  sendsms = new SendSms();

            ActivationCodeModel activationCodeModel = new ActivationCodeModel()
            {
                AccessHash = " 1c738e0e - 4f10 - 4299 - bdaa - 1cff6eb84908",
                PatternId = "1825564654",
                token1 = model.Name,
                Mobile = model.PhoneNumber,
                UserGroupID = "23132123",
                SendDateInTimeStamp = 1,
                username = "231313",
                password = "231321",
            };


            var result = sendsms.SendSmsViaRayeganSms(activationCodeModel);
            if (result != "Ok")
            {
                TempData["W"] = result;
                return View();
            }
            ///در این قسمت کد های مربوط به ارسال ایمیل تایید را بنویسید

            TempData["S"] = "ثبت نام شما موفقیت آمیز بود، لطفا به بخش تایید موبایل رفته و شماره موبایل خود را تایید نمایید";

            return RedirectToAction(nameof(ConfirmMobile));
        }

        public IActionResult ConfirmMobile()
        {
            return View();
        }


        [HttpPost]
        public async Task<IActionResult> ConfirmMobile(ConfirmMobileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["W"] = ErrMsg.ComplateInfo;
                return View();
            }
            var user = _context.TblUser.Where(a => a.UserName == model.PhoneNumber).SingleOrDefault();
            if (user == null)
            {
               TempData["W"] = ErrMsg.IncorrectInformation;
               return View();
            }
           if (user.PhoneNumberConfirmed)
            {
                TempData["W"] = "شماره موبایل شما قبلا تایید شده است، لطفا از بخش ورورد وارد سامانه شوید";
                return RedirectToAction(nameof(LogIn));
            }
            if (model.Code != user.MobileConfirmCode)
            {
                TempData["W"] = "کد تایید وارد شده صحیح نمیباشد، لطفا مجددا اقدام نمایید";
                return View();
            }

           user.PhoneNumberConfirmed = true;

            _context.Update(user);
            await _context.SaveChangesAsync();


           TempData["S"] = "شماره شما با موفقیت تایید شد";
            return View();
        }


        public IActionResult LogIn()
        {
           return View();
        }


        [HttpPost]
        public async Task<IActionResult> LogIn(LogInViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["W"] = ErrMsg.ComplateInfo;
                return View();
            }
            var user = _userManager.Users.Where(a => a.UserName == model.PhoneNumber).SingleOrDefault();

            if (user == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return View();
            }

            if (!user.PhoneNumberConfirmed)
            {
                TempData["W"] = "شماره موبایل شما تایید نشده است، لطفا شماره خود را تایید نمایید";
                return RedirectToAction(nameof(ConfirmMobile));
            }

            var result = await _signInManager.PasswordSignInAsync(user, model.Password, true, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                var cookies = HttpContext.Request.Cookies;
                string cookiBaseket = cookies.Where(a => a.Key == "ProgrammingCalssShoppingcart").SingleOrDefault().Value;
                if (cookiBaseket == null)
                {
                    TempData["S"] = "شما با موفقیت وارد سامانه شدید";
                    return RedirectToAction("Index", "Home");
                }

                // فقط سبدی که هنوز مهمانه (UserId نداره) میتونه به این کاربر منتقل بشه
                // وگرنه اگه این کوکی از یه کاربرِ لاگین‌شده‌ی قبلی روی همین مرورگر باقی مونده باشه
                // (مثلا چون Logout کوکی رو پاک نمیکرد)، سبد اون کاربر به اشتباه مالِ این کاربر جدید میشد
                var shoppingcart = _context.TblShoppingcart
                    .Where(a => a.Cookie == cookiBaseket && a.UserId == null && !a.IsPaied && !a.IsSentToBank)
                    .Include(a => a.TblShoppingCartDetails)
                    .SingleOrDefault();

                if (shoppingcart == null)
                {
                    // یا کوکی به هیچ سبدی اشاره نمیکرد، یا سبدی که پیدا شد از قبل مال یه کاربر دیگه بود
                    // -> در هر دو حالت نباید بهش دست بزنیم؛ کوکی قدیمی رو هم پاک میکنیم تا گیج‌کننده نمونه
                    Response.Cookies.Delete("ProgrammingCalssShoppingcart");
                    TempData["S"] = "شما با موفقیت وارد سامانه شدید";
                    return RedirectToAction("Index", "Home");
                }

                // اگه این کاربر از قبل یه سبد خرید فعال دیگه هم داشته باشه، دو تا سبد فعال همزمان
                // نداشته باشیم (چون جاهای دیگه با SingleOrDefault میخونن و اکسپشن میخوره)
                var existingUserCart = _context.TblShoppingcart
                    .Where(a => a.UserId == user.Id && !a.IsPaied && !a.IsSentToBank && a.Id != shoppingcart.Id)
                    .Include(a => a.TblShoppingCartDetails)
                    .SingleOrDefault();

                if (existingUserCart != null)
                {
                    // آیتم‌های سبد مهمان رو به سبدِ اصلیِ کاربر منتقل میکنیم (merge)
                    foreach (var detail in shoppingcart.TblShoppingCartDetails.ToList())
                    {
                        var alreadyInCart = existingUserCart.TblShoppingCartDetails
                            .SingleOrDefault(a => a.ProductId == detail.ProductId);

                        if (alreadyInCart == null)
                        {
                            detail.ShoppingCartId = existingUserCart.Id;
                            _context.Update(detail);
                        }
                        else
                        {
                            _context.TblShoppingCartDetails.Remove(detail);
                        }
                    }

                    _context.TblShoppingcart.Remove(shoppingcart);
                    await _context.SaveChangesAsync();

                    var syncCookiOpt = new CookieOptions()
                    {
                        Expires = DateTime.Now.AddMonths(3),
                        HttpOnly = true,
                        Secure = true,
                        SameSite = SameSiteMode.Lax
                    };
                    HttpContext.Response.Cookies.Append("ProgrammingCalssShoppingcart", existingUserCart.Cookie, syncCookiOpt);
                }
                else
                {
                    shoppingcart.UserId = user.Id;
                    _context.Update(shoppingcart);
                    await _context.SaveChangesAsync();
                }

                TempData["S"] = "شما با موفقیت وارد سامانه شدید";
                return RedirectToAction("Index", "Home");
            }

            TempData["W"] = "نام کاربری یا کلمه عبور شما صحیح نمیباشد";
            return View();
        }


        public async Task<IActionResult> LogOut()
        {
            await _signInManager.SignOutAsync();
            Response.Cookies.Delete("ProgrammingCalssShoppingcart");
            return RedirectToAction("Index", "Home");
        }
        [Authorize]
        public async Task<IActionResult> ChengePass()
        {
            return View();
        }
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ChengePass(ChangePass model)
        {
            if (!ModelState.IsValid)
            {
                TempData["W"] = ErrMsg.ComplateInfo;
                return View();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var result = await _userManager.ChangePasswordAsync(currentUser, model.OldPassword, model.NewPassword);

            if (!result.Succeeded)
            {
                TempData["W"] = result.Errors;
                return View();
            }

            await _signInManager.RefreshSignInAsync(currentUser);

            TempData["S"] = "کلمه عبور شما با موفقیت تغییر کرد";

            return View();
        }


        #region Json

        [HttpPost]
        public JsonResult DuplicateMobile(string PhoneNumber)
        {
            if (PhoneNumber == null || PhoneNumber == string.Empty)
                return Json(false);

            if (_context.TblUser.Where(a => a.PhoneNumber == PhoneNumber).SingleOrDefault() != null)
                return Json(false);

            return Json(true);
        }

        [HttpPost]
        public JsonResult DuplicateEmail(string Email)
        {
            if (Email == null || Email == string.Empty)
                return Json(false);

            if (_context.TblUser.Where(a => a.Email == Email).SingleOrDefault() != null)
                return Json(false);

            return Json(true);
        }
        #endregion



    }
}