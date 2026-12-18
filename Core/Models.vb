Imports System.IO

''' <summary>投稿前概要欄点検の結果1件。</summary>
Public Class CheckIssue
    Public Property Level As String = "注意"   ' エラー / 注意 / OK
    Public Property Category As String = ""
    Public Property Message As String = ""
    Public Property LineNumber As Integer
End Class

Public Class CheckResult
    Public Property Issues As New List(Of CheckIssue)()
    Public Property ChapterCount As Integer
    Public Property LinkCount As Integer
    Public Property HashtagCount As Integer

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

    ''' <summary>100点満点。エラー-15、注意-5(下限0)。</summary>
    Public ReadOnly Property Score As Integer
        Get
            Return Math.Max(0, 100 - ErrorCount * 15 - WarningCount * 5)
        End Get
    End Property
End Class

Public Class ChapterEntry
    Public Property Seconds As Integer
    Public Property TimeText As String = ""
    Public Property Title As String = ""
    Public Property LineNumber As Integer
End Class

Public Module FileStore
    Public Function UniquePath(path As String) As String
        If Not File.Exists(path) Then Return path
        Dim dir = IO.Path.GetDirectoryName(path)
        Dim stem = IO.Path.GetFileNameWithoutExtension(path)
        Dim ext = IO.Path.GetExtension(path)
        Dim n = 2
        While True
            Dim candidate = IO.Path.Combine(dir, stem & "-" & n.ToString() & ext)
            If Not File.Exists(candidate) Then Return candidate
            n += 1
        End While
        Return path
    End Function
End Module
