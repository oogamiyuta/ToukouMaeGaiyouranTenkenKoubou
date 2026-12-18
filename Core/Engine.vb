Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions

''' <summary>
''' 投稿前概要欄点検の中核ロジック(UI分離)。
''' チャプター・リンク・クレジット・プレースホルダ・ハッシュタグを日本語で点検する。
''' 外部送信は行わず、リンク先への接続確認もしない(URL形式の確認のみ)。
''' </summary>
Public Module Engine

Private ReadOnly ChapterRegex As New Regex(
"^\s*(?:(\d{1,2}):)?([0-5]?\d):([0-5]\d)\s+(.+)$")
Private ReadOnly UrlRegex As New Regex("https?://[^\s<>""'）】]+")
Private ReadOnly HashtagRegex As New Regex("#[^\s#]+")

Public ReadOnly PlaceholderWords As String() = {
"TODO", "TBD", "○○", "〇〇", "××", "リンクを入れる", "後で書く", "あとで書く", "未定", "サンプルテキスト"}
Public ReadOnly CreditWords As String() = {
"BGM", "音楽", "素材", "提供", "クレジット", "使用させていただ", "お借り", "フリー素材", "ライセンス"}

Public Function ParseChapters(text As String) As List(Of ChapterEntry)
Dim chapters As New List(Of ChapterEntry)()
Dim lines = SplitLines(text)
For i = 0 To lines.Length - 1
Dim m = ChapterRegex.Match(lines(i))
If m.Success Then
Dim hours = If(m.Groups(1).Success, Integer.Parse(m.Groups(1).Value), 0)
Dim minutes = Integer.Parse(m.Groups(2).Value)
Dim seconds = Integer.Parse(m.Groups(3).Value)
chapters.Add(New ChapterEntry With {
.Seconds = hours * 3600 + minutes * 60 + seconds,
.TimeText = lines(i).Trim().Split({" "c, "　"c}, 2)(0),
.Title = m.Groups(4).Value.Trim(),
.LineNumber = i + 1})
End If
Next
Return chapters
End Function

Public Function SplitLines(text As String) As String()
Return If(text, "").Replace(vbCrLf, vbLf).Replace(vbCr, vbLf).Split({vbLf}, StringSplitOptions.None)
End Function

''' <summary>概要欄テキストを点検する。durationSeconds が0以下なら動画長チェックを省略。</summary>
Public Function CheckDescription(text As String, Optional durationSeconds As Integer = 0) As CheckResult
Dim result As New CheckResult()
Dim body = If(text, "")
If String.IsNullOrWhiteSpace(body) Then
result.Issues.Add(Issue("エラー", "本文", "概要欄が空です", 0))
Return result
End If
Dim lines = SplitLines(body)

' チャプター
Dim chapters = ParseChapters(body)
result.ChapterCount = chapters.Count
If chapters.Count = 0 Then
result.Issues.Add(Issue("注意", "チャプター",
"チャプター(00:00 タイトル形式)がありません。長尺動画では付けると見やすくなります", 0))
Else
If chapters(0).Seconds <> 0 Then
result.Issues.Add(Issue("エラー", "チャプター",
"最初のチャプターは00:00から始めてください(現在: " & chapters(0).TimeText & ")",
chapters(0).LineNumber))
End If
If chapters.Count < 3 Then
result.Issues.Add(Issue("注意", "チャプター",
"チャプターが3つ未満です(動画サイトのチャプター表示には3つ以上必要です)", 0))
End If
For i = 1 To chapters.Count - 1
If chapters(i).Seconds <= chapters(i - 1).Seconds Then
result.Issues.Add(Issue("エラー", "チャプター",
"チャプターの時刻が逆転・重複しています: " & chapters(i).TimeText,
chapters(i).LineNumber))
ElseIf chapters(i).Seconds - chapters(i - 1).Seconds < 10 Then
result.Issues.Add(Issue("注意", "チャプター",
"チャプター間隔が10秒未満です: " & chapters(i).TimeText,
chapters(i).LineNumber))
End If
Next
If durationSeconds > 0 Then
For Each ch In chapters
If ch.Seconds > durationSeconds Then
result.Issues.Add(Issue("エラー", "チャプター",
"チャプターが動画の長さを超えています: " & ch.TimeText, ch.LineNumber))
End If
Next
End If
For Each ch In chapters
If ch.Title.Length = 0 Then
result.Issues.Add(Issue("注意", "チャプター",
"チャプターのタイトルが空です: " & ch.TimeText, ch.LineNumber))
End If
Next
End If

