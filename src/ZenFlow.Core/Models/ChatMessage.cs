using System;

namespace ZenFlow.Core.Models;

public class ChatMessage
{
    public string Sender { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime Timestamp { get; set; }
    public string FormattedTime => Timestamp.ToString("HH:mm");
    public bool IsUser => Sender == "User";
}
