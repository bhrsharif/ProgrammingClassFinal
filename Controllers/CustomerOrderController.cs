using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PgrogrammingClass.Core.Domain;
using PgrogrammingClass.Data.DataContext;
using ProgramingClassFinal.Models.Utillity;

namespace ProgramingClassFinal.Controllers
{

    [Authorize]
    public class CustomerOrderController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IpersianDateTime _dt;
        private readonly UserManager<ApplicationUser> _userManager;

        public CustomerOrderController(
            ApplicationDbContext context,
            IpersianDateTime dt,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _dt = dt;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(int PageIndex = 1, int PageSize = 10, int? Status = null)
        {
            var currentuser = await _userManager.GetUserAsync(User);

            IQueryable<TblShoppingcart> query = _context.TblShoppingcart
                            .Where(a => a.UserId == currentuser.Id && a.IsPaied);

            if (Status == 1)
                query = query.Where(a => a.IsSentToUser);
            else if (Status == 2)
                query = query.Where(a => !a.IsSentToUser);

            query = query.OrderByDescending(a => a.CreateDate);

            int totalCount = await query.CountAsync();
            int pageCount = (int)Math.Ceiling((double)totalCount / PageSize);

            var model = await query
                            .Skip((PageIndex - 1) * PageSize)
                            .Take(PageSize)
                            .ToListAsync();

            ViewBag.PageIndex = PageIndex;
            ViewBag.PageSize = PageSize;
            ViewBag.PageCount = pageCount == 0 ? 1 : pageCount;
            ViewBag.Status = Status;

            return View(model);
        }


        public async Task<IActionResult> Details(string Id, int PageIndex = 1, int PageSize = 10)
        {
            var currentuser = await _userManager.GetUserAsync(User);

            // اطلاعات سربرگ سفارش (بدون محصولات)
            var order = await _context.TblShoppingcart
                            .Where(a => a.Id == Id && a.UserId == currentuser.Id && a.IsPaied)
                            .Include(a => a.TblUserAddresses)
                                .ThenInclude(a => a.TblCity)
                                .ThenInclude(a => a.TblProvince)
                            .SingleOrDefaultAsync();

            if (order == null)
                return NotFound();

            // محصولات همین سفارش، جدا و صفحه‌بندی‌شده
            var detailsQuery = _context.TblShoppingCartDetails
                            .Where(a => a.ShoppingCartId == Id);

            int totalCount = await detailsQuery.CountAsync();
            int pageCount = (int)Math.Ceiling((double)totalCount / PageSize);

            var products = await detailsQuery
                            .Skip((PageIndex - 1) * PageSize)
                            .Take(PageSize)
                            .ToListAsync();

            ViewBag.Products = products;
            ViewBag.PageIndex = PageIndex;
            ViewBag.PageSize = PageSize;
            ViewBag.PageCount = pageCount == 0 ? 1 : pageCount;
            ViewBag.TotalCount = totalCount;

            return View(order);
        }


    }
}