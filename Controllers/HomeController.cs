using DNTCaptcha.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.V4.Pages.Account.Manage.Internal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using PgrogrammingClass.Core.Domain;
using PgrogrammingClass.Data.DataContext;
using PgrogrammingClass.Sevices.EntitesServices;
using PgrogrammingClass.Sevices.Mapper.MapperModels;
using ProgramingCalssProject.Models;
using ProgrammingClass.Services.EntitiesServices;
using ProgrammingClassFinal.Models.ViewModel;
using System.Diagnostics;
using System.Reflection;

namespace ProgramingCalssProject.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IAboutUsService _aboutUsService;
        private readonly IContactUsService _contactUsService;
        private readonly IDNTCaptchaValidatorService _dNTCaptchaValidatorService;
        private readonly DNTCaptchaOptions _dNTCaptchaOptions;
        private readonly ApplicationDbContext _context;
        private readonly IWishListService _wishListService;
        private readonly UserManager<ApplicationUser> _userManager;
        public HomeController(
            ILogger<HomeController> logger,
            IAboutUsService aboutUsService,
            IContactUsService contactUsService,
            IDNTCaptchaValidatorService dNTCaptchaValidatorService,
            DNTCaptchaOptions dNTCaptchaOptions,
            ApplicationDbContext context,
             IWishListService wishListService,
    UserManager<ApplicationUser> userManager)
        {
            _logger = logger;
            _aboutUsService = aboutUsService;
            _contactUsService = contactUsService;
            _dNTCaptchaValidatorService = dNTCaptchaValidatorService;
            _dNTCaptchaOptions = dNTCaptchaOptions;
            _context = context;
            _wishListService = wishListService;
            _userManager = userManager;
        }
        #region Other
        public async Task<IActionResult> Index()
        {
            ViewBag.indexSentens = _context.TblAboutUs.FirstOrDefault().IndexSentens;
            var model = _context.Tblproduct.Where(a => !a.IsDeleted).Include(a => a.ProductImages).OrderBy(a => a.CreateDate).Take(10).ToList();
            model.AddRange(_context.Tblproduct.Where(a => !a.IsDeleted).Include(a => a.ProductImages).OrderBy(a => a.SoldCount).Take(10).ToList());
            model.AddRange(_context.Tblproduct.Where(a => !a.IsDeleted).Include(a => a.ProductImages).OrderBy(a => a.ViewCount).Take(10).ToList());

            ViewBag.WishlistIds = await GetCurrentUserWishlistIds();
            return View(model);
        }

        public IActionResult AboutUs()
        {
            return View(_aboutUsService.GetAll().Result.FirstOrDefault());
        }

        public IActionResult ContactUs()
        {
            return View(_aboutUsService.GetAll().Result.FirstOrDefault());
        }
        public IActionResult ContactUsForm(TblContactUs model, string DNT_CaptchaInputText)
        {
            if (!ModelState.IsValid)
            {
                var test = Request;
                TempData["W"] = ErrMsg.ComplateInfo;
                return RedirectToAction(nameof(Index));
            }
            if (!_dNTCaptchaValidatorService.HasRequestValidCaptchaEntry())
            {
                TempData["W"] = "کد امنیتی وارد شده صحیح نیست";
                return RedirectToAction(nameof(Index));
            }

            model.CreateDate = DateTime.Now;
            model.ModifyDate = DateTime.Now;
            model.IsRead = false;
            model.UserIp = Request.HttpContext.Connection.RemoteIpAddress.ToString();
            _contactUsService.Add(model);

            TempData["S"] = "پیغام شما با موفقیت برای ادمین ارسال شد";
            return RedirectToAction(nameof(Index));

        }

        #endregion

        #region Product

        public async Task<IActionResult> Product(string? Title, int CatId = 0, int PageIndex = 1, int PageSize = 10)
        {
            {
                if (PageIndex < 1) PageIndex = 1;
                if (PageSize < 1 || PageSize > 50) PageSize = 10; // جلوگیری از PageSize های عجیب

                var query = _context.Tblproduct
                                .Where(a => !a.IsDeleted)
                                .Include(a => a.ProductImages)
                                .Include(a => a.TblProductComments)
                                .AsQueryable();
                if (!string.IsNullOrEmpty(Title))
                {
                    query = query.Where(a => a.Title.Contains(Title));
                }
                if (CatId > 0)
                {
                    query = query.Where(a => a.CategoryId == CatId);
                }

                int totalCount = await query.CountAsync();
                int pageCount = (int)Math.Ceiling((double)totalCount / PageSize);
                if (pageCount == 0) pageCount = 1;
                if (PageIndex > pageCount) PageIndex = pageCount; // اگه صفحه‌ای که خواسته وجود نداشت

                var model = await query.OrderByDescending(a => a.CreateDate)
                    .Skip((PageIndex - 1) * PageSize)
                    .Take(PageSize)
                    .ToListAsync();

                ViewBag.SearchTitle = Title;
                ViewBag.CatId = CatId;
                ViewBag.PageIndex = PageIndex;
                ViewBag.PageSize = PageSize;
                ViewBag.PageCount = pageCount;
                ViewBag.TotalCount = totalCount;
                ViewBag.WishlistIds = await GetCurrentUserWishlistIds();
                return View(model);

            }
        }

        public async Task<IActionResult> ProductDetails(int id, string title)
        {
            var product = _context.Tblproduct.Where(a => !a.IsDeleted && a.Id == id)
                .Include(a => a.ProductImages)
                .Include(a => a.TblProductComments)
                .SingleOrDefault();

            ViewBag.WishlistIds = await GetCurrentUserWishlistIds();
            return View(product);
        }
        public async Task<IActionResult> ProductsBySkinType(int id, int PageIndex = 1, int PageSize = 10)
        {
            if (PageIndex < 1) PageIndex = 1;
            if (PageSize < 1 || PageSize > 50) PageSize = 10;

            var skinType = await _context.TblSkinType.FirstOrDefaultAsync(a => a.Id == id);
            if (skinType == null) return NotFound();

            var query = _context.Tblproduct
                .Where(a => !a.IsDeleted && a.TblSkinTypes.Any(s => s.Id == id))
                .Include(a => a.ProductImages)
                .AsQueryable();

            int totalCount = await query.CountAsync();
            int pageCount = (int)Math.Ceiling((double)totalCount / PageSize);
            if (pageCount == 0) pageCount = 1;
            if (PageIndex > pageCount) PageIndex = pageCount;

            var products = await query.OrderByDescending(a => a.CreateDate)
                .Skip((PageIndex - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.SkinTypeTitle = skinType.Title;
            ViewBag.SkinTypeId = id;
            ViewBag.PageIndex = PageIndex;
            ViewBag.PageSize = PageSize;
            ViewBag.PageCount = pageCount;
            ViewBag.TotalCount = totalCount;
            ViewBag.WishlistIds = await GetCurrentUserWishlistIds();

            return View(products);
        }
        #endregion

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Error()
        {
            return View();
        }
        private async Task<HashSet<int>> GetCurrentUserWishlistIds()
        {
            if (User.Identity.IsAuthenticated)
            {
                var userId = _userManager.GetUserId(User);
                return await _wishListService.GetWishlistProductIds(userId);
            }
            return new HashSet<int>();
        }
        #region Category

        public async Task<IActionResult> Category(int id)
        {
            var category = await _context.TblCategory
                .Include(c => c.SubCategories)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null) return NotFound();

            // اگه زیردسته دارد، صفحه‌ی سکشن‌ها رو نشون بده
            if (category.SubCategories.Any())
            {
                return View(category); // Views/Home/Category.cshtml
            }

            // اگه سکشن نهایی بود، مستقیم برو صفحه محصولات همون دسته
            return RedirectToAction(nameof(Product), new { CatId = category.Id });
        }

        #endregion
        [HttpPost]
        public IActionResult AddProductComment(ProductCommentCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["W"] = "لطفاً همه فیلدها را کامل کنید";
                return RedirectToAction(nameof(ProductDetails), new { id = model.ProductId });
            }

            var comment = new TblProductComment
            {
                NameAndFamily = model.NameAndFamily,
                PhoneNumber = model.PhoneNumber,
                Email = model.Email,
                Comment = model.Comment,
                Rating = model.Rating,
                ProductId = model.ProductId,
                UserIp = Request.HttpContext.Connection.RemoteIpAddress.ToString(),
                IsRead = false,
                IsApproved = false,
                CreateDate = DateTime.Now
            };

            _context.TblProductComment.Add(comment);
            _context.SaveChanges();

            TempData["S"] = "نظر شما ثبت شد و پس از تایید نمایش داده می‌شود";
            return RedirectToAction(nameof(ProductDetails), new { id = model.ProductId });
        }
    }
}