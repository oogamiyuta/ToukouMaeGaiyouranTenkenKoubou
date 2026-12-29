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
        ' 概要欄表示プレビュー(task321)
        Check("プレビュー幅 スマホ=36 PC=100",
            DescriptionPreviewEngine.LineWidthFor(DescriptionPreviewMode.Smartphone) = 36 AndAlso
            DescriptionPreviewEngine.LineWidthFor(DescriptionPreviewMode.Desktop) = 100)
        Check("プレビュー冒頭行数 スマホ=3 PC=4",
            DescriptionPreviewEngine.VisibleLineLimitFor(DescriptionPreviewMode.Smartphone) = 3 AndAlso
            DescriptionPreviewEngine.VisibleLineLimitFor(DescriptionPreviewMode.Desktop) = 4)
        Dim wrapSample = New String("あ"c, 20)
        Check("折り返し スマホ幅(36)では2行",
            DescriptionPreviewEngine.WrapLines(wrapSample, DescriptionPreviewEngine.SmartphoneLineWidth).Count = 2)
        Check("折り返し PC幅(100)では1行",
            DescriptionPreviewEngine.WrapLines(wrapSample, DescriptionPreviewEngine.DesktopLineWidth).Count = 1)
        Check("折り返し 明示改行を保持",
            DescriptionPreviewEngine.WrapLines("ab" & vbLf & "cd", 100).Count = 2)
        Check("折り返し 空行を保持",
            DescriptionPreviewEngine.WrapLines("a" & vbLf & vbLf & "b", 100).Count = 3)
        Check("折り返し 空テキストは0行",
            DescriptionPreviewEngine.WrapLines("", 36).Count = 0)
        Check("折り返し サロゲートペアを割らない",
            DescriptionPreviewEngine.WrapLines(String.Concat(Enumerable.Repeat("😀", 19)), 36).Count = 2 AndAlso
            DescriptionPreviewEngine.WrapLines(String.Concat(Enumerable.Repeat("😀", 19)), 36)(0) =
            String.Concat(Enumerable.Repeat("😀", 18)))
        Dim longDesc = String.Join(vbLf, Enumerable.Range(1, 6).Select(Function(n) "行" & n.ToString()))
        Dim spPreview = DescriptionPreviewEngine.BuildPreview(longDesc, DescriptionPreviewMode.Smartphone)
        Check("プレビュー折り返し 結合絵文字は分割しない",
            DescriptionPreviewEngine.WrapLines(New String("あ"c, 17) & "👩‍💻", 36).Count = 1 AndAlso
            DescriptionPreviewEngine.WrapLines(New String("あ"c, 18) & "👩‍💻", 36).Count = 2 AndAlso
            DescriptionPreviewEngine.WrapLines(New String("あ"c, 18) & "👩‍💻", 36)(1) = "👩‍💻")
        Check("スマホプレビュー 冒頭3行で見切れ判定",
            spPreview.IsTruncated AndAlso spPreview.VisibleLines.Count = 3 AndAlso
            spPreview.HiddenLineCount = 3 AndAlso spPreview.GuideLineIndex = 3)
        Dim pcPreview = DescriptionPreviewEngine.BuildPreview(longDesc, DescriptionPreviewMode.Desktop)
        Check("PCプレビュー 冒頭4行で見切れ判定",
            pcPreview.IsTruncated AndAlso pcPreview.VisibleLines.Count = 4 AndAlso
            pcPreview.HiddenLineCount = 2 AndAlso pcPreview.GuideLineIndex = 4)
        Dim shortPreview = DescriptionPreviewEngine.BuildPreview("短い概要", DescriptionPreviewMode.Smartphone)
        Check("短い概要は冒頭に収まる",
            Not shortPreview.IsTruncated AndAlso shortPreview.VisibleText = "短い概要")
        Dim formattedPreview = DescriptionPreviewEngine.FormatPreview(spPreview)
        Check("整形に目安線と幅ラベル",
            formattedPreview.Contains(DescriptionPreviewEngine.GuideLineText) AndAlso
            formattedPreview.Contains("スマホ幅"))
        Check("幅で目安線位置が変わる",
            spPreview.GuideLineIndex <> pcPreview.GuideLineIndex AndAlso
            DescriptionPreviewEngine.FormatPreview(pcPreview).Contains("PC幅"))
        ' チャプター時刻点検(task352)
        Dim sec352 As Integer = 0
        Check("時刻解析 0:00=0秒", ChapterCheckEngine.TryParseChapterTime("0:00", sec352) AndAlso sec352 = 0)
        Check("時刻解析 01:20=80秒", ChapterCheckEngine.TryParseChapterTime("01:20", sec352) AndAlso sec352 = 80)
        Check("時刻解析 1:02:03=3723秒", ChapterCheckEngine.TryParseChapterTime("1:02:03", sec352) AndAlso sec352 = 3723)
        Check("時刻形式不正 0:60を拒否", Not ChapterCheckEngine.TryParseChapterTime("0:60", sec352))
        Check("時刻形式不正 0:5(秒1桁)を拒否", Not ChapterCheckEngine.TryParseChapterTime("0:5", sec352))
        Check("時刻形式不正 1:2:03を拒否", Not ChapterCheckEngine.TryParseChapterTime("1:2:03", sec352))
        Dim goodChapters = ChapterCheckEngine.CheckChapters(ChapterCheckEngine.DemoChapters())
        Check("正常系チャプターは問題なし", goodChapters.Issues.Count = 0 AndAlso goodChapters.Chapters.Count = 4)
        Dim notZero = ChapterCheckEngine.CheckChapters("00:05 a" & vbLf & "01:00 b" & vbLf & "02:00 c")
        Check("0:00でない開始をエラー検出", notZero.Issues.Any(Function(i) i.Level = "エラー" AndAlso i.Message.Contains("00:00から始めて")))
        Dim reversed = ChapterCheckEngine.CheckChapters("00:00 a" & vbLf & "02:00 b" & vbLf & "01:00 c")
        Check("逆行(逆転)をエラー検出", reversed.Issues.Any(Function(i) i.Level = "エラー" AndAlso i.Message.Contains("逆転")))
        Dim duplicated = ChapterCheckEngine.CheckChapters("00:00 a" & vbLf & "01:00 b" & vbLf & "01:00 c")
        Check("重複をエラー検出", duplicated.Issues.Any(Function(i) i.Level = "エラー" AndAlso i.Message.Contains("重複")))
        Dim tooClose = ChapterCheckEngine.CheckChapters("00:00 a" & vbLf & "00:05 b" & vbLf & "01:00 c")
        Check("10秒未満間隔を注意検出", tooClose.Issues.Any(Function(i) i.Level = "注意" AndAlso i.Message.Contains("10秒未満")))
        Dim exact10 = ChapterCheckEngine.CheckChapters("00:00 a" & vbLf & "00:10 b" & vbLf & "01:00 c")
        Check("ちょうど10秒間隔は注意なし", Not exact10.Issues.Any(Function(i) i.Message.Contains("10秒未満")))
        Dim badFormat = ChapterCheckEngine.CheckChapters("00:00 a" & vbLf & "0:60 b" & vbLf & "02:00 c")
        Check("形式不正(0:60)をエラー検出", badFormat.Issues.Any(Function(i) i.Level = "エラー" AndAlso i.Message.Contains("形式が正しくありません")))
        Check("形式不正行はチャプター数に数えない", badFormat.Chapters.Count = 2)
        Dim badChaptersDemo = ChapterCheckEngine.CheckChapters(ChapterCheckEngine.DemoBadChapters())
        Check("悪い例デモは全ルール検出", badChaptersDemo.Issues.Any(Function(i) i.Message.Contains("00:00から始めて")) AndAlso badChaptersDemo.Issues.Any(Function(i) i.Message.Contains("形式が正しくありません")) AndAlso badChaptersDemo.Issues.Any(Function(i) i.Message.Contains("重複")) AndAlso badChaptersDemo.Issues.Any(Function(i) i.Message.Contains("10秒未満")) AndAlso badChaptersDemo.Issues.Any(Function(i) i.Message.Contains("逆転")))
        Dim integrated = Engine.CheckDescription("00:00 a" & vbLf & "0:60 b" & vbLf & "02:00 c" & vbLf & "https://example.invalid BGM")
        Check("本体点検にも形式不正が表示される", integrated.Issues.Any(Function(i) i.Category = "チャプター" AndAlso i.Message.Contains("形式が正しくありません")))
        Check("チャプター整形に件数", ChapterCheckEngine.FormatChapterResult(goodChapters).Contains("チャプター4件"))
        Check("広告項目が有効", HouseAds.Validate(HouseAds.CommonItems()).Count = 0)
        _lines.Insert(0, $"selftest: {_pass}/{_pass + _fail} passed (free)")
        File.WriteAllLines(Path.Combine(outputDir, "selftest-report.txt"), _lines)
        Console.WriteLine(_lines(0))
        Return If(_fail = 0, 0, 1)
    End Function
End Module
