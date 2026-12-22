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
        ' タイトル見切れ点検(task317)
        Check("タイトル幅 半角ABC=3", TitleEngine.TextWidth("ABC") = 3)
        Check("タイトル幅 全角あいう=6", TitleEngine.TextWidth("あいう") = 6)
        Check("タイトル幅 半角カナ=3", TitleEngine.TextWidth("ｱｲｳ") = 3)
        Check("タイトル幅 混在 Aあ=3", TitleEngine.TextWidth("Aあ") = 3)
        Check("タイトル幅 絵文字(サロゲートペア)=2", TitleEngine.TextWidth("😀") = 2)
        Check("タイトル文字数 絵文字=1", TitleEngine.RuneCountOf("😀") = 1)
        Check("タイトル幅 結合文字は幅0", TitleEngine.TextWidth("e" & ChrW(&H301)) = 1)
        Check("タイトル幅 空=0", TitleEngine.TextWidth("") = 0)
        Dim shortTitle = TitleEngine.CheckTitle("短いタイトル")
        Check("短いタイトルは見切れない", Not shortTitle.IsTruncated AndAlso shortTitle.Preview = "短いタイトル")
        Check("短いタイトルは幅12", shortTitle.Width = 12)
        Dim longText = New String("あ"c, 40)
        Dim longTitle = TitleEngine.CheckTitle(longText)
        Check("長いタイトルは見切れ判定", longTitle.IsTruncated AndAlso longTitle.Width = 80)
        Check("プレビューは幅60+省略記号", longTitle.Preview = New String("あ"c, 30) & "…")
        Check("プレビューはサロゲートペアを割らない",
            TitleEngine.BuildPreview(String.Concat(Enumerable.Repeat("😀", 31)), 60) =
            String.Concat(Enumerable.Repeat("😀", 30)) & "…")
        Dim forbidden = TitleEngine.CheckTitle("速報<必見>タイトル")
        Check("使用不可文字 < > をエラー検出",
            forbidden.ErrorCount = 2 AndAlso
            forbidden.Issues.Any(Function(i) i.Message.Contains("使用できない文字「<」")) AndAlso
            forbidden.Issues.Any(Function(i) i.Message.Contains("使用できない文字「>」")))
        Check("使用不可文字なしはエラー0", TitleEngine.CheckTitle("通常のタイトル").ErrorCount = 0)
        Dim multi = TitleEngine.CheckTitles("候補1" & vbLf & vbLf & "候補2 ABC")
        Check("複数行は空行を除き2候補", multi.Count = 2 AndAlso multi(1).Width = 9)
        Check("空タイトルはエラー", TitleEngine.CheckTitle("").ErrorCount = 1)
        Check("広告項目が有効", HouseAds.Validate(HouseAds.CommonItems()).Count = 0)
        Try
        ' 概要欄プレビュー(Hub486)
        Check("プレビュー幅 スマホ=36/PC=100",
              DescriptionPreview.WidthUnitsFor(PreviewWidthKind.Smartphone) = 36 AndAlso
              DescriptionPreview.WidthUnitsFor(PreviewWidthKind.Pc) = 100)
        Check("プレビュー文字幅 半角ABC=3/全角あいう=6/混在Aあ=3",
              DescriptionPreview.TextWidth("ABC") = 3 AndAlso
              DescriptionPreview.TextWidth("あいう") = 6 AndAlso
              DescriptionPreview.TextWidth("Aあ") = 3)
        Check("プレビュー文字幅 絵文字=2/空=0",
              DescriptionPreview.TextWidth("😀") = 2 AndAlso
              DescriptionPreview.TextWidth("") = 0)
        Dim longLine = New String("あ"c, 30)
        Dim spWrap = DescriptionPreview.WrapLines(longLine, DescriptionPreview.SmartphoneWidthUnits)
        Check("スマホ幅では全角30文字が2行に折り返す", spWrap.Count = 2 AndAlso spWrap(0).Length = 18)
        Dim pcWrap = DescriptionPreview.WrapLines(longLine, DescriptionPreview.PcWidthUnits)
        Check("PC幅では全角30文字が1行に収まる", pcWrap.Count = 1)
        Dim nlWrap = DescriptionPreview.WrapLines("ab" & vbLf & "cd", DescriptionPreview.PcWidthUnits)
        Check("改行は折り返しでも保持される", nlWrap.Count = 2 AndAlso nlWrap(0) = "ab" AndAlso nlWrap(1) = "cd")
        Dim fiveLines = String.Join(vbLf, {"1行目", "2行目", "3行目", "4行目", "5行目"})
        Dim pv = DescriptionPreview.BuildPreview(fiveLines, PreviewWidthKind.Pc)
        Check("冒頭範囲は先頭3行で続きあり判定",
              pv.HeadLines.Count = 3 AndAlso pv.HeadText.Contains("3行目") AndAlso
              Not pv.HeadText.Contains("4行目") AndAlso pv.HasBeyondHead)
        Dim shortPv = DescriptionPreview.BuildPreview("短い本文", PreviewWidthKind.Smartphone)
        Check("短い本文は冒頭範囲内", Not shortPv.HasBeyondHead AndAlso shortPv.HeadText = "短い本文")
        Dim disp = DescriptionPreview.BuildDisplayText(fiveLines, PreviewWidthKind.Pc)
        Check("表示テキストに冒頭3行の目安線が入る",
              disp.Contains("ここまでが冒頭3行の目安") AndAlso
              disp.IndexOf("3行目") < disp.IndexOf("ここまでが冒頭3行の目安") AndAlso
              disp.IndexOf("ここまでが冒頭3行の目安") < disp.IndexOf("4行目"))
        Check("空テキストでもプレビュー生成できる",
              DescriptionPreview.BuildPreview("", PreviewWidthKind.Smartphone).WrappedLines.Count = 1)
        Catch ex As Exception
            Check("プレビューSelfTestで例外なし: " & ex.Message, False)
        End Try
        _lines.Insert(0, $"selftest: {_pass}/{_pass + _fail} passed (free)")
        File.WriteAllLines(Path.Combine(outputDir, "selftest-report.txt"), _lines)
        Console.WriteLine(_lines(0))
        Return If(_fail = 0, 0, 1)
    End Function
End Module
