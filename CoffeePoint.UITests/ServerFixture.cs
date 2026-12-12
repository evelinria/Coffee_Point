using System.Diagnostics;
using System.Net.Http;

namespace CoffeePoint.UITests
{
    public class ServerFixture : IDisposable
    {
        private readonly Process? _serverProcess;
        public string BaseUrl { get; } = "https://localhost:7041";

        public ServerFixture()
        {
            if (!IsServerRunning())
            {
                // Знаходимо шлях до папки основного проєкту CoffeePoint
                var solutionDir = Directory.GetParent(AppContext.BaseDirectory)!.Parent!.Parent!.Parent!.Parent!.FullName;
                var webProjectPath = Path.Combine(solutionDir, "CoffeePoint");

                var startInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"run --no-build --urls {BaseUrl}",
                    WorkingDirectory = webProjectPath,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                _serverProcess = Process.Start(startInfo);
                WaitForServerReady();
            }
        }

        private bool IsServerRunning()
        {
            try
            {
                using var handler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (_, _, _, _) => true
                };
                using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(1) };
                var response = client.GetAsync(BaseUrl).GetAwaiter().GetResult();
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private void WaitForServerReady()
        {
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < deadline)
            {
                if (IsServerRunning())
                    return;
                Thread.Sleep(250);
            }
            throw new TimeoutException($"Не вдалося запустити вебсервер за адресою {BaseUrl}.");
        }

        public void Dispose()
        {
            if (_serverProcess != null && !_serverProcess.HasExited)
            {
                _serverProcess.Kill(entireProcessTree: true);
                _serverProcess.Dispose();
            }
        }
    }
}