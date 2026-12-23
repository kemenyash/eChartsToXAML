using System.Configuration;
using System.Data;
using System.IO;
using System.Windows;

namespace Tests
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            var started = DateTimeOffset.UtcNow;
            base.OnStartup(e);
            var index = Array.IndexOf(e.Args, "--benchmark");
            if (index >= 0 && index + 1 < e.Args.Length)
                Dispatcher.InvokeAsync(() => BenchmarkAsync(e.Args[index + 1], started));
        }

        private async Task BenchmarkAsync(string output, DateTimeOffset started)
        {
            try
            {
                await ChartBenchmark.RunAsync((MainWindow)MainWindow, output, started);
                Shutdown(0);
            }
            catch (Exception exception)
            {
                File.WriteAllText(output, exception.ToString());
                Shutdown(1);
            }
        }
    }

}
