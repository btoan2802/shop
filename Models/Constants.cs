namespace Web.Models
{
    public static class PaymentMethods
    {
        public const string Balance = "Balance";
        public const string Bank = "Bank";
        public const string MoMo = "MoMo";
    }

    public static class OrderStatuses
    {
        public const string Pending = "Chờ xử lý";
        public const string PaidWallet = "Đã thanh toán (Trừ ví tài khoản)";
        public const string PendingBank = "Chờ chuyển khoản VietQR";
        public const string PendingMoMo = "Chờ thanh toán qua Ví MoMo";
        public const string Cancelled = "Đã hủy";
    }

    public static class SystemRoles
    {
        public const int Admin = 1;
        public const int Employee = 2;
        public const int Customer = 3;
    }
}
