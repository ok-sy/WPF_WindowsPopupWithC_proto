using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Popup.Dtos;
using Popup.Models;

namespace Popup
{
    public partial class DemoWindow
    {
        private void JsonValidatorButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new Window
            {
                Title = "JSON Validator — 로컬 검증 (API 미호출)",
                Owner = this, Width = 1070, Height = 790, MinWidth = 740, MinHeight = 560,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Background = Brushes.White
            };
            var main = new Grid { Margin = new Thickness(16) };
            main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(2, GridUnitType.Star) });
            main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new StackPanel { Orientation = Orientation.Horizontal };
            var mode = new ComboBox { Width = 205, Margin = new Thickness(0,0,12,8) };
            mode.Items.Add("WPF 수신 JSON");
            mode.Items.Add("서버 저장 JSON (3117)");
            mode.SelectedIndex = 0;
            header.Children.Add(mode);
            // POL-14-02 : Demo 모드 (2026-11-30) — 유형별 예시·3117 옵션 샘플을 한 창으로 합친다. 장애 샘플은 Demo 화면 '장애 샘플' 버튼(별도 창).
            var samples = new Button { Content = "샘플", Padding = new Thickness(14,6,14,6), Margin = new Thickness(0,0,10,8),
                ToolTip = "유형별 JSON 예시(WPF 수신) · 3117 옵션 샘플(기본 + 옵션 1개 변경 + 규칙 위반)" };
            header.Children.Add(samples);
            var submit = new Button { Content = "Submit · 검증", Padding = new Thickness(16,6,16,6), Margin = new Thickness(0,0,10,8) };
            header.Children.Add(submit);
            var preview = new Button { Content = "팝업 띄우기", Padding = new Thickness(14,6,14,6), Margin = new Thickness(0,0,0,8),
                ToolTip = "검증 통과한 정규화 JSON으로 실제 팝업을 띄웁니다. 결과는 저장·전송하지 않습니다." };
            header.Children.Add(preview);
            Grid.SetRow(header,0); main.Children.Add(header);

            var input = new TextBox
            {
                AcceptsReturn = true, AcceptsTab = true, FontFamily = new FontFamily("Consolas"),
                FontSize = 12, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Text = DemoJsonValidator.Example("TEXT", true)
            };
            Grid.SetRow(input,1); main.Children.Add(input);
            var filters = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,10,0,6) };
            var summary = new TextBlock { Text = "JSON을 붙여넣고 Submit을 누르세요.", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,20,0) };
            filters.Children.Add(summary);
            var filter = new ComboBox { Width = 125 };
            foreach (var name in new[] { "전체", "ERROR", "WARNING", "PASS" }) filter.Items.Add(name);
            filter.SelectedIndex = 0;
            filters.Children.Add(filter);
            Grid.SetRow(filters,2); main.Children.Add(filters);

            var issueList = new ListBox { FontFamily = new FontFamily("Consolas"), FontSize = 12 };
            Grid.SetRow(issueList,3); main.Children.Add(issueList);
            var normalizedPanel = new DockPanel { Margin = new Thickness(0,8,0,0) };
            var normalizedCopy = new Button { Content = "보정 결과 복사", IsEnabled = false, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(normalizedCopy, Dock.Top);
            normalizedPanel.Children.Add(normalizedCopy);
            var normalized = new TextBox
            {
                IsReadOnly = true, AcceptsReturn = true, FontFamily = new FontFamily("Consolas"), FontSize = 12,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            normalizedPanel.Children.Add(normalized);
            Grid.SetRow(normalizedPanel,4); main.Children.Add(normalizedPanel);

            DemoJsonValidator.Outcome? last = null;
            void Render()
            {
                if (last == null) return;
                issueList.Items.Clear();
                string selected = filter.SelectedItem?.ToString() ?? "전체";
                foreach (var i in last.Issues.Where(i => selected == "전체" || i.Severity == selected))
                    issueList.Items.Add($"{i.Severity,-7} {i.Path} — {i.Description}");
                summary.Text = $"ERROR {last.Issues.Count(i => i.Severity == "ERROR")} / WARNING {last.Issues.Count(i => i.Severity == "WARNING")} / PASS {last.Issues.Count(i => i.Severity == "PASS")}";
                normalized.Text = last.Normalized;
                normalizedCopy.IsEnabled = last.Normalized.Length > 0;
            }
            submit.Click += (_, _) => { last = DemoJsonValidator.Validate(input.Text, mode.SelectedIndex == 0); Render(); };
            preview.Click += (_, _) =>
            {
                last = DemoJsonValidator.Validate(input.Text, mode.SelectedIndex == 0);
                Render();
                PreviewValidatedJson(last, window);
            };
            samples.Click += (_, _) => ShowSamplesDialog(window, (json, receiveMode) =>
            {
                mode.SelectedIndex = receiveMode ? 0 : 1;
                input.Text = json; last = null; issueList.Items.Clear(); normalized.Clear();
                summary.Text = $"샘플이 입력됐습니다({(receiveMode ? "WPF 수신" : "3117")} 모드). Submit으로 검증하거나 '팝업 띄우기'를 누르세요.";
            });
            filter.SelectionChanged += (_, _) => Render();
            normalizedCopy.Click += (_, _) => { if (last?.Normalized.Length > 0) Clipboard.SetText(last.Normalized); };
            issueList.SelectionChanged += (_, _) =>
            {
                if (issueList.SelectedItem is not string selected) return;
                var issue = last?.Issues.FirstOrDefault(i => selected.StartsWith(i.Severity.PadRight(7) + " " + i.Path + " —", StringComparison.Ordinal));
                if (issue == null) return;
                string key = issue.Path.Split('.').Last().Split('[')[0];
                int pos = input.Text.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
                if (pos >= 0) { input.Focus(); input.Select(pos, key.Length + 2); input.ScrollToLine(input.GetLineIndexFromCharacterIndex(pos)); }
            };
            window.Content = main;
            window.ShowDialog();
        }

        /*
         * POL-14-02 : Demo 모드 (TODO51 장애 샘플, 2026-11-30)
         * ■ 장애 샘플 창 — 카테고리(결과 수신 / 결과 저장) → 샘플 선택 → WPF·Server 2열 × 요청·수신 2행으로 HTTP 교환 1번을 보여 준다.
         *   WPF 요청 | Server 수신(받은 요청 + 서버 처리)
         *   WPF 수신(받은 응답 + WPF 처리) | Server 응답(보낸 응답)
         * - 결과 수신의 WPF 처리 칸은 실제 표시 변환(_popupService.CreatePopupOptions)·장애 결과 생성 코드를 돌린 결과다.
         * - API·결과 큐를 호출하지 않고 팝업도 띄우지 않는다.
         */
        private void FaultSamplesButton_Click(object sender, RoutedEventArgs e)
        {
            var scenarios = DemoFaultScenarios.Build(dto => _popupService.CreatePopupOptions(new List<PopupResponseDto> { dto }).Single());
            var window = new Window
            {
                Title = "Error Sample — 결과 수신 · 결과 저장 (API 미호출)",
                Owner = this, Width = 1180, Height = 820, MinWidth = 820, MinHeight = 560,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brushes.White
            };
            var root = new DockPanel { Margin = new Thickness(16) };
            var toolbar = new StackPanel { Orientation = Orientation.Horizontal };
            DockPanel.SetDock(toolbar, Dock.Top);
            var category = new ComboBox { Width = 190, Margin = new Thickness(0,0,8,8), ToolTip = "결과 수신 = 조회 응답 장애, 결과 저장 = 결과 응답 장애" };
            foreach (string c in DemoFaultScenarios.Categories) category.Items.Add(c);
            var picker = new ComboBox { Width = 420, Margin = new Thickness(0,0,8,8) };
            // 체크 = 요청·응답 JSON 본문만(HTTP 줄·헤더·서버/WPF 처리 설명 제외). 1행은 요청 본문, 2행은 응답 본문.
            var jsonOnly = new CheckBox { Content = "JSON만 보기", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4,0,0,8),
                ToolTip = "요청·응답 JSON 본문만 표시합니다(HTTP 요청줄·헤더·서버/WPF 처리 설명 제외)." };
            var codes = new Button { Content = "코드표", Padding = new Thickness(12,4,12,4), Margin = new Thickness(12,0,0,8),
                ToolTip = "응답 code(E·R)·결과 status·장애 결과 resultCode와 WPF 처리" };
            codes.Click += (_, _) => ShowResponseCodeTable(window);
            toolbar.Children.Add(category); toolbar.Children.Add(picker); toolbar.Children.Add(jsonOnly); toolbar.Children.Add(codes);
            root.Children.Add(toolbar);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            void Place(UIElement element, int row, int column) { Grid.SetRow(element, row); Grid.SetColumn(element, column); grid.Children.Add(element); }
            TextBlock Heading(string text) => new() { Text = text, FontWeight = FontWeights.SemiBold, FontSize = 14, Margin = new Thickness(0,0,0,6) };
            TextBlock RowLabel(string text) => new() { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,4,10,0), Foreground = Brushes.DimGray };
            TextBox Pane(string name)
            {
                var box = new TextBox
                {
                    IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Consolas"), FontSize = 12,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(6), Background = new SolidColorBrush(Color.FromRgb(0xF8, 0xF9, 0xFB))
                };
                System.Windows.Automation.AutomationProperties.SetName(box, name);
                return box;
            }
            Place(Heading("WPF"), 0, 1);
            Place(Heading("Server"), 0, 3);
            Place(RowLabel("요청"), 1, 0);
            Place(RowLabel("수신"), 3, 0);
            var wpfRequest = Pane("WPF 요청"); var serverReceived = Pane("Server 수신");
            var wpfReceived = Pane("WPF 수신"); var serverResponse = Pane("Server 응답");
            // 1행: WPF가 보낸 요청 → 서버가 받은 요청 / 2행: WPF가 받은 응답 ← 서버가 보낸 응답
            Place(new DockPanel { Children = { Caption("WPF → 서버 (보낸 요청)"), wpfRequest } }, 1, 1);
            Place(new DockPanel { Children = { Caption("서버가 받은 요청 · 서버 처리"), serverReceived } }, 1, 3);
            Place(new DockPanel { Children = { Caption("WPF가 받은 응답 · WPF 처리"), wpfReceived } }, 3, 1);
            Place(new DockPanel { Children = { Caption("서버 → WPF (보낸 응답)"), serverResponse } }, 3, 3);
            root.Children.Add(grid);

            static TextBlock Caption(string text)
            {
                var caption = new TextBlock { Text = text, Foreground = Brushes.Gray, FontSize = 12, Margin = new Thickness(0,0,0,4) };
                DockPanel.SetDock(caption, Dock.Top);
                return caption;
            }
            category.SelectionChanged += (_, _) =>
            {
                picker.Items.Clear();
                foreach (var s in scenarios.Where(s => s.Category == (string)category.SelectedItem)) picker.Items.Add(s);
                picker.SelectedIndex = 0;
            };
            void ShowScenario()
            {
                if (picker.SelectedItem is not DemoFaultScenarios.Scenario s) return;
                bool json = jsonOnly.IsChecked == true;
                wpfRequest.Text = json ? s.RequestJson : s.WpfRequest;
                serverReceived.Text = json ? s.RequestJson : s.ServerReceived;
                wpfReceived.Text = json ? s.ResponseJson : s.WpfReceived;
                serverResponse.Text = json ? s.ResponseJson : s.ServerResponse;
            }
            picker.SelectionChanged += (_, _) => ShowScenario();
            jsonOnly.Checked += (_, _) => ShowScenario();
            jsonOnly.Unchecked += (_, _) => ShowScenario();
            window.Content = root;
            category.SelectedIndex = 0;
            window.ShowDialog();
        }

        /* ■ 응답 코드표 창 — DemoFaultScenarios.CodeTable()을 표로 보여 준다(읽기 전용, 행 선택·Ctrl+C 복사). */
        private static void ShowResponseCodeTable(Window owner)
        {
            var grid = new DataGrid
            {
                ItemsSource = DemoFaultScenarios.CodeTable(), IsReadOnly = true, AutoGenerateColumns = false,
                HeadersVisibility = DataGridHeadersVisibility.Column, CanUserAddRows = false, GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
                ClipboardCopyMode = DataGridClipboardCopyMode.IncludeHeader, FontSize = 12, Margin = new Thickness(0,8,0,0)
            };
            void Column(string header, string path, double width, bool wrap = false)
            {
                var style = new Style(typeof(TextBlock));
                if (wrap) style.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
                style.Setters.Add(new Setter(TextBlock.MarginProperty, new Thickness(4,3,4,3)));
                grid.Columns.Add(new DataGridTextColumn
                {
                    Header = header, Binding = new System.Windows.Data.Binding(path), ElementStyle = style,
                    Width = wrap ? new DataGridLength(width, DataGridLengthUnitType.Star) : new DataGridLength(width)
                });
            }
            Column("status", nameof(DemoFaultScenarios.CodeRow.Status), 150);
            Column("구분", nameof(DemoFaultScenarios.CodeRow.Kind), 80);
            Column("code", nameof(DemoFaultScenarios.CodeRow.Code), 100);
            Column("이름", nameof(DemoFaultScenarios.CodeRow.Name), 190);
            Column("응답", nameof(DemoFaultScenarios.CodeRow.Response), 110);
            Column("상황", nameof(DemoFaultScenarios.CodeRow.Situation), 1, wrap: true);
            Column("WPF 처리", nameof(DemoFaultScenarios.CodeRow.WpfHandling), 1.3, wrap: true);
            var note = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DimGray,
                Text = "E = HTTP 오류 본문 {code, message, timestamp}, R = HTTP 200 결과 응답 {resultId, status, code, message}. "
                     + "WPF는 code를 판정에 쓰지 않고(로그 전용) HTTP 상태와 결과 status로만 분기한다. 서버 기준: WpfResponseCodes."
            };
            DockPanel.SetDock(note, Dock.Top);
            var dialog = new Window
            {
                Title = "응답 코드표 — code · status · WPF 처리", Owner = owner, Width = 1180, Height = 640, MinWidth = 760, MinHeight = 400,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brushes.White,
                Content = new DockPanel { Margin = new Thickness(12), Children = { note, grid } }
            };
            dialog.ShowDialog();
        }

        /*
         * ■ 검증 결과로 팝업 띄우기 — in : 검증 결과 · 소유 창 · out: 없음(팝업 표시 또는 안내)
         * - ERROR가 있으면 띄우지 않는다. 정규화 JSON(기본값 적용 후)을 PopupResponseDto로 바꿔 실제 PopupFactory·PopupManager로 표시한다.
         * - 결과 훅(EnqueueResult)을 연결하지 않아 닫기·제출 결과를 저장·전송하지 않고 Demo 서버 상태도 바꾸지 않는다.
         */
        private void PreviewValidatedJson(DemoJsonValidator.Outcome outcome, Window owner)
        {
            var errors = outcome.Issues.Where(i => i.Severity == "ERROR").ToList();
            if (errors.Count > 0 || outcome.Normalized.Length == 0)
            {
                MessageBox.Show(owner, "ERROR가 있어 팝업을 띄우지 않습니다.\n\n" + string.Join("\n", errors.Take(6).Select(i => i.Path + " — " + i.Description)),
                    "팝업 띄우기", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_popupManager.HasOpenPopups)
            {
                MessageBox.Show(owner, "표시 중인 팝업이 있습니다. 먼저 닫아 주세요.", "팝업 띄우기", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                PopupResponseDto dto = DemoJsonSamples3117.ToPreviewDto(outcome.Normalized);
                PopupOptions options = _popupService.CreatePopupOptions(new List<PopupResponseDto> { dto }).Single();
                options.FlushResultsInBackground = () => SetRunState("대기 · JSON 미리보기 닫힘(결과 미전송)");
                _popupManager.Show(options);
                SetRunState($"JSON 미리보기 표시 중 · {dto.PopupId} — 결과는 저장·전송하지 않습니다");
            }
            catch (Exception exception)
            {
                MessageBox.Show(owner, "팝업을 만드는 중 오류가 발생했습니다.\n\n" + exception.Message, "팝업 띄우기",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /* 샘플 창 한 줄. ReceiveMode = WPF 수신 모드로 검증(아니면 3117 모드). ExpectValid = ERROR 없이 통과해야 하는 샘플. */
        internal sealed record ValidatorSample(string Group, string Display, string Json, bool ReceiveMode, bool ExpectValid)
        {
            public override string ToString() => Display;
        }

        internal const string ExampleGroup = "유형별 예시 (WPF 수신)";
        private const string Prefix3117 = "3117 · ";

        /* 그룹 순서: 유형별 예시(최소·전체) → 3117 유형별 → 3117 규칙 위반 */
        internal static List<ValidatorSample> ValidatorSamples()
        {
            var list = new List<ValidatorSample>();
            foreach (string type in DemoJsonValidator.Types)
                foreach (bool minimal in new[] { true, false })
                    list.Add(new(ExampleGroup, $"{type,-10} {(minimal ? "최소 JSON" : "전체 JSON(기본값 채움)")}", DemoJsonValidator.Example(type, minimal), true, true));
            foreach (var s in DemoJsonSamples3117.Samples())
                list.Add(new(Prefix3117 + (s.ExpectValid ? s.Type : DemoJsonSamples3117.InvalidGroup), s.ToString(), s.Json, false, s.ExpectValid));
            return list;
        }

        /*
         * ■ 샘플 창 — 유형별 JSON 예시(WPF 수신)와 3117 옵션 샘플을 한 창에서 고른다(2026-11-30 통합).
         * - 그룹 필터·설명(3117은 가짓수 산정)·JSON 보기·입력창 적용(그룹에 맞게 검증 모드 전환)·검증 후 팝업 띄우기
         * - API·결과 큐는 호출하지 않는다. 조회 응답 장애 샘플은 Demo 화면의 '장애 샘플' 버튼(OpenJsonValidator)에서 연다.
         */
        private void ShowSamplesDialog(Window owner, Action<string, bool> applyToInput)
        {
            var all = ValidatorSamples();
            var all3117 = DemoJsonSamples3117.Samples();
            var dialog = new Window
            {
                Title = "샘플 — 유형별 예시 · 3117 옵션 샘플", Owner = owner, Width = 1100, Height = 760,
                MinWidth = 760, MinHeight = 520, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brushes.White
            };
            var root = new DockPanel { Margin = new Thickness(12) };
            var toolbar = new StackPanel { Orientation = Orientation.Horizontal };
            DockPanel.SetDock(toolbar, Dock.Top);
            var filter = new ComboBox { Width = 190, Margin = new Thickness(0,0,8,8) };
            filter.Items.Add(ExampleGroup);
            filter.Items.Add(Prefix3117 + "전체");
            foreach (string t in DemoJsonSamples3117.SampleTypes) filter.Items.Add(Prefix3117 + t);
            filter.Items.Add(Prefix3117 + DemoJsonSamples3117.InvalidGroup);
            var apply = new Button { Content = "입력창에 적용", Margin = new Thickness(0,0,8,8) };
            var show = new Button { Content = "검증 후 팝업 띄우기", Margin = new Thickness(0,0,8,8) };
            var copy = new Button { Content = "JSON 복사", Margin = new Thickness(0,0,8,8) };
            toolbar.Children.Add(filter); toolbar.Children.Add(apply); toolbar.Children.Add(show); toolbar.Children.Add(copy);
            root.Children.Add(toolbar);
            var count = new TextBox
            {
                IsReadOnly = true, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Consolas"), FontSize = 12,
                Height = 110, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0,0,0,8)
            };
            DockPanel.SetDock(count, Dock.Top);
            root.Children.Add(count);
            var body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var list = new ListBox { FontFamily = new FontFamily("Consolas"), FontSize = 12, Margin = new Thickness(0,0,8,0) };
            var json = new TextBox
            {
                IsReadOnly = true, AcceptsReturn = true, FontFamily = new FontFamily("Consolas"), FontSize = 12,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            Grid.SetColumn(json, 1);
            body.Children.Add(list); body.Children.Add(json);
            root.Children.Add(body);

            string CountText(string selected)
            {
                if (selected == ExampleGroup)
                    return $"유형별 JSON 예시 {all.Count(s => s.Group == ExampleGroup)}건 — WPF 수신 JSON(popupId·deliveryId 포함). 최소 = 필수값만, 전체 = WPF DTO 기본값을 채운 형태.";
                string sub = selected[Prefix3117.Length..];
                if (sub == DemoJsonSamples3117.InvalidGroup)
                    return $"규칙 위반 예시 {all3117.Count(s => !s.ExpectValid)}건 — 3117 모드 검증에서 ERROR가 나와야 정상입니다(저장 전 거절 대상).";
                var types = sub == "전체" ? DemoJsonSamples3117.SampleTypes : new[] { sub };
                var lines = types.Select(t =>
                {
                    int n = all3117.Count(s => s.Type == t && s.ExpectValid);
                    return $"{t,-10} 이론 {DemoJsonSamples3117.CombinationCount(t),13:N0}가지 · 옵션 영역 {DemoJsonSamples3117.Domains(t).Count}개 · 샘플 {n}건(기본 1 + 옵션 변경 {n - 1})"
                        + (sub == "전체" ? "" : "\n  = " + DemoJsonSamples3117.Breakdown(t));
                }).ToList();
                if (sub == "전체")
                    lines.Add($"{"합계",-10} 이론 {DemoJsonSamples3117.SampleTypes.Sum(DemoJsonSamples3117.CombinationCount),13:N0}가지 · 샘플 {all3117.Count(s => s.ExpectValid)}건 + 규칙 위반 {all3117.Count(s => !s.ExpectValid)}건");
                return string.Join("\n", lines) + "\n※ 이론 = 옵션 영역 값 수의 곱(숫자 옵션은 기본/지정 대표값 2개). 샘플은 옵션 값을 하나씩만 바꿔 모든 값이 한 번 이상 나옵니다.";
            }
            void Refresh()
            {
                string selected = filter.SelectedItem?.ToString() ?? ExampleGroup;
                list.Items.Clear();
                foreach (var s in all.Where(s => s.Group == selected
                             || (selected == Prefix3117 + "전체" && s.Group.StartsWith(Prefix3117, StringComparison.Ordinal))))
                    list.Items.Add(s);
                count.Text = CountText(selected);
                if (list.Items.Count > 0) list.SelectedIndex = 0;
            }
            ValidatorSample? Current() => list.SelectedItem as ValidatorSample;
            void ShowSelected() { if (Current() is { } s) PreviewValidatedJson(DemoJsonValidator.Validate(s.Json, s.ReceiveMode), dialog); }
            list.SelectionChanged += (_, _) => json.Text = Current()?.Json ?? "";
            filter.SelectionChanged += (_, _) => Refresh();
            copy.Click += (_, _) => { if (Current() is { } s) Clipboard.SetText(s.Json); };
            apply.Click += (_, _) => { if (Current() is { } s) { applyToInput(s.Json, s.ReceiveMode); dialog.Close(); } };
            show.Click += (_, _) => ShowSelected();
            list.MouseDoubleClick += (_, _) => ShowSelected();
            dialog.Content = root;
            filter.SelectedIndex = 0;
            Refresh();
            dialog.ShowDialog();
        }
    }
}
