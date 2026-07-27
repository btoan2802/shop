using System;

namespace Web.Models
{
    public class ChatMessage
    {
        public int Id { get; set; }

        public int SenderId { get; set; }

        public string SenderName { get; set; } = string.Empty;

        public int? ReceiverId { get; set; }

        public string Message { get; set; } = string.Empty;

        public DateTime SentDate { get; set; }

        public bool IsFromCustomer { get; set; }
        public bool IsRead { get; set; }
    }
}

