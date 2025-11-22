using System;
using System.Timers;
using ZenFlow.Core.Enums;
using ZenFlow.Core.Models;

using Timer = System.Timers.Timer;

namespace ZenFlow.Core.Services;

public class BreathingTicker
{
    private readonly Timer _timer;
    private BreathingPattern _pattern;
    private DateTime _stateStartTime;

    public event Action<BreathingState, double>? StateChanged;
    public event Action<double>? ProgressUpdated; // 0.0 to 1.0

    public BreathingState CurrentState { get; private set; }

    public BreathingTicker()
    {
        _pattern = new BreathingPattern();
        _timer = new Timer(50); // 20 updates per second
        _timer.Elapsed += OnTimerElapsed;
    }

    public void Start(BreathingPattern pattern)
    {
        _pattern = pattern;
        CurrentState = BreathingState.Inhale;
        _stateStartTime = DateTime.Now;
        _timer.Start();
        StateChanged?.Invoke(CurrentState, _pattern.InhaleDuration);
    }

    public void Stop()
    {
        _timer.Stop();
        CurrentState = BreathingState.Idle;
        StateChanged?.Invoke(CurrentState, 0);
    }

    private void OnTimerElapsed(object? sender, ElapsedEventArgs e)
    {
        var elapsed = (DateTime.Now - _stateStartTime).TotalSeconds;
        double duration = GetDurationForState(CurrentState);

        if (elapsed >= duration)
        {
            MoveToNextState();
        }
        else
        {
            ProgressUpdated?.Invoke(elapsed / duration);
        }
    }

    private void MoveToNextState()
    {
        switch (CurrentState)
        {
            case BreathingState.Inhale:
                CurrentState = BreathingState.HoldAfterInhale;
                break;
            case BreathingState.HoldAfterInhale:
                CurrentState = BreathingState.Exhale;
                break;
            case BreathingState.Exhale:
                CurrentState = BreathingState.HoldAfterExhale;
                break;
            case BreathingState.HoldAfterExhale:
                CurrentState = BreathingState.Inhale;
                break;
        }

        _stateStartTime = DateTime.Now;
        double nextDuration = GetDurationForState(CurrentState);
        
        // Skip zero duration states
        if (nextDuration <= 0)
        {
            MoveToNextState();
            return;
        }

        StateChanged?.Invoke(CurrentState, nextDuration);
    }

    private double GetDurationForState(BreathingState state)
    {
        return state switch
        {
            BreathingState.Inhale => _pattern.InhaleDuration,
            BreathingState.HoldAfterInhale => _pattern.HoldAfterInhaleDuration,
            BreathingState.Exhale => _pattern.ExhaleDuration,
            BreathingState.HoldAfterExhale => _pattern.HoldAfterExhaleDuration,
            _ => 0
        };
    }
}