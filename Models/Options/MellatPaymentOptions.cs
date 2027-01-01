namespace ProgrammingClassFinal.Models.Options
{
    /// <summary>
    /// تنظیمات درگاه پرداخت بانک ملت. مقادیر این کلاس از appsettings.json / User Secrets /
    /// Environment Variables خوانده می‌شوند و هرگز نباید مستقیم در کد هاردکد شوند.
    /// </summary>
    public class MellatPaymentOptions
    {
        public string TerminalId { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string PayerId { get; set; }
        public string CallBackUrl { get; set; }
        public string GatewayBaseUrl { get; set; }
    }
}
