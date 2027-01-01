using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PgrogrammingClass.Core.Domain;
using PgrogrammingClass.Data.DataContext;
using ProgramingCalssProject.Models;
using ProgramingClassFinal.Models.Utillity;
using Microsoft.EntityFrameworkCore;

namespace ProgramingClassFinal.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    [Area("Admin")]
    public class UsersController : Controller
    {

        private readonly ApplicationDbContext _context;
        private readonly IpersianDateTime _dt;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public UsersController(
            ApplicationDbContext context,
            IpersianDateTime dt,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _context = context;
            _dt = dt;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _context.TblUser.ToListAsync());
        }

        public async Task<IActionResult> Details(string id)
        {
            var user = await _context.TblUser.FindAsync(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var thisUser = await _context.TblUser.FindAsync(id);
            if (thisUser == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null && thisUser.Id == currentUser.Id)
            {
                TempData["W"] = "شما نمیتوانید حساب کاربری خودتان را حذف کنید";
                return RedirectToAction(nameof(Details), new { id });
            }

            var checkShoppingcart = _context.TblShoppingcart.Any(a => a.UserId == id);
            if (checkShoppingcart)
            {
                TempData["W"] = "این کاربر دارای سبد خرید است و شما امکان حذف این کاربر را ندارید";
                return RedirectToAction(nameof(Details), new { id });
            }

            var checkUserAddresses = _context.TblUserAddresses.Any(a => a.UserId == id);
            if (checkUserAddresses)
            {
                TempData["W"] = "این کاربر دارای آدرس ثبت‌شده است و شما امکان حذف این کاربر را ندارید";
                return RedirectToAction(nameof(Details), new { id });
            }

            await _userManager.UpdateSecurityStampAsync(thisUser);
            _context.Remove(thisUser);
            await _context.SaveChangesAsync();

            TempData["W"] = ErrMsg.Deleted;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActiveAdmin(string id)
        {
            var thisUser = await _context.TblUser.FindAsync(id);
            if (thisUser == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null && thisUser.Id == currentUser.Id)
            {
                TempData["W"] = "شما نمیتوانید سطح دسترسی خودتان را تغییر دهید";
                return RedirectToAction(nameof(Details), new { id });
            }

            await _userManager.AddToRoleAsync(thisUser, "Admin");
            await _userManager.UpdateSecurityStampAsync(thisUser);
            TempData["S"] = ErrMsg.Edited;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeActiveAdmin(string id)
        {
            var thisUser = await _context.TblUser.FindAsync(id);
            if (thisUser == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null && thisUser.Id == currentUser.Id)
            {
                TempData["W"] = "شما نمیتوانید سطح دسترسی خودتان را تغییر دهید";
                return RedirectToAction(nameof(Details), new { id });
            }

            await _userManager.RemoveFromRoleAsync(thisUser, "Admin");
            await _userManager.UpdateSecurityStampAsync(thisUser);
            TempData["S"] = ErrMsg.Edited;
            return RedirectToAction(nameof(Index));
        }
    }
}