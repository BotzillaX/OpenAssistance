namespace ZenFlow.Core.Models;

public class BreathingPattern
{
    public string Name { get; set; } = "Standard";
    public double InhaleDuration { get; set; } = 4.0;
    public double HoldAfterInhaleDuration { get; set; } = 7.0;
    public double ExhaleDuration { get; set; } = 8.0;
    public double HoldAfterExhaleDuration { get; set; } = 0.0;
}