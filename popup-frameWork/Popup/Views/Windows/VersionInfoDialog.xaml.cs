using System.Reflection;
using System.Windows;
using System.Windows.Input;
using Popup.Services;

namespace Popup.Views.Windows;

/// <summary>
/// 운영 트레이 전용 버전정보 창. 업무 팝업/공통 PopupAlert의 디자인과 동작을 변경하지 않는다.
/// 모서리 및 모든 버튼의 CornerRadius=0, 헤더 검정, 로고 없음.
/// </summary>
public partial class VersionInfoDialog : Window
{
    public VersionInfoDialog()
    {
        InitializeComponent();

        // 배포 제품명은 어셈블리 Product 메타데이터에서 가져온다.
        // 실제 브랜드명이 미확정이므로 i-oneNet/FTC 레퍼런스 문구를 하드코딩하지 않는다.
        Assembly assembly = typeof(ClientVersion).Assembly;
        string? product = assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product;
        ProductNameText.Text = string.IsNullOrWhiteSpace(product)
            ? assembly.GetName().Name ?? string.Empty
            : product.Trim();
        VersionText.Text = ClientVersion.Value;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }
}
