using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Collections.ObjectModel;
using System.Windows;
using ZenFlow.Core.Enums;
using ZenFlow.Core.Models;
using ZenFlow.Core.Services;

namespace ZenFlow.UI.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly BreathingTicker _ticker;
    private readonly CompanionService _companion;
    private string _statusText = "Ready";
    private string _companionMessage = "Hi! I'm ZenBot.";
    private string _recommendationText = "";
    private double _progress = 0;
    private double _breathingScale = 1.0;
    private string _faceExpression = "( ◕ ᴗ ◕ )";
    private bool _isRunning;
    private BreathingState _currentState = BreathingState.Idle;
    private bool _isChatOpen;
    private string _userMessage = "";

    private DateTime _lastJokeTime = DateTime.MinValue;

    public ObservableCollection<ChatMessage> ChatHistory { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsChatOpen
    {
        get => _isChatOpen;
        set { _isChatOpen = value; OnPropertyChanged(); }
    }

    public string UserMessage
    {
        get => _userMessage;
        set { _userMessage = value; OnPropertyChanged(); }
    }

    public string StatusText
    {
        get => _statusText;
        set { _statusText = value; OnPropertyChanged(); }
    }

    public string CompanionMessage
    {
        get => _companionMessage;
        set { _companionMessage = value; OnPropertyChanged(); }
    }

    public string RecommendationText
    {
        get => _recommendationText;
        set { _recommendationText = value; OnPropertyChanged(); }
    }

    public double Progress
    {
        get => _progress;
        set { _progress = value; OnPropertyChanged(); }
    }

    public double BreathingScale
    {
        get => _breathingScale;
        set { _breathingScale = value; OnPropertyChanged(); }
    }

    public string FaceExpression
    {
        get => _faceExpression;
        set { _faceExpression = value; OnPropertyChanged(); }
    }

    public ICommand ToggleCommand { get; }
    public ICommand LoginCommand { get; }
    public ICommand ToggleChatCommand { get; }
    public ICommand SendMessageCommand { get; }

    public MainViewModel()
    {
        _ticker = new BreathingTicker();
        _companion = new CompanionService();
        
        _ticker.StateChanged += OnStateChanged;
        _ticker.ProgressUpdated += OnProgressUpdated;
        ToggleCommand = new RelayCommand(ToggleBreathing);
        LoginCommand = new RelayCommand(LoginToCopilot);
        ToggleChatCommand = new RelayCommand(ToggleChat);
        SendMessageCommand = new RelayCommand(SendMessage);
        
        CompanionMessage = _companion.GetMessageForState(BreathingState.Idle);
    }

    private void ToggleChat()
    {
        IsChatOpen = !IsChatOpen;
        if (IsChatOpen)
        {
            UserMessage = ""; // Clear input
            if (ChatHistory.Count == 0)
            {
                ChatHistory.Add(new ChatMessage { Sender = "ZenBot", Text = CompanionMessage, Timestamp = DateTime.Now });
            }
        }
    }

    private async void SendMessage()
    {
        if (string.IsNullOrWhiteSpace(UserMessage)) return;

        var msg = UserMessage;
        UserMessage = ""; // Clear input immediately
        
        try
        {
            // Add User Message
            AddToHistory("User", msg);

            // Show thinking state in bubble
            CompanionMessage = "Thinking... ( . _ . )";
            
            var response = await _companion.Copilot.SendChatAsync(msg);
            
            // Check for Pattern Command
            if (response.Contains("[PATTERN:"))
            {
                try
                {
                    var start = response.IndexOf("[PATTERN:") + 9;
                    var end = response.IndexOf("]", start);
                    var content = response.Substring(start, end - start);
                    var parts = content.Split(',');
                    
                    if (parts.Length == 4)
                    {
                        var p = new BreathingPattern
                        {
                            Name = "Custom Flow",
                            InhaleDuration = double.Parse(parts[0].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                            HoldAfterInhaleDuration = double.Parse(parts[1].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                            ExhaleDuration = double.Parse(parts[2].Trim(), System.Globalization.CultureInfo.InvariantCulture),
                            HoldAfterExhaleDuration = double.Parse(parts[3].Trim(), System.Globalization.CultureInfo.InvariantCulture)
                        };
                        
                        _ticker.Stop();
                        _ticker.Start(p);
                        _isRunning = true;
                        
                        // Clean response for display
                        response = response.Substring(0, response.IndexOf("[PATTERN:")).Trim();
                    }
                }
                catch { /* Ignore parsing errors */ }
            }

            // Add Bot Response
            AddToHistory("ZenBot", response);
            CompanionMessage = response;
        }
        catch (Exception ex)
        {
            AddToHistory("System", $"Error: {ex.Message}");
            CompanionMessage = "Ouch, something went wrong.";
        }
    }

    private void AddToHistory(string sender, string text)
    {
        Application.Current.Dispatcher.Invoke(() => 
        {
            ChatHistory.Add(new ChatMessage { Sender = sender, Text = text, Timestamp = DateTime.Now });
        });
    }

    private async void LoginToCopilot()
    {
        StatusText = "Connecting...";
        await _companion.Copilot.StartDeviceFlowAsync((code, uri) => 
        {
            CompanionMessage = $"LOGIN REQUIRED!\nCode: {code}\n(Browser opened)";
        });
        
        if (_companion.Copilot.IsLoggedIn)
        {
            StatusText = "Connected!";
            CompanionMessage = "Copilot connected! ( ^ _ ^ )v";
        }
        else
        {
            StatusText = "Login Failed";
            CompanionMessage = "Could not connect. ( T _ T )";
        }
    }

    private void ToggleBreathing()
    {
        if (_isRunning)
        {
            _ticker.Stop();
            StatusText = "Paused";
            CompanionMessage = "Good job! Take a break. ( ^ _ ^ )";
            FaceExpression = "( ^ _ ^ )";
            BreathingScale = 1.0;
            _isRunning = false;
            
            // Try to recommend something when stopping
            var recommendation = _companion.GetRecommendation();
            if (recommendation != null)
            {
                RecommendationText = $"Tip: {recommendation.Name} - {recommendation.Description}";
            }
        }
        else
        {
            // 4s Inhale / 4s Exhale pattern
            var pattern = new BreathingPattern 
            { 
                Name = "Energy & Calm", 
                InhaleDuration = 4.0, 
                HoldAfterInhaleDuration = 0.0, 
                ExhaleDuration = 4.0, 
                HoldAfterExhaleDuration = 0.0 
            };
            _ticker.Start(pattern);
            _isRunning = true;
            RecommendationText = ""; // Clear recommendation
        }
    }

    private async void OnStateChanged(BreathingState state, double duration)
    {
        _currentState = state;
        StatusText = state.ToString();
        
        // Only update message if chat is NOT open and we are not in a conversation
        // For simplicity, if chat was just used, maybe we pause auto-jokes?
        // Let's just check IsChatOpen.
        if (!IsChatOpen)
        {
             // Async update for jokes - throttled to every 25 seconds
             if ((DateTime.Now - _lastJokeTime).TotalSeconds >= 25)
             {
                 CompanionMessage = await _companion.GetJokeForStateAsync(state);
                 _lastJokeTime = DateTime.Now;
             }
        }
        
        Progress = 0;

        // Set initial scale for hold states to prevent jumping
        if (state == BreathingState.HoldAfterInhale) BreathingScale = 1.5;
        if (state == BreathingState.HoldAfterExhale) BreathingScale = 1.0;

        // Update Face
        FaceExpression = state switch
        {
            BreathingState.Inhale => "( 0 ◡ 0 )",
            BreathingState.HoldAfterInhale => "( > ◡ < )",
            BreathingState.Exhale => "( ￣ ▽ ￣ )",
            BreathingState.HoldAfterExhale => "( . _ . )",
            _ => "( ◕ ᴗ ◕ )"
        };
    }

    private void OnProgressUpdated(double progress)
    {
        Progress = progress * 100; // For ProgressBar (optional now)

        // Calculate Scale for Breathing Animation (1.0 to 1.5)
        if (_currentState == BreathingState.Inhale)
        {
            BreathingScale = 1.0 + (0.5 * progress);
        }
        else if (_currentState == BreathingState.Exhale)
        {
            BreathingScale = 1.5 - (0.5 * progress);
        }
    }

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public class RelayCommand : ICommand
{
    private readonly Action _execute;
    public RelayCommand(Action execute) => _execute = execute;
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => _execute();
    public event EventHandler? CanExecuteChanged
    {
        add { CommandManager.RequerySuggested += value; }
        remove { CommandManager.RequerySuggested -= value; }
    }
}