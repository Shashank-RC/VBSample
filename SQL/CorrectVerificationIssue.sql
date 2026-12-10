-- Illustrative only. Not used by the application.
-- Hypothetical correction for application 1002 (verified income with NULL VerificationDate).
-- Rolls back by default.

SELECT
    ApplicationId,
    ApplicantName,
    HouseholdSize,
    AnnualIncome,
    IncomeVerified,
    VerificationDate,
    Status
FROM AssistanceApplications
WHERE ApplicationId = 1002;

BEGIN TRANSACTION;

    UPDATE AssistanceApplications
    SET IncomeVerified = 0
    WHERE ApplicationId = 1002
      AND IncomeVerified = 1
      AND VerificationDate IS NULL
      AND Status <> 'Approved';

    IF @@ROWCOUNT = 1
    BEGIN
        PRINT 'Correction applied to application 1002.';
    END
    ELSE
    BEGIN
        PRINT 'No row updated. The inconsistency may not exist, or the application is finalized.';
    END

    SELECT
        ApplicationId,
        ApplicantName,
        HouseholdSize,
        AnnualIncome,
        IncomeVerified,
        VerificationDate,
        Status
    FROM AssistanceApplications
    WHERE ApplicationId = 1002;

ROLLBACK TRANSACTION;
