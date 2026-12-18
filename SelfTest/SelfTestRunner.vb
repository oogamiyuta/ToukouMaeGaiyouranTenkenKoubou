Imports System.IO

Public Module SelfTestRunner
    Private _pass As Integer
    Private _fail As Integer
    Private ReadOnly _lines As New List(Of String)()

    Private Sub Check(name As String, condition As Boolean)
        If condition Then
            _pass += 1 : _lines.Add("PASS: " & name)
        Else
            _fail += 1 : _lines.Add("FAIL: " & name)
        End If
    End Sub

    Public Function Run(outputDir As String) As Integer
        _pass = 0 : _fail = 0 : _lines.Clear()
        Directory.CreateDirectory(outputDir)
        Dim good = Engine.CheckDescription(Engine.DemoDescription(), 900)
        Check("良い例はエラー0", good.ErrorCount = 0)
        Check("良い例チャプター4件", good.ChapterCount = 4)
        Check("良い例リンク2件", good.LinkCount = 2)
        Check("良い例ハッシュタグ2個", good.HashtagCount = 2)
        Check("良い例は高得点", good.Score >= 90)
        Dim bad = Engine.CheckDescription(Engine.DemoBadDescription())
        Check("悪い例はエラーあり", bad.ErrorCount >= 3)
        Check("TODO検出", bad.Issues.Any(Function(i) i.Message.Contains("TODO")))
        Check("最初00:00でない検出", bad.Issues.Any(Function(i) i.Message.Contains("00:00")))
        Check("逆転チャプター検出", bad.Issues.Any(Function(i) i.Message.Contains("逆転")))
        Check("URL空白検出", bad.Issues.Any(Function(i) i.Category = "リンク" AndAlso i.Level = "エラー"))
        Check("空はエラー", Engine.CheckDescription("").ErrorCount = 1)
        Dim chapters = Engine.ParseChapters("00:00 開始" & vbLf & "1:02:03 終盤")
        Check("時間付きチャプター解析", chapters.Count = 2 AndAlso chapters(1).Seconds = 3723)
        Dim over = Engine.CheckDescription(
            "00:00 a" & vbLf & "00:30 b" & vbLf & "10:00 c" & vbLf &
            "https://example.invalid BGMクレジット", 300)
        Check("動画長超過検出", over.Issues.Any(Function(i) i.Message.Contains("動画の長さを超え")))
        Dim dup = Engine.CheckDescription(
            "00:00 a" & vbLf & "00:30 b" & vbLf & "01:00 c" & vbLf &
            "https://example.invalid/x https://example.invalid/x BGM", 0)
        Check("リンク重複検出", dup.Issues.Any(Function(i) i.Message.Contains("重複")))
        Dim manyTags = Engine.CheckDescription(
            "00:00 a" & vbLf & "00:30 b" & vbLf & "01:00 c" & vbLf &
            "https://example.invalid BGM " &
            String.Join(" ", Enumerable.Range(1, 16).Select(Function(n) "#tag" & n.ToString())), 0)
        Check("ハッシュタグ過多検出", manyTags.Issues.Any(Function(i) i.Category = "ハッシュタグ"))
        Check("点数下限0", Engine.CheckDescription(Engine.DemoBadDescription()).Score >= 0)
        Dim formatted = Engine.FormatResult(good)
        Check("結果整形に点数", formatted.Contains("点数:"))
        File.WriteAllText(Path.Combine(outputDir, "dummy-check.txt"), formatted)
        Check("広告項目が有効", HouseAds.Validate(HouseAds.CommonItems()).Count = 0)
        _lines.Insert(0, $"selftest: {_pass}/{_pass + _fail} passed (free)")
        File.WriteAllLines(Path.Combine(outputDir, "selftest-report.txt"), _lines)
        Console.WriteLine(_lines(0))
        Return If(_fail = 0, 0, 1)
    End Function
End Module
