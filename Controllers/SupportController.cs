using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers
{
    public class SupportController : Controller
    {
        [HttpGet]
        public IActionResult Instruction()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Warranty()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Repair()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Terms()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Privacy()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ReturnPolicy()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Faq()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Sitemap()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Blog()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Contact()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ContactSubmit(string name, string email, string message)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(message))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ thông tin liên hệ!";
                return RedirectToAction("Contact");
            }

            TempData["SuccessMessage"] = "Cảm ơn bạn đã liên hệ! Chúng tôi đã nhận được thông tin và sẽ phản hồi sớm nhất.";
            return RedirectToAction("Contact");
        }

        [HttpPost]
        public IActionResult SubscribeNewsletter(string email)
        {
            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
            {
                return Json(new { success = false, message = "Email không hợp lệ hoặc không đúng định dạng!" });
            }

            return Json(new { success = true, message = "Đăng ký nhận bản tin thành công! Cảm ơn bạn." });
        }
    }
}
