Imports System.Globalization
Imports System.Text

''' <summary>プレビュー幅の種類(Hub486)。</summary>
Public Enum PreviewWidthKind
    Smartphone = 0
    Pc = 1
End Enum

''' <summary>概要欄プレビューの計算結果。</summary>
Public Class DescriptionPreviewResult
    Public Property Kind As PreviewWidthKind
    ''' <summary>1行あたりの表示幅(全角=2、半角=1とした単位)。</summary>
    Public Property WidthUnits As Integer
    ''' <summary>折り返し後の全行。</summary>
    Public Property WrappedLines As New List(Of String)()
    ''' <summary>冒頭行数(既定3行)。</summary>
    Public Property HeadLineCount As Integer = DescriptionPreview.HeadLinesDefault
    ''' <summary>冒頭範囲内の行(先頭HeadLineCount行まで)。</summary>
    Public ReadOnly Property HeadLines As List(Of String)
        Get
            Return WrappedLines.Take(HeadLineCount).ToList()
        End Get
    End Property
    ''' <summary>冒頭範囲のテキスト(改行区切り)。</summary>
    Public ReadOnly Property HeadText As String
        Get
            Return String.Join(vbLf, HeadLines)
        End Get
    End Property
    ''' <summary>冒頭範囲を超える行があるか(冒頭だけでは全文が見えない)。</summary>
    Public ReadOnly Property HasBeyondHead As Boolean
        Get
            Return WrappedLines.Count > HeadLineCount
        End Get
    End Property
End Class

''' <summary>
''' Hub486: 概要欄をスマホ幅/PC幅で折り返し、冒頭の見え方を判定する
''' ロジック(UI分離)。幅は目安であり、実機のフォントや表示領域で
''' 多少前後する。外部送信は行わない。
''' </summary>
Public Module DescriptionPreview
    ' スマホは全角約18文字、PCは全角約50文字を1行の目安とする。
    Public Const SmartphoneWidthUnits As Integer = 36
    Public Const PcWidthUnits As Integer = 100
    Public Const HeadLinesDefault As Integer = 3

    Public Function WidthUnitsFor(kind As PreviewWidthKind) As Integer
        Return If(kind = PreviewWidthKind.Smartphone,
                  SmartphoneWidthUnits, PcWidthUnits)
    End Function

    Public Function KindLabel(kind As PreviewWidthKind) As String
        Return If(kind = PreviewWidthKind.Smartphone, "スマホ幅", "PC幅")
    End Function

    ''' <summary>表示幅(全角=2、半角=1、結合文字=0、サロゲートペア=2)。</summary>
    Public Function TextWidth(text As String) As Integer
        If String.IsNullOrEmpty(text) Then Return 0
        Dim width = 0
        Dim i = 0
        While i < text.Length
            Dim c = text(i)
            If Char.IsHighSurrogate(c) AndAlso i + 1 < text.Length AndAlso
               Char.IsLowSurrogate(text(i + 1)) Then
                width += 2
                i += 2
                Continue While
            End If
            Dim cat = CharUnicodeInfo.GetUnicodeCategory(c)
            If cat = UnicodeCategory.NonSpacingMark OrElse
               cat = UnicodeCategory.SpacingCombiningMark OrElse
               cat = UnicodeCategory.EnclosingMark Then
                ' 結合文字は幅0
            ElseIf IsHalfWidth(c) Then
                width += 1
            Else
                width += 2
            End If
            i += 1
        End While
        Return width
    End Function

    Private Function IsHalfWidth(c As Char) As Boolean
        Dim code = AscW(c)
        If code >= &H20 AndAlso code <= &H7E Then Return True   ' 半角英数記号
        If code >= &HFF61 AndAlso code <= &HFF9F Then Return True ' 半角カナ
        Return False
    End Function

    ''' <summary>改行を尊重しつつ、表示幅で折り返した行を返す。</summary>
    Public Function WrapLines(text As String, widthUnits As Integer) As List(Of String)
        Dim result As New List(Of String)()
        If widthUnits <= 0 Then widthUnits = PcWidthUnits
        For Each logical In Engine.SplitLines(If(text, ""))
            If logical = "" Then
                result.Add("")
                Continue For
            End If
            Dim current As New StringBuilder()
            Dim currentWidth = 0
            Dim i = 0
            While i < logical.Length
                Dim charLen = 1
                If Char.IsHighSurrogate(logical(i)) AndAlso i + 1 < logical.Length AndAlso
                   Char.IsLowSurrogate(logical(i + 1)) Then charLen = 2
                Dim piece = logical.Substring(i, charLen)
                Dim w = TextWidth(piece)
                If currentWidth + w > widthUnits AndAlso current.Length > 0 Then
                    result.Add(current.ToString())
                    current.Clear()
                    currentWidth = 0
                End If
                current.Append(piece)
                currentWidth += w
                i += charLen
            End While
            result.Add(current.ToString())
        Next
        Return result
    End Function

    ''' <summary>プレビューを計算する。headLinesは冒頭範囲の行数(既定3)。</summary>
    Public Function BuildPreview(text As String, kind As PreviewWidthKind,
                                 Optional headLines As Integer = HeadLinesDefault
                                 ) As DescriptionPreviewResult
        Dim width = WidthUnitsFor(kind)
        Dim result As New DescriptionPreviewResult With {
            .Kind = kind,
            .WidthUnits = width,
            .HeadLineCount = Math.Max(1, headLines)}
        result.WrappedLines = WrapLines(text, width)
        Return result
    End Function

    ''' <summary>
    ''' 表示用テキスト: 冒頭範囲の直後に目安線を挟み、続きをそのまま続ける。
    ''' </summary>
    Public Function BuildDisplayText(text As String, kind As PreviewWidthKind,
                                     Optional headLines As Integer = HeadLinesDefault
                                     ) As String
        Dim preview = BuildPreview(text, kind, headLines)
        Dim sb As New StringBuilder()
        For i = 0 To preview.WrappedLines.Count - 1
            If i = preview.HeadLineCount Then
                sb.AppendLine("―― ここまでが冒頭" & preview.HeadLineCount &
                              "行の目安(" & KindLabel(kind) & ") ――")
            End If
            sb.AppendLine(preview.WrappedLines(i))
        Next
        If preview.WrappedLines.Count <= preview.HeadLineCount Then
            sb.AppendLine("―― ここまでが冒頭" & preview.HeadLineCount &
                          "行の目安(" & KindLabel(kind) & ": 全文が冒頭範囲内) ――")
        End If
        Return sb.ToString()
    End Function
End Module
