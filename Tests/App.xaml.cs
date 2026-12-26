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
            if (e.Args is ["--render-benchmark", var resultPath, var mode])
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                base.OnStartup(e);
                Dispatcher.InvokeAsync(() => RunBenchmarkAsync(resultPath,
                    () => RenderingBenchmark.RunAsync(resultPath, mode == "dashboard")));
                return;
            }

            if (e.Args is ["--virtualization-benchmark", var output, var count, var enabled])
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                base.OnStartup(e);
                Dispatcher.InvokeAsync(() => RunBenchmarkAsync(output,
                    () => VirtualizationBenchmark.RunAsync(output, int.Parse(count), bool.Parse(enabled))));
                return;
            }

            StartupUri = new Uri("MainWindow.xaml", UriKind.Relative);
            base.OnStartup(e);
            var index = Array.IndexOf(e.Args, "--benchmark");
            if (index >= 0 && index + 1 < e.Args.Length)
                Dispatcher.InvokeAsync(() => RunBenchmarkAsync(e.Args[index + 1],
                    () => ChartBenchmark.RunAsync((MainWindow)MainWindow, e.Args[index + 1], started)));
        }

        private async Task RunBenchmarkAsync(string output, Func<Task> benchmark)
        {
            try
            {
                await benchmark();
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
