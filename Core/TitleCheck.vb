Imports System.Globalization
Imports System.Text

''' <summary>タイトル候補1件の点検結果。</summary>
Public Class TitleCheckResult
    Public Property Title As String = ""
    Public Property LineNumber As Integer
    ''' <summary>文字幅の合計(全角=2、半角=1)。</summary>
    Public Property Width As Integer
    ''' <summary>文字数(Rune単位。サロゲートペアは1文字として数える)。</summary>
    Public Property RuneCount As Integer
    ''' <summary>見切れ目安位置までのプレビュー。見切れる場合は末尾に「…」が付く。</summary>
    Public Property Preview As String = ""
    Public Property IsTruncated As Boolean
    Public Property Issues As New List(Of CheckIssue)()

    Public ReadOnly Property ErrorCount As Integer
        Get
            Return Issues.Where(Function(i) i.Level = "エラー").Count()
        End Get
    End Property
End Class

''' <summary>
''' タイトル見切れ点検の中核ロジック(UI分離)。
''' 文字数ではなく文字幅(全角=2、半角=1)で見切れ目安を判定する。
''' 絵文字・サロゲートペアは Rune 単位で処理し、結合文字と異体字セレクタは幅0とする。
''' 外部送信は行わない。
''' </summary>
Public Module TitleEngine

    ''' <summary>見切れ目安の幅。これを超えると一覧表示で見切れる可能性が高い(全角30文字相当)。</summary>
    Public Const PreviewWidthLimit As Integer = 60

    ''' <summary>YouTubeのタイトルに使用できない文字。</summary>
    Public ReadOnly ForbiddenChars As Char() = {"<"c, ">"c}

    ''' <summary>1文字(Rune)の表示幅を返す。結合文字・制御文字・ZWJ・異体字セレクタは0。</summary>
    Public Function RuneWidth(r As Rune) As Integer
        Dim v = r.Value
        If v = &H200D Then Return 0 ' ZWJ
        If v >= &HFE00 AndAlso v <= &HFE0F Then Return 0 ' 異体字セレクタ
        If v >= &HE0100 AndAlso v <= &HE01EF Then Return 0
        If v >= &H1F3FB AndAlso v <= &H1F3FF Then Return 0 ' 肌色修飾子(単独では表示されない前提)
        Dim cat = CharUnicodeInfo.GetUnicodeCategory(r.ToString(), 0)
        If cat = UnicodeCategory.NonSpacingMark OrElse
           cat = UnicodeCategory.SpacingCombiningMark OrElse
           cat = UnicodeCategory.EnclosingMark Then Return 0
        If cat = UnicodeCategory.Control OrElse cat = UnicodeCategory.Format Then Return 0
        If v >= &H20 AndAlso v <= &H7E Then Return 1 ' 半角ASCII
        If v >= &HFF61 AndAlso v <= &HFF9F Then Return 1 ' 半角カタカナ
        If IsWide(v) Then Return 2
        Return 1
    End Function

    Private Function IsWide(v As Integer) As Boolean
        Return (v >= &H1100 AndAlso v <= &H115F) OrElse ' ハングル字母
            (v >= &H2E80 AndAlso v <= &H303E) OrElse ' CJK部首・句読点など
            (v >= &H3041 AndAlso v <= &H33FF) OrElse ' ひらがな・カタカナ・CJK互換
            (v >= &H3400 AndAlso v <= &H4DBF) OrElse ' CJK拡張A
            (v >= &H4E00 AndAlso v <= &H9FFF) OrElse ' CJK統合漢字
            (v >= &HA000 AndAlso v <= &HA4CF) OrElse ' イ文字
            (v >= &HAC00 AndAlso v <= &HD7A3) OrElse ' ハングル音節
            (v >= &HF900 AndAlso v <= &HFAFF) OrElse ' CJK互換漢字
            (v >= &HFE30 AndAlso v <= &HFE6F) OrElse ' CJK互換形・小形
            (v >= &HFF00 AndAlso v <= &HFF60) OrElse ' 全角英数・記号
            (v >= &HFFE0 AndAlso v <= &HFFE6) OrElse ' 全角記号
            (v >= &H2600 AndAlso v <= &H27BF) OrElse ' 記号・絵記号(☀〜➿)
            (v >= &H1F000 AndAlso v <= &H1FAFF) OrElse ' 絵文字全般
            (v >= &H20000 AndAlso v <= &H2FFFD) OrElse ' CJK拡張B以降
            (v >= &H30000 AndAlso v <= &H3FFFD)
    End Function

    ''' <summary>文字列の文字幅合計(全角=2、半角=1)。</summary>
    Public Function TextWidth(text As String) As Integer
        Dim total = 0
        For Each r In If(text, "").EnumerateRunes()
            total += RuneWidth(r)
        Next
        Return total
    End Function

    ''' <summary>文字列の文字数(Rune単位)。</summary>
    Public Function RuneCountOf(text As String) As Integer
        Dim n = 0
        For Each r In If(text, "").EnumerateRunes()
            n += 1
        Next
        Return n
    End Function

    ''' <summary>
    ''' 見切れ目安位置までのプレビューを作る。
    ''' 幅が limit 以下なら原文そのまま、超える場合は幅 limit 以内で切って「…」を付ける。
    ''' サロゲートペアの途中で切ることはない。
    ''' </summary>
    Public Function BuildPreview(text As String, Optional limit As Integer = PreviewWidthLimit) As String
        Dim body = If(text, "")
        If TextWidth(body) <= limit Then Return body
        Dim sb As New StringBuilder()
        Dim w = 0
        For Each r In body.EnumerateRunes()
            Dim rw = RuneWidth(r)
            If w + rw > limit Then Exit For
            sb.Append(r.ToString())
            w += rw
        Next
        sb.Append("…")
        Return sb.ToString()
    End Function

    ''' <summary>使用できない文字の一覧(重複なし、出現順)。制御文字は「制御文字(U+XXXX)」と表す。</summary>
    Public Function FindForbidden(text As String) As List(Of String)
        Dim found As New List(Of String)()
        For Each r In If(text, "").EnumerateRunes()
            Dim label As String = Nothing
            If r.Value = AscW("<"c) OrElse r.Value = AscW(">"c) Then
                label = r.ToString()
            ElseIf CharUnicodeInfo.GetUnicodeCategory(r.ToString(), 0) = UnicodeCategory.Control AndAlso r.Value <> 9 Then
                label = "制御文字(U+" & r.Value.ToString("X4") & ")"
            End If
            If label IsNot Nothing AndAlso Not found.Contains(label) Then found.Add(label)
        Next
        Return found
    End Function

    ''' <summary>タイトル候補1件を点検する。</summary>
    Public Function CheckTitle(title As String, Optional lineNumber As Integer = 0) As TitleCheckResult
        Dim result As New TitleCheckResult With {
            .Title = If(title, ""), .LineNumber = lineNumber}
        If String.IsNullOrWhiteSpace(result.Title) Then
            result.Issues.Add(New CheckIssue With {.Level = "エラー", .Category = "タイトル",
                .Message = "タイトルが空です", .LineNumber = lineNumber})
            Return result
        End If
        result.Width = TextWidth(result.Title)
        result.RuneCount = RuneCountOf(result.Title)
        result.Preview = BuildPreview(result.Title)
        result.IsTruncated = result.Width > PreviewWidthLimit
        For Each bad In FindForbidden(result.Title)
            result.Issues.Add(New CheckIssue With {.Level = "エラー", .Category = "タイトル",
                .Message = "使用できない文字「" & bad & "」が含まれています(YouTubeのタイトルでは使えません)",
                .LineNumber = lineNumber})
        Next
        If result.IsTruncated Then
            result.Issues.Add(New CheckIssue With {.Level = "注意", .Category = "タイトル",
                .Message = "文字幅が目安(" & PreviewWidthLimit.ToString() & ")を超えています(現在: " &
                    result.Width.ToString() & ")。一覧表示で見切れる可能性があります。大事な言葉は前半に入れてください",
                .LineNumber = lineNumber})
        End If
        If result.Issues.Count = 0 Then
            result.Issues.Add(New CheckIssue With {.Level = "OK", .Category = "タイトル",
                .Message = "見切れの心配は少ないです(文字幅: " & result.Width.ToString() & ")",
                .LineNumber = lineNumber})
        End If
        Return result
    End Function

    ''' <summary>複数行のタイトル候補を1行=1候補として点検する。空行は候補にしない。</summary>
    Public Function CheckTitles(multilineText As String) As List(Of TitleCheckResult)
        Dim results As New List(Of TitleCheckResult)()
        Dim lines = Engine.SplitLines(If(multilineText, ""))
        For i = 0 To lines.Length - 1
            If String.IsNullOrWhiteSpace(lines(i)) Then Continue For
            results.Add(CheckTitle(lines(i).Trim(), i + 1))
        Next
        Return results
    End Function

    Public Function FormatTitleResults(results As List(Of TitleCheckResult)) As String
        Dim sb As New StringBuilder()
        If results.Count = 0 Then
            sb.AppendLine("タイトル候補がありません。1行に1候補を入力してください。")
            Return sb.ToString()
        End If
        sb.AppendLine("見切れ目安: 文字幅 " & PreviewWidthLimit.ToString() & "(全角30文字相当)。全角=2、半角=1で計算しています。")
        For Each r In results
            sb.AppendLine("---- " & r.LineNumber.ToString() & "行目: 文字幅 " & r.Width.ToString() &
                          " / 文字数 " & r.RuneCount.ToString())
            sb.AppendLine("プレビュー: " & r.Preview)
            For Each entry In r.Issues
                sb.AppendLine($"[{entry.Level}] {entry.Category}: {entry.Message}")
            Next
        Next
        Return sb.ToString()
    End Function

    Public Function DemoTitles() As String
        Return "【自宅サーバー】初心者向け構築手順" & vbLf &
            "😀 絵文字つきタイトル ABC" & vbLf &
            "とても長いタイトルの例です。検索結果や関連動画の一覧では後半が見切れてしまうので大事な言葉は前半に入れます" & vbLf &
            "使えない文字<テスト>を含むタイトル"
    End Function
End Module
