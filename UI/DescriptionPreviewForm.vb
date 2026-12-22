Imports System.Drawing
Imports System.Windows.Forms

''' <summary>
''' Hub486: 概要欄プレビュー画面。スマホ幅/PC幅を切り替え、
''' 冒頭3行相当の位置に目安線を表示する。計算はCore側
''' (DescriptionPreview)が行い、この画面は表示だけを担う。
''' </summary>
Public Class DescriptionPreviewForm
    Inherits Form

    Private ReadOnly _sourceText As String
    Private ReadOnly _smartphoneRadio As New RadioButton()
    Private ReadOnly _pcRadio As New RadioButton()
    Private ReadOnly _previewBox As TextBox = UiHelpers.MakeText(16, 76, 560, True, 420)
    Private ReadOnly _summaryLabel As New Label()

    Public Sub New(sourceText As String)
        _sourceText = If(sourceText, "")
        Text = "概要欄プレビュー (冒頭の見え方)"
        ClientSize = New Size(592, 560)
        Font = New Font("Yu Gothic UI", 10)
        StartPosition = FormStartPosition.CenterParent

        Controls.Add(UiHelpers.MakeLabel(
            "表示幅を選ぶと折り返し直します。線の上側が冒頭3行の目安です(実機では多少前後します)。",
            16, 12, 560))
        _smartphoneRadio.Text = "スマホ幅"
        _smartphoneRadio.Location = New Point(16, 42)
        _smartphoneRadio.Size = New Size(110, 26)
        _smartphoneRadio.Checked = True
        _pcRadio.Text = "PC幅"
        _pcRadio.Location = New Point(140, 42)
        _pcRadio.Size = New Size(110, 26)
        AddHandler _smartphoneRadio.CheckedChanged, Sub(s, e) RefreshPreview()
        AddHandler _pcRadio.CheckedChanged, Sub(s, e) RefreshPreview()
        Controls.Add(_smartphoneRadio)
        Controls.Add(_pcRadio)

        _previewBox.ReadOnly = True
        _previewBox.Font = New Font("Yu Gothic UI", 10)
        Controls.Add(_previewBox)

        _summaryLabel.Location = New Point(16, 506)
        _summaryLabel.Size = New Size(560, 44)
        Controls.Add(_summaryLabel)

        RefreshPreview()
    End Sub

    Private Function SelectedKind() As PreviewWidthKind
        Return If(_pcRadio.Checked, PreviewWidthKind.Pc,
                  PreviewWidthKind.Smartphone)
    End Function

    Private Sub RefreshPreview()
        Try
            Dim kind = SelectedKind()
            Dim preview = DescriptionPreview.BuildPreview(_sourceText, kind)
            _previewBox.Text = DescriptionPreview.BuildDisplayText(
                _sourceText, kind).Replace(vbLf, vbCrLf)
            _summaryLabel.Text =
                DescriptionPreview.KindLabel(kind) & ": 折り返し後 " &
                preview.WrappedLines.Count & "行 / 冒頭" & preview.HeadLineCount &
                "行に収まる文字数 " & preview.HeadText.Length & "文字" &
                If(preview.HasBeyondHead, " / 冒頭以降にも本文があります",
                   " / 全文が冒頭範囲に収まります")
        Catch ex As Exception
            Dim logPath = Diagnostics.SaveCrashLog(ex)
            _summaryLabel.Text = "プレビューの生成に失敗しました: " & ex.Message &
                If(logPath <> "", " (ログ: " & logPath & ")", "")
        End Try
    End Sub
End Class
