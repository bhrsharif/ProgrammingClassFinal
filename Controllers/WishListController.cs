using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PgrogrammingClass.Core.Domain;
using ProgrammingClass.Services.EntitiesServices;
using Microsoft.AspNetCore.Antiforgery;
namespace ProgrammingClassFinal.Controllers
{
    public class WishListController : Controller
    {
        private readonly IWishListService _wishListService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAntiforgery _antiforgery;

        public WishListController(
            IWishListService wishListService,
            UserManager<ApplicationUser> userManager,
            IAntiforgery antiforgery)
        {
            _wishListService = wishListService;
            _userManager = userManager;
            _antiforgery = antiforgery;
        }

        [HttpPost]
        public async Task<IActionResult> Toggle([FromBody] int productId)
        {
            try
            {
                await _antiforgery.ValidateRequestAsync(HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return Json(new { success = false, error = "درخواست نامعتبر است، لطفا صفحه را رفرش کنید" });
            }

            if (!User.Identity.IsAuthenticated)
            {
                return Json(new { success = false, redirectToLogin = true });
            }
            var userId = _userManager.GetUserId(User);
            var existing = _wishListService.Find(w => w.UserId == userId && w.ProductId == productId)
                                            .FirstOrDefault();
            if (existing != null)
            {
                await _wishListService.Remove(existing);
                return Json(new { success = true, inWishlist = false });
            }
            else
            {
                var item = new TblWishlist
                {
                    UserId = userId,
                    ProductId = productId,
                    AddedDate = DateTime.Now
                };
                await _wishListService.Add(item);
                return Json(new { success = true, inWishlist = true });
            }
        }

        [Authorize]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var items = await _wishListService.GetUserWishlistWithProducts(userId);
            return View(items);
            // اگه Product رو هم لازم داری نمایش بدی و Find navigation include نمی‌کنه،
            // باید یا مستقیم از context با Include بگیری یا لیست ProductId ها رو جدا با سرویس محصول resolve کنی

        }
    }
}