' リンク
Dim urls = UrlRegex.Matches(body).Cast(Of Match)().Select(Function(m) m.Value).ToList()
result.LinkCount = urls.Count
If urls.Count = 0 Then
result.Issues.Add(Issue("注意", "リンク", "リンクが1つもありません(SNSや関連動画への導線を確認)", 0))
End If
For Each dup In urls.GroupBy(Function(u) u).Where(Function(g) g.Count() > 1)
result.Issues.Add(Issue("注意", "リンク", "同じリンクが重複しています: " & dup.Key, 0))
Next
For i = 0 To lines.Length - 1
If lines(i).Contains("http") AndAlso Not UrlRegex.IsMatch(lines(i)) Then
result.Issues.Add(Issue("エラー", "リンク",
"URLの形式が崩れている可能性があります", i + 1))
End If
If lines(i).Contains("https:// ") OrElse lines(i).Contains("http:// ") Then
result.Issues.Add(Issue("エラー", "リンク",
"URLの途中に空白が入っています", i + 1))
End If
Next

' クレジット
If Not CreditWords.Any(Function(w) body.Contains(w)) Then
result.Issues.Add(Issue("注意", "クレジット",
"BGM・素材のクレジット表記が見当たりません(使用素材がある場合は記載を)", 0))
End If

' プレースホルダ
For i = 0 To lines.Length - 1
For Each word In PlaceholderWords
If lines(i).Contains(word) Then
result.Issues.Add(Issue("エラー", "書きかけ",
"書きかけの表記が残っています: " & word, i + 1))
End If
Next
Next

' ハッシュタグ
Dim hashtags = HashtagRegex.Matches(body).Count
result.HashtagCount = hashtags
If hashtags > 15 Then
result.Issues.Add(Issue("注意", "ハッシュタグ",
"ハッシュタグが多すぎます(" & hashtags.ToString() & "個)。15個を超えると無効になる場合があります", 0))
End If

If result.Issues.Count = 0 Then
result.Issues.Add(Issue("OK", "総合", "大きな問題は見つかりませんでした", 0))
End If
Return result
End Function

Private Function Issue(level As String, category As String, message As String, line As Integer) As CheckIssue
Return New CheckIssue With {.Level = level,.Category = category,
.Message = message,.LineNumber = line}
End Function

Public Function FormatResult(result As CheckResult) As String
Dim sb As New StringBuilder()
sb.AppendLine($"点数: {result.Score}点 / エラー{result.ErrorCount}件 / 注意{result.WarningCount}件")
sb.AppendLine($"チャプター{result.ChapterCount}件 / リンク{result.LinkCount}件 / ハッシュタグ{result.HashtagCount}個")
For Each entry In result.Issues
sb.AppendLine($"[{entry.Level}] {entry.Category}: {entry.Message}" &
If(entry.LineNumber > 0, $" ({entry.LineNumber}行目)", ""))
Next
Return sb.ToString()
End Function

Public Function Csv(value As String) As String
Dim v = If(value, "")
If v.Contains(",") OrElse v.Contains("""") OrElse v.Contains(vbLf) OrElse v.Contains(vbCr) Then
Return """" & v.Replace("""", """""") & """"
End If
Return v
End Function

Public Function WriteNewText(path As String, text As String) As String
Dim actual = FileStore.UniquePath(path)
Directory.CreateDirectory(IO.Path.GetDirectoryName(IO.Path.GetFullPath(actual)))
File.WriteAllText(actual, text, New UTF8Encoding(True))
Return actual
End Function

Public Function DemoDescription() As String
Return "自宅サーバーの作り方" & vbLf &
"今回はダミーの概要欄です。" & vbLf & vbLf &
"00:00 オープニング" & vbLf &
"01:20 必要なもの" & vbLf &
"05:40 構築手順" & vbLf &
"12:10 動作確認" & vbLf & vbLf &
"■リンク" & vbLf &
"ブログ: https://example.invalid/blog" & vbLf &
"BOOTH: https://example.invalid/shop" & vbLf & vbLf &
"■クレジット" & vbLf &
"BGM: フリー素材サイト様より使用させていただきました" & vbLf &
"#自宅サーバー #ダミー"
End Function

Public Function DemoBadDescription() As String
Return "動画の説明 TODO" & vbLf &
"01:00 はじめ" & vbLf &
"00:30 逆転チャプター" & vbLf &
"リンク: https:// example.invalid" & vbLf &
"#タグ1 #タグ2"
End Function
End Module
