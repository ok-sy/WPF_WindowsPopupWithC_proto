using System.IO;

namespace Popup.Services
{
    /// <summary>
    /// POL-14-02 : Demo 모드
    /// ■ Demo 미디어 주소
    /// - in : ImageUrl/VideoUrl(appsettings PopupApi.DemoMedia, MainWindow가 시작 때 넣음) · 로컬 파일 이름 상수 demo-image.jpg / demo-video.mp4
    /// - out: GetImageSource/GetVideoSource → 외부 URL 또는 로컬 파일 경로(예외 없음)
    /// - 우선순위: ① 설정 URL(외부 URL, 비어 있지 않으면 그대로) ② EXE 옆 Media 파일
    ///   ③ 없으면 EXE 옆 Media 경로를 그대로 돌려준다 — 파일이 없으므로 IMAGE·VIDEO 화면이 "불러올 수 없음" 오류를 표시한다(예외 없음).
    /// - 데모 미디어는 EXE에 내장하지 않는다(2026-12-04 용량 축소). Debug 빌드만 테스트용 미디어를 출력 폴더 Media에 복사한다(Popup.csproj).
    /// </summary>
    public static class DemoMediaPathService
    {
        public const string ImageFileName =
            "demo-image.jpg";

        public const string VideoFileName =
            "demo-video.mp4";

        /// <summary>appsettings PopupApi.DemoMedia.ImageUrl. 비어 있으면 로컬 데모 이미지를 쓴다.</summary>
        public static string ImageUrl { get; set; } = string.Empty;

        /// <summary>appsettings PopupApi.DemoMedia.VideoUrl. 비어 있으면 로컬 데모 영상을 쓴다.</summary>
        public static string VideoUrl { get; set; } = string.Empty;

        public static string GetImageSource()
        {
            return GetMediaSource(ImageUrl, ImageFileName);
        }

        public static string GetVideoSource()
        {
            return GetMediaSource(VideoUrl, VideoFileName);
        }

        private static string GetMediaSource(
            string configuredUrl,
            string fileName)
        {
            if (!string.IsNullOrWhiteSpace(configuredUrl))
            {
                return configuredUrl.Trim();
            }

            string mediaPath =
                Path.Combine(
                    AppContext.BaseDirectory,
                    "Media",
                    fileName);

            if (File.Exists(mediaPath))
            {
                return mediaPath;
            }

            return mediaPath;
        }
    }
}
