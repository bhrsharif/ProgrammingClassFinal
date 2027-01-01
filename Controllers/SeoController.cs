using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PgrogrammingClass.Data.DataContext;
using System.Text;
using System.Globalization;

namespace ProgrammingClassFinal.Controllers
{
    public class SeoController : Controller
    {
        private readonly ApplicationDbContext _context;
        public SeoController(ApplicationDbContext context)
        {
            _context = context;
        }

        [Route("sitemap.xml")]
        public async Task<IActionResult> Sitemap()
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var products = await _context.Tblproduct
                .Where(a => !a.IsDeleted)
                .Select(a => new { a.Id, a.Title, a.ModifyDate })
                .ToListAsync();
            var categories = await _context.TblCategory
                .Select(c => new { c.Id, c.ModifyDate })
                .ToListAsync();

            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
            sb.Append($"<url><loc>{baseUrl}/Home/Index</loc><changefreq>daily</changefreq></url>");

            foreach (var p in products)
            {
                sb.Append("<url>");
                sb.Append($"<loc>{baseUrl}/Product/{p.Id}/{Uri.EscapeDataString(p.Title)}</loc>");
                sb.Append($"<lastmod>{p.ModifyDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}</lastmod>");
                sb.Append("<changefreq>weekly</changefreq>");
                sb.Append("</url>");
            }

            foreach (var c in categories)
            {
                sb.Append("<url>");
                sb.Append($"<loc>{baseUrl}/Home/Product?CatId={c.Id}</loc>");
                sb.Append("</url>");
            }

            sb.Append("</urlset>");
            return Content(sb.ToString(), "application/xml");
        }
    }
}