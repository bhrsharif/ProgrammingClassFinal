using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PgrogrammingClass.Core.Domain;
using PgrogrammingClass.Sevices.EntitesServices;
using ProgramingCalssProject.Models;

namespace ProgramingCalssProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CategoryController : Controller
    {
        private readonly ICategoryService _categoryService;
        private readonly IProductService _productService;
        private readonly IWebHostEnvironment _env;

        public CategoryController(
            ICategoryService categoryService,
            IProductService productService,
            IWebHostEnvironment env)
        {
            _categoryService = categoryService;
            _productService = productService;
            _env = env;
        }

        // ---------------- Picture helpers ----------------
        private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxPictureSize = 5 * 1024 * 1024; // 5MB

        private string? ValidatePicture(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExt.Contains(ext))
                return "فقط فرمت jpg، png و webp مجاز است.";
            if (file.Length > MaxPictureSize)
                return "حجم عکس نباید بیشتر از ۲ مگابایت باشد.";
            return null;
        }

        private async Task<string> SavePicture(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = Guid.NewGuid().ToString("N") + ext;
            var folder = Path.Combine(_env.WebRootPath, "images", "categories");
            Directory.CreateDirectory(folder);
            using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
            await file.CopyToAsync(stream);
            return fileName;
        }

        private void DeletePicture(string? fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return;
            var path = Path.Combine(_env.WebRootPath, "images", "categories", Path.GetFileName(fileName));
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        }

        // لیست والدها: همه دسته‌ها به جز خود دسته (برای جلوگیری از والد شدن به خودش)
        private async Task FillParents(int? excludeId = null)
        {
            var all = await _categoryService.GetAll();
            ViewBag.ParrentCategory = all
                .Where(c => excludeId == null || c.Id != excludeId)
                .OrderBy(c => c.Name)
                .ToList();
        }

        // ---------------- Actions ----------------
        public async Task<IActionResult> Index()
        {
            var model = (await _categoryService.GetAll()).OrderByDescending(a => a.Id);
            return View(model);
        }

        public async Task<IActionResult> Create()
        {
            await FillParents();
            return View(new TblCategory());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TblCategory model, IFormFile? pictureFile)
        {
            ModelState.Remove(nameof(model.Tblproducts));
            ModelState.Remove(nameof(model.ParentCategory));
            ModelState.Remove(nameof(model.SubCategories));

            if (!ModelState.IsValid)
            {
                TempData["W"] = ErrMsg.ComplateInfo;
                await FillParents();
                return View(model);
            }

            if (pictureFile != null && pictureFile.Length > 0)
            {
                var error = ValidatePicture(pictureFile);
                if (error != null)
                {
                    TempData["W"] = error;
                    await FillParents();
                    return View(model);
                }
                model.Picture = await SavePicture(pictureFile);
            }

            model.CreateDate = DateTime.Now;
            model.ModifyDate = DateTime.Now;
            await _categoryService.Add(model);

            TempData["S"] = ErrMsg.Success;
            return RedirectToAction(nameof(Create));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var model = await _categoryService.GetById(id);
            if (model == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }
            await FillParents(id);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TblCategory model, IFormFile? pictureFile)
        {
            ModelState.Remove(nameof(model.Tblproducts));
            ModelState.Remove(nameof(model.ParentCategory));
            ModelState.Remove(nameof(model.SubCategories));
            ModelState.Remove(nameof(model.CreateDate));
            ModelState.Remove(nameof(model.ModifyDate));

            if (model.ParentCategoryId == model.Id)
            {
                TempData["W"] = "یک دسته نمی‌تواند والد خودش باشد.";
                await FillParents(model.Id);
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                TempData["W"] = ErrMsg.ComplateInfo;
                await FillParents(model.Id);
                return View(model);
            }

            // رکورد اصلی از دیتابیس (CreateDate و Picture قبلی از اینجا میان)
            var entity = await _categoryService.GetById(model.Id);
            if (entity == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            string? oldPicture = entity.Picture;

            if (pictureFile != null && pictureFile.Length > 0)
            {
                var error = ValidatePicture(pictureFile);
                if (error != null)
                {
                    TempData["W"] = error;
                    await FillParents(model.Id);
                    return View(model);
                }
                entity.Picture = await SavePicture(pictureFile);
            }

            entity.ParentCategoryId = model.ParentCategoryId;
            entity.Name = model.Name;
            entity.Description = model.Description;
            entity.IconClass = model.IconClass;
            entity.MetaKeywords = model.MetaKeywords;
            entity.MetaDescription = model.MetaDescription;
            entity.MetaTitle = model.MetaTitle;
            entity.IsIncludeInTopMenu = model.IsIncludeInTopMenu;
            entity.ModifyDate = DateTime.Now;

            await _categoryService.Update(entity);

            // اگه عکس جدید آپلود شد، عکس قدیمی رو پاک کن
            if (entity.Picture != oldPicture) DeletePicture(oldPicture);

            TempData["S"] = ErrMsg.Success;
            return RedirectToAction(nameof(Edit), new { id = model.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var model = await _categoryService.GetById(id);
            if (model == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            if (_categoryService.Find(a => a.ParentCategoryId == id).ToList().Count() > 0)
            {
                TempData["W"] = "این دسته شامل زیر دسته است و شما نمیتوانید آن را حذف کنید،" +
                    " در صورتی که به طور قطع قصد حذف این دسته را دارید،" +
                    " لطفا اول تمامی زیر دسته های این دسته را حذف کرده سپس اقدام نمایید";
                return RedirectToAction(nameof(Index));
            }

            if (_productService.Find(a => a.CategoryId == id).ToList().Count() > 0)
            {
                TempData["W"] = "این دسته شامل محصولاتی است و شما نمیتوانید آن را حذف کنید،" +
                   " در صورتی که به طور قطع قصد حذف این دسته را دارید،" +
                   " لطفا اول تمامی محصولات این دسته را حذف کرده سپس اقدام نمایید";
                return RedirectToAction(nameof(Index));
            }

            DeletePicture(model.Picture);
            await _categoryService.Remove(model);
            TempData["S"] = ErrMsg.Deleted;
            return RedirectToAction(nameof(Index));
        }

    }
}
