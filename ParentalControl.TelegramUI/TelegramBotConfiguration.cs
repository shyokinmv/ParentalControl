namespace ParentalControl.TelegramUI
{
    public class TelegramBotConfiguration
    {
        public static string Name => "Telegram";

        public string BotToken { get; set; }
        public long ChatId { get; set; }
    }
}
