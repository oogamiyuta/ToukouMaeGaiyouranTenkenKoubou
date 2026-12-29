Imports System.Drawing
Imports System.Windows.Forms

''' <summary>チャプター時刻点検の画面。概要欄テキストを貼り付け、形式・開始・昇順・重複・間隔の警告を表示する(task352)。</summary>
Public Class ChapterCheckForm
    Inherits Form

    Private ReadOnly _input As TextBox = UiHelpers.MakeText(16, 44, 560, True, 300)
    Private ReadOnly _grid As DataGridView = UiHelpers.MakeGrid(592, 44, 312, 300)
    Private ReadOnly _result As TextBox = UiHelpers.MakeText(16, 396, 888, True, 150)

    Public Sub New(Optional initialText As String = "")
        Text = "チャプター時刻点検 - " & Edition.AppName
        ClientSize = New Size(920, 560)
        Font = New Font("Yu Gothic UI", 10)
        Controls.Add(UiHelpers.MakeLabel("概要欄テキスト(チャプター行を点検)", 16, 16, 300))
        Controls.Add(_input)
        Controls.Add(UiHelpers.MakeLabel("点検結果", 592, 16, 200))
        Controls.Add(_grid)
        Dim checkButton = UiHelpers.MakeButton("点検する", 16, 356, 160)
        AddHandler checkButton.Click, AddressOf OnCheck
        Controls.Add(checkButton)
        Dim demoButton = UiHelpers.MakeButton("ダミー例を入れる", 190, 356, 180)
        AddHandler demoButton.Click, Sub(s, e)
                                          _input.Text = ChapterCheckEngine.DemoBadChapters().Replace(vbLf, vbCrLf)
                                          OnCheck(s, e)
                                      End Sub
        Controls.Add(demoButton)
        _result.ReadOnly = True
        Controls.Add(_result)
        If Not String.IsNullOrEmpty(initialText) Then
            _input.Text = initialText.Replace(vbLf, vbCrLf)
        End If
        _result.Text = "概要欄テキストを貼って「点検する」を押してください。先頭が0:00開始か、時刻が昇順か、重複がないか、形式が正しいかを点検し、間隔が10秒未満のチャプターには注意を表示します。"
    End Sub

    Public Sub LoadDemoData()
        _input.Text = ChapterCheckEngine.DemoChapters().Replace(vbLf, vbCrLf)
        OnCheck(Me, EventArgs.Empty)
    End Sub

    Private Sub OnCheck(sender As Object, e As EventArgs)
        Try
            Dim result = ChapterCheckEngine.CheckChapters(_input.Text)
            UiHelpers.SetGrid(_grid, {"区分", "内容"},
                result.Issues.Select(Function(i) New String() {
                    i.Level & "/" & i.Category, i.Message}).ToList())
            _result.Text = ChapterCheckEngine.FormatChapterResult(result)
        Catch ex As Exception
            _result.Text = "点検中にエラーが発生しました: " & ex.Message
        End Try
    End Sub
End Class
