Imports System.Text

''' <summary>概要欄プレビューの表示幅モード。</summary>
Public Enum DescriptionPreviewMode
    Smartphone
    Desktop
End Enum

''' <summary>概要欄表示プレビュー1件の結果。</summary>
Public Class DescriptionPreviewResult
    Public Property Mode As DescriptionPreviewMode
    Public Property ModeLabel As String = ""
    ''' <summary>1行あたりの文字幅(全角=2、半角=1)。</summary>
    Public Property LineWidth As Integer
    ''' <summary>冒頭表示の目安となる行数(この行数までが最初に見える想定)。</summary>
    Public Property VisibleLineLimit As Integer
    ''' <summary>折り返し後の全行。</summary>
    Public Property WrappedLines As New List(Of String)()
    ''' <summary>冒頭表示範囲内の行(先頭 VisibleLineLimit 行)。</summary>
    Public Property VisibleLines As New List(Of String)()
    ''' <summary>冒頭表示範囲のテキスト(改行区切り)。</summary>
    Public Property VisibleText As String = ""
    ''' <summary>冒頭範囲を超える内容があるか。</summary>
    Public Property IsTruncated As Boolean
    ''' <summary>冒頭範囲の後ろに隠れる行数。</summary>
    Public Property HiddenLineCount As Integer
    ''' <summary>目安線を入れる位置(表示行のインデックス。VisibleLines.Count と同じ)。</summary>
    Public Property GuideLineIndex As Integer
End Class

''' <summary>
''' 概要欄の表示プレビュー中核ロジック(UI分離、task321)。
''' スマホ幅とPC幅で折り返し位置が変わることを再現し、
''' 冒頭に何が見えるか(目安線までの範囲)を投稿前に確認できるようにする。
''' 幅計算はタイトル点検と同じ文字幅(全角=2、半角=1、TitleEngine.RuneWidth)を再利用する。
''' 既存の概要欄点検(Engine.CheckDescription)の仕様は変更しない。外部送信は行わない。
''' </summary>
Public Module DescriptionPreviewEngine

    ''' <summary>スマホ幅: 1行の文字幅(全角18文字相当)。</summary>
    Public Const SmartphoneLineWidth As Integer = 36
    ''' <summary>PC幅: 1行の文字幅(全角50文字相当)。</summary>
    Public Const DesktopLineWidth As Integer = 100
    ''' <summary>スマホ幅: 冒頭表示の目安行数。</summary>
    Public Const SmartphoneVisibleLines As Integer = 3
    ''' <summary>PC幅: 冒頭表示の目安行数。</summary>
    Public Const DesktopVisibleLines As Integer = 4
    ''' <summary>目安線の文言。</summary>
    Public Const GuideLineText As String = "---- ここまでが冒頭表示の目安 (これ以降は「もっと見る」の後ろ) ----"

    Public Function LineWidthFor(mode As DescriptionPreviewMode) As Integer
        Return If(mode = DescriptionPreviewMode.Smartphone, SmartphoneLineWidth, DesktopLineWidth)
    End Function

    Public Function VisibleLineLimitFor(mode As DescriptionPreviewMode) As Integer
        Return If(mode = DescriptionPreviewMode.Smartphone, SmartphoneVisibleLines, DesktopVisibleLines)
    End Function

    Public Function ModeLabelFor(mode As DescriptionPreviewMode) As String
        Return If(mode = DescriptionPreviewMode.Smartphone, "スマホ幅", "PC幅")
    End Function

    ''' <summary>
    ''' テキストを文字幅 lineWidth で折り返した行一覧を返す。
    ''' 明示改行は保持する。サロゲートペアの途中で切ることはない。
    ''' 空テキストは空のリストを返す。
    ''' </summary>
    Public Function WrapLines(text As String, lineWidth As Integer) As List(Of String)
        Dim result As New List(Of String)()
        If lineWidth <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(lineWidth))
        Dim body = If(text, "")
        If body.Length = 0 Then Return result
        For Each rawLine In Engine.SplitLines(body)
            If rawLine.Length = 0 Then
                result.Add("")
                Continue For
            End If
            Dim sb As New StringBuilder()
            Dim w = 0
            Dim enumerator = Globalization.StringInfo.GetTextElementEnumerator(rawLine)
            While enumerator.MoveNext()
                Dim element = enumerator.GetTextElement()
                Dim ew = element.EnumerateRunes().Select(Function(r) TitleEngine.RuneWidth(r)).DefaultIfEmpty(0).Max()
                If w > 0 AndAlso w + ew > lineWidth Then
                    result.Add(sb.ToString())
                    sb.Clear()
                    w = 0
                End If
                sb.Append(element)
                w += ew
            End While
            result.Add(sb.ToString())
        Next
        Return result
    End Function

    ''' <summary>指定モードで概要欄プレビューを作る。</summary>
    Public Function BuildPreview(text As String, mode As DescriptionPreviewMode) As DescriptionPreviewResult
        Dim lineWidth = LineWidthFor(mode)
        Dim limit = VisibleLineLimitFor(mode)
        Dim wrapped = WrapLines(text, lineWidth)
        Dim visible = wrapped.Take(limit).ToList()
        Dim result As New DescriptionPreviewResult With {
            .Mode = mode,
            .ModeLabel = ModeLabelFor(mode),
            .LineWidth = lineWidth,
            .VisibleLineLimit = limit,
            .WrappedLines = wrapped,
            .VisibleLines = visible,
            .VisibleText = String.Join(vbLf, visible),
            .IsTruncated = wrapped.Count > limit,
            .HiddenLineCount = Math.Max(0, wrapped.Count - limit),
            .GuideLineIndex = visible.Count}
        Return result
    End Function

    ''' <summary>
    ''' 目安線入りの表示用テキストを作る。
    ''' 冒頭範囲の後に GuideLineText を1行挟み、残りはその後ろに続ける。
    ''' 冒頭範囲に収まる場合は目安線の下に「(全文が冒頭表示の目安に収まっています)」を付ける。
    ''' </summary>
    Public Function FormatPreview(result As DescriptionPreviewResult) As String
        Dim sb As New StringBuilder()
        sb.AppendLine("表示幅: " & result.ModeLabel & " (1行の文字幅 " & result.LineWidth.ToString() &
                      " / 冒頭 " & result.VisibleLineLimit.ToString() & "行まで)")
        If result.WrappedLines.Count = 0 Then
            sb.AppendLine("(概要欄が空です)")
            Return sb.ToString()
        End If
        For Each line In result.VisibleLines
            sb.AppendLine(line)
        Next
        sb.AppendLine(GuideLineText)
        If result.IsTruncated Then
            For i = result.GuideLineIndex To result.WrappedLines.Count - 1
                sb.AppendLine(result.WrappedLines(i))
            Next
            sb.AppendLine("(冒頭範囲の後ろに " & result.HiddenLineCount.ToString() & " 行あります)")
        Else
            sb.AppendLine("(全文が冒頭表示の目安に収まっています)")
        End If
        Return sb.ToString()
    End Function
End Module
