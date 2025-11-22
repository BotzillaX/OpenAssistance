using System;
using System.Collections.Generic;
using System.Linq;
using ZenFlow.Core.Enums;
using ZenFlow.Core.Models;

namespace ZenFlow.Core.Services;

public class CompanionService
{
    private readonly List<AffiliateItem> _affiliateItems;
    private readonly Random _random = new Random();
    private readonly CopilotService _copilotService;

    public CompanionService()
    {
        _copilotService = new CopilotService();
        _affiliateItems = new List<AffiliateItem>
        {
            new AffiliateItem { Name = "Calming Green Tea", Description = "Perfect for relaxation after breathing.", AffiliateLink = "https://example.com/tea", Category = "Tea" },
            new AffiliateItem { Name = "Yoga Mat Pro", Description = "Stay grounded during your sessions.", AffiliateLink = "https://example.com/mat", Category = "Yoga" },
            new AffiliateItem { Name = "Meditation Cushion", Description = "Sit comfortably for longer.", AffiliateLink = "https://example.com/cushion", Category = "Comfort" }
        };
    }

    public CopilotService Copilot => _copilotService;

    public string GetMessageForState(BreathingState state)
    {
        return state switch
        {
            BreathingState.Idle => "Hi! I'm ZenBot. ( ◕ ᴗ ◕ ) \nClick Toggle to start!",
            BreathingState.Inhale => "Breathe in... ( ◡ ‿ ◡ )",
            BreathingState.HoldAfterInhale => "Hold it... ( ⊙ _ ⊙ )",
            BreathingState.Exhale => "Let it go... ( ￣ ▽ ￣ )",
            BreathingState.HoldAfterExhale => "Wait... ( . _ . )",
            _ => "Just breathe."
        };
    }

    public async System.Threading.Tasks.Task<string> GetJokeForStateAsync(BreathingState state)
    {
        if (!_copilotService.IsLoggedIn)
        {
            return GetMessageForState(state);
        }

        string context = state.ToString();
        string joke = await _copilotService.GenerateJokeAsync(context);
        return $"{GetMessageForState(state)}\n\n💡 {joke}";
    }

    public AffiliateItem? GetRecommendation()
    {
        // 20% chance to get a recommendation
        if (_random.NextDouble() > 0.8)
        {
            int index = _random.Next(_affiliateItems.Count);
            return _affiliateItems[index];
        }
        return null;
    }
}