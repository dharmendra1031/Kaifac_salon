-- Emergency rollback after cutover: restores the entire fresh pre-cutover backup.
-- Run in master only, after stopping API/POS and confirming the backup belongs
-- to KeifacSalonDB. All writes since that backup will be lost.
-- Fill @BackupPath and set @Apply = 1 only in a reviewed execution copy.
SET NOCOUNT ON;
DECLARE @Apply bit = 0;
DECLARE @BackupPath nvarchar(4000) = N'';
IF DB_NAME() <> N'master'
    THROW 51000, 'Run rollback only from master.', 1;
IF DB_ID(N'KeifacSalonDB') IS NULL
    THROW 51001, 'KeifacSalonDB does not exist.', 1;
IF @Apply <> 1 OR @BackupPath = N''
    THROW 51002, 'Rollback guard: review backup path and set @Apply = 1.', 1;

RESTORE VERIFYONLY FROM DISK = @BackupPath WITH CHECKSUM;
BEGIN TRY
    ALTER DATABASE [KeifacSalonDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    RESTORE DATABASE [KeifacSalonDB] FROM DISK = @BackupPath WITH REPLACE, CHECKSUM;
    ALTER DATABASE [KeifacSalonDB] SET MULTI_USER;
END TRY
BEGIN CATCH
    IF DB_ID(N'KeifacSalonDB') IS NOT NULL
        ALTER DATABASE [KeifacSalonDB] SET MULTI_USER;
    THROW;
END CATCH;
