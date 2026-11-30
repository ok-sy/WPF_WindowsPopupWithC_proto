using Popup.Services;
using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;

namespace Popup
{
    /*
     * POL-14-02 : Demo 모드 (2026-11-30)
     * ■ Demo 모드 전환 버튼 — 인메모리 Demo(--demo) ↔ API Demo(-Demo -Api)
     * - in : 상단 모드 배지 옆 전환 버튼 클릭(확인 창)
     * - out: 반대 모드 실행 인자로 같은 EXE를 새로 실행하고 지금 프로세스는 정상 종료(App.ExitAgent)
     * - 창 안에서 화면만 바꾸지 않는다: 모드마다 결과 큐·HTTP 연결·로그가 달라 상태가 섞이지 않게 프로세스를 새로 띄운다.
     * - 단일 실행 잠금은 새 프로세스에 --restarted를 붙여 앞 프로세스가 끝날 때까지 최대 5초 기다리게 한다(CrashGuard 재시작과 같은 경로).
     * - 그 밖의 실행 인자(--tray 등)는 그대로 넘긴다. 로그·입력값·장애 주입 선택·메모리 결과 큐는 초기화된다.
     */
    public partial class DemoWindow
    {
        private void InitializeModeSwitch()
        {
            ModeSwitchButton.Content = IsApiDemo ? "로컬 샘플로 전환" : "API 모드로 전환";
            ModeSwitchButton.ToolTip = IsApiDemo
                ? "인메모리 Demo(--demo)로 다시 실행합니다. 로그·입력값·미전송 결과는 초기화됩니다."
                : "API Demo(-Demo -Api)로 다시 실행합니다. 로그·샘플 상태는 초기화됩니다.";
        }

        /// <summary>전환 후 실행 인자. 모드 인자(demo·api)와 --restarted를 지우고 새 모드 인자 + --restarted를 붙인다.</summary>
        internal static string[] ModeSwitchArguments(string[] current, bool toApi)
        {
            static string Name(string a) => a.Trim().TrimStart('-').ToLowerInvariant();
            var kept = current.Where(a => Name(a) is not ("demo" or "api") && !a.Equals(CrashGuard.RestartedArgument, StringComparison.OrdinalIgnoreCase));
            var mode = toApi ? new[] { "-Demo", "-Api" } : new[] { "--demo" };
            return kept.Concat(mode).Append(CrashGuard.RestartedArgument).ToArray();
        }

        private void ModeSwitchButton_Click(object sender, RoutedEventArgs e)
        {
            bool toApi = !IsApiDemo;
            string target = toApi ? "API Demo(-Demo -Api)" : "로컬 샘플(--demo)";
            string lost = IsApiDemo && _apiQueue?.CountPending() > 0
                ? $"\n\n미전송 결과 {_apiQueue.CountPending()}건이 있습니다. 전환하면 버려집니다."
                : string.Empty;
            if (MessageBox.Show(this, $"{target} 모드로 다시 실행합니다.\n로그·입력값·장애 주입 선택·표시 중 팝업은 초기화됩니다.{lost}",
                    "Demo 모드 전환", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
                return;

            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath))
            {
                MessageBox.Show(this, "실행 파일 경로를 알 수 없어 전환하지 못했습니다.", "Demo 모드 전환", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            string[] arguments = ModeSwitchArguments(Environment.GetCommandLineArgs().Skip(1).ToArray(), toApi);
            try
            {
                var start = new ProcessStartInfo(exePath) { UseShellExecute = false, WorkingDirectory = AppContext.BaseDirectory };
                foreach (string argument in arguments) start.ArgumentList.Add(argument);
                Process.Start(start);
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, "새 모드로 실행하지 못했습니다.\n\n" + exception.Message, "Demo 모드 전환", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (Application.Current is App app) app.ExitAgent();
            else Application.Current?.Shutdown();
        }
    }
}
