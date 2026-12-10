Imports System.Text
Imports EnergyAssistanceValidator

Public Class MainForm
    Inherits Form

    Private ReadOnly _repository As New ApplicationRepository()
    Private ReadOnly _validator As New ApplicationValidator()

    Private ReadOnly _applicationList As New ListBox()
    Private ReadOnly _txtDetails As New TextBox()
    Private ReadOnly _txtOutput As New TextBox()

    Public Sub New()
        Text = "Energy Assistance Workflow Validator"
        Width = 860
        Height = 560
        StartPosition = FormStartPosition.CenterScreen
        Font = New Font("Segoe UI", 9.0F)

        BuildLayout()
        RefreshApplicationList()
    End Sub

    Private Sub BuildLayout()
        Dim leftPanel As New Panel With {
            .Dock = DockStyle.Left,
            .Width = 300,
            .Padding = New Padding(8)
        }

        Dim lblList As New Label With {
            .Text = "Applications",
            .Dock = DockStyle.Top,
            .Height = 24
        }

        _applicationList.Dock = DockStyle.Fill
        AddHandler _applicationList.SelectedIndexChanged, AddressOf ApplicationList_SelectedIndexChanged

        leftPanel.Controls.Add(_applicationList)
        leftPanel.Controls.Add(lblList)

        Dim rightPanel As New Panel With {
            .Dock = DockStyle.Fill,
            .Padding = New Padding(8)
        }

        Dim lblDetails As New Label With {
            .Text = "Selected Application",
            .Dock = DockStyle.Top,
            .Height = 24
        }

        _txtDetails.Dock = DockStyle.Top
        _txtDetails.Height = 160
        _txtDetails.Multiline = True
        _txtDetails.ReadOnly = True
        _txtDetails.ScrollBars = ScrollBars.Vertical

        Dim buttonPanel As New FlowLayoutPanel With {
            .Dock = DockStyle.Top,
            .Height = 44,
            .Padding = New Padding(0, 8, 0, 8),
            .WrapContents = False
        }

        AddButton(buttonPanel, "Find Issues", AddressOf FindIssuesHandler)
        AddButton(buttonPanel, "Validate", AddressOf ValidateApplicationHandler)
        AddButton(buttonPanel, "Correct Issue", AddressOf CorrectVerificationHandler)
        AddButton(buttonPanel, "Mark Verified", AddressOf MarkVerifiedHandler)
        AddButton(buttonPanel, "Approve", AddressOf ApproveHandler)
        AddButton(buttonPanel, "View Audit", AddressOf ViewAuditHandler)

        Dim lblOutput As New Label With {
            .Text = "Results",
            .Dock = DockStyle.Top,
            .Height = 24
        }

        _txtOutput.Dock = DockStyle.Fill
        _txtOutput.Multiline = True
        _txtOutput.ScrollBars = ScrollBars.Vertical
        _txtOutput.ReadOnly = True

        rightPanel.Controls.Add(_txtOutput)
        rightPanel.Controls.Add(lblOutput)
        rightPanel.Controls.Add(buttonPanel)
        rightPanel.Controls.Add(_txtDetails)
        rightPanel.Controls.Add(lblDetails)

        Controls.Add(rightPanel)
        Controls.Add(leftPanel)
    End Sub

    Private Sub AddButton(panel As FlowLayoutPanel, text As String, handler As EventHandler)
        Dim button As New Button With {
            .Text = text,
            .AutoSize = True,
            .Margin = New Padding(4)
        }
        AddHandler button.Click, handler
        panel.Controls.Add(button)
    End Sub

    Private Sub RefreshApplicationList()
        Dim selectedId As Integer = GetSelectedApplicationId()

        _applicationList.Items.Clear()
        For Each application In _repository.GetAllApplications()
            _applicationList.Items.Add(
                $"{application.ApplicationId} | {application.ApplicantName} | {application.Status}")
        Next

        If selectedId > 0 Then
            SelectApplicationById(selectedId)
        ElseIf _applicationList.Items.Count > 0 Then
            _applicationList.SelectedIndex = 0
        End If
    End Sub

    Private Sub ApplicationList_SelectedIndexChanged(sender As Object, e As EventArgs)
        Dim application As AssistanceApplication = GetSelectedApplication()
        If application Is Nothing Then
            _txtDetails.Text = ""
            Return
        End If

        Dim builder As New StringBuilder()
        builder.AppendLine($"Application ID: {application.ApplicationId}")
        builder.AppendLine($"Applicant: {application.ApplicantName}")
        builder.AppendLine($"Household Size: {application.HouseholdSize}")
        builder.AppendLine($"Annual Income: {application.AnnualIncome:C}")
        builder.AppendLine($"Income Verified: {application.IncomeVerified}")
        builder.AppendLine($"Verification Date: {FormatVerificationDate(application.VerificationDate)}")
        builder.AppendLine($"Status: {application.Status}")
        _txtDetails.Text = builder.ToString()
    End Sub

    Private Sub FindIssuesHandler(sender As Object, e As EventArgs)
        Dim builder As New StringBuilder()
        builder.AppendLine("Inconsistent Applications")
        builder.AppendLine()

        Dim foundIssue As Boolean = False
        For Each application In _repository.GetAllApplications()
            Dim errors As List(Of String) = _validator.Validate(application)
            If errors.Count = 0 Then
                Continue For
            End If

            foundIssue = True
            builder.AppendLine($"{application.ApplicationId} | {application.ApplicantName} | {application.Status}")
            For Each errorMessage In errors
                builder.AppendLine($"  - {errorMessage}")
            Next
            builder.AppendLine()
        Next

        If Not foundIssue Then
            builder.AppendLine("No inconsistent applications were found.")
        End If

        ShowMessage(builder.ToString())
    End Sub

    Private Sub ValidateApplicationHandler(sender As Object, e As EventArgs)
        Dim application As AssistanceApplication = GetSelectedApplication()
        If application Is Nothing Then
            ShowMessage("Select an application first.")
            Return
        End If

        Dim errors As List(Of String) = _validator.Validate(application)
        Dim builder As New StringBuilder()
        builder.AppendLine($"Validation for application {application.ApplicationId}")
        builder.AppendLine()

        If errors.Count = 0 Then
            builder.AppendLine("VALIDATION PASSED")
            builder.AppendLine("The application data is internally consistent.")
            builder.AppendLine("This does not mean the applicant is eligible for assistance.")
        Else
            builder.AppendLine("VALIDATION FAILED")
            For Each errorMessage In errors
                builder.AppendLine($"- {errorMessage}")
            Next
        End If

        ShowMessage(builder.ToString())
    End Sub

    Private Sub CorrectVerificationHandler(sender As Object, e As EventArgs)
        Dim application As AssistanceApplication = GetSelectedApplication()
        If application Is Nothing Then
            ShowMessage("Select an application first.")
            Return
        End If

        Dim hasInconsistency As Boolean =
            application.IncomeVerified AndAlso Not application.VerificationDate.HasValue

        If Not hasInconsistency Then
            ShowMessage("This application does not have the verification inconsistency.")
            Return
        End If

        Dim confirm As DialogResult = MessageBox.Show(
            "Reset IncomeVerified to False?" & Environment.NewLine &
            "A verification date will NOT be invented.",
            "Confirm Correction",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question)

        If confirm <> DialogResult.Yes Then
            ShowMessage("Correction cancelled. The record was left unchanged.")
            Return
        End If

        Dim result As OperationResult = _repository.CorrectVerificationIssue(application.ApplicationId)
        ShowOperationResult(result)
        RefreshApplicationList()
    End Sub

    Private Sub MarkVerifiedHandler(sender As Object, e As EventArgs)
        Dim applicationId As Integer = GetSelectedApplicationId()
        If applicationId = 0 Then
            ShowMessage("Select an application first.")
            Return
        End If

        Dim result As OperationResult = _repository.MarkIncomeVerified(applicationId)
        ShowOperationResult(result)
        RefreshApplicationList()
    End Sub

    Private Sub ApproveHandler(sender As Object, e As EventArgs)
        Dim applicationId As Integer = GetSelectedApplicationId()
        If applicationId = 0 Then
            ShowMessage("Select an application first.")
            Return
        End If

        Dim result As OperationResult = _repository.ChangeStatus(applicationId, "Approved")
        ShowOperationResult(result)
        RefreshApplicationList()
    End Sub

    Private Sub ViewAuditHandler(sender As Object, e As EventArgs)
        Dim builder As New StringBuilder()
        builder.AppendLine("Audit History")
        builder.AppendLine()

        Dim entries As List(Of AuditLogEntry) = _repository.GetAuditLog()
        If entries.Count = 0 Then
            builder.AppendLine("No audited changes have been made in this session.")
        Else
            For Each entry In entries
                builder.AppendLine($"{entry.ChangedAt}: {entry.Action} on {entry.ApplicationId}")
                builder.AppendLine($"  {entry.OldValue} -> {entry.NewValue}")
                builder.AppendLine($"  {entry.Reason}")
                builder.AppendLine()
            Next
        End If

        ShowMessage(builder.ToString())
    End Sub

    Private Function GetSelectedApplication() As AssistanceApplication
        Dim applicationId As Integer = GetSelectedApplicationId()
        If applicationId = 0 Then
            Return Nothing
        End If

        Return _repository.GetApplicationById(applicationId)
    End Function

    Private Function GetSelectedApplicationId() As Integer
        If _applicationList.SelectedItem Is Nothing Then
            Return 0
        End If

        Dim text As String = _applicationList.SelectedItem.ToString()
        Dim parts As String() = text.Split("|"c)
        Dim idValue As Integer
        If parts.Length = 0 OrElse Not Integer.TryParse(parts(0).Trim(), idValue) Then
            Return 0
        End If

        Return idValue
    End Function

    Private Sub SelectApplicationById(applicationId As Integer)
        For index As Integer = 0 To _applicationList.Items.Count - 1
            Dim text As String = _applicationList.Items(index).ToString()
            If text.StartsWith(applicationId.ToString() & " |") Then
                _applicationList.SelectedIndex = index
                Return
            End If
        Next
    End Sub

    Private Sub ShowOperationResult(result As OperationResult)
        ShowMessage(result.Message & Environment.NewLine & $"Reason code: {result.Reason}")
    End Sub

    Private Sub ShowMessage(message As String)
        _txtOutput.Text = message
    End Sub

    Private Function FormatVerificationDate(verificationDate As Nullable(Of DateTime)) As String
        If verificationDate.HasValue Then
            Return verificationDate.Value.ToShortDateString()
        End If

        Return "Missing"
    End Function

End Class
