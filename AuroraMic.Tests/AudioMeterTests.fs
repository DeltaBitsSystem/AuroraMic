module AuroraMic.Tests.AudioMeterTests

open Xunit
open System
open AuroraMic.Client

// Helper to reset state between tests
let private resetLevels () = AndroidMic.resetLevelsForTest()

[<Fact>]
let ``rmsLevel returns zero when not running`` () =
    resetLevels()
    let level = AndroidMic.rmsLevel()
    Assert.Equal(0.0f, level)

[<Fact>]
let ``peakLevel returns zero when not running`` () =
    resetLevels()
    let level = AndroidMic.peakLevel()
    Assert.Equal(0.0f, level)

[<Fact>]
let ``isRunning returns false initially`` () =
    resetLevels()
    Assert.False(AndroidMic.isRunning())

// ========== REAL BEHAVIOR TESTS ==========

[<Fact>]
let ``calculateLevels computes correct RMS for uniform samples`` () =
    // All samples at 0.5 → RMS = 0.5
    let samples = System.Span([| 0.5f; 0.5f; 0.5f; 0.5f |])
    AndroidMic.calculateLevels samples
    let level = AndroidMic.rmsLevel()
    Assert.InRange(level, 0.49f, 0.51f)

[<Fact>]
let ``calculateLevels computes correct RMS for varying samples`` () =
    // Samples: 0.3, 0.4 → RMS = sqrt((0.09 + 0.16) / 2) = sqrt(0.125) ≈ 0.354
    let samples = System.Span([| 0.3f; 0.4f |])
    AndroidMic.calculateLevels samples
    let level = AndroidMic.rmsLevel()
    Assert.InRange(level, 0.35f, 0.36f)

[<Fact>]
let ``calculateLevels computes correct peak for varying samples`` () =
    let samples = System.Span([| 0.1f; 0.9f; 0.3f |])
    AndroidMic.calculateLevels samples
    let peak = AndroidMic.peakLevel()
    Assert.InRange(peak, 0.89f, 0.91f)

[<Fact>]
let ``calculateLevels handles silence`` () =
    let samples = System.Span([| 0.0f; 0.0f; 0.0f |])
    AndroidMic.calculateLevels samples
    Assert.Equal(0.0f, AndroidMic.rmsLevel())
    Assert.Equal(0.0f, AndroidMic.peakLevel())

[<Fact>]
let ``calculateLevels handles negative samples`` () =
    // abs(-0.8) = 0.8, so peak should be 0.8
    let samples = System.Span([| -0.8f; 0.2f |])
    AndroidMic.calculateLevels samples
    Assert.InRange(AndroidMic.peakLevel(), 0.79f, 0.81f)

[<Fact>]
let ``rmsLevel is always less than or equal to peakLevel`` () =
    let samples = System.Span([| 0.1f; 0.7f; 0.3f; 0.9f |])
    AndroidMic.calculateLevels samples
    Assert.True(AndroidMic.rmsLevel() <= AndroidMic.peakLevel(),
        $"RMS ({AndroidMic.rmsLevel()}) should be <= Peak ({AndroidMic.peakLevel()})")

[<Fact>]
let ``calculateLevels resets correctly`` () =
    // First call with audio
    AndroidMic.calculateLevels (System.Span([| 0.9f |]))
    Assert.True(AndroidMic.rmsLevel() > 0.0f)
    
    // Simulate stop (reset levels)
    AndroidMic.resetLevelsForTest()
    Assert.Equal(0.0f, AndroidMic.rmsLevel())
    Assert.Equal(0.0f, AndroidMic.peakLevel())
