using Microsoft.AspNetCore.Mvc;
using Web.Models;

namespace Web.Controllers
{
    public class ChatController : Controller
    {
        private readonly AppDbContext _context;

        public ChatController(AppDbContext context)
        {
            _context = context;
        }

        // GET /Chat/AdminChats - Employee/Admin chat management dashboard
        [HttpGet]
        public IActionResult AdminChats()
        {
            int? roleId = HttpContext.Session.GetInt32("RoleId");
            if (roleId == null || (roleId != 1 && roleId != 2))
                return RedirectToAction("Index", "Home");

            // Get distinct customer IDs who have sent messages
            var customerIds = _context.ChatMessages
                .Where(m => m.IsFromCustomer)
                .Select(m => m.SenderId)
                .Distinct()
                .ToList();

            var customers = _context.Users
                .Where(u => customerIds.Contains(u.Id))
                .Select(u => new { u.Id, u.FullName, u.UserName })
                .ToList()
                .Select(u => new { u.Id, Name = u.FullName ?? u.UserName })
                .ToList();

            ViewBag.Customers = customers;
            return View();
        }

        // GET /Chat/GetMessages?customerId=X - Load conversation history
        [HttpGet]
        public IActionResult GetMessages(int? customerId)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            int? roleId = HttpContext.Session.GetInt32("RoleId");

            if (userId == null)
                return Json(new { success = false, message = "Unauthorized" });

            List<ChatMessage> messages;

            // Admin/Employee: view specific customer conversation
            if ((roleId == 1 || roleId == 2) && customerId.HasValue)
            {
                messages = _context.ChatMessages
                    .Where(m => m.SenderId == customerId.Value || m.ReceiverId == customerId.Value)
                    .OrderBy(m => m.SentDate)
                    .ToList();
            }
            else
            {
                // Customer: view their own conversation
                messages = _context.ChatMessages
                    .Where(m => m.SenderId == userId.Value || m.ReceiverId == userId.Value)
                    .OrderBy(m => m.SentDate)
                    .ToList();
            }

            return Json(messages.Select(m => new
            {
                m.Id,
                m.SenderName,
                m.Message,
                m.IsFromCustomer,
                sentDate = m.SentDate.ToString("HH:mm dd/MM")
            }));
        }

        // POST /Chat/SendMessage - Customer sends a message
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SendMessage([FromBody] SendMessageRequest req)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            int? roleId = HttpContext.Session.GetInt32("RoleId");
            string? userName = HttpContext.Session.GetString("UserName");

            if (userId == null)
                return Json(new { success = false, message = "Vui lòng đăng nhập để sử dụng tính năng chat." });

            if (string.IsNullOrWhiteSpace(req.Message))
                return Json(new { success = false, message = "Tin nhắn không được để trống." });

            bool isCustomer = roleId == 3 || roleId == null;

            var msg = new ChatMessage
            {
                SenderId = userId.Value,
                SenderName = userName ?? "Khách hàng",
                ReceiverId = isCustomer ? null : req.CustomerId,
                Message = req.Message.Trim(),
                SentDate = DateTime.Now,
                IsFromCustomer = isCustomer
            };
            _context.ChatMessages.Add(msg);
            _context.SaveChanges();

            // Auto-reply from support if customer sent and no employee reply yet in the last 5 min
            if (isCustomer)
            {
                var recentReply = _context.ChatMessages
                    .Where(m => m.ReceiverId == userId.Value && !m.IsFromCustomer && m.SentDate >= DateTime.Now.AddMinutes(-5))
                    .Any();

                if (!recentReply)
                {
                    var autoReply = new ChatMessage
                    {
                        SenderId = 0,
                        SenderName = "Hỗ trợ viên",
                        ReceiverId = userId.Value,
                        Message = "Cảm ơn bạn đã liên hệ! Bộ phận hỗ trợ của FlycamStore đã nhận được câu hỏi và sẽ liên hệ trực tiếp với bạn ngay.",
                        SentDate = DateTime.Now.AddSeconds(1),
                        IsFromCustomer = false
                    };
                    _context.ChatMessages.Add(autoReply);
                    _context.SaveChanges();
                }
            }

            return Json(new { success = true });
        }

        // POST /Chat/ReplyMessage - Employee/Admin replies to a customer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ReplyMessage([FromBody] ReplyMessageRequest req)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            int? roleId = HttpContext.Session.GetInt32("RoleId");
            string? userName = HttpContext.Session.GetString("UserName");

            if (userId == null || (roleId != 1 && roleId != 2))
                return Json(new { success = false, message = "Không có quyền." });

            if (string.IsNullOrWhiteSpace(req.Message) || req.CustomerId <= 0)
                return Json(new { success = false, message = "Dữ liệu không hợp lệ." });

            var msg = new ChatMessage
            {
                SenderId = userId.Value,
                SenderName = userName ?? "Hỗ trợ viên",
                ReceiverId = req.CustomerId,
                Message = req.Message.Trim(),
                SentDate = DateTime.Now,
                IsFromCustomer = false
            };
            _context.ChatMessages.Add(msg);
            _context.SaveChanges();

            return Json(new { success = true });
        }
    }

    public class SendMessageRequest
    {
        public string Message { get; set; } = string.Empty;
        public int? CustomerId { get; set; }
    }

    public class ReplyMessageRequest
    {
        public string Message { get; set; } = string.Empty;
        public int CustomerId { get; set; }
    }
}
