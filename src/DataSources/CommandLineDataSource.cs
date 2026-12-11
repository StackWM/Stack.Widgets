namespace LostTech.Stack.Widgets.DataSources;

using System;
using System.Threading.Tasks;
using System.Windows.Markup;

/// <summary>
/// Executes specified command and returns the generated text
/// </summary>
[ContentProperty(nameof(CommandLineValueSource))]
public class CommandLineDataSource : AsyncDataSourceBase<string> {
    /// <summary>
    /// Default value of <see cref="Timeout"/>: <see cref="System.Threading.Timeout.InfiniteTimeSpan"/> (no limit).
    /// </summary>
    public static readonly TimeSpan DefaultTimeout = System.Threading.Timeout.InfiniteTimeSpan;

    public CommandLineValueSource CommandLineValueSource { get; set; } = new();

    TimeSpan timeout = DefaultTimeout;
    /// <summary>
    /// Optional limit on how long the command may take to finish writing its output.
    /// When set to a finite value and exceeded, the command is killed together with its child processes,
    /// and <see cref="AsyncDataSourceBase{T}.Error"/> is set to <see cref="TimeoutException"/>.
    /// <see cref="System.Threading.Timeout.InfiniteTimeSpan"/> means no limit.
    /// Default: <see cref="System.Threading.Timeout.InfiniteTimeSpan"/> (no limit: the command may take as long as it needs).
    /// </summary>
    /// <remarks>
    /// Regardless of this setting, only one command runs at a time: refreshes requested
    /// while it is running are coalesced into a single follow-up refresh.
    /// </remarks>
    public TimeSpan Timeout {
        get => this.timeout;
        set {
            if (value < TimeSpan.Zero && value != System.Threading.Timeout.InfiniteTimeSpan)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (value == this.timeout)
                return;
            this.timeout = value;
            this.OnPropertyChanged();
        }
    }

    public CommandLineDataSource() {
        this.CommandLineValueSource.PropertyChanged += delegate { this.DoAutoRefresh(); };
    }

    protected override async Task<string> RefreshValueAsync() {
        if (string.IsNullOrEmpty(this.CommandLineValueSource?.Program))
            throw new InvalidOperationException("Value source has not been configured");

        var timeLimit = this.Timeout;
        using var process = this.CommandLineValueSource.Start();
        var stream = this.CommandLineValueSource.ValueFromStdErr
            ? process.StandardError
            : process.StandardOutput;
        var output = stream.ReadToEndAsync();
        try {
            return await output.WaitAsync(timeLimit).ConfigureAwait(false);
        } catch (TimeoutException) {
            // A command that never closes its output (e.g. ssh to an unresponsive host)
            // would otherwise keep running until Stack exits.
            process.Kill();
            // the abandoned read ends once the process is gone. Observe its failure, if any.
            _ = output.ContinueWith(static t => t.Exception,
                                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
            throw new TimeoutException($"{this.CommandLineValueSource.Program} did not complete within {timeLimit}");
        }
    }
}
