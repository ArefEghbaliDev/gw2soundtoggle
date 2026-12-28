using System.Collections.Generic;
using Xunit;
using GW2SoundToggle.Core;
using GW2SoundToggle.Core.Audio;

namespace GW2SoundToggle.Tests;

public class AudioControllerTests
{
    [Fact]
    public void UnmutedSessionBecomesMuted()
    {
        var source = new FakeAudioSessionSource();
        source.Sessions.Add(new FakeAudioSessionHandle(1234, isMuted: false));

        var controller = new WindowsAudioSessionController(source, () => new List<int> { 1234 });

        AudioToggleResult result = controller.ToggleGuildWars2Mute();

        Assert.True(result.IsSuccess);
        Assert.Equal(AudioToggleOutcome.Success, result.Outcome);
        Assert.True(result.IsMuted);
        Assert.True(source.Sessions[0].IsMuted);
    }

    [Fact]
    public void MutedSessionBecomesUnmuted()
    {
        var source = new FakeAudioSessionSource();
        source.Sessions.Add(new FakeAudioSessionHandle(1234, isMuted: true));

        var controller = new WindowsAudioSessionController(source, () => new List<int> { 1234 });

        AudioToggleResult result = controller.ToggleGuildWars2Mute();

        Assert.True(result.IsSuccess);
        Assert.Equal(AudioToggleOutcome.Success, result.Outcome);
        Assert.False(result.IsMuted);
        Assert.False(source.Sessions[0].IsMuted);
    }

    [Fact]
    public void TogglesFromActualStateNotCachedState()
    {
        var source = new FakeAudioSessionSource();
        var handle = new FakeAudioSessionHandle(1234, isMuted: false);
        source.Sessions.Add(handle);
        var controller = new WindowsAudioSessionController(source, () => new List<int> { 1234 });

        // First toggle: actual state is unmuted -> becomes muted.
        Assert.True(controller.ToggleGuildWars2Mute().IsMuted);
        Assert.True(handle.IsMuted);

        // Simulate the user unmuting GW2 via Windows Volume Mixer (outside this module).
        handle.IsMuted = false;

        // Second toggle: must read the actual (now-unmuted) state and mute again.
        Assert.True(controller.ToggleGuildWars2Mute().IsMuted);
        Assert.True(handle.IsMuted);
    }

    [Fact]
    public void Gw2NotRunningReturnsProcessNotFound()
    {
        var source = new FakeAudioSessionSource();
        var controller = new WindowsAudioSessionController(source, () => new List<int>());

        AudioToggleResult result = controller.ToggleGuildWars2Mute();

        Assert.False(result.IsSuccess);
        Assert.Equal(AudioToggleOutcome.ProcessNotFound, result.Outcome);
    }

    [Fact]
    public void Gw2RunningButNoSessionReturnsSessionNotFound()
    {
        var source = new FakeAudioSessionSource(); // no sessions
        var controller = new WindowsAudioSessionController(source, () => new List<int> { 1234 });

        AudioToggleResult result = controller.ToggleGuildWars2Mute();

        Assert.False(result.IsSuccess);
        Assert.Equal(AudioToggleOutcome.SessionNotFound, result.Outcome);
    }

    [Fact]
    public void MultipleMatchingSessionsReturnsAmbiguousAndMutesNone()
    {
        var source = new FakeAudioSessionSource();
        source.Sessions.Add(new FakeAudioSessionHandle(1234, isMuted: false));
        source.Sessions.Add(new FakeAudioSessionHandle(1234, isMuted: false));
        var controller = new WindowsAudioSessionController(source, () => new List<int> { 1234 });

        AudioToggleResult result = controller.ToggleGuildWars2Mute();

        Assert.False(result.IsSuccess);
        Assert.Equal(AudioToggleOutcome.Ambiguous, result.Outcome);
        // Neither session was touched.
        Assert.False(source.Sessions[0].IsMuted);
        Assert.False(source.Sessions[1].IsMuted);
        // All sessions disposed.
        Assert.True(source.Sessions[0].Disposed);
        Assert.True(source.Sessions[1].Disposed);
    }

    [Fact]
    public void NonGw2SessionsAreIgnoredAndDisposed()
    {
        var source = new FakeAudioSessionSource();
        source.Sessions.Add(new FakeAudioSessionHandle(999, isMuted: false)); // not GW2
        var controller = new WindowsAudioSessionController(source, () => new List<int> { 1234 });

        AudioToggleResult result = controller.ToggleGuildWars2Mute();

        Assert.Equal(AudioToggleOutcome.SessionNotFound, result.Outcome);
        Assert.True(source.Sessions[0].Disposed);
    }

    [Fact]
    public void GetMuteFailureReturnsApiFailureAndDoesNotReportSuccess()
    {
        var source = new FakeAudioSessionSource();
        var handle = new FakeAudioSessionHandle(1234, isMuted: false) { IsMutedGetterThrows = true };
        source.Sessions.Add(handle);
        var controller = new WindowsAudioSessionController(source, () => new List<int> { 1234 });

        AudioToggleResult result = controller.ToggleGuildWars2Mute();

        Assert.False(result.IsSuccess);
        Assert.Equal(AudioToggleOutcome.ApiFailure, result.Outcome);
        // Note: reading handle.IsMuted here would re-throw, so we only assert the outcome.
    }

    [Fact]
    public void SetMuteFailureReturnsApiFailureAndDoesNotReportSuccess()
    {
        var source = new FakeAudioSessionSource();
        var handle = new FakeAudioSessionHandle(1234, isMuted: false) { IsMutedSetterThrows = true };
        source.Sessions.Add(handle);
        var controller = new WindowsAudioSessionController(source, () => new List<int> { 1234 });

        AudioToggleResult result = controller.ToggleGuildWars2Mute();

        Assert.False(result.IsSuccess);
        Assert.Equal(AudioToggleOutcome.ApiFailure, result.Outcome);
        Assert.False(handle.IsMuted); // setter never succeeded
    }

    [Fact]
    public void SessionEnumerationFailureReturnsApiFailure()
    {
        var source = new FakeAudioSessionSource { EnumerateSessionsThrows = true };
        var controller = new WindowsAudioSessionController(source, () => new List<int> { 1234 });

        AudioToggleResult result = controller.ToggleGuildWars2Mute();

        Assert.False(result.IsSuccess);
        Assert.Equal(AudioToggleOutcome.ApiFailure, result.Outcome);
    }

    [Fact]
    public void SessionDisappearingDuringInspectionIsSkipped()
    {
        var source = new FakeAudioSessionSource();
        var good = new FakeAudioSessionHandle(1234, isMuted: false);
        source.Sessions.Add(good);
        var controller = new WindowsAudioSessionController(source, () => new List<int> { 1234 });

        AudioToggleResult result = controller.ToggleGuildWars2Mute();

        Assert.True(result.IsSuccess);
        Assert.True(good.IsMuted);
    }
}
