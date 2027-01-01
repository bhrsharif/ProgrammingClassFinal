using Azure;
using MellatPayment2ProgrammingClass;
using MellatPaymentForProgrammingClass;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Server.Kestrel;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PgrogrammingClass.Core.Domain;
using PgrogrammingClass.Data.DataContext;
using ProgramingCalssProject.Models;
using ProgrammingClass.Data.Migrations;
using ProgrammingClassFinal.Models.Getdata;
using ProgrammingClassFinal.Models.Options;
using SkiaSharp;
using static MellatPaymentForProgrammingClass.SaleServiceSoapClient;

namespace ProgrammingClassFinal.Controllers
{
    public class OrderController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IGetData _getData;
        private readonly IAntiforgery _antiforgery;
        private readonly ILogger<OrderController> _logger;
        private readonly MellatPaymentOptions _mellatOptions;

        public OrderController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IGetData getData,
            IAntiforgery antiforgery,
            ILogger<OrderController> logger,
            IOptions<MellatPaymentOptions> mellatOptions)
        {
            _userManager = userManager;
            _context = context;
            _getData = getData;
            _antiforgery = antiforgery;
            _logger = logger;
            _mellatOptions = mellatOptions.Value;
        }

        /// <summary>
        /// دیکشنری متمرکز کدهای خطای بانک ملت (سرویس Sale و Confirm).
        /// این متد جایگزین سه‌بار تکرارِ همین switch در نسخه‌ی قبلی کد شده تا:
        /// ۱) نگهداری کد راحت‌تر شود (فقط یک جا باید تغییر داد)
        /// ۲) خطر ناهماهنگی بین چند کپی از یک منطق از بین برود
        /// خروجی null یعنی بدون خطا (status == 0).
        /// </summary>
        private static string GetBankErrorMessage(int status)
        {
            switch (status)
            {
                case 0: return null;
                case -32768: return " خطاي ناشناخته رخ داده است";
                case -1552: return "برگشت تراکنش مجاز نمی باشد";
                case -1551: return "برگشت تراکنش قبلا اًنجام شده است ";
                case -1550: return "  برگشت تراکنش در وضعیت جاري امکان پذیر نمی باشد ";
                case -1549: return "زمان مجاز براي درخواست برگشت تراکنش به اتمام رسیده است ";
                case -1548: return "فراخوانی سرویس درخواست پرداخت قبض  ناموفق بود";
                case -1540: return "تایید تراکنش ناموفق می باشد ";
                case -1536: return "فراخوانی سرویس درخواست شارژ تاپ آپ ناموفق بود";
                case -1533: return "تراکنش قبلاً تایید شده است";
                case -1532: return "تراکنش از سوي پذیرنده تایید شد";
                case -1531: return "تایید تراکنش ناموفق امکان پذیر نمی باشد  ";
                case -1530: return "پذیرنده مجاز به تایید این تراکنش نمی باشد";
                case -1528: return "اطلاعات پرداخت یافت نشد";
                case -1527: return "انجام عملیات درخواست پرداخت تراکنش خرید ناموفق بود";
                case -1507: return "تراکنش برگشت به سوئیچ ارسال شد";
                case -1505: return "تایید تراکنش توسط پذیرنده انجام شد ";
                case -138: return "عملیات پرداخت توسط کاربر لغو شد ";
                case -132: return "مبلغ تراکنش کمتر از حداقل مجاز میباشد  ";
                case -131: return "نامعتبر می باشد Token  ";
                case -130: return "زمان منقضی شده است Token";
                case -128: return "معتبر نمی باشد IP قالب آدرس";
                case -127: return "آدرس اینترنتی معتبر نمی باشد";
                case -126: return "کد شناسایی پذیرنده معتبر نمی باشد  ";
                case -121: return "رشته داده شده بطور کامل عددي نمی باشد ";
                case -120: return "طول داده ورودي معتبر نمی باشد";
                case -119: return "سازمان نامعتبر می باشد ";
                case -118: return "مقدار ارسال شده عدد نمی باشد";
                case -117: return "طول رشته کم تر از حد مجاز می باشد";
                case -116: return "طول رشته بیش از حد مجاز می باشد";
                case -115: return "شناسه پرداخت نامعتبر می باشد";
                case -114: return "شناسه قبض نامعتبر می باشد";
                case -113: return "پارامتر ورودي خالی می باشد ";
                case -112: return "شماره سفارش تکراري است ";
                case -111: return "مبلغ تراکنش بیش از حد مجاز پذیرنده می باشد";
                case -108: return "قابلیت برگشت تراکنش براي پذیرنده غیر فعال می باشد";
                case -107: return " قابلیت ارسال تاییده تراکنش براي پذیرنده غیر فعال می باشد";
                case -106: return "قابلیت شارژ براي پذیرنده غیر فعال می باشد";
                case -105: return "قابلیت تاپ آپ براي پذیرنده غیر فعال می باشد";
                case -104: return "قابلیت پرداخت قبض براي پذیرنده غیر فعال می باشد";
                case -103: return "قابلیت خرید براي پذیرنده غیر فعال می باشد ";
                case -102: return "تراکنش با موفقیت برگشت داده شد ";
                case -101: return "پذیرنده اهراز هویت نشد ";
                case -100: return "پذیرنده غیرفعال می باشد";
                case -1: return "خطاي سرور Server Error ";
                case 1: return "صادرکننده ي کارت از انجام تراکنش صرف نظر کرد";
                case 2: return "عملیات تاییدیه این تراکنش قبلا باموفقیت  صورت پذیرفته است";
                case 3: return "پذیرنده ي فروشگاهی نامعتبر می باشد ";
                case 5: return "از انجام تراکنش صرف نظر شد ";
                case 6: return "بروز خطایی ناشناخته ";
                case 8: return "باتشخیص هویت دارنده ي کارت، تراکنش موفق می باشد";
                case 9: return "درخواست رسیده در حال پی گیري و انجام است";
                case 10: return "تراکنش با مبلغی پایین تر از مبلغ درخواستی  )کمبود حساب مشتري(پذیرفته شده است";
                case 12: return "تراکنش نامعتبر است";
                case 13: return "مبلغ تراکنش نادرست است";
                case 14: return "شماره کارت ارسالی نامعتبر است(وجود ندارد)";
                case 15: return "صادرکننده ي کارت نامعتبراست(وجود ندارد)";
                case 17: return "مشتري درخواست کننده حذف شده است Customer Cancellation ";
                case 20: return "در موقعیتی که سوئیچ جهت پذیرش تراکنش نیازمند پرس و جو از کارت است ممکن است درخواست از کارت(ترمینال) بنماید این پیام مبین نامعتبر بودن جواب است";
                case 21: return "خطا در ارسال به درگاه پرداخت: کد خطا 21";
                case 22: return "تراکنش مشکوك به بد عمل کردن(کارت، ترمینال ، دارنده کارت) بوده است لذا پذیرفته نشده است";
                case 30: return "قالب پیام داراي اشکال است  ";
                case 31: return "پذیرنده توسط سوئی پشتیبانی نمی شود  ";
                case 32: return "تراکنش به صورت غیر قطعی کامل شده است Completed Partially ";
                case 33: return "تاریخ انقضاي کارت سپري شده است  ";
                case 38: return "تعداد دفعات ورود رمزغلط بیش از حدمجاز است";
                case 39: return "کارت حساب اعتباري ندارد";
                case 40: return "عملیات درخواستی پشتیبانی نمی گردد ";
                case 41: return "کارت مفقودي می باشد  ";
                case 43: return "کارت مسروقه می باشد  ";
                case 45: return "قبض قابل پرداخت نمی باشد ";
                case 51: return "موجودي کافی نمی باشد ";
                case 54: return "تاریخ انقضاي کارت سپري شده است ";
                case 55: return "رمز کارت نا معتبر است";
                case 56: return "کارت نا معتبر است ";
                case 57: return "انجام تراکنش مربوطه توسط دارنده ي  کارت مجاز نمی باشد";
                case 58: return "انجام تراکنش مربوطه توسط پایانه ي انجام دهنده مجاز نمی باشد";
                case 59: return "کارت مظنون به تقلب است ";
                case 61: return "مبلغ تراکنش بیش از حد مجاز می باشد ";
                case 62: return "کارت محدود شده است ";
                case 63: return "تمهیدات امنیتی نقضگردیده است  ";
                case 65: return "تعداد درخواست تراکنش بیش از حد مجاز می باشد";
                case 68: return "پاسخ لازم براي تکمیل یا انجام تراکنش خیلی دیر رسیده است";
                case 69: return "تعداد دفعات تکرار رمز از حد مجاز گذشته است";
                case 75: return "تعداد دفعات ورود رمزغلط بیش از حدمجاز است";
                case 78: return "کارت فعال نیست ";
                case 79: return "حساب متصل به کارت نا معتبر است یا داراي اشکال است";
                case 80: return "درخواست تراکنش رد شده است ";
                case 81: return "کارت پذیرفته نشد ";
                case 83: return "سرویس دهنده سوئیچ کارت تراکنش را نپذیرفته است";
                case 84: return " Issuer Down-Slm";
                case 91: return "سیستم صدور مجوز انجام تراکنش موقتا غیر  فعال است و یا زمان تعیین شده براي صدو مجوز به پایان رسیده است";
                case 92: return " مقصد تراکنش پیدا نشد";
                case 93: return "امکان تکمیل تراکنش وجود ندارد ";
                default: return null;
            }
        }

        /// <summary>
        /// نقطه‌ی مرکزی و یکتا برای پیدا کردن سبد خرید فعلی.
        /// اگر کاربر لاگین کرده باشد، اولویت با سبدِ متصل به UserId است (چون منبع اصلی و پایدار هویت است)
        /// و در همین متد کوکی مرورگر هم با آن سینک می‌شود تا در فراخوانی‌های بعدی هم یکسان بمانند.
        /// اگر کاربر مهمان باشد (یا سبدی برای UserId پیدا نشود)، بر اساس کوکی جستجو می‌شود.
        /// همه‌ی اکشن‌های دیگر باید از همین متد استفاده کنند تا دیگر پیش نیاید
        /// که AddTocart یک سبد را ببیند و Index/بقیه‌ی اکشن‌ها سبد دیگری (یا هیچی) را.
        /// </summary>
        private async Task<TblShoppingcart> GetCurrentCartAsync(bool includeAddress = false)
        {
            TblShoppingcart cart = null;

            var currentUser = await _userManager.GetUserAsync(HttpContext.User);
            if (currentUser != null)
            {
                var query = _context.TblShoppingcart
                    .Where(a => a.UserId == currentUser.Id && !a.IsPaied && !a.IsSentToBank)
                    .Include(a => a.TblShoppingCartDetails)
                    .AsQueryable();

                if (includeAddress)
                {
                    query = query
                        .Include(a => a.TblUserAddresses)
                            .ThenInclude(addr => addr.TblCity)
                            .ThenInclude(city => city.TblProvince);
                }

                cart = query.SingleOrDefault();

                if (cart != null)
                {
                    // کوکی مرورگر را با کوکیِ سبدِ واقعیِ کاربر سینک می‌کنیم
                    // تا اکشن‌های دیگری که هنوز بر اساس کوکی کار می‌کنند هم همین سبد را ببینند.
                    var cookies = HttpContext.Request.Cookies;
                    string currentCookie = cookies.Where(a => a.Key == "ProgrammingCalssShoppingcart").SingleOrDefault().Value;
                    if (currentCookie != cart.Cookie)
                    {
                        var cookiOpt = new CookieOptions()
                        {
                            Expires = DateTime.Now.AddMonths(3),
                            HttpOnly = true,
                            Secure = true,
                            SameSite = SameSiteMode.Lax,
                            IsEssential= true
                        };
                        HttpContext.Response.Cookies.Append("ProgrammingCalssShoppingcart", cart.Cookie, cookiOpt);
                    }
                    return cart;
                }
            }

            // کاربر مهمان است، یا کاربر لاگین کرده ولی هنوز سبدی برایش ساخته نشده -> بر اساس کوکی
            var cookieList = HttpContext.Request.Cookies;
            string cookiBaseket = cookieList.Where(a => a.Key == "ProgrammingCalssShoppingcart").SingleOrDefault().Value;
            if (cookiBaseket == null)
                return null;

            var byCookieQuery = _context.TblShoppingcart
                .Where(a => a.Cookie == cookiBaseket && !a.IsPaied && !a.IsSentToBank)
                .Include(a => a.TblShoppingCartDetails)
                .AsQueryable();

            if (includeAddress)
            {
                byCookieQuery = byCookieQuery
                    .Include(a => a.TblUserAddresses)
                        .ThenInclude(addr => addr.TblCity)
                        .ThenInclude(city => city.TblProvince);
            }

            return byCookieQuery.SingleOrDefault();
        }

        public async Task<IActionResult> Index()
        {
            var shoppingcart = await GetCurrentCartAsync(includeAddress: true);
            if (shoppingcart == null)
            {
                Response.Cookies.Delete("ProgrammingCalssShoppingcart");
                TempData["W"] = "سبد خرید شما خالی است";
                return RedirectToAction("Index", "Home");
            }

            await RecalculateCartAsync(shoppingcart);

            shoppingcart = _context.TblShoppingcart.Where(a => a.Id == shoppingcart.Id)
     .Include(a => a.TblShoppingCartDetails)
     .Include(a => a.TblUserAddresses)
         .ThenInclude(addr => addr.TblCity)
         .ThenInclude(city => city.TblProvince)
     .SingleOrDefault();
            if (shoppingcart.TblShoppingCartDetails == null || !shoppingcart.TblShoppingCartDetails.Any())
            {
                Response.Cookies.Delete("ProgrammingCalssShoppingcart");
                TempData["W"] = "سبد خرید شما خالی است";
                return RedirectToAction("Index", "Home");
            }

            return View(shoppingcart);
        }
        private async Task RecalculateCartAsync(TblShoppingcart shoppingcart)
        {
            var cartDetails = _context.TblShoppingCartDetails
                .Where(a => a.ShoppingCartId == shoppingcart.Id)
                .ToList();

            foreach (var detail in cartDetails)
            {
                var product = _context.Tblproduct
                    .Where(a => a.Id == detail.ProductId && !a.IsDeleted)
                    .SingleOrDefault();

                // اگه محصول حذف شده یا موجودیش صفر شده، از سبد خرید حذفش کن
                if (product == null || product.StockQuantity == 0)
                {
                    _context.TblShoppingCartDetails.Remove(detail);
                    continue;
                }

                // قیمت و مشخصات رو همیشه از جدول محصول (منبع اصلی) بخون، نه از مقدار قدیمی سبد
                detail.Price = product.Price;
                detail.PriceWithOffCopon = product.Price;
                detail.ProductName = product.Title;
                detail.Weight = product.Weight;

                _context.Update(detail);
            }

            await _context.SaveChangesAsync();

            var remainingDetails = _context.TblShoppingCartDetails
                .Where(a => a.ShoppingCartId == shoppingcart.Id)
                .ToList();

            int priceWithoutOff = remainingDetails.Sum(a => a.Price * a.Count);
            int totalOff = shoppingcart.IsCoponSet
                ? (priceWithoutOff * shoppingcart.OffPercent) / 100
                : 0;

            shoppingcart.PriceWithoutOff = priceWithoutOff;
            shoppingcart.TotalPrice = priceWithoutOff - totalOff;

            _context.Update(shoppingcart);
            await _context.SaveChangesAsync();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromCart(string id)
        {
            var shoppingcart = await GetCurrentCartAsync();
            if (shoppingcart == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            // چک میکنیم که این آیتم واقعا مال همین سبد خرید کاربره (امنیتی)
            var detail = shoppingcart.TblShoppingCartDetails.SingleOrDefault(a => a.Id == id);
            if (detail == null)
            {
                TempData["W"] = "این محصول در سبد خرید شما یافت نشد";
                return RedirectToAction(nameof(Index));
            }

            _context.TblShoppingCartDetails.Remove(detail);
            await _context.SaveChangesAsync();

            // بعد از حذف، کل سبد خرید مجددا محاسبه میشود
            await RecalculateCartAsync(shoppingcart);

            TempData["S"] = "محصول از سبد خرید حذف شد";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<string> AddTocart([FromBody] int id)
        {
            try
            {
                await _antiforgery.ValidateRequestAsync(HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return "درخواست نامعتبر است، لطفا صفحه را رفرش کنید";
            }

            var product = _context.Tblproduct.Where(a => a.Id == id).SingleOrDefault();
            if (product == null)
            {
                return "محصولی یافت نشد";
            }
            if (product.StockQuantity == 0)
            {
                return "موجودی انبار این محصول به اتمام رسیده است";
            }
            var currentUser = await _userManager.GetUserAsync(HttpContext.User);

            //Guest User
            if (currentUser == null)
            {
                var cookies = HttpContext.Request.Cookies;
                string cookiBaseket = cookies.Where(a => a.Key == "ProgrammingCalssShoppingcart").SingleOrDefault().Value;
                

                //if user is a guest, then what is his shoppingcart cookie? 
                TblShoppingcart currentShoppingCart = null;
                if (cookiBaseket != null)
                {
                    currentShoppingCart = _context.TblShoppingcart
                        .Where(a => a.Cookie == cookiBaseket && !a.IsPaied && !a.IsSentToBank)
                        .Include(a => a.TblShoppingCartDetails)
                        .SingleOrDefault();
                }


                // there is no shoppingcart for this user/guest
                if (currentShoppingCart == null) // if there is no shoppingcart for this user whether there is no cookie at all or the shoppingcart is not found: create a new cookie
                {
                    var cookiOpt = new CookieOptions()
                    {
                        Expires = DateTime.Now.AddMonths(3),
                        HttpOnly = true,
                        Secure = true,
                        SameSite = SameSiteMode.Lax,
                        IsEssential=true
                    };
                    var cookivalue = Guid.NewGuid().ToString().Replace("-", "");
                    HttpContext.Response.Cookies.Append("ProgrammingCalssShoppingcart", cookivalue, cookiOpt);

                   // make a new record of the new shoppingcart with  the new cookie 
                    TblShoppingcart tblShoppingcart = new TblShoppingcart()
                    {
                        Cookie = cookivalue,
                        IsCoponSet = false,
                        CreateDate = DateTime.Now,
                        IsSentToBank = false,
                        IsPaied = false,
                        IsSentToUser = false,
                        Id = Guid.NewGuid().ToString()
                    };
                    _context.Add(tblShoppingcart);
                    _context.SaveChanges();


                    // now create a new item in this new shoppingcart
                    TblShoppingCartDetails tblShoppingCartDetails = new TblShoppingCartDetails()
                    {
                        Count = 1,
                        Price = product.Price,
                        PriceWithOffCopon = product.Price,
                        ShoppingCartId = tblShoppingcart.Id,
                        ProductId = id,
                        ProductName = product.Title,
                        Weight = product.Weight,
                        Id = Guid.NewGuid().ToString()
                    };
                    _context.Add(tblShoppingCartDetails);
                    _context.SaveChanges();

                    return "محصول با موفقیت به سبد خرید اضافه شد";
                }
                //this user/ guest already has a shoppingcart
                if (currentShoppingCart.TblShoppingCartDetails.Where(a => a.ProductId == id).SingleOrDefault() != null)
                {
                    return "این محصول قبلا به سبد خرید شما اضافه شده است ";
                }

                TblShoppingCartDetails tblShoppingCartDetails2 = new TblShoppingCartDetails()
                {
                    Count = 1,
                    Price = product.Price,
                    PriceWithOffCopon = product.Price,
                    ShoppingCartId = currentShoppingCart.Id,
                    ProductId = id,
                    ProductName = product.Title,
                    Weight = product.Weight,
                    Id = Guid.NewGuid().ToString()
                };
                _context.Add(tblShoppingCartDetails2);
                _context.SaveChanges();
                return "محصول با موفقیت به سبد خرید اضافه شد";
            }


            //logged-in user
            var userShoppingcart = _context.TblShoppingcart
                .Where(a => !a.IsPaied && !a.IsSentToBank && a.UserId == currentUser.Id)
                .Include(a => a.TblShoppingCartDetails)
                .SingleOrDefault();
            if (userShoppingcart == null)
            {
                var cookiOpt = new CookieOptions()
                {
                    Expires = DateTime.Now.AddMonths(3),
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Lax,
                    IsEssential=true
                };
                var cookivalue = Guid.NewGuid().ToString().Replace("-", "");
                HttpContext.Response.Cookies.Append("ProgrammingCalssShoppingcart", cookivalue, cookiOpt);
                TblShoppingcart tblShoppingcart = new TblShoppingcart()
                {
                    Cookie = cookivalue,
                    IsCoponSet = false,
                    CreateDate = DateTime.Now,
                    IsSentToBank = false,
                    IsPaied = false,
                    IsSentToUser = false,
                    UserId = currentUser.Id,
                    Id = Guid.NewGuid().ToString()
                };
                _context.Add(tblShoppingcart);
                _context.SaveChanges();

                TblShoppingCartDetails tblShoppingCartDetails = new TblShoppingCartDetails()
                {
                    Count = 1,
                    Price = product.Price,
                    PriceWithOffCopon = product.Price,
                    ShoppingCartId = tblShoppingcart.Id,
                    ProductId = id,
                    ProductName = product.Title,
                    Weight = product.Weight,
                    Id = Guid.NewGuid().ToString()
                };
                _context.Add(tblShoppingCartDetails);
                _context.SaveChanges();
                return "محصول با موفقیت به سبد خرید اضافه شد";
            }
            // checking whether current cookie is as the same as saved cookie in the shoppingcart of the user
            var currentCookies = HttpContext.Request.Cookies;
            string existingCookie = currentCookies.Where(a => a.Key == "ProgrammingCalssShoppingcart").SingleOrDefault().Value;
            if (existingCookie != userShoppingcart.Cookie)
            {
                var syncCookiOpt = new CookieOptions()
                {
                    Expires = DateTime.Now.AddMonths(3),
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Lax,
                    IsEssential=true
                };
                HttpContext.Response.Cookies.Append("ProgrammingCalssShoppingcart", userShoppingcart.Cookie, syncCookiOpt);
            }

            if (userShoppingcart.TblShoppingCartDetails.Where(a => a.ProductId == id).SingleOrDefault() != null)
            {
                return "این محصول قبلا به سبد خرید شما اضافه شده است ";
            }

            TblShoppingCartDetails tblShoppingCartDetails3 = new TblShoppingCartDetails()
            {
                Count = 1,
                Price = product.Price,
                PriceWithOffCopon = product.Price,
                ShoppingCartId = userShoppingcart.Id,
                ProductId = id,
                ProductName = product.Title,
                Weight = product.Weight,
                Id = Guid.NewGuid().ToString()
            };
            _context.Add(tblShoppingCartDetails3);
            _context.SaveChanges();
            return "محصول با موفقیت به سبد خرید اضافه شد";
        }
        [HttpPost]
        public async Task<PartialViewResult> GetShoppingcartData()
        {
            var shoppingcart = await GetCurrentCartAsync();
            var details = shoppingcart?.TblShoppingCartDetails
                          ?? new List<TblShoppingCartDetails>();

            return PartialView("_ShoppingcartPartial", details);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCount(int count, string id)
        {
            if (count <= 0)
            {
                TempData["W"] = "تعداد نمیتواند کمتر از 1 باشد";
                return RedirectToAction(nameof(Index));
            }

            // اول سبد خرید خودِ کاربر فعلی رو میگیریم (نه هر سبدی)
            var shoppingcart = await GetCurrentCartAsync();
            if (shoppingcart == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            // چک امنیتی: این آیتم باید واقعا متعلق به سبدِ همین کاربر باشه، وگرنه
            // یه کاربر میتونست با فرستادن id سبدِ خریدِ یه کاربر دیگه رو دستکاری کنه (IDOR)
            var shoppingCartdetails = shoppingcart.TblShoppingCartDetails.SingleOrDefault(a => a.Id == id);
            if (shoppingCartdetails == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            var product = _context.Tblproduct.Where(a => a.Id == shoppingCartdetails.ProductId).SingleOrDefault();
            if (product == null)
            {
                TempData["W"] = "این محصول دیگر موجود نیست";
                return RedirectToAction(nameof(Index));
            }

            if (product.StockQuantity < count)
            {
                TempData["W"] = "تعداد وارد شده از موجودی انبار بیشتر است، تعداد موجودی انبار این محصول " + product.StockQuantity + " است ";
                return RedirectToAction(nameof(Index));
            }

            shoppingCartdetails.Count = count;
            _context.Update(shoppingCartdetails);
            await _context.SaveChangesAsync();

            // بعد از تغییر تعداد، قیمت کل سبد باید دوباره محاسبه بشه
            await RecalculateCartAsync(shoppingcart);

            TempData["S"] = ErrMsg.Edited;
            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCopon(string copon)
        {
            var shoppingcart = await GetCurrentCartAsync();
            if (shoppingcart == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }
            var tblCopon = _context.TblOffCopon.Where(a => a.CoponName == copon).SingleOrDefault();

            if (tblCopon == null)
            {
                TempData["W"] = "کد تخفیف وارد شده صحیح نیست";
                return RedirectToAction(nameof(Index));
            }

            shoppingcart.OffPercent = tblCopon.Percent;
            shoppingcart.IsCoponSet = true;
            shoppingcart.OffCopon = tblCopon.CoponName;
            _context.Update(shoppingcart);
            await _context.SaveChangesAsync();

            TempData["S"] = "کد تخفیف شما با موفقیت اعمال گردید ";
            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAddress(int addressId)
        {
            var shoppingcart = await GetCurrentCartAsync(includeAddress: true);
            if (shoppingcart == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }
            var tblAddress = _context.TblUserAddresses.Where(a => a.Id == addressId && !a.IsDeleted).SingleOrDefault();

            if (tblAddress == null)
            {
                TempData["W"] = "آدرس وارد شده صحیح نیست";
                return RedirectToAction(nameof(Index));
            }
            var currentuser = await _userManager.GetUserAsync(HttpContext.User);

            // کاربر مهمان (بدون لاگین) نباید بتونه آدرس ثبت کنه، وگرنه خط بعدی
            // با NullReferenceException کرش میکنه
            if (currentuser == null)
            {
                TempData["W"] = "برای ثبت آدرس ابتدا وارد حساب کاربری خود شوید";
                return RedirectToAction(nameof(Index));
            }

            if (tblAddress.UserId.ToString() != currentuser.Id.ToString())
            {
                TempData["W"] = "ادرس وارد شده صحیح نیست";
                return RedirectToAction(nameof(Index));
            }

            shoppingcart.AddressId = addressId;
            _context.Update(shoppingcart);
            await _context.SaveChangesAsync();
            TempData["S"] = "آدرس با موفقیت ثبت گردید";
            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddShippingWay(string shippingWay)
        {
            var shoppingcart = await GetCurrentCartAsync(includeAddress: true);
            if (shoppingcart == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            var shippngList = shippingWay.Split(',');
            int price = Convert.ToInt32(shippngList[0]);
            string shippingPostWay = shippngList[1];

            ///نکته بسیار مهم ، در این قسمت حتما ما باید چک کنیم که روش ارسال انتخابی مشتری و قیمتی که در حال حاضر داریم
            ///با قیمت واقعی حتما یکی باشند و مشتری تخلفی انجام نداده باشد

            if (shoppingcart.TblUserAddresses == null)
            {
                TempData["W"] = "لطفا ابتدا آدرس خود را ثبت کنید";
                return RedirectToAction(nameof(Index));
            }

            var shippingcalculate =
                _getData.GetShippingWay(
                shoppingcart.TblUserAddresses.TblCity.ProvinceId,
                shoppingcart.TblShoppingCartDetails.Sum(a => a.Count * (int)a.Weight));

            if (shippingPostWay.Contains("پست سفارشی"))
            {
                var matched = shippingcalculate.Where(a => a.ShippingName.Contains("پست سفارشی")).SingleOrDefault();
                if (matched == null || matched.ShippingPrice != price)
                {
                    TempData["W"] = "هزینه پستی وارد شده معتبر نیست";
                    return RedirectToAction(nameof(Index));
                }
            }
            if (shippingPostWay.Contains("پست پیشتاز"))
            {
                var matched = shippingcalculate.Where(a => a.ShippingName.Contains("پست پیشتاز")).SingleOrDefault();
                if (matched == null || matched.ShippingPrice != price)
                {
                    TempData["W"] = "هزینه پستی وارد شده معتبر نیست";
                    return RedirectToAction(nameof(Index));
                }
            }

            shoppingcart.ShippingPrice = price;
            shoppingcart.ShippingWayName = shippingPostWay;
            _context.Update(shoppingcart);
            await _context.SaveChangesAsync();

            TempData["S"] = "شیوه ارسال شما ثبت گردید";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(string shoppingcartId)
        {
            var shoppingcart = await GetCurrentCartAsync(includeAddress: true);
            if (shoppingcart == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            var checkShoppingCart = await _context.TblShoppingcart.Where(a => a.Id == shoppingcartId).SingleOrDefaultAsync();
            if (checkShoppingCart == null || checkShoppingCart.Id != shoppingcart.Id)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            // قبل از پرداخت، حتما یکبار دیگه همه چیز از دیتابیس چک و بروزرسانی میشه
            await RecalculateCartAsync(shoppingcart);

            shoppingcart = _context.TblShoppingcart.Where(a => a.Id == shoppingcart.Id)
                .Include(a => a.TblShoppingCartDetails)
                .SingleOrDefault();

            if (shoppingcart.TblShoppingCartDetails == null || !shoppingcart.TblShoppingCartDetails.Any())
            {
                TempData["W"] = "سبد خرید شما خالی است";
                return RedirectToAction(nameof(Index));
            }

            foreach (var item in shoppingcart.TblShoppingCartDetails)
            {
                var product = _context.Tblproduct.Where(a => a.Id == item.ProductId).SingleOrDefault();
                if (product == null || product.StockQuantity == 0)
                {
                    TempData["W"] = "موجودی محصولی در سبد خرید شما به اتمام رسیده، لطفا مجددا بررسی نمایید";
                    return RedirectToAction(nameof(Index));
                }
                if (product.StockQuantity < item.Count)
                {
                    TempData["W"] = "موجودی " + product.Title + " کافی نیست، موجودی فعلی: " + product.StockQuantity;
                    return RedirectToAction(nameof(Index));
                }
            }

            int totalPrice = (shoppingcart.TotalPrice + shoppingcart.ShippingPrice) * 10;

            ///چهار متغیر زیر را باید از بانک دریافت نمایید و هرگز نباید در کد هاردکد شوند؛
            ///این‌ها از appsettings.json / User Secrets / Environment Variables خوانده می‌شوند
            ///(به کلاس MellatPaymentOptions و ثبت آن در Program.cs مراجعه کنید)

            ///ای دی درگاه پرداخت فروشگاه ما
            string terminalId = _mellatOptions.TerminalId;

            string username = _mellatOptions.Username;
            string password = _mellatOptions.Password;

            ///شناسه پرداخت کننده که صاحب پروژه از بانک میگیرد
            string PayerId = _mellatOptions.PayerId;
            int amount = totalPrice;
            DateTime dt = DateTime.Now;

            string date = string.Format("{0}{1}{2}", dt.Year, dt.Month, dt.Day);
            string time = string.Format("{0}{1}{2}", dt.Hour, dt.Minute, dt.Second);
            string localDate = date;
            string localTime = time;

            /// هر متنی حداکثر تا 1000 کاراکتر که طراح مایل به حفظ آنها برای هر تراکنش است
            string additionalData = shoppingcart.Id.ToString();

            string callBackUrl = _mellatOptions.CallBackUrl;
            var baseUrl = _mellatOptions.GatewayBaseUrl;

            //از این قسمت تمامی کد ها طبق مستندات درگاه پرداخت بانک ملت است

            // --- تولید CustomOrderNumber به‌صورت امن دربرابر race condition ---
            // به‌جای «تولید عدد تصادفی -> چک یکتایی -> در ادامه ذخیره»، این کار را در یک
            // حلقه‌ی retry-on-conflict انجام می‌دهیم. برای این‌که این روش واقعا اتمیک باشد
            // باید یک UNIQUE INDEX روی ستون CustomOrderNumber در دیتابیس وجود داشته باشد
            // (اگر هنوز اضافه نشده، حتما به مایگریشن اضافه کنید)، در غیر این صورت دو
            // درخواست هم‌زمان همچنان می‌توانند یک عدد تکراری را با هم پاس کنند.
            Random rnd = new Random();
            const int maxOrderNumberAttempts = 5;
            bool orderNumberSaved = false;

            for (int attempt = 0; attempt < maxOrderNumberAttempts && !orderNumberSaved; attempt++)
            {
                shoppingcart.CustomOrderNumber = rnd.Next(10000, 922337204).ToString();
                try
                {
                    _context.Update(shoppingcart);
                    await _context.SaveChangesAsync();
                    orderNumberSaved = true;
                }
                catch (DbUpdateException ex)
                {
                    // احتمالا برخورد با UNIQUE INDEX روی CustomOrderNumber؛ یک عدد دیگر امتحان کن
                    _logger.LogWarning(ex,
                        "Collision generating CustomOrderNumber for cart {CartId}, attempt {Attempt}",
                        shoppingcart.Id, attempt + 1);
                    _context.Entry(shoppingcart).State = EntityState.Unchanged;
                }
            }

            if (!orderNumberSaved)
            {
                _logger.LogError("Could not generate a unique CustomOrderNumber for cart {CartId} after {Attempts} attempts",
                    shoppingcart.Id, maxOrderNumberAttempts);
                TempData["W"] = "خطایی رخ داد، لطفا مجددا تلاش نمایید";
                return RedirectToAction(nameof(Index));
            }

            SaleServiceSoapClient saleServiceSoapClient = new SaleServiceSoapClient(SaleServiceSoapClient.EndpointConfiguration.SaleServiceSoap);
            ClientSaleRequestData clientSaleRequestData = new ClientSaleRequestData()
            {
                AdditionalData = additionalData,
                Amount = amount,
                LoginAccount = PayerId,
                OrderId = Convert.ToInt64(shoppingcart.CustomOrderNumber),
                CallBackUrl = callBackUrl,
                Originator = ""
            };

            SalePaymentRequestRequestBody salePaymentRequestRequestBody = new SalePaymentRequestRequestBody(clientSaleRequestData);

            SalePaymentRequestRequest salePaymentRequestRequest = new SalePaymentRequestRequest(salePaymentRequestRequestBody);

            var status = await saleServiceSoapClient.SalePaymentRequestAsync(clientSaleRequestData);

            string errors = GetBankErrorMessage(status.Body.SalePaymentRequestResult.Status);
            if (errors != null)
            {
                _logger.LogWarning(
                    "Payment request failed for cart {CartId}. Bank status: {Status}, Error: {Error}",
                    shoppingcart.Id, status.Body.SalePaymentRequestResult.Status, errors);
                TempData["W"] = errors;
                return RedirectToAction(nameof(Index));
            }

            Dictionary<string, string> parametrs = new Dictionary<string, string>()
            {
                ["Token"] = status.Body.SalePaymentRequestResult.Token.ToString()
            };

            var url = QueryHelpers.AddQueryString(baseUrl, parametrs);

            // نکته: قبلا اینجا یک ریدایرکت دستی با HttpContext.Response.Redirect(url) هم زده می‌شد
            // که باعث می‌شد پاسخ HTTP زودتر از ذخیره‌ی IsSentToBank شروع به ارسال شود -
            // یعنی کاربر می‌توانست سریع‌تر از تکمیل SaveChangesAsync به بانک برود و برگردد،
            // و در آن حالت claim اتمیک داخل ComeBackFromBank (که منتظر IsSentToBank=1 است) شکست می‌خورد.
            // همچنین فراخوانی دوباره‌ی Redirect بعد از شروع پاسخ می‌توانست exception بیندازد.
            // فیکس: اول IsSentToBank را ذخیره کن، بعد فقط یک بار Redirect برگردان.
            //
            // در ضمن توصیه می‌شود Token صادر شده در همین‌جا روی شوپینگ‌کارت ذخیره شود
            // (مثلا shoppingcart.PaymentToken) تا در ComeBackFromBank بتوان Token برگشتی
            // را با Token واقعا صادرشده مطابقت داد، نه صرفا به هرچه در query string آمده اعتماد کرد.
            // این نیازمند اضافه‌کردن یک ستون/پراپرتی متناظر به مدل TblShoppingcart است.
            shoppingcart.PaymentToken = status.Body.SalePaymentRequestResult.Token.ToString();
            shoppingcart.IsSentToBank = true;
            _context.Update(shoppingcart);
            await _context.SaveChangesAsync();

            return Redirect(url);
        }
        [IgnoreAntiforgeryToken]
        [HttpPost]
        public async Task<IActionResult> ComeBackFromBank(long Token, string status, string OrderId, string TerminalNo, string RRN, string HasCardNumber, string Amount)
        {
            if (string.IsNullOrWhiteSpace(OrderId))
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            string tokenText = Token.ToString();

            // claim اتمیک: فقط درخواستی که OrderId و Token درست داره می‌تونه این سبد رو بگیره
            int claimedRows = await _context.Database.ExecuteSqlInterpolatedAsync(
                $@"UPDATE TblShoppingcart
       SET IsSentToBank = 0
       WHERE CustomOrderNumber = {OrderId}
         AND PaymentToken = {tokenText}
         AND IsPaied = 0
         AND IsSentToBank = 1");

            if (claimedRows == 0)
            {
                _logger.LogWarning(
                    "ComeBackFromBank: cart could not be claimed (wrong OrderId/Token, already processed, or not found). OrderId: {OrderId}",
                    OrderId);
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            var shoppingcart = _context.TblShoppingcart
                .Where(a => a.CustomOrderNumber == OrderId && a.PaymentToken == tokenText && !a.IsPaied)
                .Include(a => a.TblShoppingCartDetails)
                .Include(a => a.TblUserAddresses)
                .SingleOrDefault();

            if (shoppingcart == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }
            // --- اعتبارسنجی امن ورودی‌های عددی آمده از callback ---
            // این پارامترها از یک درخواست POST خارجی می‌آیند (که در تئوری هرکسی، نه فقط بانک،
            // می‌تواند به این آدرس درخواست بزند)، پس Convert.ToInt32/ToInt64 نباید مستقیم روی
            // آن‌ها صدا زده شود؛ ورودی نامعتبر باعث FormatException و خطای ۵۰۰ می‌شد.
            if (!long.TryParse(Amount, out long amountValue))
            {
                _logger.LogWarning("Invalid Amount format in bank callback for cart {CartId}: {Amount}", shoppingcart.Id, Amount);
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            if (!int.TryParse(status, out int statusValue))
            {
                _logger.LogWarning("Invalid status format in bank callback for cart {CartId}: {Status}", shoppingcart.Id, status);
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            int expectedAmount = (shoppingcart.TotalPrice + shoppingcart.ShippingPrice) * 10;
            if (amountValue != expectedAmount)
            {
                _logger.LogWarning(
        "Amount mismatch for cart {CartId}. Expected: {Expected}, Received: {Received}, OrderId: {OrderId}",
        shoppingcart.Id, expectedAmount, Amount, OrderId);
                TempData["W"] = "مبلغ پرداختی با مبلغ سفارش مطابقت ندارد";
                return RedirectToAction(nameof(Index));
            }

            string errors = GetBankErrorMessage(statusValue);
            if (errors != null)
            {
                _logger.LogWarning(
        "Bank callback returned error for cart {CartId}. Status: {Status}, Error: {Error}",
        shoppingcart.Id, status, errors);
                TempData["W"] = errors;
                return RedirectToAction(nameof(Index));
            }
            if (statusValue != 0)
            {
                _logger.LogWarning(
        "Bank callback status not zero for cart {CartId}. Status: {Status}",
        shoppingcart.Id, status);
                TempData["W"] = "خطای نا شناخته در پرداخت!!! لطفا مجددا اقدام نمایید";
                return RedirectToAction(nameof(Index));
            }
            //وقتی از کدهای بالا عبور کردیم به این معناست که میتوانیم خرید را نهایی کنیم و تاییده را به درگاه بانک ارسال نماییم

            ClientConfirmRequestData clientConfirmRequestData = new ClientConfirmRequestData()
            {
                LoginAccount = _mellatOptions.PayerId,
                Token = Token
            };

            ConfirmServiceSoapClient confirmServiceSoapClient = new ConfirmServiceSoapClient(ConfirmServiceSoapClient.EndpointConfiguration.ConfirmServiceSoap);
            ConfirmPaymentRequestBody confirmPaymentRequestBody = new ConfirmPaymentRequestBody(clientConfirmRequestData);

            ConfirmPaymentRequest confirmPaymentRequest = new ConfirmPaymentRequest(confirmPaymentRequestBody);

            var verifyPay = await confirmServiceSoapClient.ConfirmPaymentAsync(clientConfirmRequestData);

            errors = GetBankErrorMessage(Convert.ToInt32(verifyPay.Body.ConfirmPaymentResult.Status));

            if (errors != null)
            {
                _logger.LogError(
        "Payment CONFIRMATION failed for cart {CartId} after SalePayment succeeded. Status: {Status}, Error: {Error}. Money may have been captured without order completion!",
        shoppingcart.Id, verifyPay.Body.ConfirmPaymentResult.Status, errors);
                TempData["W"] = errors;
                return RedirectToAction(nameof(Index));
            }
            //در این قسمت اگر تمامی موارد بالا اوکی باشد به این معناست که پرداخت تمام شده و تاییدیه بانک هم موفقیت آمیز بوده است 

            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    bool allSucceeded = true;
                    var failedProducts = new List<string>();

                    foreach (var item in shoppingcart.TblShoppingCartDetails)
                    {
                        // آپدیت اتمیک: فقط اگر موجودی کافی باشه کم میکنه، جلوی race condition رو میگیره
                        int rowsAffected = await _context.Database.ExecuteSqlInterpolatedAsync(
                            $@"UPDATE Tblproduct 
                               SET StockQuantity = StockQuantity - {item.Count}, 
                                   SoldCount = SoldCount + {item.Count}
                               WHERE Id = {item.ProductId} AND StockQuantity >= {item.Count}");

                        if (rowsAffected == 0)
                        {
                            allSucceeded = false;
                            failedProducts.Add(item.ProductName);
                        }
                    }

                    if (!allSucceeded)
                    {
                        await transaction.RollbackAsync();
                        _logger.LogError(
      "Stock insufficient AFTER payment for cart {CartId}. Failed products: {Products}. Refund required!",
      shoppingcart.Id, string.Join(", ", failedProducts));

                        // نکته مهم: پول از کاربر کسر شده ولی موجودی کافی نبوده
                        // اینجا باید سفارش رو برای بررسی/استرداد دستی علامت بزنی
                        TempData["W"] = "متاسفانه موجودی محصولات زیر کافی نبود: " +
                                         string.Join("، ", failedProducts) +
                                         ". مبلغ پرداختی شما به زودی بازگردانده خواهد شد";

                        // TODO: علامت‌گذاری سفارش برای استرداد وجه دستی/خودکار
                        return RedirectToAction(nameof(Index));
                    }

                    shoppingcart.IsSentToBank = true;
                    shoppingcart.IsPaied = true;
                    shoppingcart.PayDate = DateTime.Now;
                    shoppingcart.TransactionNumber = verifyPay.Body.ConfirmPaymentResult.RRN.ToString();
                    _context.Update(shoppingcart);
                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }

            Response.Cookies.Delete("ProgrammingCalssShoppingcart");

            ///در این قسمت میتوانید کد تراکنش را به کاربر اس ام اس کنید    

            TempData["S"] = "عملیات خرید با موفقیت انجام گرفت";
            return RedirectToAction(nameof(Index));
        }
    }
}
