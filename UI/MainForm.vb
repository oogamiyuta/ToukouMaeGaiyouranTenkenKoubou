Imports System.Drawing
Imports System.Windows.Forms

Public Class MainForm
    Inherits Form

    Private ReadOnly _input As TextBox = UiHelpers.MakeText(16, 44, 560, True, 420)
    Private ReadOnly _durationBox As TextBox = UiHelpers.MakeText(720, 16, 90)
    Private ReadOnly _grid As DataGridView = UiHelpers.MakeGrid(592, 60, 312, 300)
    Private ReadOnly _result As TextBox = UiHelpers.MakeText(592, 374, 312, True, 150)

    Public Sub New()
        Text = Edition.AppName & " " & Edition.VersionText
        ClientSize = New Size(920, 600)
        Font = New Font("Yu Gothic UI", 10)
        Controls.Add(UiHelpers.MakeLabel("概要欄テキストを貼り付け", 16, 16, 240))
        Controls.Add(_input)
        Controls.Add(UiHelpers.MakeLabel("動画の長さ(秒・任意)", 592, 16, 120))
        Controls.Add(_durationBox)
        Dim checkButton = UiHelpers.MakeButton("点検する", 16, 476, 160)
        AddHandler checkButton.Click, AddressOf OnCheck
        Controls.Add(checkButton)
        Dim demoButton = UiHelpers.MakeButton("ダミー例を入れる", 190, 476, 180)
        AddHandler demoButton.Click, Sub(s, e)
                                          _input.Text = Engine.DemoDescription().Replace(vbLf, vbCrLf)
                                          OnCheck(s, e)
                                      End Sub
        Controls.Add(demoButton)
        Dim titleButton = UiHelpers.MakeButton("タイトル見切れ点検", 384, 476, 192)
        AddHandler titleButton.Click, Sub(s, e)
                                          Dim titleForm As New TitleCheckForm()
                                          titleForm.Show(Me)
                                      End Sub
        Controls.Add(titleButton)
        Dim previewButton = UiHelpers.MakeButton("概要欄プレビュー", 16, 512, 192)
        AddHandler previewButton.Click, Sub(s2, e2)
                                            Try
                                                Dim previewForm As New DescriptionPreviewForm(_input.Text)
                                                previewForm.Show(Me)
                                            Catch ex As Exception
                                                Diagnostics.SaveCrashLog(ex)
                                                MessageBox.Show("プレビューを開けませんでした: " & ex.Message,
                                                                "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                                            End Try
                                        End Sub
        Controls.Add(previewButton)
        Controls.Add(_grid)
        _result.ReadOnly = True
        Controls.Add(_result)
        Controls.Add(New HouseAdBanner(
            New List(Of HouseAdItem) From {
                New HouseAdItem("広告: 投稿前概要欄点検工房 Pro(980円) プリセット・一括点検・レポートはBOOTHで",
                                "https://yuta-vtuber.booth.pm/")
            }.Concat(HouseAds.CommonItems()).ToList()))
        ShowResult("概要欄を貼って「点検する」を押してください。リンク先への接続は行いません。")
    End Sub

    Public Sub LoadDemoData()
        _input.Text = Engine.DemoDescription().Replace(vbLf, vbCrLf)
        OnCheck(Me, EventArgs.Empty)
    End Sub

    Private Sub OnCheck(sender As Object, e As EventArgs)
        Dim duration As Integer = 0
        Integer.TryParse(_durationBox.Text.Trim(), duration)
        Dim result = Engine.CheckDescription(_input.Text, duration)
        UiHelpers.SetGrid(_grid, {"区分", "内容"},
            result.Issues.Select(Function(i) New String() {
                i.Level & "/" & i.Category, i.Message}).ToList())
        ShowResult(Engine.FormatResult(result))
    End Sub

    Private Sub ShowResult(text As String)
        _result.Text = text
    End Sub
End Class
