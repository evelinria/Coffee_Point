using System.Diagnostics;
using System.Net.Http;
using OpenQA.Selenium.Support.UI;

namespace CoffeePoint.UITests
{
    public class ServerFixture : IDisposable
    {
        private readonly Process? _serverProcess;
        public string BaseUrl { get; } = "https://localhost:7099";

        public ServerFixture()
        {
            var solutionDir = Directory.GetParent(AppContext.BaseDirectory)!.Parent!.Parent!.Parent!.Parent!.FullName;
            var webProjectPath = Path.Combine(solutionDir, "CoffeePoint");

            // Кожен прогін починається з чистої тестової бази
            foreach (var file in new[] { "coffeepoint.test.db", "coffeepoint.test.db-shm", "coffeepoint.test.db-wal" })
            {
                File.Delete(Path.Combine(webProjectPath, file));
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"run --no-build --urls {BaseUrl}",
                WorkingDirectory = webProjectPath,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.Environment["ConnectionStrings__Default"] = "Data Source=coffeepoint.test.db";

            _serverProcess = Process.Start(startInfo);
            WaitForServerReady();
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
            var wait = new DefaultWait<ServerFixture>(this)
            {
                Timeout = TimeSpan.FromSeconds(30),
                PollingInterval = TimeSpan.FromMilliseconds(250),
                Message = $"Не вдалося запустити вебсервер за адресою {BaseUrl}."
            };
            wait.Until(server => server.IsServerRunning());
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