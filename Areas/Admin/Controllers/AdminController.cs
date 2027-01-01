using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PgrogrammingClass.Core.Domain;
using PgrogrammingClass.Core.Utilitty;
using PgrogrammingClass.Data.DataContext;
using PgrogrammingClass.Sevices.EntitesServices;
using ProgramingCalssProject.Models;
namespace ProgramingCalssProject.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    [Area("Admin")]
    public class AdminController : Controller
    {
        private readonly IAboutUsService _aboutUsService;
        private readonly IContactUsService _contactUsService;
        private readonly IPostService _postService;
        private readonly ApplicationDbContext _context;

        public AdminController(
            IAboutUsService aboutUsService,
            IContactUsService contactUsService,
            IPostService postService,
            ApplicationDbContext context)
        {
            _aboutUsService = aboutUsService;
            _contactUsService = contactUsService;
            _postService = postService;
            _context = context;
        }
        public IActionResult Index()
        {
            return View();
        }
        public async Task<IActionResult> AboutUs()
        {
            var about = (await _aboutUsService.GetAll()).FirstOrDefault();
            return View(about);
        }
        [HttpPost]
        public async Task<IActionResult> AboutUs(TblAboutUs model)
        {
            var tblaboutUs = (await _aboutUsService.GetAll()).FirstOrDefault();
            if (tblaboutUs != null)
            {
                tblaboutUs.AboutUs = model.AboutUs;
                tblaboutUs.IndexSentens = model.IndexSentens;
                tblaboutUs.ContactUs = model.ContactUs;
                tblaboutUs.AboutUsFooter = model.AboutUsFooter;
                tblaboutUs.Email = model.Email;
                tblaboutUs.PhoneNumbers = model.PhoneNumbers;
                tblaboutUs.Address = model.Address;
                tblaboutUs.ModifyDate = DateTime.Now;
                await _aboutUsService.Update(tblaboutUs);
                TempData["S"] = ErrMsg.Success;
                return View(tblaboutUs);
            }
            else
            {
                model.CreateDate = DateTime.Now;
                model.ModifyDate = DateTime.Now;
                await _aboutUsService.Add(model);
                TempData["S"] = ErrMsg.Success;
                return View(tblaboutUs);
            }
        }
        public async Task<IActionResult> Shipping()
        {
            var currentPost = (await _postService.GetAll())
                .Where(p => p.IsCurrent)
                .OrderByDescending(p => p.Id)
                .FirstOrDefault();

            return View(currentPost);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Shipping(TblPost model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // به‌جای اعتماد به model.Id که از فرم اومده،
            // خودمون از دیتابیس آخرین رکورد فعال رو پیدا می‌کنیم
            var currentPost = await _context.Set<TblPost>()
                .Where(p => p.IsCurrent)
                .OrderByDescending(p => p.Id)
                .FirstOrDefaultAsync();

            if (currentPost != null)
            {
                model.Id = currentPost.Id;
            }

            model.ModifyDate = DateTime.Now;

            await _postService.Update(model);

            TempData["S"] = ErrMsg.Edited;

            var updatedPost = (await _postService.GetAll())
                .Where(p => p.IsCurrent)
                .OrderByDescending(p => p.Id)
                .FirstOrDefault();

            return View(updatedPost);
        }
    }
}