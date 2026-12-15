# Migration review and recovery

## 15 December · CampusLinks

20261214184554_CampusLinks follows the six existing lab migrations. It adds nullable Complaints.Category, InboxItems.RelatedArea and RelatedId, two check constraints and an audit index on TargetId and OccurredUtc. Existing nulls retain their original meaning. The five approved categories and supported reference pairs are constrained. Ownership remains enforced by the read service. Historical events were not fabricated.

The initial backup path failed before migration. The corrected copy-only backup processed 890 pages and passed RESTORE VERIFYONLY. This checks backup readability and is distinct from a restore rehearsal. Reviewed upgrade.sql and rollback.sql. Only UniPassFrontendTest received this deployment. Removing the three columns would discard newly captured categories and links. Do not roll back without an approved backup and reconciliation. EF reports no pending model change. The protected database remains on its four original migrations. Earlier review below is historical.

## Scope

The existing development database is protected. Its applied sequence is 20261211134249_InitialAcademicFoundation, 20261212172508_FoundationAudit, 20261212173001_IdentityAndDevices and 20261213072122_Stage4Attendance. Neither these migrations nor the permanent connection settings were edited. The new binaries require the two later migrations for full use. Readiness with pending migrations should fail. Keep this build pointed at the test database.

## Reviewed changes

1. **20261214170052_CampusOperations** creates 16 tables for academic metadata and change history, invitations, decisions, leave, catalogue and circulation, visits, complaints and responses, and inbox. Optional student program, teacher department and designation, and session room preserve the existing synthetic graph. Existing offerings keep their historical codes. New offerings require existing course and term. The migration temporarily drops the attempt composite index, makes AttemptId nullable and recreates a unique filtered index. Attendance requires either a station attempt or teacher identity with a nonblank reason. Additional restrictive foreign keys protect the source records. Existing attempt-backed records need no conversion. Review large-table locking and free space before any separate rollout.
2. **20261214171605_VisitReview** adds nullable reviewer, review time, decision and reason plus a restrictive account reference and check constraint. A visit cannot enter until approved. The only retained test database had zero visits before upgrade. An installation that already has entries must stop for evidence-based reconciliation before applying this constraint. Never assume historical approvals.

Filtered unique keys protect pending academic invitations, pending correction requests and outstanding loans. Existing single-role uniqueness, permanent account links, class-session and attendance uniqueness remain enforced. SQL transactions include inbox and audit writes. Mutable workflow rows use rowversion and serializable writes. Referential actions are restrictive. There is no physical reader data conversion.

## Evidence and limitations

The initial standalone CampusOperations SQL batch encountered SQL Server compile-time resolution of newly added proof columns. There were still four migrations and no new proof columns or loan table. The EF runner sent separate commands and applied the reviewed migration successfully. The generated SQL files are for review only. Do not execute a combined SQL batch. Stage 4 to current was exercised against a populated UniPassFrontendTest and from fresh disposable test databases. A second backup was made before VisitReview. Six migrations, five accounts and zero disabled or untrusted foreign keys were verified after the second upgrade. No application migration on startup.

The reverse scripts drop new tables and columns, including all approvals and delivery state. CampusOperations Down refuses to convert manual records into invented station IDs. Reverse scripts are destructive. They were reviewed, not executed against persistent data. Copy-only SQL backups with checksums were created in SQL Server's configured backup directory. RESTORE VERIFYONLY passed. A separate GUID-named copy restored from the five-migration backup passed DBCC CHECKDB, contained five accounts and was removed. Keep these backups private.

## Future deployment only

No permission to deploy to UniPassDevelopment is implied. The following commands are a review reference for a later, separately authorized maintenance window. Use the exact reviewed build. Verify server, database and four-entry history in the same session. Stop writers, take a fresh COPY_ONLY backup WITH CHECKSUM, verify it, and restore it with MOVE under a new isolated database name. Run DBCC CHECKDB and the full suite against a separate approved copy. Back up Data Protection keys and deployment configuration separately under restricted access. Verify that Visits has no incompatible entries before the second update.

```powershell
# Future authorized maintenance only. This block is intentionally inert.
if ($false) {
    $target='Server=.\SQLEXPRESS;Database=UniPassDevelopment;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
    dotnet ef database update 20261214170052_CampusOperations --project src/UniPass.Api --connection $target
    if ($LASTEXITCODE) { throw 'Stop and inspect migration history' }
    dotnet ef database update 20261214171605_VisitReview --project src/UniPass.Api --connection $target
}
```

Recheck trusted constraints, history, original counts, model consistency, health and role scope before reopening. On any failure keep writers stopped, preserve diagnostics without secrets, inspect transaction rollback and restore the verified backup to a separate target. Obtain explicit recovery approval before any cutover. Restore matching code, configuration and protected keys. Never use an unreviewed Down or replace a live database in place.
