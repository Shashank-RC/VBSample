Imports Microsoft.VisualStudio.TestTools.UnitTesting

<TestClass>
Public Class ApplicationValidatorTests

    Private ReadOnly _validator As New ApplicationValidator()
    Private ReadOnly _workflow As New ApplicationWorkflow()

    <TestMethod>
    Public Sub Validate_ConsistentApplication_ReturnsNoErrors()
        Dim application As New AssistanceApplication With {
            .ApplicationId = 2001,
            .ApplicantName = "Test Applicant",
            .HouseholdSize = 2,
            .AnnualIncome = 20000D,
            .IncomeVerified = True,
            .VerificationDate = New DateTime(2024, 9, 1),
            .Status = "Under Review"
        }

        Dim errors As List(Of String) = _validator.Validate(application)

        Assert.AreEqual(0, errors.Count)
    End Sub

    <TestMethod>
    Public Sub Validate_MissingApplicantName_ReturnsError()
        Dim application As AssistanceApplication = CreateValidApplication()
        application.ApplicantName = "   "

        Dim errors As List(Of String) = _validator.Validate(application)

        Assert.AreEqual(1, errors.Count)
        Assert.AreEqual("Applicant name must not be empty.", errors(0))
    End Sub

    <TestMethod>
    Public Sub Validate_InvalidHouseholdSize_ReturnsError()
        Dim application As AssistanceApplication = CreateValidApplication()
        application.HouseholdSize = 0

        Dim errors As List(Of String) = _validator.Validate(application)

        Assert.AreEqual(1, errors.Count)
        Assert.AreEqual("Household size must be greater than zero.", errors(0))
    End Sub

    <TestMethod>
    Public Sub Validate_NegativeAnnualIncome_ReturnsError()
        Dim application As AssistanceApplication = CreateValidApplication()
        application.AnnualIncome = -100D

        Dim errors As List(Of String) = _validator.Validate(application)

        Assert.AreEqual(1, errors.Count)
        Assert.AreEqual("Annual income cannot be negative.", errors(0))
    End Sub

    <TestMethod>
    Public Sub Validate_VerifiedIncomeWithoutDate_ReturnsError()
        Dim application As AssistanceApplication = CreateValidApplication()
        application.IncomeVerified = True
        application.VerificationDate = Nothing

        Dim errors As List(Of String) = _validator.Validate(application)

        Assert.AreEqual(1, errors.Count)
        Assert.AreEqual("Income is marked as verified, but the verification date is missing.", errors(0))
    End Sub

    <TestMethod>
    Public Sub Validate_UnverifiedIncomeWithDate_ReturnsError()
        Dim application As AssistanceApplication = CreateValidApplication()
        application.IncomeVerified = False
        application.VerificationDate = New DateTime(2024, 8, 20)

        Dim errors As List(Of String) = _validator.Validate(application)

        Assert.AreEqual(1, errors.Count)
        Assert.AreEqual("Income is not verified, but a verification date is present.", errors(0))
    End Sub

    <TestMethod>
    Public Sub Validate_InvalidStatus_ReturnsError()
        Dim application As AssistanceApplication = CreateValidApplication()
        application.Status = "In Progress"

        Dim errors As List(Of String) = _validator.Validate(application)

        Assert.AreEqual(1, errors.Count)
        Assert.AreEqual("Application status must be Pending, Under Review, Approved, or Rejected.", errors(0))
    End Sub

    <TestMethod>
    Public Sub CreateApplication_ValidInput_AddsPendingApplicationAndAudit()
        Dim repository As New ApplicationRepository()

        Dim result As OperationResult = repository.CreateApplication("New Applicant", 2, 18000D)

        Assert.IsTrue(result.Success)
        Assert.AreEqual("Created", result.Reason)

        Dim created As AssistanceApplication = repository.GetApplicationById(1006)
        Assert.IsNotNull(created)
        Assert.AreEqual("Pending", created.Status)
        Assert.AreEqual(1, repository.GetAuditLog().Count)
        Assert.AreEqual("Created", repository.GetAuditLog()(0).Action)
    End Sub

    <TestMethod>
    Public Sub CreateApplication_InvalidIncome_ReturnsValidationFailure()
        Dim repository As New ApplicationRepository()
        Dim originalCount As Integer = repository.GetAllApplications().Count

        Dim result As OperationResult = repository.CreateApplication("Bad Income", 2, -10D)

        Assert.IsFalse(result.Success)
        Assert.AreEqual("ValidationFailed", result.Reason)
        Assert.AreEqual(originalCount, repository.GetAllApplications().Count)
        Assert.AreEqual(0, repository.GetAuditLog().Count)
    End Sub

    <TestMethod>
    Public Sub UpdateApplication_Finalized_LeavesUnchanged()
        Dim repository As New ApplicationRepository()
        Dim approved As AssistanceApplication = repository.GetApplicationById(1004)
        Dim originalName As String = approved.ApplicantName

        Dim result As OperationResult = repository.UpdateApplication(1004, "Changed Name", 2, 10000D)

        Assert.IsFalse(result.Success)
        Assert.AreEqual("Finalized", result.Reason)
        Assert.AreEqual(originalName, approved.ApplicantName)
    End Sub

    <TestMethod>
    Public Sub ChangeStatus_PendingToUnderReview_Succeeds()
        Dim repository As New ApplicationRepository()

        Dim result As OperationResult = repository.ChangeStatus(1001, "Under Review")

        Assert.IsTrue(result.Success)
        Assert.AreEqual("Under Review", repository.GetApplicationById(1001).Status)
        Assert.AreEqual("StatusChanged", repository.GetAuditLog()(0).Action)
    End Sub

    <TestMethod>
    Public Sub ChangeStatus_UnderReviewToApproved_WhenInconsistent_Fails()
        Dim repository As New ApplicationRepository()

        Dim result As OperationResult = repository.ChangeStatus(1002, "Approved")

        Assert.IsFalse(result.Success)
        Assert.AreEqual("ValidationFailed", result.Reason)
        Assert.AreEqual("Under Review", repository.GetApplicationById(1002).Status)
    End Sub

    <TestMethod>
    Public Sub ChangeStatus_UnderReviewToApproved_WhenUnverified_Fails()
        Dim repository As New ApplicationRepository()
        repository.CorrectVerificationIssue(1002)

        Dim result As OperationResult = repository.ChangeStatus(1002, "Approved")

        Assert.IsFalse(result.Success)
        Assert.AreEqual("NotVerified", result.Reason)
        Assert.AreEqual("Under Review", repository.GetApplicationById(1002).Status)
    End Sub

    <TestMethod>
    Public Sub Workflow_AfterCorrectionAndVerification_CanApprove()
        Dim repository As New ApplicationRepository()

        Dim correction As OperationResult = repository.CorrectVerificationIssue(1002)
        Dim verification As OperationResult = repository.MarkIncomeVerified(1002)
        Dim approval As OperationResult = repository.ChangeStatus(1002, "Approved")

        Assert.IsTrue(correction.Success)
        Assert.IsTrue(verification.Success)
        Assert.IsTrue(approval.Success)
        Assert.AreEqual("Approved", repository.GetApplicationById(1002).Status)
        Assert.AreEqual(3, repository.GetAuditLog().Count)
    End Sub

    <TestMethod>
    Public Sub EvaluateTransition_InvalidPath_ReturnsInvalidTransition()
        Dim application As AssistanceApplication = CreateValidApplication()
        application.Status = "Pending"

        Dim result As OperationResult = _workflow.EvaluateTransition(application, "Approved")

        Assert.IsFalse(result.Success)
        Assert.AreEqual("InvalidTransition", result.Reason)
    End Sub

    <TestMethod>
    Public Sub CorrectVerificationIssue_SeededInconsistency_ResetsOnlyIncomeVerified()
        Dim repository As New ApplicationRepository()
        Dim application As AssistanceApplication = repository.GetApplicationById(1002)
        Dim originalName As String = application.ApplicantName
        Dim originalIncome As Decimal = application.AnnualIncome
        Dim originalStatus As String = application.Status

        Dim result As OperationResult = repository.CorrectVerificationIssue(1002)

        Assert.IsTrue(result.Success)
        Assert.AreEqual("Corrected", result.Reason)
        Assert.IsFalse(application.IncomeVerified)
        Assert.IsFalse(application.VerificationDate.HasValue)
        Assert.AreEqual(originalName, application.ApplicantName)
        Assert.AreEqual(originalIncome, application.AnnualIncome)
        Assert.AreEqual(originalStatus, application.Status)
        Assert.AreEqual(0, _validator.Validate(application).Count)
    End Sub

    <TestMethod>
    Public Sub CorrectVerificationIssue_ConsistentOrFinalized_LeavesUnchanged()
        Dim repository As New ApplicationRepository()
        Dim consistent As AssistanceApplication = repository.GetApplicationById(1003)
        Dim finalized As AssistanceApplication = repository.GetApplicationById(1004)
        Dim consistentVerified As Boolean = consistent.IncomeVerified
        Dim finalizedVerified As Boolean = finalized.IncomeVerified

        Dim consistentResult As OperationResult = repository.CorrectVerificationIssue(1003)
        Dim finalizedResult As OperationResult = repository.CorrectVerificationIssue(1004)

        Assert.IsFalse(consistentResult.Success)
        Assert.AreEqual("NoInconsistency", consistentResult.Reason)
        Assert.IsFalse(finalizedResult.Success)
        Assert.AreEqual("Finalized", finalizedResult.Reason)
        Assert.AreEqual(consistentVerified, consistent.IncomeVerified)
        Assert.AreEqual(finalizedVerified, finalized.IncomeVerified)
        Assert.AreEqual(0, repository.GetAuditLog().Count)
    End Sub

    <TestMethod>
    Public Sub MarkIncomeVerified_WhenInconsistent_IsBlocked()
        Dim repository As New ApplicationRepository()

        Dim result As OperationResult = repository.MarkIncomeVerified(1002)

        Assert.IsFalse(result.Success)
        Assert.AreEqual("InconsistentData", result.Reason)
    End Sub

    <TestMethod>
    Public Sub FindInconsistentApplications_SeedData_IncludesKnownProblemRecords()
        Dim repository As New ApplicationRepository()
        Dim inconsistentIds As New List(Of Integer)()

        For Each application In repository.GetAllApplications()
            If _validator.Validate(application).Count > 0 Then
                inconsistentIds.Add(application.ApplicationId)
            End If
        Next

        Assert.IsTrue(inconsistentIds.Contains(1002))
        Assert.IsTrue(inconsistentIds.Contains(1005))
        Assert.IsFalse(inconsistentIds.Contains(1001))
        Assert.IsFalse(inconsistentIds.Contains(1003))
        Assert.IsFalse(inconsistentIds.Contains(1004))
    End Sub

    <TestMethod>
    Public Sub SearchByStatus_UnderReview_ReturnsExpectedApplications()
        Dim repository As New ApplicationRepository()

        Dim matches As List(Of AssistanceApplication) = repository.SearchByStatus("Under Review")

        Assert.AreEqual(2, matches.Count)
        Assert.AreEqual(1002, matches(0).ApplicationId)
        Assert.AreEqual(1003, matches(1).ApplicationId)
    End Sub

    Private Function CreateValidApplication() As AssistanceApplication
        Return New AssistanceApplication With {
            .ApplicationId = 2000,
            .ApplicantName = "Valid Applicant",
            .HouseholdSize = 1,
            .AnnualIncome = 15000D,
            .IncomeVerified = False,
            .VerificationDate = Nothing,
            .Status = "Pending"
        }
    End Function

End Class
