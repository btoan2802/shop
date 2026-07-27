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
                .Select(u => new { 
                    u.Id, 
                    Name = u.FullName ?? u.UserName,
                    UnreadCount = _context.ChatMessages.Count(m => m.SenderId == u.Id && m.IsFromCustomer && !m.IsRead)
                })
                .ToList();

            ViewBag.Customers = customers;
            return View();
        }

        // GET /Chat/GetCustomerList - Load customer list dynamically for sidebar updates
        [HttpGet]
        public IActionResult GetCustomerList()
        {
            int? roleId = HttpContext.Session.GetInt32("RoleId");
            if (roleId != 1 && roleId != 2)
                return Json(new List<object>());

            var customerIds = _context.ChatMessages
                .Where(m => m.IsFromCustomer)
                .Select(m => m.SenderId)
                .Distinct()
                .ToList();

            var customers = _context.Users
                .Where(u => customerIds.Contains(u.Id))
                .Select(u => new { u.Id, u.FullName, u.UserName })
                .ToList()
                .Select(u => new { 
                    u.Id, 
                    name = u.FullName ?? u.UserName,
                    unreadCount = _context.ChatMessages.Count(m => m.SenderId == u.Id && m.IsFromCustomer && !m.IsRead)
                })
                .ToList();

            return Json(customers);
        }

        // GET /Chat/GetUnreadCount - Get total unread messages count for Employee/Admin
        [HttpGet]
        public IActionResult GetUnreadCount()
        {
            int? roleId = HttpContext.Session.GetInt32("RoleId");
            if (roleId != 1 && roleId != 2)
                return Json(new { count = 0 });

            int count = _context.ChatMessages
                .Count(m => m.IsFromCustomer && !m.IsRead);

            return Json(new { count = count });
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

                // Mark customer messages as read
                var unread = messages.Where(m => m.IsFromCustomer && !m.IsRead).ToList();
                if (unread.Any())
                {
                    foreach (var m in unread)
                    {
                        m.IsRead = true;
                    }
                    _context.SaveChanges();
                }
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
                return Json(new { success = false, message = "Vui lÃ²ng Ä‘Äƒng nháº­p Ä‘á»ƒ sá»­ dá»¥ng tÃ­nh nÄƒng chat." });

            if (string.IsNullOrWhiteSpace(req.Message))
                return Json(new { success = false, message = "Tin nháº¯n khÃ´ng Ä‘Æ°á»£c Ä‘á»ƒ trá»‘ng." });

            bool isCustomer = roleId == 3 || roleId == null;

            var msg = new ChatMessage
            {
                SenderId = userId.Value,
                SenderName = userName ?? "KhÃ¡ch hÃ ng",
                ReceiverId = isCustomer ? null : req.CustomerId,
                Message = req.Message.Trim(),
                SentDate = DateTime.Now,
                IsFromCustomer = isCustomer,
                IsRead = false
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
                        SenderName = "Há»— trá»£ viÃªn",
                        ReceiverId = userId.Value,
                        Message = "Cáº£m Æ¡n báº¡n Ä‘Ã£ liÃªn há»‡! Bá»™ pháº­n há»— trá»£ cá»§a FlycamStore Ä‘Ã£ nháº­n Ä‘Æ°á»£c cÃ¢u há»i vÃ  sáº½ liÃªn há»‡ trá»±c tiáº¿p vá»›i báº¡n ngay.",
                        SentDate = DateTime.Now.AddSeconds(1),
                        IsFromCustomer = false,
                        IsRead = true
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
                return Json(new { success = false, message = "KhÃ´ng cÃ³ quyá»n." });

            if (string.IsNullOrWhiteSpace(req.Message) || req.CustomerId <= 0)
                return Json(new { success = false, message = "Dá»¯ liá»‡u khÃ´ng há»£p lá»‡." });

            var msg = new ChatMessage
            {
                SenderId = userId.Value,
                SenderName = userName ?? "Há»— trá»£ viÃªn",
                ReceiverId = req.CustomerId,
                Message = req.Message.Trim(),
                SentDate = DateTime.Now,
                IsFromCustomer = false,
                IsRead = true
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
