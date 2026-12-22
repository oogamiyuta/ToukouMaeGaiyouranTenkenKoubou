Imports System.Drawing
Imports System.Windows.Forms

''' <summary>タイトル見切れ点検の画面。1行に1候補を入力し、文字幅とプレビューと警告を表示する。</summary>
Public Class TitleCheckForm
    Inherits Form

    Private ReadOnly _input As TextBox = UiHelpers.MakeText(16, 44, 560, True, 300)
    Private ReadOnly _grid As DataGridView = UiHelpers.MakeGrid(592, 44, 312, 300)
    Private ReadOnly _result As TextBox = UiHelpers.MakeText(16, 396, 888, True, 150)

    Public Sub New()
        Text = "タイトル見切れ点検 - " & Edition.AppName
        ClientSize = New Size(920, 560)
        Font = New Font("Yu Gothic UI", 10)
        Controls.Add(UiHelpers.MakeLabel("タイトル候補(1行に1候補)", 16, 16, 300))
        Controls.Add(_input)
        Controls.Add(UiHelpers.MakeLabel("候補ごとの結果", 592, 16, 200))
        Controls.Add(_grid)
        Dim checkButton = UiHelpers.MakeButton("点検する", 16, 356, 160)
        AddHandler checkButton.Click, AddressOf OnCheck
        Controls.Add(checkButton)
        Dim demoButton = UiHelpers.MakeButton("ダミー例を入れる", 190, 356, 180)
        AddHandler demoButton.Click, Sub(s, e)
                                          _input.Text = TitleEngine.DemoTitles().Replace(vbLf, vbCrLf)
                                          OnCheck(s, e)
                                      End Sub
        Controls.Add(demoButton)
        _result.ReadOnly = True
        Controls.Add(_result)
        _result.Text = "タイトル候補を1行に1つ入力して「点検する」を押してください。文字数ではなく文字幅(全角=2、半角=1)で見切れ目安を表示します。"
    End Sub

    Public Sub LoadDemoData()
        _input.Text = TitleEngine.DemoTitles().Replace(vbLf, vbCrLf)
        OnCheck(Me, EventArgs.Empty)
    End Sub

    Private Sub OnCheck(sender As Object, e As EventArgs)
        Dim results = TitleEngine.CheckTitles(_input.Text)
        UiHelpers.SetGrid(_grid, {"タイトル", "幅 / プレビュー"},
            results.Select(Function(r) New String() {
                r.Title, r.Width.ToString() & " / " & r.Preview}).ToList())
        _result.Text = TitleEngine.FormatTitleResults(results)
    End Sub
End Class
