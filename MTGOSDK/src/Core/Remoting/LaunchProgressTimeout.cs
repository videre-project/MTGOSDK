/** @file
  Copyright (c) 2026, Cory Bennett. All rights reserved.
  SPDX-License-Identifier: Apache-2.0
**/

using System;
using System.Globalization;
using System.Threading;


namespace MTGOSDK.Core.Remoting;

/// <summary>
/// Cancels stalled launcher operations while allowing active downloads to continue.
/// Shared with Launcher so standalone and SDK calls use the same timeout policy.
/// </summary>
internal sealed class LaunchProgressTimeout : IDisposable
{
  private readonly object _lock = new();
  private readonly TimeSpan _timeout;
  private readonly CancellationTokenSource _cancellation;
  private LaunchProgress? _lastProgress;
  private int _stage = -1;
  private long _bytesDownloaded = -1;
  private int _percentage = -1;
  private bool _disposed;

  public LaunchProgressTimeout(TimeSpan timeout)
  {
    _timeout = timeout;
    _cancellation = new CancellationTokenSource(timeout);
  }

  public CancellationToken Token => _cancellation.Token;

  public void Report(LaunchProgress progress)
  {
    lock (_lock)
    {
      // Output callbacks can finish after a timed-out operation has been disposed.
      if (_disposed) return;

      _lastProgress = progress;
      bool advanced = (int)progress.Stage > _stage;
      if (advanced)
      {
        _stage = (int)progress.Stage;
        _bytesDownloaded = -1;
        _percentage = -1;
      }

      // Repeated or regressing reports must not extend a stalled operation.
      // Use percentages only when ClickOnce does not supply byte counts.
      if ((int)progress.Stage == _stage)
      {
        advanced |= progress.BytesDownloaded.HasValue
          ? progress.BytesDownloaded.Value > _bytesDownloaded
          : progress.Percentage.HasValue && progress.Percentage.Value > _percentage;
        _bytesDownloaded = Math.Max(_bytesDownloaded, progress.BytesDownloaded ?? -1);
        _percentage = Math.Max(_percentage, progress.Percentage ?? -1);
      }

      if (advanced) _cancellation.CancelAfter(_timeout);
    }
  }

  public string Details
  {
    get
    {
      lock (_lock)
      {
        if (_lastProgress is null) return "No progress was reported.";

        string stage = _lastProgress.Stage switch
        {
          LaunchStage.CheckingForUpdates => "checking for updates",
          LaunchStage.VerifyingRequirements => "verifying application requirements",
          LaunchStage.Downloading => "downloading application files",
          LaunchStage.UpdateCompleted => "installation completed",
          LaunchStage.Starting => "starting MTGO",
          LaunchStage.Started => "MTGO started",
          LaunchStage.Failed => "failed",
          _ => _lastProgress.Stage.ToString()
        };
        string bytes = _lastProgress.BytesDownloaded.HasValue
          ? _lastProgress.TotalBytes.HasValue
            ? string.Format(CultureInfo.InvariantCulture, "{0} of {1} bytes downloaded",
                _lastProgress.BytesDownloaded, _lastProgress.TotalBytes)
            : string.Format(CultureInfo.InvariantCulture, "{0} bytes downloaded",
                _lastProgress.BytesDownloaded)
          : "download byte count unavailable";

        return $"Last progress: {stage}; {bytes}.";
      }
    }
  }

  public void Dispose()
  {
    lock (_lock)
    {
      _disposed = true;
      _cancellation.Dispose();
    }
  }
}
