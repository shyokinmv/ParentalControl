namespace ParentalControl.Interfaces
{
    public class MyEventArgs : EventArgs
    {
        public string MsgType { get; set; }
        public long ChatId { get; set; }
        public string Text { get; set; }
    }
}
