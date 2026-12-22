Imports System.Drawing
Imports System.Windows.Forms

''' <summary>
''' 概要欄表示プレビューの画面(task321)。
''' スマホ幅/PC幅を切り替えると折り返しと目安線の位置が変わり、
''' 冒頭に何が見えるかを投稿前に確認できる。点検仕様には影響しない。
''' </summary>
Public Class DescriptionPreviewForm
    Inherits Form

    Private ReadOnly _input As TextBox = UiHelpers.MakeText(16, 44, 420, True, 420)
    Private ReadOnly _preview As TextBox = UiHelpers.MakeText(452, 76, 452, True, 388)
    Private ReadOnly _smartphoneButton As RadioButton
    Private ReadOnly _desktopButton As RadioButton
    Private ReadOnly _status As Label = UiHelpers.MakeLabel("", 452, 476, 452)

    Public Sub New(Optional initialText As String = "")
        Text = "概要欄表示プレビュー - " & Edition.AppName
        ClientSize = New Size(920, 560)
        Font = New Font("Yu Gothic UI", 10)
        Controls.Add(UiHelpers.MakeLabel("概要欄テキスト(編集するとプレビューが更新されます)", 16, 16, 420))
        _input.Text = If(initialText, "")
        AddHandler _input.TextChanged, Sub(s, e) UpdatePreview()
        Controls.Add(_input)
        Controls.Add(UiHelpers.MakeLabel("表示プレビュー", 452, 16, 200))
        _smartphoneButton = New RadioButton With {
            .Text = "スマホ幅", .Location = New Point(452, 44), .Size = New Size(110, 24), .Checked = True}
        _desktopButton = New RadioButton With {
            .Text = "PC幅", .Location = New Point(574, 44), .Size = New Size(110, 24)}
        AddHandler _smartphoneButton.CheckedChanged, Sub(s, e) UpdatePreview()
        AddHandler _desktopButton.CheckedChanged, Sub(s, e) UpdatePreview()
        Controls.Add(_smartphoneButton)
        Controls.Add(_desktopButton)
        _preview.ReadOnly = True
        _preview.WordWrap = False
        Controls.Add(_preview)
        Controls.Add(_status)
        UpdatePreview()
    End Sub

    Private Function CurrentMode() As DescriptionPreviewMode
        Return If(_desktopButton.Checked, DescriptionPreviewMode.Desktop,
                  DescriptionPreviewMode.Smartphone)
    End Function

    ''' <summary>エンジンの文字幅(全角=2単位)にフォント実測を掛け、1行が収まるピクセル幅を返す。</summary>
    Private Function PreviewPixelWidth(mode As DescriptionPreviewMode) As Integer
        Dim units = DescriptionPreviewEngine.LineWidthFor(mode)
        Dim fullWidth = TextRenderer.MeasureText("あ", _preview.Font).Width
        Return CInt(Math.Ceiling(fullWidth * units / 2.0)) + 30
    End Function

    Private Sub UpdatePreview()
        Dim mode = CurrentMode()
        Dim result = DescriptionPreviewEngine.BuildPreview(_input.Text, mode)
        _preview.Text = DescriptionPreviewEngine.FormatPreview(result).Replace(vbLf, vbCrLf)
        ' 幅切替が目で分かるよう、プレビュー欄の幅をそのモードの1行が収まる幅に合わせる
        _preview.Width = PreviewPixelWidth(mode)
        ClientSize = New Size(Math.Max(920, _preview.Left + _preview.Width + 16), ClientSize.Height)
        _status.Width = _preview.Width
        _status.Text = result.ModeLabel & ": 全" & result.WrappedLines.Count.ToString() & "行 / 冒頭 " &
            result.VisibleLines.Count.ToString() & "行" &
            If(result.IsTruncated, " (後ろに " & result.HiddenLineCount.ToString() & " 行)", " (全文が冒頭に収まります)")
    End Sub
End Class
