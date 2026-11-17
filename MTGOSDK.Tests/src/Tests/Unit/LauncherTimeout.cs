/** @file
  Copyright (c) 2026, Cory Bennett. All rights reserved.
  SPDX-License-Identifier: Apache-2.0
**/

using System;
using System.Threading;
using System.Threading.Tasks;

using MTGOSDK.Core.Remoting;


namespace MTGOSDK.UnitTests;

/// <summary>
/// Launcher deadlines measure inactivity, not total installation time.
/// </summary>
public class LauncherTimeout
{
  private static readonly Type s_timeout = typeof(LaunchProgress).Assembly
    .GetType("MTGOSDK.Core.Remoting.LaunchProgressTimeout", throwOnError: true)!;

  [TestCase(false)]
  [TestCase(true)]
  public async Task Test_AdvancingStagesOrPercentages_ExtendTheDeadline(bool stages)
  {
    using var timeout = Create(TimeSpan.FromSeconds(2));
    CancellationToken token = Token(timeout);

    // Each report arrives within the idle limit, but total work exceeds it.
    for (int step = 0; step < 4; step++)
    {
      Report(timeout, stages
        ? new LaunchProgress((LaunchStage)step)
        : new LaunchProgress(LaunchStage.Downloading, percentage: step * 10));
      await Task.Delay(750);
      Assert.That(token.IsCancellationRequested, Is.False);
    }
  }

  [TestCase(20)]
  [TestCase(10)]
  public async Task Test_RepeatedOrRegressingByteCounts_DoNotKeepAnOperationAlive(long bytes)
  {
    using var timeout = Create(TimeSpan.FromSeconds(1));
    CancellationToken token = Token(timeout);
    Report(timeout, new LaunchProgress(LaunchStage.Downloading,
      percentage: 20, bytesDownloaded: 20, totalBytes: 100));

    // Changing percentages, totals and messages cannot substitute for downloaded bytes.
    for (int attempt = 0; attempt < 30 && !token.IsCancellationRequested; attempt++)
    {
      Report(timeout, new LaunchProgress(LaunchStage.Downloading,
        percentage: 50, bytesDownloaded: bytes, totalBytes: 200, message: "Still downloading"));
      await Task.Delay(100);
    }

    Assert.That(token.IsCancellationRequested, Is.True,
      "A stalled transfer must time out even when ClickOnce keeps reporting status");
  }

  [Test]
  public async Task Test_NoProgress_StillTimesOutAndReportsMissingDetails()
  {
    using var timeout = Create(TimeSpan.FromMilliseconds(100));
    CancellationToken token = Token(timeout);
    await Task.Delay(300);

    Assert.Multiple(() =>
    {
      Assert.That(token.IsCancellationRequested, Is.True);
      Assert.That(Details(timeout), Does.Contain("No progress was reported"));
    });
  }

  [Test]
  public void Test_LateOutput_AfterDisposal_DoesNotThrow()
  {
    var timeout = Create(TimeSpan.FromSeconds(1));
    timeout.Dispose();

    Assert.DoesNotThrow(() => Report(timeout,
      new LaunchProgress(LaunchStage.Downloading, bytesDownloaded: 12, totalBytes: 100)));
  }

  // Exercise the SDK implementation without adding a public API for its deadline.
  private static IDisposable Create(TimeSpan timeout) =>
    (IDisposable)Activator.CreateInstance(s_timeout, [timeout])!;

  private static CancellationToken Token(IDisposable timeout) =>
    (CancellationToken)s_timeout.GetProperty("Token")!.GetValue(timeout)!;

  private static string Details(IDisposable timeout) =>
    (string)s_timeout.GetProperty("Details")!.GetValue(timeout)!;

  private static void Report(IDisposable timeout, LaunchProgress progress) =>
    s_timeout.GetMethod("Report")!.Invoke(timeout, [progress]);
}
