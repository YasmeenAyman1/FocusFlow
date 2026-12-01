using FocusFlow.BLL.Services;
using FocusFlow.DAL.Entities;

namespace FocusFlow.Tests;

public class TimerStateCalculatorTests
{
    private static readonly DateTime Start = new(2026, 11, 30, 9, 0, 0, DateTimeKind.Utc);

    private static TimerSessionSnapshot Snapshot(
        SessionPhase phase = SessionPhase.Focus,
        int completedCycles = 0,
        bool paused = false,
        int pausedSeconds = 0,
        TimerMode mode = TimerMode.Pomodoro)
        => new(mode, phase, 25, 5, 15, Start, completedCycles, paused, pausedSeconds, Start);

    [Fact]
    public void FocusPhase_CompletesAndStartsBreak()
    {
        var result = TimerStateCalculator.Advance(Snapshot(), Start.AddMinutes(25));

        Assert.Equal(SessionPhase.Break, result.Snapshot.Phase);
        Assert.Equal(1, result.Snapshot.CompletedFocusCycles);
        Assert.Equal(Start.AddMinutes(25), result.Snapshot.PhaseStartedAt);
        Assert.Single(result.PhaseTransitions);
        Assert.Equal(SessionPhase.Break, result.PhaseTransitions[0]);
        Assert.Equal(0, result.State.ElapsedSec);
    }

    [Fact]
    public void FourthFocusCycle_StartsLongBreak()
    {
        var result = TimerStateCalculator.Advance(
            Snapshot(completedCycles: 3),
            Start.AddMinutes(25));

        Assert.Equal(SessionPhase.LongBreak, result.Snapshot.Phase);
        Assert.Equal(4, result.Snapshot.CompletedFocusCycles);
    }

    [Fact]
    public void LongElapsedTime_AdvancesThroughMultiplePhases()
    {
        // 25 focus + 5 break + 25 focus + 5 break = 60 minutes.
        var result = TimerStateCalculator.Advance(Snapshot(), Start.AddMinutes(60));

        Assert.Equal(2, result.Snapshot.CompletedFocusCycles);
        Assert.Equal(SessionPhase.Focus, result.Snapshot.Phase);
        Assert.Equal(Start.AddMinutes(60), result.Snapshot.PhaseStartedAt);
        Assert.Equal(4, result.PhaseTransitions.Count);
        Assert.Equal(0, result.State.ElapsedSec);
    }

    [Fact]
    public void Pause_FreezesElapsedTime()
    {
        var paused = TimerStateCalculator.Pause(Snapshot(), Start.AddMinutes(10));
        var result = TimerStateCalculator.Advance(paused, Start.AddMinutes(30));

        Assert.True(result.Snapshot.IsPaused);
        Assert.Equal(600, result.Snapshot.PausedElapsedSeconds);
        Assert.Equal(600, result.State.ElapsedSec);
        Assert.Equal(SessionPhase.Focus, result.Snapshot.Phase);
        Assert.Empty(result.PhaseTransitions);
    }

    [Fact]
    public void Resume_ContinuesFromPausedElapsedTime()
    {
        var paused = TimerStateCalculator.Pause(Snapshot(), Start.AddMinutes(10));
        var resumed = TimerStateCalculator.Resume(paused, Start.AddMinutes(30));
        var result = TimerStateCalculator.Advance(resumed, Start.AddMinutes(32));

        Assert.False(result.Snapshot.IsPaused);
        Assert.Equal(720, result.State.ElapsedSec);
    }

    [Fact]
    public void SkipBreak_ReturnsToFocusAtCurrentTime()
    {
        var breakSnapshot = Snapshot(phase: SessionPhase.Break, completedCycles: 1);
        var result = TimerStateCalculator.SkipBreak(breakSnapshot, Start.AddMinutes(2));

        Assert.Equal(SessionPhase.Focus, result.Phase);
        Assert.Equal(Start.AddMinutes(2), result.PhaseStartedAt);
        Assert.Equal(1, result.CompletedFocusCycles);
    }

    [Fact]
    public void NormalMode_DoesNotTransitionPhases()
    {
        var result = TimerStateCalculator.Advance(
            Snapshot(mode: TimerMode.Normal),
            Start.AddHours(2));

        Assert.Equal(SessionPhase.Focus, result.Snapshot.Phase);
        Assert.Equal(0, result.State.PhaseDurationSec);
        Assert.Equal(7200, result.State.ElapsedSec);
        Assert.Empty(result.PhaseTransitions);
    }
}
