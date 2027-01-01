using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PgrogrammingClass.Core.Domain;
using PgrogrammingClass.Sevices.EntitesServices;
using ProgramingCalssProject.Models;

namespace ProgramingCalssProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SkinTypeController : Controller
    {
        private readonly ISkinTypeService _skinTypeService;
        private readonly IProductService _productService;

        public SkinTypeController(
            ISkinTypeService skinTypeService,
            IProductService productService)
        {
            _skinTypeService = skinTypeService;
            _productService = productService;
        }

        public async Task<IActionResult> Index()
        {
            var model = (await _skinTypeService.GetAll()).OrderByDescending(a => a.Id);
            return View(model);
        }


        public async Task<IActionResult> Create()
        {
            ViewBag.Products = await _productService.GetAll();
            return View(new TblSkinType());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TblSkinType model, int[] selectedProductIds)
        {
            ModelState.Remove(nameof(model.Tblproducts));
            ViewBag.Products = await _productService.GetAll();

            if (!ModelState.IsValid)
            {
                TempData["W"] = ErrMsg.ComplateInfo;
                return View(model);
            }

            model.CreateDate = DateTime.Now;
            model.ModifyDate = DateTime.Now;

            if (selectedProductIds?.Length > 0)
            {
                model.Tblproducts = (await _productService.GetAll())
                    .Where(p => selectedProductIds.Contains(p.Id))
                    .ToList();
            }

            await _skinTypeService.Add(model);
            TempData["S"] = ErrMsg.Success;
            return RedirectToAction(nameof(Create));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var model = await _skinTypeService.GetByIdWithProducts(id);
            if (model == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Products = await _productService.GetAll();
            ViewBag.SelectedProductIds = model.Tblproducts.Select(p => p.Id).ToList();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TblSkinType model, int[] selectedProductIds)
        {
            ModelState.Remove(nameof(model.Tblproducts));
            ModelState.Remove(nameof(model.CreateDate));
            ModelState.Remove(nameof(model.ModifyDate));

            var entity = await _skinTypeService.GetByIdWithProducts(model.Id);
            if (entity == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                TempData["W"] = ErrMsg.ComplateInfo;
                ViewBag.Products = await _productService.GetAll();
                ViewBag.SelectedProductIds = selectedProductIds?.ToList() ?? new List<int>();
                return View(model);
            }

            entity.Title = model.Title;
            entity.IconClass = model.IconClass;
            entity.ModifyDate = DateTime.Now;

            entity.Tblproducts.Clear();
            if (selectedProductIds?.Length > 0)
            {
                var products = (await _productService.GetAll())
                    .Where(p => selectedProductIds.Contains(p.Id));
                foreach (var p in products)
                    entity.Tblproducts.Add(p);
            }

            await _skinTypeService.Update(entity);
            TempData["S"] = ErrMsg.Success;
            return RedirectToAction(nameof(Edit), new { id = model.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var model = await _skinTypeService.GetById(id);
            if (model == null)
            {
                TempData["W"] = ErrMsg.IncorrectInformation;
                return RedirectToAction(nameof(Index));
            }

            if (_productService.Find(a => a.TblSkinTypes.Any(s => s.Id == id)).ToList().Count() > 0)
            {
                TempData["W"] = "این نوع پوست به محصولاتی اختصاص داده شده و شما نمیتوانید آن را حذف کنید،" +
                    " در صورتی که به طور قطع قصد حذف این مورد را دارید،" +
                    " لطفا اول ارتباط آن با محصولات را حذف کرده سپس اقدام نمایید";
                return RedirectToAction(nameof(Index));
            }

            await _skinTypeService.Remove(model);
            TempData["S"] = ErrMsg.Deleted;
            return RedirectToAction(nameof(Index));
        }

    }
}