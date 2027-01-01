using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PgrogrammingClass.Core.Domain;
using PgrogrammingClass.Data.DataContext;
using ProgrammingClassFinal.Models.ViewModels;

[Authorize]
public class UserAddressController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserAddressController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // لیست آدرس‌های کاربر - فقط آدرس‌های حذف‌نشده
    public async Task<IActionResult> Index()
    {
        var currentuser = await _userManager.GetUserAsync(User);
        var addresses = _context.TblUserAddresses
            .Include(a => a.TblCity)
            .ThenInclude(c => c.TblProvince)
            .Where(a => a.UserId == currentuser.Id && !a.IsDeleted)
            .ToList();

        return View(addresses);
    }

    // GET: Create
    public IActionResult Create()
    {
        ViewBag.Provinces = new SelectList(
            _context.TblProvince.ToList(),
            "Id", "ProvinceName");

        return View(new UserAddressCreateViewModel());
    }

    // POST: Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserAddressCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            // دوباره لیست استان‌ها رو برگردون تا دراپ‌داون خالی نباشه
            ViewBag.Provinces = new SelectList(
                _context.TblProvince.ToList(),
                "Id", "ProvinceName", model.ProvinceId);

            // اگه استان انتخاب شده بود، شهرهای همون استان رو هم برگردون
            if (model.ProvinceId > 0)
            {
                ViewBag.Cities = new SelectList(
                    _context.TblCity.Where(c => c.ProvinceId == model.ProvinceId).ToList(),
                    "Id", "CityName", model.CityId);
            }

            return View(model);
        }

        var currentuser = await _userManager.GetUserAsync(User);

        var address = new TblUserAddresses
        {
            UserId = currentuser.Id,
            Name = model.Name,
            Family = model.Family,
            PhoneNumber = model.PhoneNumber,
            Email = model.Email,
            CityId = model.CityId,
            PostalCode = model.PostalCode,
            Address = model.Address,
            CreateDate = DateTime.Now,
            ModifyDate = DateTime.Now,
            IsDeleted = false
        };

        _context.TblUserAddresses.Add(address);
        await _context.SaveChangesAsync();

        TempData["S"] = "آدرس با موفقیت ثبت شد";
        return RedirectToAction(nameof(Index));
    }

    // حذف نرم (Soft Delete)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var currentuser = await _userManager.GetUserAsync(User);

        var address = _context.TblUserAddresses
            .SingleOrDefault(a => a.Id == id && a.UserId == currentuser.Id && !a.IsDeleted);

        if (address == null)
        {
            TempData["W"] = "آدرس یافت نشد";
            return RedirectToAction(nameof(Index));
        }

        address.IsDeleted = true;
        address.ModifyDate = DateTime.Now;

        _context.Update(address);
        await _context.SaveChangesAsync();

        TempData["S"] = "آدرس با موفقیت حذف شد";
        return RedirectToAction(nameof(Index));
    }

    // GET: Edit
    public async Task<IActionResult> Edit(int id)
    {
        var currentuser = await _userManager.GetUserAsync(User);

        var address = _context.TblUserAddresses
            .Include(a => a.TblCity)
            .SingleOrDefault(a => a.Id == id && a.UserId == currentuser.Id && !a.IsDeleted);

        if (address == null)
        {
            TempData["W"] = "آدرس یافت نشد";
            return RedirectToAction(nameof(Index));
        }

        var model = new UserAddressEditViewModel
        {
            Id = address.Id,
            Name = address.Name,
            Family = address.Family,
            PhoneNumber = address.PhoneNumber,
            Email = address.Email,
            ProvinceId = address.TblCity.ProvinceId,
            CityId = address.CityId,
            PostalCode = address.PostalCode,
            Address = address.Address
        };

        ViewBag.Provinces = new SelectList(
            _context.TblProvince.ToList(),
            "Id", "ProvinceName", model.ProvinceId);

        ViewBag.Cities = new SelectList(
            _context.TblCity.Where(c => c.ProvinceId == model.ProvinceId).ToList(),
            "Id", "CityName", model.CityId);

        return View(model);
    }

    // POST: Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserAddressEditViewModel model)
    {
        var currentuser = await _userManager.GetUserAsync(User);

        if (!ModelState.IsValid)
        {
            ViewBag.Provinces = new SelectList(
                _context.TblProvince.ToList(),
                "Id", "ProvinceName", model.ProvinceId);

            ViewBag.Cities = new SelectList(
                _context.TblCity.Where(c => c.ProvinceId == model.ProvinceId).ToList(),
                "Id", "CityName", model.CityId);

            return View(model);
        }

        var oldAddress = _context.TblUserAddresses
            .SingleOrDefault(a => a.Id == model.Id && a.UserId == currentuser.Id && !a.IsDeleted);

        if (oldAddress == null)
        {
            TempData["W"] = "آدرس یافت نشد";
            return RedirectToAction(nameof(Index));
        }

        // آدرس قدیمی رو Soft Delete می‌کنیم تا سفارش‌هایی که قبلاً
        // به همین آدرس (AddressId) وصل شدن، آدرسشون دست‌نخورده بمونه
        oldAddress.IsDeleted = true;
        oldAddress.ModifyDate = DateTime.Now;
        _context.Update(oldAddress);

        // به‌جای Update، یه آدرس جدید با اطلاعات ویرایش‌شده می‌سازیم
        var newAddress = new TblUserAddresses
        {
            UserId = currentuser.Id,
            Name = model.Name,
            Family = model.Family,
            PhoneNumber = model.PhoneNumber,
            Email = model.Email,
            CityId = model.CityId,
            PostalCode = model.PostalCode,
            Address = model.Address,
            CreateDate = DateTime.Now,
            ModifyDate = DateTime.Now,
            IsDeleted = false
        };

        _context.TblUserAddresses.Add(newAddress);
        await _context.SaveChangesAsync();

        TempData["S"] = "آدرس با موفقیت ویرایش شد";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public JsonResult GetCitiesByProvince(int provinceId)
    {
        var cities = _context.TblCity
            .Where(c => c.ProvinceId == provinceId)
            .Select(c => new { id = c.Id, name = c.CityName })
            .ToList();

        return Json(cities);
    }
}
