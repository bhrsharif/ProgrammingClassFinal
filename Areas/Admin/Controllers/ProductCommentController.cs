using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PgrogrammingClass.Core.Domain;
using PgrogrammingClass.Data.DataContext;

namespace ProgramingCalssProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProductCommentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductCommentController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/ProductComment
        // status: null = همه, false = در انتظار تایید, true = تایید شده
        public async Task<IActionResult> Index(bool? IsApproved = null, int PageIndex = 1, int PageSize = 20)
        {
            if (PageIndex < 1) PageIndex = 1;
            if (PageSize < 1 || PageSize > 100) PageSize = 20;

            var query = _context.TblProductComment
                .Include(a => a.Tblproduct) // اگه اسم navigation property فرق داره اینجا رو عوض کن
                .AsQueryable();

            if (IsApproved.HasValue)
            {
                query = query.Where(a => a.IsApproved == IsApproved.Value);
            }

            var totalCount = await query.CountAsync();
            var pageCount = (int)Math.Ceiling((double)totalCount / PageSize);
            if (pageCount == 0) pageCount = 1;
            if (PageIndex > pageCount) PageIndex = pageCount;

            var model = await query
                .OrderByDescending(a => a.CreateDate)
                .Skip((PageIndex - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.IsApproved = IsApproved;
            ViewBag.PageIndex = PageIndex;
            ViewBag.PageSize = PageSize;
            ViewBag.PageCount = pageCount;
            ViewBag.TotalCount = totalCount;
            ViewBag.PendingCount = await _context.TblProductComment.CountAsync(a => !a.IsApproved);

            return View(model);
        }

        // GET: Admin/ProductComment/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var comment = await _context.TblProductComment
                .Include(a => a.Tblproduct)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (comment == null) return NotFound();

            // بازدید ادمین از نظر = خونده‌شده
            if (!comment.IsRead)
            {
                comment.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return View(comment);
        }

        // POST: Admin/ProductComment/Approve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var comment = await _context.TblProductComment.FindAsync(id);
            if (comment == null)
            {
                TempData["W"] = "نظر مورد نظر یافت نشد";
                return RedirectToAction(nameof(Index));
            }

            comment.IsApproved = true;
            comment.ModifyDate = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["S"] = "نظر با موفقیت تایید شد";
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/ProductComment/Reject/5
        // تایید رو برمی‌گردونه به حالت رد/نمایش‌نداده‌شده (بدون حذف از دیتابیس)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var comment = await _context.TblProductComment.FindAsync(id);
            if (comment == null)
            {
                TempData["W"] = "نظر مورد نظر یافت نشد";
                return RedirectToAction(nameof(Index));
            }

            comment.IsApproved = false;
            comment.ShowOnHome = false; 
            comment.ModifyDate = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["S"] = "نظر رد شد";
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/ProductComment/Delete/5
        // حذف کامل نظر از دیتابیس (نه Soft Delete، چون فیلد IsDeleted روی این Entity وجود نداره)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var comment = await _context.TblProductComment.FindAsync(id);
            if (comment == null)
            {
                TempData["W"] = "نظر مورد نظر یافت نشد";
                return RedirectToAction(nameof(Index));
            }

            _context.TblProductComment.Remove(comment);
            await _context.SaveChangesAsync();

            TempData["S"] = "نظر حذف شد";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleShowOnHome(int id)
        {
            var c = await _context.TblProductComment.FindAsync(id);
            if (c == null) return NotFound();
            if (!c.IsApproved) return BadRequest("ابتدا نظر را تأیید کنید");

            c.ShowOnHome = !c.ShowOnHome;
            c.ModifyDate = DateTime.Now;
            await _context.SaveChangesAsync();
            return Json(new { showOnHome = c.ShowOnHome });
        }
    }
}
