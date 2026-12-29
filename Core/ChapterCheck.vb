Imports System.Text
Imports System.Text.RegularExpressions

''' <summary>チャプター点検1件分の結果(概要欄全体に対する点検)。</summary>
Public Class ChapterCheckResult
    ''' <summary>形式が正しいチャプター行(時刻順とは限らない、出現順)。</summary>
    Public Property Chapters As New List(Of ChapterEntry)()
    ''' <summary>形式が不正なチャプター候補行の時刻トークンと行番号。</summary>
    Public Property InvalidTimeTexts As New List(Of String)()
    Public Property Issues As New List(Of CheckIssue)()

    Public ReadOnly Property ErrorCount As Integer
        Get
            Return Issues.Where(Function(i) i.Level = "エラー").Count()
        End Get
    End Property

    Public ReadOnly Property WarningCount As Integer
        Get
            Return Issues.Where(Function(i) i.Level = "注意").Count()
        End Get
    End Property
End Class

''' <summary>
''' チャプター時刻点検の中核ロジック(UI分離、task352)。
''' 概要欄テキストから時刻で始まる行(チャプター行)を抽出し、次のルールで点検する。
''' 必須ルール(エラー): 先頭チャプターが0:00開始であること、時刻が昇順であること、
''' 重複がないこと、時刻形式が正しいこと。
''' 注意ルール(注意): チャプター間隔が10秒未満であること。
''' 形式が正しい時刻は 分:秒 (例 0:00、01:20) または 時:分:秒 (例 1:02:03) で、
''' 秒(と時:分:秒の分)は00から59、秒は必ず2桁とする。
''' 時刻らしいのに形式が崩れている行(例 0:60、0:5、1:2:03)は、従来はチャプターとして
''' 数えられず見落とされていたため、候補行として拾ってエラーにする。
''' 外部送信は行わない。
''' </summary>
Public Module ChapterCheckEngine

    ''' <summary>チャプター間隔の注意しきい値(秒)。これ未満は注意。</summary>
    Public Const MinIntervalSeconds As Integer = 10

    ' 形式が正しい時刻: 分:秒 / 時:分:秒。秒は2桁必須、分・時は1-2桁。
    Private ReadOnly ValidTimeRegex As New Regex("^(\d{1,2}):([0-5]\d)(?::([0-5]\d))?$")
    ' チャプター候補行: 行頭(空白可)が数字で始まり、最初のトークンにコロン(半角/全角)を含む行。
    Private ReadOnly CandidateRegex As New Regex("^\s*(\d[0-9:：]*)\s+(.+)$")

    ''' <summary>
    ''' 時刻トークンが正しい形式かどうかを判定し、正しければ総秒を返す。
    ''' 分:秒 の場合は 分 をそのまま使う(60分以上は 時:分:秒 形式を使う想定)。
    ''' </summary>
    Public Function TryParseChapterTime(token As String, ByRef seconds As Integer) As Boolean
        seconds = 0
        If String.IsNullOrWhiteSpace(token) Then Return False
        Dim m = ValidTimeRegex.Match(token.Trim())
        If Not m.Success Then Return False
        Dim first = Integer.Parse(m.Groups(1).Value)
        Dim second = Integer.Parse(m.Groups(2).Value)
        If m.Groups(3).Success Then
            ' 時:分:秒
            seconds = first * 3600 + second * 60 + Integer.Parse(m.Groups(3).Value)
        Else
            ' 分:秒
            seconds = first * 60 + second
        End If
        Return True
    End Function

    ''' <summary>行がチャプター候補(時刻で始まる行)かどうか。候補なら時刻トークンを返す。</summary>
    Public Function IsChapterCandidate(line As String, ByRef token As String) As Boolean
        token = ""
        If String.IsNullOrWhiteSpace(line) Then Return False
        Dim m = CandidateRegex.Match(line)
        If Not m.Success Then Return False
        Dim head = m.Groups(1).Value
        If Not head.Contains(":"c) AndAlso Not head.Contains("："c) Then Return False
        token = head
        Return True
    End Function

    ''' <summary>概要欄テキストのチャプターを点検する。</summary>
    Public Function CheckChapters(text As String) As ChapterCheckResult
        Dim result As New ChapterCheckResult()
        Dim lines = Engine.SplitLines(If(text, ""))
        For i = 0 To lines.Length - 1
            Dim token As String = ""
            If Not IsChapterCandidate(lines(i), token) Then Continue For
            Dim secs = 0
            If TryParseChapterTime(token, secs) Then
                Dim title = lines(i).Trim().Substring(token.Length).Trim()
                result.Chapters.Add(New ChapterEntry With {
                    .Seconds = secs, .TimeText = token, .Title = title, .LineNumber = i + 1})
            Else
                result.InvalidTimeTexts.Add(token)
                result.Issues.Add(New CheckIssue With {.Level = "エラー", .Category = "チャプター",
                    .Message = "チャプターの時刻の形式が正しくありません: " & token &
                        "(0:00 や 1:02:03 のように、分:秒 または 時:分:秒 で、秒は2桁・00-59にしてください)",
                    .LineNumber = i + 1})
            End If
        Next

        Dim chapters = result.Chapters
        If chapters.Count = 0 AndAlso result.InvalidTimeTexts.Count = 0 Then
            result.Issues.Add(New CheckIssue With {.Level = "注意", .Category = "チャプター",
                .Message = "チャプター(00:00 タイトル形式)がありません。長尺動画では付けると見やすくなります",
                .LineNumber = 0})
            Return result
        End If
        If chapters.Count = 0 Then Return result

        If chapters(0).Seconds <> 0 Then
            result.Issues.Add(New CheckIssue With {.Level = "エラー", .Category = "チャプター",
                .Message = "最初のチャプターは00:00から始めてください(現在: " & chapters(0).TimeText & ")",
                .LineNumber = chapters(0).LineNumber})
        End If
        If chapters.Count < 3 Then
            result.Issues.Add(New CheckIssue With {.Level = "注意", .Category = "チャプター",
                .Message = "チャプターが3つ未満です(動画サイトのチャプター表示には3つ以上必要です)",
                .LineNumber = 0})
        End If
        For i = 1 To chapters.Count - 1
            Dim diff = chapters(i).Seconds - chapters(i - 1).Seconds
            If diff = 0 Then
                result.Issues.Add(New CheckIssue With {.Level = "エラー", .Category = "チャプター",
                    .Message = "チャプターの時刻が重複しています: " & chapters(i).TimeText,
                    .LineNumber = chapters(i).LineNumber})
            ElseIf diff < 0 Then
                result.Issues.Add(New CheckIssue With {.Level = "エラー", .Category = "チャプター",
                    .Message = "チャプターの時刻が逆転しています(昇順になっていません): " & chapters(i).TimeText,
                    .LineNumber = chapters(i).LineNumber})
            ElseIf diff < MinIntervalSeconds Then
                result.Issues.Add(New CheckIssue With {.Level = "注意", .Category = "チャプター",
                    .Message = "チャプター間隔が10秒未満です: " & chapters(i).TimeText,
                    .LineNumber = chapters(i).LineNumber})
            End If
        Next
        Return result
    End Function

    Public Function FormatChapterResult(result As ChapterCheckResult) As String
        Dim sb As New StringBuilder()
        sb.AppendLine($"チャプター{result.Chapters.Count}件 / エラー{result.ErrorCount}件 / 注意{result.WarningCount}件")
        If result.Issues.Count = 0 Then
            sb.AppendLine("[OK] チャプター: 時刻の形式・開始・昇順・間隔に問題はありません")
        End If
        For Each entry In result.Issues
            sb.AppendLine($"[{entry.Level}] {entry.Category}: {entry.Message}" &
                If(entry.LineNumber > 0, $" ({entry.LineNumber}行目)", ""))
        Next
        Return sb.ToString()
    End Function

    Public Function DemoChapters() As String
        Return "00:00 オープニング" & vbLf &
            "01:20 必要なもの" & vbLf &
            "05:40 構築手順" & vbLf &
            "12:10 動作確認"
    End Function

    Public Function DemoBadChapters() As String
        Return "00:05 開始が0:00でない" & vbLf &
            "0:60 秒が範囲外" & vbLf &
            "00:05 重複" & vbLf &
            "00:12 間隔が10秒未満の次" & vbLf &
            "00:10 逆転"
    End Function
End Module
