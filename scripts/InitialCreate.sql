-- InitialCreate.sql
-- Creates schemas, tables, indexes, foreign keys, rowversion and audit columns
SET NOCOUNT ON;

-- Create schemas
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'prj')
	EXEC('CREATE SCHEMA prj');

-- Categories
IF OBJECT_ID('prj.Categories', 'U') IS NULL
BEGIN
	CREATE TABLE prj.Categories (
		Id uniqueidentifier NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
		Name nvarchar(200) NOT NULL,
		Description nvarchar(1000) NULL,
		CreationTime datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
		LastModificationTime datetime2 NULL,
		CreatedBy nvarchar(256) NULL,
		LastModifiedBy nvarchar(256) NULL,
		IsDeleted bit NOT NULL DEFAULT(0),
		RowVersion rowversion NOT NULL
	);

	CREATE INDEX IX_Categories_Name ON prj.Categories(Name);
END

-- Projects
IF OBJECT_ID('prj.Projects', 'U') IS NULL
BEGIN
	CREATE TABLE prj.Projects (
		Id uniqueidentifier NOT NULL CONSTRAINT PK_Projects PRIMARY KEY,
		Name nvarchar(200) NOT NULL,
		Description nvarchar(2000) NULL,
		CategoryId uniqueidentifier NOT NULL,
		CreationTime datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
		LastModificationTime datetime2 NULL,
		CreatedBy nvarchar(256) NULL,
		LastModifiedBy nvarchar(256) NULL,
		IsDeleted bit NOT NULL DEFAULT(0),
		RowVersion rowversion NOT NULL
	);

	ALTER TABLE prj.Projects
		ADD CONSTRAINT FK_Projects_Categories_CategoryId FOREIGN KEY (CategoryId)
		REFERENCES prj.Categories(Id) ON DELETE NO ACTION;

	CREATE INDEX IX_Projects_Name ON prj.Projects(Name);
	CREATE INDEX IX_Projects_CategoryId ON prj.Projects(CategoryId);
END

-- ProjectIntegrations
IF OBJECT_ID('prj.ProjectIntegrations', 'U') IS NULL
BEGIN
	CREATE TABLE prj.ProjectIntegrations (
		Id uniqueidentifier NOT NULL CONSTRAINT PK_ProjectIntegrations PRIMARY KEY,
		ProjectId uniqueidentifier NOT NULL,
		IntegrationType nvarchar(200) NOT NULL,
		ConfigurationJson nvarchar(max) NULL,
		CreationTime datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
		LastModificationTime datetime2 NULL,
		CreatedBy nvarchar(256) NULL,
		LastModifiedBy nvarchar(256) NULL,
		IsDeleted bit NOT NULL DEFAULT(0),
		RowVersion rowversion NOT NULL
	);

	ALTER TABLE prj.ProjectIntegrations
		ADD CONSTRAINT FK_ProjectIntegrations_Projects_ProjectId FOREIGN KEY (ProjectId)
		REFERENCES prj.Projects(Id) ON DELETE CASCADE;

	CREATE INDEX IX_ProjectIntegrations_ProjectId ON prj.ProjectIntegrations(ProjectId);
	CREATE INDEX IX_ProjectIntegrations_IntegrationType ON prj.ProjectIntegrations(IntegrationType);
END

PRINT 'InitialCreate.sql completed.';
