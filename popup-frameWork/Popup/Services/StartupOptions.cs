using System;
using System.Diagnostics;

namespace Popup.Services
{
    /*
     * POL-15 : 배포·실행 환경
     * ■ 시작 옵션(트레이 표시·로그인 자동 시작)
     * - in : LaunchArguments(--tray) · 환경변수 WPF_POPUP_TRAY_ENABLED·WPF_POPUP_AUTOSTART_ENABLED · appsettings Startup.TrayEnabled·AutostartEnabled
     * - out: StartupOptions(TrayEnabled, AutostartEnabled)
     * - 개발 빌드는 기본 트레이 없음; 운영 빌드는 트레이 필수(버전정보 단일 메뉴). 관리 화면은 백그라운드로 숨긴다.
     *   우선순위: 명령행 옵션 > 환경변수 > appsettings(Startup) > 기본값.
     *   [설계 75] 운영 빌드(BuildProfile.AllowsExternalConfiguration=false)는 앱 설정 환경변수를 읽지 않으며 트레이를 true로 고정한다.
     *   --tray는 환경변수·appsettings의 false보다 우선한다(명령행이 없을 때 환경변수·appsettings 값을 false로 덮지 않음).
     *   환경변수가 비었거나 잘못된 값이면 appsettings, 그것도 없으면 기본값을 쓴다.
     *
     *   | 설정            | 환경변수                     | appsettings              | 기본값 | 명령행        |
     *   | 트레이 표시(개발) | WPF_POPUP_TRAY_ENABLED      | Startup.TrayEnabled      | false  | --tray → true |
     *   | 트레이 표시(운영) | 읽지 않음                    | 강제 true                | true   | 변경 불가 |
     *   | 로그인 자동 시작 | WPF_POPUP_AUTOSTART_ENABLED | Startup.AutostartEnabled | true   | 없음          |
     *
     * bool 값: true/false, 1/0, yes/no, on/off(대소문자·앞뒤 공백 무시). 그 밖의 값은 잘못된 값으로 보고 다음 순위를 쓴다(Debug 로그).
     * Demo 모드는 개발 화면을 다시 열 수단이 트레이뿐이라 이 값과 관계없이 트레이를 만든다(App에서 처리).
     */
    public sealed record StartupOptions(bool TrayEnabled, bool AutostartEnabled)
    {
        public const string TrayEnvironmentVariable = "WPF_POPUP_TRAY_ENABLED";
        public const string AutostartEnvironmentVariable = "WPF_POPUP_AUTOSTART_ENABLED";

        public static StartupOptions Resolve(LaunchArguments arguments, Func<string, string?>? readEnvironment = null,
            bool? configuredTray = null, bool? configuredAutostart = null)
        {
            ArgumentNullException.ThrowIfNull(arguments);
            // [설계 75] 운영 빌드는 앱 설정용 환경변수를 읽지 않는다(명령행 > appsettings > 기본값).
            readEnvironment ??= DefaultEnvironmentReader;
            // 운영 빌드는 앱 설정·환경변수·명령행과 관계없이 알림 영역 아이콘을 반드시 표시한다.
            // 개발 빌드에서는 종전 우선순위(--tray > 환경변수 > appsettings > false)를 유지한다.
            bool tray = !BuildProfile.AllowsExternalConfiguration || arguments.Tray
                || (ParseBool(readEnvironment(TrayEnvironmentVariable), TrayEnvironmentVariable) ?? configuredTray ?? false);
            bool autostart = ParseBool(readEnvironment(AutostartEnvironmentVariable), AutostartEnvironmentVariable)
                ?? configuredAutostart ?? true;
            return new StartupOptions(tray, autostart);
        }

        /// <summary>빌드 프로필별 기본 환경변수 읽기. 운영 빌드는 항상 null(미설정)을 돌려준다.</summary>
        internal static string? DefaultEnvironmentReader(string name) =>
            BuildProfile.AllowsExternalConfiguration ? Environment.GetEnvironmentVariable(name) : null;

        /// <summary>환경변수 bool 값. 비어 있으면 null(미설정), 알 수 없는 값도 null(다음 순위 사용)로 돌려준다.</summary>
        public static bool? ParseBool(string? value, string name = "")
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            switch (value.Trim().ToLowerInvariant())
            {
                case "true": case "1": case "yes": case "on": return true;
                case "false": case "0": case "no": case "off": return false;
                default:
                    Debug.WriteLine($"[STARTUP] {name} 값 '{value}'을 알 수 없어 다음 순위(appsettings·기본값)를 씁니다.");
                    return null;
            }
        }
    }
}
